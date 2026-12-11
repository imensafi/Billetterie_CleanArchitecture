using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Application.Features.Evenements;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Moq;

namespace BilletterieTests;

public class EvenementsProjectionTests
{
    [Fact]
    public async Task GetEvenements_ConvertitLesElementsDeLaPage()
    {
        var evenements = new Mock<IEvenementRepository>();
        var mapper = new Mock<IMapper>();

        var page = new PagedResult<Evenement>
        {
            Items = new List<Evenement>
            {
                new() { Id = 1, Titre = "Concert Sfax" }
            },
            Page = 1,
            PageSize = 10,
            TotalCount = 1
        };

        evenements.Setup(x => x.GetPagedAsync(
                null, null, null, 1, 10))
            .ReturnsAsync(page);

        mapper.Setup(x => x.Map<List<EvenementDto>>(
                It.IsAny<object>()))
            .Returns(new List<EvenementDto>
            {
                new() { Id = 1, Titre = "Concert Sfax" }
            });

        var handler = new GetEvenementsQueryHandler(
            evenements.Object, mapper.Object);

        var result = await handler.Handle(
            new GetEvenementsQuery(null, null, null, 1, 10),
            CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal("Concert Sfax", result.Items[0].Titre);

        mapper.Verify(x => x.Map<List<EvenementDto>>(
            It.IsAny<object>()), Times.Once);
    }

    [Fact]
    public async Task GetTypesBilletsEvenement_ConvertitLesElementsDeLaPage()
    {
        var evenements = new Mock<IEvenementRepository>();
        var types = new Mock<ITypeBilletRepository>();
        var mapper = new Mock<IMapper>();

        evenements.Setup(x => x.GetByIdAsync(5))
            .ReturnsAsync(new Evenement { Id = 5 });

        var page = new PagedResult<TypeBillet>
        {
            Items = new List<TypeBillet>
            {
                new()
                {
                    Id = 2,
                    Libelle = "VIP",
                    Tarif = 50m,
                    QuantiteTotale = 30,
                    QuantiteRestante = 25,
                    EvenementId = 5
                }
            },
            Page = 1,
            PageSize = 10,
            TotalCount = 1
        };

        types.Setup(x => x.GetByEvenementAsync(5, 1, 10))
            .ReturnsAsync(page);

        mapper.Setup(x => x.Map<List<TypeBilletDto>>(
                It.IsAny<object>()))
            .Returns(new List<TypeBilletDto>
            {
                new()
                {
                    Id = 2,
                    Libelle = "VIP",
                    Tarif = 50m,
                    QuantiteTotale = 30,
                    QuantiteRestante = 25,
                    EvenementId = 5
                }
            });

        var handler = new GetTypesBilletsEvenementQueryHandler(
            evenements.Object, types.Object, mapper.Object);

        var result = await handler.Handle(
            new GetTypesBilletsEvenementQuery(5, 1, 10),
            CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal("VIP", result.Items[0].Libelle);

        mapper.Verify(x => x.Map<List<TypeBilletDto>>(
            It.IsAny<object>()), Times.Once);
    }
}
