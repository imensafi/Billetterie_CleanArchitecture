using Billetterie.Application.Common;
using Xunit;

namespace BilletterieTests;

public class GeoTests
{
    [Fact]
    public void DistanceKm_MemePosition_DoitRetournerZero()
    {
        var distance = Geo.DistanceKm(
            34.7406, 10.7603,
            34.7406, 10.7603
        );

        Assert.Equal(0, distance, 10);
    }

    [Fact]
    public void DistanceKm_DoitEtrePositiveEntreDeuxPositionsDifferentes()
    {
        var distance = Geo.DistanceKm(
            34.7406, 10.7603,
            36.8065, 10.1815
        );

        Assert.True(distance > 0);
    }

    [Fact]
    public void DistanceKm_DoitEtreSymetrique()
    {
        var distanceAB = Geo.DistanceKm(
            34.7406, 10.7603,
            36.8065, 10.1815
        );

        var distanceBA = Geo.DistanceKm(
            36.8065, 10.1815,
            34.7406, 10.7603
        );

        Assert.Equal(distanceAB, distanceBA, 8);
    }

    [Fact]
    public void DistanceKm_DoitRetournerUneDistanceConnueApproximative()
    {
        // Distance approximative entre deux points connus.
        var distance = Geo.DistanceKm(
            0, 0,
            0, 1
        );

        Assert.InRange(distance, 111.0, 112.0);
    }
}
