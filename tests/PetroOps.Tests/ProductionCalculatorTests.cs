using PetroOps.Api.Common;
using PetroOps.Api.Domain;

namespace PetroOps.Tests;

public class ProductionCalculatorTests
{
    [Theory]
    [InlineData(200, 60, 80, 120)]
    [InlineData(100, 0, 100, 0)]
    [InlineData(100, 100, 0, 100)]
    public void SplitLiquid_uses_water_cut(int gross, int waterCut, int oil, int water)
    {
        var result = ProductionCalculator.SplitLiquid(gross, waterCut);

        Assert.Equal(oil, result.OilBbl);
        Assert.Equal(water, result.WaterBbl);
    }

    [Fact]
    public void SplitLiquid_parts_always_add_up_to_gross()
    {
        var result = ProductionCalculator.SplitLiquid(123.45m, 33.33m);

        Assert.Equal(123.45m, result.OilBbl + result.WaterBbl);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void SplitLiquid_rejects_impossible_water_cut(int waterCut) =>
        Assert.Throws<BusinessRuleException>(
            () => ProductionCalculator.SplitLiquid(100, waterCut));

    [Fact]
    public void DeferredOil_is_proportional_to_downtime() =>
        Assert.Equal(60m, ProductionCalculator.DeferredOil(240, 6));

    [Fact]
    public void Hours_must_add_up_to_24()
    {
        ProductionCalculator.EnsureHoursBalance(20, [2.5m, 1.5m], 100);

        Assert.Throws<BusinessRuleException>(
            () => ProductionCalculator.EnsureHoursBalance(20, [2m], 100));
    }

    [Fact]
    public void A_well_that_was_down_all_day_cannot_produce() =>
        Assert.Throws<BusinessRuleException>(
            () => ProductionCalculator.EnsureHoursBalance(0, [24m], 10));
}
