using Billetterie.Application.Common;
using Xunit;

namespace BilletterieTests;

public class ReservationRulesTests
{
    [Fact]
    public void DelaiPaiementHeures_DoitEtreDe48Heures()
    {
        Assert.Equal(48, ReservationRules.DelaiPaiementHeures);
    }

    [Fact]
    public void MargeAvantEvenementHeures_DoitEtreDe2Heures()
    {
        Assert.Equal(2, ReservationRules.MargeAvantEvenementHeures);
    }

    [Fact]
    public void DelaiMinimumHeures_DoitEtreDe1Heure()
    {
        Assert.Equal(1, ReservationRules.DelaiMinimumHeures);
    }
}
