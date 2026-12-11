using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Application.Features.Achats;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Moq;

namespace BilletterieTests;

public class ConsultationAchatsHandlerTests
{
    private readonly Mock<IAchatRepository> _achats = new();
    private readonly Mock<ISpectateurRepository> _spectateurs = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly Mock<IMapper> _mapper = new();

    private readonly Spectateur _spectateur = new()
    {
        Id = 5,
        Nom = "Test",
        Prenom = "Spectateur",
        Email = "test@example.com",
        UserId = "user-1"
    };

    private readonly Achat _achat = new()
    {
        Id = 1,
        Quantite = 1,
        MontantTotal = 30m,
        Statut = StatutAchat.Confirme,
        TypeBilletId = 10,
        SpectateurId = 5
    };

    public ConsultationAchatsHandlerTests()
    {
        _user.SetupGet(x => x.UserId).Returns("user-1");
        _user.SetupGet(x => x.IsAdmin).Returns(false);

        _spectateurs.Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync(_spectateur);

        _mapper.Setup(x => x.Map<AchatDto>(It.IsAny<Achat>()))
            .Returns(new AchatDto { Id = 1 });

        _mapper.Setup(x => x.Map<List<AchatDto>>(It.IsAny<List<Achat>>()))
            .Returns((List<Achat> items) =>
                items.Select(x => new AchatDto { Id = x.Id }).ToList());
    }

    // ==================== GET ACHAT BY ID ====================

    [Fact]
    public async Task GetById_Achat_Inexistant_Declenche_NotFound()
    {
        _achats.Setup(x => x.GetByIdAsync(99))
            .ReturnsAsync((Achat?)null);

        var handler = new GetAchatByIdQueryHandler(
            _achats.Object, _spectateurs.Object, _user.Object, _mapper.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetAchatByIdQuery(99), CancellationToken.None));
    }

    [Fact]
    public async Task GetById_Achat_Appartenant_A_Un_Autre_Spectateur_Declenche_Forbidden()
    {
        _achat.SpectateurId = 99;
        _achats.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(_achat);

        var handler = new GetAchatByIdQueryHandler(
            _achats.Object, _spectateurs.Object, _user.Object, _mapper.Object);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new GetAchatByIdQuery(1), CancellationToken.None));
    }

    [Fact]
    public async Task GetById_Admin_Peut_Consulter_Achat()
    {
        _user.SetupGet(x => x.IsAdmin).Returns(true);
        _achats.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(_achat);

        var handler = new GetAchatByIdQueryHandler(
            _achats.Object, _spectateurs.Object, _user.Object, _mapper.Object);

        var result = await handler.Handle(
            new GetAchatByIdQuery(1), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        _mapper.Verify(x => x.Map<AchatDto>(_achat), Times.Once);
    }

    // ==================== GET MES ACHATS ====================

    [Fact]
    public async Task GetMesAchats_Sans_UserId_Retourne_Liste_Vide()
    {
        _user.SetupGet(x => x.UserId).Returns((string?)null);

        var handler = new GetMesAchatsQueryHandler(
            _achats.Object, _spectateurs.Object, _user.Object, _mapper.Object);

        var result = await handler.Handle(
            new GetMesAchatsQuery(2, 10), CancellationToken.None);

        Assert.Empty(result.Items);
        Assert.Equal(1, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(0, result.TotalCount);

        _achats.Verify(x => x.GetBySpectateurAsync(
            It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetMesAchats_Sans_Fiche_Spectateur_Retourne_Liste_Vide()
    {
        _spectateurs.Setup(x => x.GetByUserIdAsync("user-1"))
            .ReturnsAsync((Spectateur?)null);

        var handler = new GetMesAchatsQueryHandler(
            _achats.Object, _spectateurs.Object, _user.Object, _mapper.Object);

        var result = await handler.Handle(
            new GetMesAchatsQuery(1, 10), CancellationToken.None);

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
    }

    [Fact]
    public async Task GetMesAchats_Retourne_Achats_Du_Spectateur()
    {
        var page = new PagedResult<Achat>
        {
            Items = new List<Achat> { _achat },
            Page = 1,
            PageSize = 10,
            TotalCount = 1
        };

        _achats.Setup(x => x.GetBySpectateurAsync(5, 1, 10))
            .ReturnsAsync(page);

        var handler = new GetMesAchatsQueryHandler(
            _achats.Object, _spectateurs.Object, _user.Object, _mapper.Object);

        var result = await handler.Handle(
            new GetMesAchatsQuery(1, 10), CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(1, result.Items[0].Id);
    }

    // ==================== GET ALL ACHATS ====================

    [Fact]
    public async Task GetAllAchats_Retourne_Liste_Paginee()
    {
        var page = new PagedResult<Achat>
        {
            Items = new List<Achat> { _achat },
            Page = 2,
            PageSize = 5,
            TotalCount = 6
        };

        _achats.Setup(x => x.GetAllAsync(2, 5))
            .ReturnsAsync(page);

        var handler = new GetAllAchatsQueryHandler(
            _achats.Object, _mapper.Object);

        var result = await handler.Handle(
            new GetAllAchatsQuery(2, 5), CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(2, result.Page);
        Assert.Equal(5, result.PageSize);
        Assert.Equal(6, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
    }

    [Fact]
    public async Task GetAllAchats_Sans_Achat_Retourne_Liste_Vide()
    {
        var page = new PagedResult<Achat>
        {
            Items = new List<Achat>(),
            Page = 1,
            PageSize = 10,
            TotalCount = 0
        };

        _achats.Setup(x => x.GetAllAsync(1, 10))
            .ReturnsAsync(page);

        var handler = new GetAllAchatsQueryHandler(
            _achats.Object, _mapper.Object);

        var result = await handler.Handle(
            new GetAllAchatsQuery(1, 10), CancellationToken.None);

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
    }
}
