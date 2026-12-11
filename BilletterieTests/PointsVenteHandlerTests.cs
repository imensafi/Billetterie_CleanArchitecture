using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Application.Features.PointsVente;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Moq;

namespace BilletterieTests;

public class PointsVenteHandlerTests
{
    private readonly Mock<IPointVenteRepository> _points = new();
    private readonly Mock<ISpectateurRepository> _spectateurs = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IMapper> _mapper = new();

    private readonly PointDeVente _point = new()
    {
        Id = 1,
        Nom = "Guichet Centre",
        Adresse = "Avenue Habib Bourguiba",
        Ville = "Sfax",
        Latitude = 34.7400,
        Longitude = 10.7600,
        Telephone = "74123456",
        Horaires = "08h-17h"
    };

    private readonly PointVenteCreateDto _data = new()
    {
        Nom = "Nouveau guichet",
        Adresse = "Route de Tunis",
        Ville = "Sfax",
        Latitude = 34.7400,
        Longitude = 10.7600
    };

    public PointsVenteHandlerTests()
    {
        _mapper.Setup(x => x.Map<PointVenteDto>(It.IsAny<object>()))
            .Returns(new PointVenteDto { Id = 1, Nom = "Guichet Centre" });

        _mapper.Setup(x => x.Map<List<PointVenteDto>>(It.IsAny<object>()))
            .Returns((object source) =>
                ((IReadOnlyList<PointDeVente>)source)
                .Select(p => new PointVenteDto { Id = p.Id, Nom = p.Nom })
                .ToList());

        _mapper.Setup(x => x.Map<PointDeVente>(It.IsAny<object>()))
            .Returns(() => new PointDeVente
            {
                Nom = _data.Nom,
                Adresse = _data.Adresse,
                Ville = _data.Ville,
                Latitude = _data.Latitude,
                Longitude = _data.Longitude
            });

        _mapper.Setup(x => x.Map(
                It.IsAny<PointVenteCreateDto>(),
                It.IsAny<PointDeVente>()))
            .Returns((PointVenteCreateDto data, PointDeVente point) =>
            {
                point.Nom = data.Nom;
                point.Adresse = data.Adresse;
                point.Ville = data.Ville;
                point.Latitude = data.Latitude;
                point.Longitude = data.Longitude;
                return point;
            });

        _uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }

    // ==================== LISTE PAGINEE ====================

    [Fact]
    public async Task GetPointsVente_Retourne_Liste_Paginee()
    {
        var page = new PagedResult<PointDeVente>
        {
            Items = new List<PointDeVente> { _point },
            Page = 2,
            PageSize = 5,
            TotalCount = 6
        };

        _points.Setup(x => x.GetPagedAsync(2, 5, "Sfax"))
            .ReturnsAsync(page);

        var handler = new GetPointsVenteQueryHandler(
            _points.Object, _mapper.Object);

        var result = await handler.Handle(
            new GetPointsVenteQuery(2, 5, "Sfax"),
            CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(2, result.Page);
        Assert.Equal(5, result.PageSize);
        Assert.Equal(6, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal("Guichet Centre", result.Items[0].Nom);
    }

    // ==================== DETAIL ====================

    [Fact]
    public async Task GetPointVente_Inexistant_Declenche_NotFound()
    {
        _points.Setup(x => x.GetByIdAsync(99))
            .ReturnsAsync((PointDeVente?)null);

        var handler = new GetPointVenteByIdQueryHandler(
            _points.Object, _mapper.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetPointVenteByIdQuery(99), CancellationToken.None));
    }

    [Fact]
    public async Task GetPointVente_Existant_Retourne_Dto()
    {
        _points.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(_point);

        var handler = new GetPointVenteByIdQueryHandler(
            _points.Object, _mapper.Object);

        var result = await handler.Handle(
            new GetPointVenteByIdQuery(1), CancellationToken.None);

        Assert.Equal(1, result.Id);
        Assert.Equal("Guichet Centre", result.Nom);
        _mapper.Verify(x => x.Map<PointVenteDto>(_point), Times.Once);
    }

    // ==================== POINTS PROCHES ====================

    [Fact]
    public async Task PointsProches_Sans_Position_Et_Sans_Domicile_Declenche_BusinessRule()
    {
        _user.SetupGet(x => x.UserId).Returns((string?)null);

        var handler = new GetPointsVenteProchesQueryHandler(
            _points.Object, _spectateurs.Object, _user.Object);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.Handle(
                new GetPointsVenteProchesQuery(null, null, 10, null),
                CancellationToken.None));

        _points.Verify(x => x.GetAllAsync(), Times.Never);
    }

