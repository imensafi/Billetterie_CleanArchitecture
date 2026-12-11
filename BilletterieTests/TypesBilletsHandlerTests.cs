using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Application.Exceptions;
using Billetterie.Application.Features.TypesBillets;
using Billetterie.Application.Interfaces;
using Billetterie.Domain.Models;
using Moq;

namespace BilletterieTests;

public class TypesBilletsHandlerTests
{
    private readonly Mock<ITypeBilletRepository> _types = new();
    private readonly Mock<IEvenementRepository> _evenements = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IMapper> _mapper = new();

    private readonly TypeBillet _type = new()
    {
        Id = 1,
        Libelle = "Standard",
        Tarif = 25m,
        QuantiteTotale = 50,
        QuantiteRestante = 30,
        EvenementId = 5
    };

    private readonly TypeBilletCreateDto _createData = new()
    {
        Libelle = "VIP",
        Tarif = 50m,
        QuantiteTotale = 30,
        EvenementId = 5
    };

    public TypesBilletsHandlerTests()
    {
        _mapper.Setup(x => x.Map<TypeBilletDto>(It.IsAny<object>()))
            .Returns((object source) =>
            {
                var t = (TypeBillet)source;
                return new TypeBilletDto
                {
                    Id = t.Id,
                    Libelle = t.Libelle,
                    Tarif = t.Tarif,
                    QuantiteTotale = t.QuantiteTotale,
                    QuantiteRestante = t.QuantiteRestante,
                    EvenementId = t.EvenementId
                };
            });

        _mapper.Setup(x => x.Map<TypeBillet>(It.IsAny<object>()))
            .Returns((object source) =>
            {
                var d = (TypeBilletCreateDto)source;
                return new TypeBillet
                {
                    Libelle = d.Libelle,
                    Tarif = d.Tarif,
                    QuantiteTotale = d.QuantiteTotale,
                    QuantiteRestante = d.QuantiteTotale,
                    EvenementId = d.EvenementId
                };
            });

        _mapper.Setup(x => x.Map(
                It.IsAny<TypeBilletUpdateDto>(),
                It.IsAny<TypeBillet>()))
            .Returns((TypeBilletUpdateDto d, TypeBillet t) =>
            {
                t.Libelle = d.Libelle;
                t.Tarif = d.Tarif;
                t.QuantiteTotale = d.QuantiteTotale;
                return t;
            });

        _uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }

    private static Evenement CreerEvenement(int capacite = 100)
        => new()
        {
            Id = 5,
            Titre = "Concert",
            Lieu = new Lieu { Capacite = capacite }
        };

    // ==================== GET BY ID ====================

    [Fact]
    public async Task GetTypeBilletById_Retourne_TypeBillet()
    {
        _types.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(_type);

        var handler = new GetTypeBilletByIdQueryHandler(
            _types.Object, _mapper.Object);

        var result = await handler.Handle(
            new GetTypeBilletByIdQuery(1), CancellationToken.None);

        Assert.Equal("Standard", result.Libelle);
        Assert.Equal(25m, result.Tarif);
    }

