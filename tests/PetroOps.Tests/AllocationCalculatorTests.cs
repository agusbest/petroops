using PetroOps.Api.Common;
using PetroOps.Api.Domain;

namespace PetroOps.Tests;

public class AllocationCalculatorTests
{
    [Fact]
    public void Shares_metered_volume_in_proportion()
    {
        var result = AllocationCalculator.Allocate(
            90, [new WellVolume(1, 60), new WellVolume(2, 40)]);

        Assert.Equal(0.9m, result.Factor);
        Assert.Equal(54m, result.Lines[0].OilBbl);
        Assert.Equal(36m, result.Lines[1].OilBbl);
    }

    [Fact]
    public void Rounding_never_loses_volume()
    {
        // 100 / 3 = 33.333..., so plain rounding would give 99.99
        var result = AllocationCalculator.Allocate(
            100, [new WellVolume(1, 10), new WellVolume(2, 10), new WellVolume(3, 10)]);

        Assert.Equal(100m, result.Lines.Sum(l => l.OilBbl));
        Assert.Equal(33.34m, result.Lines[0].OilBbl);
    }

    [Fact]
    public void Rejects_metered_oil_when_no_well_produced() =>
        Assert.Throws<BusinessRuleException>(
            () => AllocationCalculator.Allocate(10, [new WellVolume(1, 0)]));

    [Fact]
    public void A_day_without_production_gives_zero()
    {
        var result = AllocationCalculator.Allocate(0, [new WellVolume(1, 0)]);

        Assert.Equal(0m, result.Factor);
        Assert.Equal(0m, result.Lines[0].OilBbl);
    }
}
