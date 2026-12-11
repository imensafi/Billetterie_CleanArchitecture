using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Application.Features.Achats;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Moq;

namespace BilletterieTests;

public class PaiementEtScanBilletHandlerTests
{
    private sealed class TestContext
    {
        public Mock<IAchatRepository> Achats { get; } = new();
        public Mock<IMapper> Mapper { get; } = new();

        public Achat Achat { get; } = new()
        {
            Id = 1,
            Quantite = 1,
            MontantTotal = 30m,
            Statut = StatutAchat.Reserve,
            ModePaiement = ModePaiement.PointDeVente,
            TypeBilletId = 10,
            SpectateurId = 5
        };

        public TestContext()
        {
            Achats.Setup(x => x.GetByCodeAsync(It.IsAny<string>()))
                .ReturnsAsync(() => Achat);

            Achats.Setup(x => x.GetByIdAsync(1))
                .ReturnsAsync(() => Achat);

            Mapper.Setup(x => x.Map<AchatDto>(It.IsAny<Achat>()))
                .Returns(new AchatDto { Id = 1 });
        }

        public ConfirmerPaiementCommandHandler PaiementHandler()
            => new(Achats.Object, Mapper.Object);

        public ScannerBilletCommandHandler ScanHandler()
            => new(Achats.Object, Mapper.Object);
    }

    // ==================== CONFIRMATION PAIEMENT ====================

    [Fact]
    public async Task Paiement_Billet_Inexistant_Declenche_NotFound()
    {
        var c = new TestContext();
        c.Achats.Setup(x => x.GetByCodeAsync(It.IsAny<string>()))
            .ReturnsAsync((Achat?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            c.PaiementHandler().Handle(
                new ConfirmerPaiementCommand("CODE-ABSENT"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Paiement_Achat_Annule_Declenche_Conflict()
    {
        var c = new TestContext();
        c.Achat.Statut = StatutAchat.Annule;

        await Assert.ThrowsAsync<ConflictException>(() =>
            c.PaiementHandler().Handle(
                new ConfirmerPaiementCommand("CODE-TEST"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Paiement_Achat_Deja_Paye_Declenche_Conflict()
    {
        var c = new TestContext();
        c.Achat.Statut = StatutAchat.Confirme;

        await Assert.ThrowsAsync<ConflictException>(() =>
            c.PaiementHandler().Handle(
                new ConfirmerPaiementCommand("CODE-TEST"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Paiement_Reservation_Expiree_Declenche_Conflict()
    {
        var c = new TestContext();
        c.Achat.Statut = StatutAchat.Reserve;
        c.Achat.ReservationExpireLe = DateTime.Now.AddMinutes(-10);

        await Assert.ThrowsAsync<ConflictException>(() =>
            c.PaiementHandler().Handle(
                new ConfirmerPaiementCommand("CODE-TEST"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Paiement_Refuse_Par_Repository_Declenche_Conflict()
    {
        var c = new TestContext();
        c.Achat.Statut = StatutAchat.Reserve;
        c.Achat.ReservationExpireLe = DateTime.Now.AddMinutes(10);

        c.Achats.Setup(x => x.ConfirmerPaiementAsync(
                1, It.IsAny<string>(), It.IsAny<DateTime>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<ConflictException>(() =>
            c.PaiementHandler().Handle(
                new ConfirmerPaiementCommand("CODE-TEST"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Paiement_Valide_Retourne_Achat_Confirme()
    {
        var c = new TestContext();
        c.Achat.Statut = StatutAchat.Reserve;
        c.Achat.ReservationExpireLe = DateTime.Now.AddMinutes(10);

        c.Achats.Setup(x => x.ConfirmerPaiementAsync(
                1, It.IsAny<string>(), It.IsAny<DateTime>()))
            .ReturnsAsync(true);

        var result = await c.PaiementHandler().Handle(
            new ConfirmerPaiementCommand("CODE-TEST"),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, result.Id);

        c.Achats.Verify(x => x.ConfirmerPaiementAsync(
            1, It.Is<string>(s => s.StartsWith("PDV-")),
            It.IsAny<DateTime>()), Times.Once);
    }

    // ==================== SCAN BILLET ====================

    [Fact]
    public async Task Scan_Billet_Inexistant_Declenche_NotFound()
    {
        var c = new TestContext();
        c.Achats.Setup(x => x.GetByCodeAsync(It.IsAny<string>()))
            .ReturnsAsync((Achat?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            c.ScanHandler().Handle(
                new ScannerBilletCommand("CODE-ABSENT"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Scan_Billet_Annule_Declenche_Conflict()
    {
        var c = new TestContext();
        c.Achat.Statut = StatutAchat.Annule;

        await Assert.ThrowsAsync<ConflictException>(() =>
            c.ScanHandler().Handle(
                new ScannerBilletCommand("CODE-TEST"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Scan_Billet_Non_Paye_Declenche_BusinessRule()
    {
        var c = new TestContext();
        c.Achat.Statut = StatutAchat.Reserve;

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            c.ScanHandler().Handle(
                new ScannerBilletCommand("CODE-TEST"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Scan_Billet_Deja_Utilise_Declenche_Conflict()
    {
        var c = new TestContext();
        c.Achat.Statut = StatutAchat.Utilise;

        await Assert.ThrowsAsync<ConflictException>(() =>
            c.ScanHandler().Handle(
                new ScannerBilletCommand("CODE-TEST"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Scan_Refuse_Par_Repository_Declenche_Conflict()
    {
        var c = new TestContext();
        c.Achat.Statut = StatutAchat.Confirme;

        c.Achats.Setup(x => x.MarquerUtiliseAsync(1))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<ConflictException>(() =>
            c.ScanHandler().Handle(
                new ScannerBilletCommand("CODE-TEST"),
                CancellationToken.None));
    }

    [Fact]
    public async Task Scan_Billet_Valide_Retourne_Achat()
    {
        var c = new TestContext();
        c.Achat.Statut = StatutAchat.Confirme;

        c.Achats.Setup(x => x.MarquerUtiliseAsync(1))
            .ReturnsAsync(true);

        var result = await c.ScanHandler().Handle(
            new ScannerBilletCommand("CODE-TEST"),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, result.Id);

        c.Achats.Verify(x => x.MarquerUtiliseAsync(1), Times.Once);
    }
}
