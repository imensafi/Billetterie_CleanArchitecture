using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Application.Features.Evenements;
using Billetterie.Application.Features.Spectateurs;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Moq;

namespace BilletterieTests;

public class EvenementsAndSpectateursHandlerTests
{
    private static EvenementCreateDto NouveauDto(int lieuId = 1, int? artisteId = null) => new()
    {
        Titre = "Concert Sfax",
        Description = "Description test",
        DateDebut = DateTime.Today.AddDays(10),
        DateFin = DateTime.Today.AddDays(11),
        LieuId = lieuId,
        ArtisteId = artisteId
    };

    [Fact]
    public async Task GetEvenementById_RetourneLeDetail()
    {
        var repo = new Mock<IEvenementRepository>();
        var mapper = new Mock<IMapper>();
        var evenement = new Evenement { Id = 1, Titre = "Concert" };
        var dto = new EvenementDetailDto { Id = 1, Titre = "Concert" };

        repo.Setup(x => x.GetDetailAsync(1)).ReturnsAsync(evenement);
        mapper.Setup(x => x.Map<EvenementDetailDto>(evenement)).Returns(dto);

        var handler = new GetEvenementByIdQueryHandler(repo.Object, mapper.Object);
        var result = await handler.Handle(new GetEvenementByIdQuery(1), CancellationToken.None);

        Assert.Equal("Concert", result.Titre);
    }

