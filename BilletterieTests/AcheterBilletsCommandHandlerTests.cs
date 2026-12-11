using AutoMapper;
using Billetterie.Application.Common;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Application.Features.Achats;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Moq;

namespace BilletterieTests;

public class AcheterBilletsCommandHandlerTests
{
    private sealed class TestContext
    {
        public Mock<IAchatRepository> Achats { get; } = new();
        public Mock<ITypeBilletRepository> Types { get; } = new();
        public Mock<ISpectateurRepository> Spectateurs { get; } = new();
        public Mock<IPointVenteRepository> PointsVente { get; } = new();
        public Mock<ICurrentUserService> User { get; } = new();
        public Mock<IMapper> Mapper { get; } = new();

        public Spectateur Spectateur { get; } = new()
        {
            Id = 5,
            Nom = "Test",
            Prenom = "Spectateur",
            Email = "test@example.com",
            UserId = "user-1"
        };

        public TypeBillet TypeBillet { get; } = new()
        {
            Id = 10,
            Libelle = "Standard",
            Tarif = 30m,
            QuantiteTotale = 100,
            QuantiteRestante = 100,
            EvenementId = 20,
            Evenement = new Evenement
            {
                Id = 20,
                Titre = "Concert de test",
                DateDebut = DateTime.Now.AddDays(10),
                DateFin = DateTime.Now.AddDays(10).AddHours(3)
            }
        };

        public Achat Achat { get; } = new()
        {
            Id = 1,
            Quantite = 2,
            MontantTotal = 60m,
            Statut = StatutAchat.Confirme,
            ModePaiement = ModePaiement.CarteBancaire,
            TypeBilletId = 10,
            SpectateurId = 5
        };

        public TestContext()
        {
            Achat.TypeBillet = TypeBillet;
            User.SetupGet(x => x.UserId).Returns("user-1");
            User.SetupGet(x => x.IsAdmin).Returns(false);

            Spectateurs
                .Setup(x => x.GetByUserIdAsync("user-1"))
                .ReturnsAsync(Spectateur);

            Types
                .Setup(x => x.GetWithEvenementAsync(10))
                .ReturnsAsync(TypeBillet);

            Achats
                .Setup(x => x.CreerAsync(
                    10, 5, 2, ModePaiement.CarteBancaire,
                    null, null))
                .ReturnsAsync(Achat);

            Achats
                .Setup(x => x.GetByIdAsync(1))
                .ReturnsAsync(Achat);

            Mapper
                .Setup(x => x.Map<AchatDto>(It.IsAny<Achat>()))
                .Returns(new AchatDto { Id = 1 });

        }

        public AcheterBilletsCommandHandler Handler()
        {
            return new AcheterBilletsCommandHandler(
                Achats.Object,
                Types.Object,
                Spectateurs.Object,
                PointsVente.Object,
                User.Object,
                Mapper.Object
            );
        }

        public AcheterBilletsCommand Command(
            ModePaiement mode = ModePaiement.CarteBancaire,
            int? pointDeVenteId = null)
        {
            return new AcheterBilletsCommand(new AchatCreateDto
            {
                TypeBilletId = 10,
                Quantite = 2,
                ModePaiement = mode,
                PointDeVenteId = pointDeVenteId
            });
        }
    }

    [Fact]
    public async Task Achat_En_Ligne_Valide_Retourne_Achat()
    {
        var context = new TestContext();

        var result = await context.Handler().Handle(
            context.Command(),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, result.Id);

        context.Achats.Verify(x => x.CreerAsync(
            10, 5, 2, ModePaiement.CarteBancaire, null, null),
            Times.Once);
    }

    [Fact]
    public async Task Achat_Sans_Fiche_Spectateur_Echoue()
    {
        var context = new TestContext();

        context.Spectateurs
            .Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync((Spectateur?)null);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            context.Handler().Handle(
                context.Command(),
                CancellationToken.None));