    [Fact]
    public async Task PointsProches_Trie_Par_Distance_Et_Filtre_Par_Rayon()
    {
        var proche = new PointDeVente
        {
            Id = 1, Nom = "Proche", Ville = "Sfax",
            Latitude = 34.7400, Longitude = 10.7600
        };

        var eloigne = new PointDeVente
        {
            Id = 2, Nom = "Eloigne", Ville = "Sfax",
            Latitude = 35.0000, Longitude = 10.7600
        };

        _points.Setup(x => x.GetAllAsync())
            .ReturnsAsync(new List<PointDeVente> { eloigne, proche });

        var handler = new GetPointsVenteProchesQueryHandler(
            _points.Object, _spectateurs.Object, _user.Object);

        var result = await handler.Handle(
            new GetPointsVenteProchesQuery(34.7400, 10.7600, 10, 2),
            CancellationToken.None);

        Assert.Single(result);
        Assert.Equal(1, result[0].Id);
        Assert.Equal(0, result[0].DistanceKm);
    }

    [Fact]
    public async Task PointsProches_Utilise_Domicile_Du_Spectateur()
    {
        _user.SetupGet(x => x.UserId).Returns("user-1");

        _spectateurs.Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync(new Spectateur
            {
                Id = 5,
                UserId = "user-1",
                DomicileLatitude = 34.7400,
                DomicileLongitude = 10.7600
            });

        _points.Setup(x => x.GetAllAsync())
            .ReturnsAsync(new List<PointDeVente> { _point });

        var handler = new GetPointsVenteProchesQueryHandler(
            _points.Object, _spectateurs.Object, _user.Object);

        var result = await handler.Handle(
            new GetPointsVenteProchesQuery(null, null, 10, null),
            CancellationToken.None);

        Assert.Single(result);
        Assert.Equal(1, result[0].Id);
        _spectateurs.Verify(x => x.GetByUserIdAsync("user-1"), Times.Once);
    }

    [Fact]
    public async Task PointsProches_Coordonnees_Invalides_Declenche_BusinessRule()
    {
        var handler = new GetPointsVenteProchesQueryHandler(
            _points.Object, _spectateurs.Object, _user.Object);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.Handle(
                new GetPointsVenteProchesQuery(95, 10, 10, null),
                CancellationToken.None));

