using Billetterie.Application.Common;
using Xunit;

namespace BilletterieTests;

public class CodeBilletGeneratorTests
{
    [Fact]
    public void Generer_DoitRetournerUnCodeAuBonFormat()
    {
        var code = CodeBilletGenerator.Generer();

        Assert.StartsWith("TKT-", code);
        Assert.Equal(20, code.Length);
    }

    [Fact]
    public void Generer_DoitUtiliserDesCaracteresHexadecimauxMajuscules()
    {
        var code = CodeBilletGenerator.Generer();
        var partieAleatoire = code.Substring(4);

        Assert.Matches("^[0-9A-F]{16}$", partieAleatoire);
    }

    [Fact]
    public void Generer_DoitProduireDesCodesDistinctsSurPlusieursEssais()
    {
        var codes = Enumerable.Range(0, 100)
            .Select(_ => CodeBilletGenerator.Generer())
            .ToList();

        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Fact]
    public void Normaliser_DoitSupprimerLePrefixeQr()
    {
        var resultat = CodeBilletGenerator.Normaliser(
            "BILLETTERIE:TKT-ABC123"
        );

        Assert.Equal("TKT-ABC123", resultat);
    }

    [Fact]
    public void Normaliser_DoitAccepterUnPrefixeEnMinuscules()
    {
        var resultat = CodeBilletGenerator.Normaliser(
            "billetterie:TKT-ABC123"
        );

        Assert.Equal("TKT-ABC123", resultat);
    }

    [Fact]
    public void Normaliser_DoitConserverUnCodeSansPrefixe()
    {
        var resultat = CodeBilletGenerator.Normaliser("TKT-ABC123");

        Assert.Equal("TKT-ABC123", resultat);
    }

    [Fact]
    public void Normaliser_DoitSupprimerLesEspacesExterieurs()
    {
        var resultat = CodeBilletGenerator.Normaliser(
            "  BILLETTERIE:TKT-ABC123  "
        );

        Assert.Equal("TKT-ABC123", resultat);
    }

    [Fact]
    public void Normaliser_DoitRetournerUneChaineVidePourUneValeurNulle()
    {
        var resultat = CodeBilletGenerator.Normaliser(null!);

        Assert.Equal(string.Empty, resultat);
    }
}
