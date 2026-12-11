using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Application.Features.Lieux;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Moq;

namespace BilletterieTests;

public class LieuxHandlerTests
{
    private readonly Mock<ILieuRepository> _lieux = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IMapper> _mapper = new();

    private readonly Lieu _lieu = new()
    {
        Id = 1,
        Nom = "Stade Municipal",
        Adresse = "Route de Tunis",
        Ville = "Sfax",
        Capacite = 5000
    };

    private readonly LieuCreateDto _data = new()
    {
        Nom = "Nouvelle Salle",
        Adresse = "Route Gremda",
        Ville = "Sfax",
        Capacite = 3000
    };

    public LieuxHandlerTests()
    {
        _mapper.Setup(x => x.Map<LieuDto>(It.IsAny<object>()))
            .Returns(new LieuDto
            {
                Id = 1,
                Nom = "Stade Municipal",
                Ville = "Sfax",
                Capacite = 5000
            });

        _mapper.Setup(x => x.Map<List<LieuDto>>(It.IsAny<object>()))
            .Returns((object source) =>
                ((IReadOnlyList<Lieu>)source)
                .Select(l => new LieuDto
                {
                    Id = l.Id,
                    Nom = l.Nom
                }).ToList());

        _mapper.Setup(x => x.Map<Lieu>(It.IsAny<object>()))
            .Returns(() => new Lieu
            {
                Nom = _data.Nom,
                Adresse = _data.Adresse,
                Ville = _data.Ville,
                Capacite = _data.Capacite
            });

        _mapper.Setup(x => x.Map(
                It.IsAny<LieuCreateDto>(),
                It.IsAny<Lieu>()))
            .Returns((LieuCreateDto data, Lieu lieu) =>
            {
                lieu.Nom = data.Nom;
                lieu.Adresse = data.Adresse;
                lieu.Ville = data.Ville;
                lieu.Capacite = data.Capacite;
                return lieu;
            });

        _uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }

    // ==================== LISTE ====================

    [Fact]
    public async Task GetLieux_Retourne_Liste_Paginee()
    {
        var page = new PagedResult<Lieu>
        {
            Items = new List<Lieu> { _lieu },
            Page = 2,
            PageSize = 5,
            TotalCount = 6
        };

        _lieux.Setup(x => x.GetPagedAsync(2, 5))
            .ReturnsAsync(page);

        var handler = new GetLieuxQueryHandler(
            _lieux.Object, _mapper.Object);

        var result = await handler.Handle(
            new GetLieuxQuery(2, 5), CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(2, result.Page);
        Assert.Equal(5, result.PageSize);
        Assert.Equal(6, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal("Stade Municipal", result.Items[0].Nom);
    }

    // ==================== DETAIL ====================

    [Fact]
    public async Task GetLieu_Inexistant_Declenche_NotFound()
    {
        _lieux.Setup(x => x.GetByIdAsync(99))
            .ReturnsAsync((Lieu?)null);

        var handler = new GetLieuByIdQueryHandler(
            _lieux.Object, _mapper.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new GetLieuByIdQuery(99), CancellationToken.None));
    }

    [Fact]
    public async Task GetLieu_Existant_Retourne_Dto()
    {
        _lieux.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(_lieu);

        var handler = new GetLieuByIdQueryHandler(
            _lieux.Object, _mapper.Object);

        var result = await handler.Handle(
            new GetLieuByIdQuery(1), CancellationToken.None);

        Assert.Equal(1, result.Id);
        Assert.Equal("Stade Municipal", result.Nom);
        _mapper.Verify(x => x.Map<LieuDto>(_lieu), Times.Once);
    }

    // ==================== CREATION ====================

    [Fact]
    public async Task CreateLieu_Cree_Lieu_Et_Sauvegarde()
    {
        Lieu? ajoute = null;

        _lieux.Setup(x => x.AddAsync(It.IsAny<Lieu>()))
            .Callback<Lieu>(l => ajoute = l)
            .ReturnsAsync((Lieu l) => l);

        var handler = new CreateLieuCommandHandler(
            _lieux.Object, _uow.Object, _mapper.Object);

        var result = await handler.Handle(
            new CreateLieuCommand(_data), CancellationToken.None);

        Assert.NotNull(ajoute);
        Assert.Equal("Nouvelle Salle", ajoute.Nom);
        Assert.Equal(3000, ajoute.Capacite);
        Assert.Equal(1, result.Id);

        _lieux.Verify(x => x.AddAsync(It.IsAny<Lieu>()), Times.Once);
        _uow.Verify(x => x.SaveChangesAsync(
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ==================== MODIFICATION ====================

    [Fact]
    public async Task UpdateLieu_Inexistant_Declenche_NotFound()
    {
        _lieux.Setup(x => x.GetByIdAsync(99))
            .ReturnsAsync((Lieu?)null);

        var handler = new UpdateLieuCommandHandler(
            _lieux.Object, _uow.Object, _mapper.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new UpdateLieuCommand(99, _data),
                CancellationToken.None));

        _lieux.Verify(x => x.UpdateAsync(
            It.IsAny<Lieu>()), Times.Never);
    }

    [Fact]
    public async Task UpdateLieu_Modifie_Lieu_Et_Sauvegarde()
    {
        _lieux.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(_lieu);

        var handler = new UpdateLieuCommandHandler(
            _lieux.Object, _uow.Object, _mapper.Object);

        await handler.Handle(
            new UpdateLieuCommand(1, _data),
            CancellationToken.None);

        Assert.Equal("Nouvelle Salle", _lieu.Nom);
        Assert.Equal(3000, _lieu.Capacite);

        _lieux.Verify(x => x.UpdateAsync(_lieu), Times.Once);
        _uow.Verify(x => x.SaveChangesAsync(
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ==================== SUPPRESSION ====================

    [Fact]
    public async Task DeleteLieu_Inexistant_Declenche_NotFound()
    {
        _lieux.Setup(x => x.GetByIdAsync(99))
            .ReturnsAsync((Lieu?)null);

        var handler = new DeleteLieuCommandHandler(
            _lieux.Object, _uow.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new DeleteLieuCommand(99), CancellationToken.None));

        _lieux.Verify(x => x.DeleteAsync(
            It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task DeleteLieu_Avec_Evenements_Declenche_Conflict()
    {
        _lieux.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(_lieu);

        _lieux.Setup(x => x.HasEvenementsAsync(1))
            .ReturnsAsync(true);

        var handler = new DeleteLieuCommandHandler(
            _lieux.Object, _uow.Object);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(
                new DeleteLieuCommand(1), CancellationToken.None));

        _lieux.Verify(x => x.DeleteAsync(
            It.IsAny<int>()), Times.Never);

        _uow.Verify(x => x.SaveChangesAsync(
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteLieu_Sans_Evenements_Supprime_Et_Sauvegarde()
    {
        _lieux.Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(_lieu);

        _lieux.Setup(x => x.HasEvenementsAsync(1))
            .ReturnsAsync(false);

        _lieux.Setup(x => x.DeleteAsync(1))
            .ReturnsAsync(true);

        var handler = new DeleteLieuCommandHandler(
            _lieux.Object, _uow.Object);

        await handler.Handle(
            new DeleteLieuCommand(1), CancellationToken.None);

        _lieux.Verify(x => x.DeleteAsync(1), Times.Once);
        _uow.Verify(x => x.SaveChangesAsync(
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