        _points.Verify(x => x.GetAllAsync(), Times.Never);
    }

    [Fact]
    public async Task PointsProches_Limite_Minimale_Est_Un()
    {
        var liste = Enumerable.Range(1, 3)
            .Select(i => new PointDeVente
            {
                Id = i,
                Nom = $"Guichet {i}",
                Latitude = 34.7400 + (i * 0.001),
                Longitude = 10.7600
            }).ToList();

        _points.Setup(x => x.GetAllAsync()).ReturnsAsync(liste);

        var handler = new GetPointsVenteProchesQueryHandler(
            _points.Object, _spectateurs.Object, _user.Object);

        var result = await handler.Handle(
            new GetPointsVenteProchesQuery(34.7400, 10.7600, 0, null),
            CancellationToken.None);

        Assert.Single(result);
    }

    [Fact]
    public async Task PointsProches_Limite_Maximale_Est_Vingt()
    {
        var liste = Enumerable.Range(1, 25)
            .Select(i => new PointDeVente
            {
                Id = i,
                Nom = $"Guichet {i}",
                Latitude = 34.7400 + (i * 0.0001),
                Longitude = 10.7600
            }).ToList();

        _points.Setup(x => x.GetAllAsync()).ReturnsAsync(liste);

        var handler = new GetPointsVenteProchesQueryHandler(
            _points.Object, _spectateurs.Object, _user.Object);

        var result = await handler.Handle(
            new GetPointsVenteProchesQuery(34.7400, 10.7600, 50, null),
            CancellationToken.None);

        Assert.Equal(20, result.Count);
    }

    // ==================== CREATION ====================

    [Fact]
    public async Task CreatePointVente_Cree_Point_Et_Sauvegarde()
    {
        PointDeVente? ajoute = null;

        _points.Setup(x => x.AddAsync(It.IsAny<PointDeVente>()))
            .Callback<PointDeVente>(p => ajoute = p)
            .ReturnsAsync((PointDeVente p) => p);

        var handler = new CreatePointVenteCommandHandler(
            _points.Object, _uow.Object, _mapper.Object);

        var result = await handler.Handle(
            new CreatePointVenteCommand(_data), CancellationToken.None);

        Assert.NotNull(ajoute);
        Assert.Equal("Nouveau guichet", ajoute.Nom);
        Assert.Equal(1, result.Id);

        _points.Verify(x => x.AddAsync(It.IsAny<PointDeVente>()), Times.Once);
        _uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ==================== MODIFICATION ====================

    [Fact]
    public async Task UpdatePointVente_Inexistant_Declenche_NotFound()
    {
        _points.Setup(x => x.GetByIdAsync(99))
            .ReturnsAsync((PointDeVente?)null);

        var handler = new UpdatePointVenteCommandHandler(
            _points.Object, _uow.Object, _mapper.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new UpdatePointVenteCommand(99, _data),
                CancellationToken.None));

        _points.Verify(x => x.UpdateAsync(It.IsAny<PointDeVente>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePointVente_Modifie_Point_Et_Sauvegarde()
    {
        _points.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(_point);

        var handler = new UpdatePointVenteCommandHandler(
            _points.Object, _uow.Object, _mapper.Object);

        await handler.Handle(
            new UpdatePointVenteCommand(1, _data),
            CancellationToken.None);

        Assert.Equal("Nouveau guichet", _point.Nom);
        _points.Verify(x => x.UpdateAsync(_point), Times.Once);
        _uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ==================== SUPPRESSION ====================

    [Fact]
    public async Task DeletePointVente_Inexistant_Declenche_NotFound()
    {
        _points.Setup(x => x.GetByIdAsync(99))
            .ReturnsAsync((PointDeVente?)null);

        var handler = new DeletePointVenteCommandHandler(
            _points.Object, _uow.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeletePointVenteCommand(99), CancellationToken.None));

        _points.Verify(x => x.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task DeletePointVente_Avec_Achats_Declenche_Conflict()
    {
        _points.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(_point);
        _points.Setup(x => x.HasAchatsAsync(1)).ReturnsAsync(true);

        var handler = new DeletePointVenteCommandHandler(
            _points.Object, _uow.Object);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new DeletePointVenteCommand(1), CancellationToken.None));

        _points.Verify(x => x.DeleteAsync(It.IsAny<int>()), Times.Never);
        _uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeletePointVente_Sans_Achats_Supprime_Et_Sauvegarde()
    {
        _points.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(_point);
        _points.Setup(x => x.HasAchatsAsync(1)).ReturnsAsync(false);
        _points.Setup(x => x.DeleteAsync(1)).ReturnsAsync(true);

        var handler = new DeletePointVenteCommandHandler(
            _points.Object, _uow.Object);

        await handler.Handle(
            new DeletePointVenteCommand(1), CancellationToken.None);

        _points.Verify(x => x.DeleteAsync(1), Times.Once);
        _uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