    [Fact]
    public async Task GetTypeBilletById_Inexistant_LeveNotFound()
    {
        _types.Setup(x => x.GetByIdAsync(99)).ReturnsAsync((TypeBillet?)null);

        var handler = new GetTypeBilletByIdQueryHandler(
            _types.Object, _mapper.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetTypeBilletByIdQuery(99), CancellationToken.None));
    }

    // ==================== CREATE ====================

    [Fact]
    public async Task CreateTypeBillet_EvenementInexistant_LeveValidation()
    {
        _evenements.Setup(x => x.GetDetailAsync(5))
            .ReturnsAsync((Evenement?)null);

        var handler = new CreateTypeBilletCommandHandler(
            _types.Object, _evenements.Object, _uow.Object, _mapper.Object);

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            handler.Handle(new CreateTypeBilletCommand(_createData), CancellationToken.None));

        _types.Verify(x => x.AddAsync(It.IsAny<TypeBillet>()), Times.Never);
    }

    [Fact]
    public async Task CreateTypeBillet_DepasseCapacite_LeveValidation()
    {
        _evenements.Setup(x => x.GetDetailAsync(5))
            .ReturnsAsync(CreerEvenement(100));

        _types.Setup(x => x.SumQuantiteTotaleAsync(5, null))
            .ReturnsAsync(80);

        var handler = new CreateTypeBilletCommandHandler(
            _types.Object, _evenements.Object, _uow.Object, _mapper.Object);

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            handler.Handle(new CreateTypeBilletCommand(_createData), CancellationToken.None));

        _types.Verify(x => x.AddAsync(It.IsAny<TypeBillet>()), Times.Never);
        _uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateTypeBillet_Valide_CreeEtSauvegarde()
    {
        _evenements.Setup(x => x.GetDetailAsync(5))
            .ReturnsAsync(CreerEvenement(100));

        _types.Setup(x => x.SumQuantiteTotaleAsync(5, null))
            .ReturnsAsync(20);

        _types.Setup(x => x.AddAsync(It.IsAny<TypeBillet>()))
            .ReturnsAsync((TypeBillet t) => t);

        var handler = new CreateTypeBilletCommandHandler(
            _types.Object, _evenements.Object, _uow.Object, _mapper.Object);

        var result = await handler.Handle(
            new CreateTypeBilletCommand(_createData), CancellationToken.None);

        Assert.Equal("VIP", result.Libelle);
        Assert.Equal(30, result.QuantiteRestante);

        _types.Verify(x => x.AddAsync(It.Is<TypeBillet>(
            t => t.Libelle == "VIP" && t.QuantiteTotale == 30)), Times.Once);

        _uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ==================== UPDATE ====================

    [Fact]
    public async Task UpdateTypeBillet_Inexistant_LeveNotFound()
    {
        _types.Setup(x => x.GetByIdAsync(99)).ReturnsAsync((TypeBillet?)null);

        var handler = new UpdateTypeBilletCommandHandler(
            _types.Object, _evenements.Object, _uow.Object, _mapper.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new UpdateTypeBilletCommand(99, new TypeBilletUpdateDto()),
                CancellationToken.None));
    }

    [Fact]
    public async Task UpdateTypeBillet_QuantiteInferieureAuxBilletsVendus_LeveValidation()
    {
        _types.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(_type);

        var data = new TypeBilletUpdateDto
        {
            Libelle = "Standard modifié",
            Tarif = 30m,
            QuantiteTotale = 15
        };

        var handler = new UpdateTypeBilletCommandHandler(
            _types.Object, _evenements.Object, _uow.Object, _mapper.Object);

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            handler.Handle(new UpdateTypeBilletCommand(1, data), CancellationToken.None));

        _evenements.Verify(x => x.GetDetailAsync(It.IsAny<int>()), Times.Never);
        _types.Verify(x => x.UpdateAsync(It.IsAny<TypeBillet>()), Times.Never);
    }

    [Fact]
    public async Task UpdateTypeBillet_DepasseCapacite_LeveValidation()
    {
        _types.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(_type);
        _evenements.Setup(x => x.GetDetailAsync(5))
            .ReturnsAsync(CreerEvenement(100));
        _types.Setup(x => x.SumQuantiteTotaleAsync(5, 1))
            .ReturnsAsync(80);

        var data = new TypeBilletUpdateDto
        {
            Libelle = "Standard modifié",
            Tarif = 30m,
            QuantiteTotale = 30
        };

        var handler = new UpdateTypeBilletCommandHandler(
            _types.Object, _evenements.Object, _uow.Object, _mapper.Object);

        await Assert.ThrowsAsync<ValidationFailedException>(() =>
            handler.Handle(new UpdateTypeBilletCommand(1, data), CancellationToken.None));

        _types.Verify(x => x.UpdateAsync(It.IsAny<TypeBillet>()), Times.Never);
    }

    [Fact]
    public async Task UpdateTypeBillet_Valide_MetAJourQuantiteRestante()
    {
        _types.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(_type);
        _evenements.Setup(x => x.GetDetailAsync(5))
            .ReturnsAsync(CreerEvenement(100));
        _types.Setup(x => x.SumQuantiteTotaleAsync(5, 1))
            .ReturnsAsync(10);

        var data = new TypeBilletUpdateDto
        {
            Libelle = "Standard Plus",
            Tarif = 35m,
            QuantiteTotale = 60
        };

        var handler = new UpdateTypeBilletCommandHandler(
            _types.Object, _evenements.Object, _uow.Object, _mapper.Object);

        await handler.Handle(
            new UpdateTypeBilletCommand(1, data), CancellationToken.None);

        Assert.Equal("Standard Plus", _type.Libelle);
        Assert.Equal(60, _type.QuantiteTotale);
        Assert.Equal(40, _type.QuantiteRestante);

        _types.Verify(x => x.UpdateAsync(_type), Times.Once);
        _uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ==================== DELETE ====================

    [Fact]
    public async Task DeleteTypeBillet_Inexistant_LeveNotFound()
    {
        _types.Setup(x => x.GetByIdAsync(99)).ReturnsAsync((TypeBillet?)null);

        var handler = new DeleteTypeBilletCommandHandler(
            _types.Object, _uow.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteTypeBilletCommand(99), CancellationToken.None));
    }

    [Fact]
    public async Task DeleteTypeBillet_AvecAchats_LeveConflict()
    {
        _types.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(_type);
        _types.Setup(x => x.HasAchatsAsync(1)).ReturnsAsync(true);

        var handler = new DeleteTypeBilletCommandHandler(
            _types.Object, _uow.Object);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new DeleteTypeBilletCommand(1), CancellationToken.None));

        _types.Verify(x => x.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task DeleteTypeBillet_SansAchats_SupprimeEtSauvegarde()
    {
        _types.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(_type);
        _types.Setup(x => x.HasAchatsAsync(1)).ReturnsAsync(false);
        _types.Setup(x => x.DeleteAsync(1)).ReturnsAsync(true);

        var handler = new DeleteTypeBilletCommandHandler(
            _types.Object, _uow.Object);

        await handler.Handle(
            new DeleteTypeBilletCommand(1), CancellationToken.None);

        _types.Verify(x => x.DeleteAsync(1), Times.Once);
        _uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