    [Fact]
    public async Task GetEvenementById_Inexistant_DeclencheNotFound()
    {
        var repo = new Mock<IEvenementRepository>();
        repo.Setup(x => x.GetDetailAsync(99)).ReturnsAsync((Evenement?)null);

        var handler = new GetEvenementByIdQueryHandler(repo.Object, new Mock<IMapper>().Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetEvenementByIdQuery(99), CancellationToken.None));
    }

    [Fact]
    public async Task GetStatistiques_RetourneLesCalculs()
    {
        var evenements = new Mock<IEvenementRepository>();
        var types = new Mock<ITypeBilletRepository>();
        var achats = new Mock<IAchatRepository>();

        evenements.Setup(x => x.GetDetailAsync(1))
            .ReturnsAsync(new Evenement { Id = 1, Titre = "Concert" });
        achats.Setup(x => x.GetStatistiquesAsync(1)).ReturnsAsync((500m, 5));
        types.Setup(x => x.SumQuantiteTotaleAsync(1, null)).ReturnsAsync(10);

        var handler = new GetStatistiquesEvenementQueryHandler(
            evenements.Object, types.Object, achats.Object);

        var result = await handler.Handle(
            new GetStatistiquesEvenementQuery(1), CancellationToken.None);

        Assert.Equal(500m, result.Recettes);
        Assert.Equal(5, result.BilletsVendus);
        Assert.Equal(10, result.QuantiteTotale);
        Assert.Equal(50m, result.TauxRemplissage);
    }

    [Fact]
    public async Task GetStatistiques_QuantiteTotaleNulle_RetourneTauxZero()
    {
        var evenements = new Mock<IEvenementRepository>();
        var types = new Mock<ITypeBilletRepository>();
        var achats = new Mock<IAchatRepository>();

        evenements.Setup(x => x.GetDetailAsync(1))
            .ReturnsAsync(new Evenement { Id = 1, Titre = "Concert" });
        achats.Setup(x => x.GetStatistiquesAsync(1)).ReturnsAsync((0m, 0));
        types.Setup(x => x.SumQuantiteTotaleAsync(1, null)).ReturnsAsync(0);

        var handler = new GetStatistiquesEvenementQueryHandler(
            evenements.Object, types.Object, achats.Object);

        var result = await handler.Handle(
            new GetStatistiquesEvenementQuery(1), CancellationToken.None);

        Assert.Equal(0m, result.TauxRemplissage);
    }

    [Fact]
    public async Task GetStatistiques_EvenementAbsent_DeclencheNotFound()
    {
        var evenements = new Mock<IEvenementRepository>();
        evenements.Setup(x => x.GetDetailAsync(99)).ReturnsAsync((Evenement?)null);

        var handler = new GetStatistiquesEvenementQueryHandler(
            evenements.Object, new Mock<ITypeBilletRepository>().Object,
            new Mock<IAchatRepository>().Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetStatistiquesEvenementQuery(99), CancellationToken.None));
    }

    [Fact]
    public async Task CreateEvenement_LieuAbsent_DeclencheValidation()
    {
        var lieux = new Mock<ILieuRepository>();
        lieux.Setup(x => x.GetByIdAsync(1)).ReturnsAsync((Lieu?)null);

        var handler = new CreateEvenementCommandHandler(
            new Mock<IEvenementRepository>().Object,
            lieux.Object,
            new Mock<IArtisteRepository>().Object,
            new Mock<IUnitOfWork>().Object,
            new Mock<IMapper>().Object);

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            handler.Handle(new CreateEvenementCommand(NouveauDto()), CancellationToken.None));
    }

    [Fact]
    public async Task CreateEvenement_ArtisteAbsent_DeclencheValidation()
    {
        var lieux = new Mock<ILieuRepository>();
        var artistes = new Mock<IArtisteRepository>();

        lieux.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(new Lieu { Id = 1 });
        artistes.Setup(x => x.GetByIdAsync(5)).ReturnsAsync((Artiste?)null);

        var handler = new CreateEvenementCommandHandler(
            new Mock<IEvenementRepository>().Object,
            lieux.Object, artistes.Object,
            new Mock<IUnitOfWork>().Object,
            new Mock<IMapper>().Object);

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            handler.Handle(new CreateEvenementCommand(NouveauDto(1, 5)), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateEvenement_EvenementAbsent_DeclencheNotFound()
    {
        var evenements = new Mock<IEvenementRepository>();
        evenements.Setup(x => x.GetByIdAsync(99)).ReturnsAsync((Evenement?)null);

        var handler = new UpdateEvenementCommandHandler(
            evenements.Object, new Mock<ILieuRepository>().Object,
            new Mock<IArtisteRepository>().Object,
            new Mock<IUnitOfWork>().Object, new Mock<IMapper>().Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateEvenementCommand(99, NouveauDto()), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateEvenement_LieuAbsent_DeclencheValidation()
    {
        var evenements = new Mock<IEvenementRepository>();
        var lieux = new Mock<ILieuRepository>();

        evenements.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(new Evenement { Id = 1 });
        lieux.Setup(x => x.GetByIdAsync(1)).ReturnsAsync((Lieu?)null);

        var handler = new UpdateEvenementCommandHandler(
            evenements.Object, lieux.Object,
            new Mock<IArtisteRepository>().Object,
            new Mock<IUnitOfWork>().Object, new Mock<IMapper>().Object);

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            handler.Handle(new UpdateEvenementCommand(1, NouveauDto()), CancellationToken.None));
    }

    [Fact]
    public async Task DeleteEvenement_AvecTypesBillets_DeclencheConflict()
    {
        var evenements = new Mock<IEvenementRepository>();

        evenements.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(new Evenement { Id = 1 });
        evenements.Setup(x => x.HasTypesBilletsAsync(1)).ReturnsAsync(true);

        var handler = new DeleteEvenementCommandHandler(
            evenements.Object, new Mock<IUnitOfWork>().Object);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new DeleteEvenementCommand(1), CancellationToken.None));

        evenements.Verify(x => x.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task DeleteEvenement_Inexistant_DeclencheNotFound()
    {
        var evenements = new Mock<IEvenementRepository>();
        evenements.Setup(x => x.GetByIdAsync(99)).ReturnsAsync((Evenement?)null);

        var handler = new DeleteEvenementCommandHandler(
            evenements.Object, new Mock<IUnitOfWork>().Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteEvenementCommand(99), CancellationToken.None));
    }

    [Fact]
    public async Task GetMonProfil_SansUtilisateur_DeclencheNotFound()
    {
        var user = new Mock<ICurrentUserService>();
        user.SetupGet(x => x.UserId).Returns((string?)null);

        var handler = new GetMonProfilQueryHandler(
            new Mock<ISpectateurRepository>().Object,
            user.Object, new Mock<IMapper>().Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetMonProfilQuery(), CancellationToken.None));
    }

    [Fact]
    public async Task GetMonProfil_SpectateurAbsent_DeclencheNotFound()
    {
        var user = new Mock<ICurrentUserService>();
        var repo = new Mock<ISpectateurRepository>();

        user.SetupGet(x => x.UserId).Returns("user-1");
        repo.Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync((Spectateur?)null);

        var handler = new GetMonProfilQueryHandler(
            repo.Object, user.Object, new Mock<IMapper>().Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetMonProfilQuery(), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateDomicile_SpectateurAbsent_DeclencheNotFound()
    {
        var user = new Mock<ICurrentUserService>();
        var repo = new Mock<ISpectateurRepository>();

        user.SetupGet(x => x.UserId).Returns("user-1");
        repo.Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync((Spectateur?)null);

        var handler = new UpdateDomicileCommandHandler(
            repo.Object, user.Object, new Mock<IMapper>().Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new UpdateDomicileCommand(new DomicileDto()),
                CancellationToken.None));
    }
}