        context.Achats.Verify(
            x => x.CreerAsync(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<ModePaiement>(), It.IsAny<int?>(), It.IsAny<DateTime?>()),
            Times.Never);
    }

    [Fact]
    public async Task Achat_Avec_Type_Billet_Inexistant_Echoue()
    {
        var context = new TestContext();

        context.Types
            .Setup(x => x.GetWithEvenementAsync(10))
            .ReturnsAsync((TypeBillet?)null);

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            context.Handler().Handle(
                context.Command(),
                CancellationToken.None));
    }

    [Fact]
    public async Task Achat_Pour_Evenement_Deja_Commence_Echoue()
    {
        var context = new TestContext();

        context.TypeBillet.Evenement!.DateDebut =
            DateTime.Now.AddMinutes(-5);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            context.Handler().Handle(
                context.Command(),
                CancellationToken.None));

        context.Achats.Verify(
            x => x.CreerAsync(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<ModePaiement>(), It.IsAny<int?>(), It.IsAny<DateTime?>()),
            Times.Never);
    }

    [Fact]
    public async Task Reservation_Sans_Point_De_Vente_Echoue()
    {
        var context = new TestContext();

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            context.Handler().Handle(
                context.Command(ModePaiement.PointDeVente),
                CancellationToken.None));

        context.Achats.Verify(
            x => x.CreerAsync(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<ModePaiement>(), It.IsAny<int?>(), It.IsAny<DateTime?>()),
            Times.Never);
    }

    [Fact]
    public async Task Achat_Avec_Stock_Epuise_Echoue()
    {
        var context = new TestContext();

        context.TypeBillet.QuantiteRestante = 0;

        context.Achats
            .Setup(x => x.CreerAsync(
                10, 5, 2, ModePaiement.CarteBancaire, null, null))
            .ReturnsAsync((Achat?)null);

        await Assert.ThrowsAsync<ConflictException>(() =>
            context.Handler().Handle(
                context.Command(),
                CancellationToken.None));
    }

    [Fact]
    public async Task Reservation_Au_Point_De_Vente_Valide_Cree_Achat()
    {
        var context = new TestContext();

        context.PointsVente
            .Setup(x => x.GetByIdAsync(7))
            .ReturnsAsync(new PointDeVente
            {
                Id = 7,
                Nom = "Point de vente test",
                Adresse = "Adresse test",
                Ville = "Sfax"
            });

        DateTime? expiration = null;
        var debutTest = DateTime.Now;

        context.Achats
            .Setup(x => x.CreerAsync(
                10, 5, 2, ModePaiement.PointDeVente,
                7, It.IsAny<DateTime?>()))
            .Callback<int, int, int, ModePaiement, int?, DateTime?>(
                (_, _, _, _, _, date) => expiration = date)
            .ReturnsAsync(context.Achat);

        var result = await context.Handler().Handle(
            context.Command(ModePaiement.PointDeVente, 7),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.NotNull(expiration);
        Assert.True(expiration.Value > debutTest.AddHours(47));
        Assert.True(expiration.Value < debutTest.AddHours(49));

        context.Achats.Verify(x => x.CreerAsync(
            10, 5, 2, ModePaiement.PointDeVente,
            7, It.IsAny<DateTime?>()), Times.Once);
    }

    [Fact]
    public async Task Reservation_Avec_Point_De_Vente_Inexistant_Echoue()
    {
        var context = new TestContext();

        context.PointsVente
            .Setup(x => x.GetByIdAsync(7))
            .ReturnsAsync((PointDeVente?)null);

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            context.Handler().Handle(
                context.Command(ModePaiement.PointDeVente, 7),
                CancellationToken.None));

        context.Achats.Verify(x => x.CreerAsync(
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(),
            It.IsAny<ModePaiement>(), It.IsAny<int?>(),
            It.IsAny<DateTime?>()), Times.Never);
    }

    [Fact]
    public async Task Reservation_Trop_Proche_Du_Debut_Evenement_Echoue()
    {
        var context = new TestContext();

        context.PointsVente
            .Setup(x => x.GetByIdAsync(7))
            .ReturnsAsync(new PointDeVente
            {
                Id = 7,
                Nom = "Point de vente test",
                Adresse = "Adresse test",
                Ville = "Sfax"
            });

        context.TypeBillet.Evenement!.DateDebut =
            DateTime.Now.AddHours(2);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            context.Handler().Handle(
                context.Command(ModePaiement.PointDeVente, 7),
                CancellationToken.None));

        context.Achats.Verify(x => x.CreerAsync(
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(),
            It.IsAny<ModePaiement>(), It.IsAny<int?>(),
            It.IsAny<DateTime?>()), Times.Never);
    }

    [Fact]
    public async Task Achat_Avec_Stock_Insuffisant_Echoue()
    {
        var context = new TestContext();

        context.TypeBillet.QuantiteRestante = 1;

        context.Achats
            .Setup(x => x.CreerAsync(
                10, 5, 2, ModePaiement.CarteBancaire,
                null, null))
            .ReturnsAsync((Achat?)null);

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            context.Handler().Handle(
                context.Command(),
                CancellationToken.None));

        Assert.Contains("Stock insuffisant", exception.Message);
        Assert.Contains("1 billet(s) restant(s)", exception.Message);
    }

    // ===== TESTS ANNULATION ACHAT =====

    [Fact]
    public async Task AnnulerAchat_NotFound()
    {
        var context = new TestContext();
        context.Achats.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync((Achat?)null);

        var handler = new AnnulerAchatCommandHandler(
            context.Achats.Object, context.Spectateurs.Object, context.User.Object);

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new AnnulerAchatCommand(1), CancellationToken.None));
    }

    [Fact]
    public async Task AnnulerAchat_Forbidden_WhenAchatBelongsToAnotherSpectator()
    {
        var context = new TestContext();
        context.Achat.SpectateurId = 999;

        var handler = new AnnulerAchatCommandHandler(
            context.Achats.Object, context.Spectateurs.Object, context.User.Object);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => handler.Handle(new AnnulerAchatCommand(1), CancellationToken.None));
    }

    [Fact]
    public async Task AnnulerAchat_Conflict_WhenAlreadyCancelled()
    {
        var context = new TestContext();
        context.Achat.Statut = StatutAchat.Annule;

        var handler = new AnnulerAchatCommandHandler(
            context.Achats.Object, context.Spectateurs.Object, context.User.Object);

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.Handle(new AnnulerAchatCommand(1), CancellationToken.None));
    }

    [Fact]
    public async Task AnnulerAchat_BusinessRule_WhenTicketAlreadyUsed()
    {
        var context = new TestContext();
        context.Achat.Statut = StatutAchat.Utilise;

        var handler = new AnnulerAchatCommandHandler(
            context.Achats.Object, context.Spectateurs.Object, context.User.Object);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => handler.Handle(new AnnulerAchatCommand(1), CancellationToken.None));
    }

    [Fact]
    public async Task AnnulerAchat_BusinessRule_WhenEventAlreadyStarted()
    {
        var context = new TestContext();
        context.TypeBillet.Evenement!.DateDebut = DateTime.Now.AddHours(-1);

        var handler = new AnnulerAchatCommandHandler(
            context.Achats.Object, context.Spectateurs.Object, context.User.Object);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => handler.Handle(new AnnulerAchatCommand(1), CancellationToken.None));
    }

    [Fact]
    public async Task AnnulerAchat_Success()
    {
        var context = new TestContext();
        context.Achats.Setup(x => x.AnnulerAsync(1)).ReturnsAsync(true);

        var handler = new AnnulerAchatCommandHandler(
            context.Achats.Object, context.Spectateurs.Object, context.User.Object);

        await handler.Handle(new AnnulerAchatCommand(1), CancellationToken.None);

        context.Achats.Verify(x => x.AnnulerAsync(1), Times.Once);
    }

    [Fact]
    public async Task AnnulerAchat_Conflict_WhenRepositoryRefusesCancellation()
    {
        var context = new TestContext();
        context.Achats.Setup(x => x.AnnulerAsync(1)).ReturnsAsync(false);

        var handler = new AnnulerAchatCommandHandler(
            context.Achats.Object, context.Spectateurs.Object, context.User.Object);

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.Handle(new AnnulerAchatCommand(1), CancellationToken.None));
    }
    // ===== TESTS QR CODE ACHAT =====

    [Fact]
    public async Task GetQrCodeAchat_NotFound()
    {
        var context = new TestContext();
        context.Achats.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync((Achat?)null);

        var qr = new Mock<IQrCodeService>();
        var handler = new GetQrCodeAchatQueryHandler(
            context.Achats.Object, context.Spectateurs.Object,
            context.User.Object, qr.Object);

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new GetQrCodeAchatQuery(1), CancellationToken.None));
    }

    [Fact]
    public async Task GetQrCodeAchat_Forbidden()
    {
        var context = new TestContext();
        context.Achat.SpectateurId = 999;

        var qr = new Mock<IQrCodeService>();
        var handler = new GetQrCodeAchatQueryHandler(
            context.Achats.Object, context.Spectateurs.Object,
            context.User.Object, qr.Object);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => handler.Handle(new GetQrCodeAchatQuery(1), CancellationToken.None));
    }

    [Fact]
    public async Task GetQrCodeAchat_Conflict_WhenPurchaseCancelled()
    {
        var context = new TestContext();
        context.Achat.Statut = StatutAchat.Annule;

        var qr = new Mock<IQrCodeService>();
        var handler = new GetQrCodeAchatQueryHandler(
            context.Achats.Object, context.Spectateurs.Object,
            context.User.Object, qr.Object);

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.Handle(new GetQrCodeAchatQuery(1), CancellationToken.None));
    }

    [Fact]
    public async Task GetQrCodeAchat_UsesExistingCode()
    {
        var context = new TestContext();
        context.Achat.CodeBillet = "ABC123";

        var qr = new Mock<IQrCodeService>();
        var expected = new byte[] { 1, 2, 3 };

        qr.Setup(x => x.GenererPng(CodeBilletGenerator.PrefixeQr + "ABC123"))
            .Returns(expected);

        var handler = new GetQrCodeAchatQueryHandler(
            context.Achats.Object, context.Spectateurs.Object,
            context.User.Object, qr.Object);

        var result = await handler.Handle(
            new GetQrCodeAchatQuery(1), CancellationToken.None);

        Assert.Equal(expected, result);
        qr.Verify(x => x.GenererPng(
            CodeBilletGenerator.PrefixeQr + "ABC123"), Times.Once);
    }

    [Fact]
    public async Task GetQrCodeAchat_GeneratesAndAssignsCode()
    {
        var context = new TestContext();
        context.Achats.Setup(x => x.AssignerCodeAsync(
            1, It.IsAny<string>())).ReturnsAsync(true);

        var qr = new Mock<IQrCodeService>();
        qr.Setup(x => x.GenererPng(It.Is<string>(
            code => code.StartsWith(CodeBilletGenerator.PrefixeQr))))
            .Returns(new byte[] { 4, 5, 6 });

        var handler = new GetQrCodeAchatQueryHandler(
            context.Achats.Object, context.Spectateurs.Object,
            context.User.Object, qr.Object);

        var result = await handler.Handle(
            new GetQrCodeAchatQuery(1), CancellationToken.None);

        Assert.Equal(new byte[] { 4, 5, 6 }, result);
        context.Achats.Verify(x => x.AssignerCodeAsync(
            1, It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task GetQrCodeAchat_UsesReloadedCode_WhenAssignmentFails()
    {
        var context = new TestContext();
        var recharge = new Achat
        {
            Id = 1,
            CodeBillet = "CODE-RECUPERE",
            SpectateurId = 5
        };

        context.Achats.SetupSequence(x => x.GetByIdAsync(1))
            .ReturnsAsync(context.Achat)
            .ReturnsAsync(recharge);

        context.Achats.Setup(x => x.AssignerCodeAsync(
            1, It.IsAny<string>())).ReturnsAsync(false);

        var qr = new Mock<IQrCodeService>();
        qr.Setup(x => x.GenererPng(
            CodeBilletGenerator.PrefixeQr + "CODE-RECUPERE"))
            .Returns(new byte[] { 7, 8, 9 });

        var handler = new GetQrCodeAchatQueryHandler(
            context.Achats.Object, context.Spectateurs.Object,
            context.User.Object, qr.Object);

        var result = await handler.Handle(
            new GetQrCodeAchatQuery(1), CancellationToken.None);

        Assert.Equal(new byte[] { 7, 8, 9 }, result);
    }

    [Fact]
    public async Task GetQrCodeAchat_Conflict_WhenCodeCannotBeRecovered()
    {
        var context = new TestContext();

        context.Achats.SetupSequence(x => x.GetByIdAsync(1))
            .ReturnsAsync(context.Achat)
            .ReturnsAsync((Achat?)null);

        context.Achats.Setup(x => x.AssignerCodeAsync(
            1, It.IsAny<string>())).ReturnsAsync(false);

        var qr = new Mock<IQrCodeService>();
        var handler = new GetQrCodeAchatQueryHandler(
            context.Achats.Object, context.Spectateurs.Object,
            context.User.Object, qr.Object);

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.Handle(new GetQrCodeAchatQuery(1), CancellationToken.None));
    }}






