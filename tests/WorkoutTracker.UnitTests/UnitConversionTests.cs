using System.Globalization;
using WorkoutTracker.Shared.Models;
using WorkoutTracker.Shared.Units;

namespace WorkoutTracker.UnitTests;

public class UnitConversionTests
{
    // Values come in as strings because attributes can't hold decimals.
    private static decimal D(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("135", "61.2")]
    [InlineData("45", "20.4")]
    [InlineData("0", "0")]
    [InlineData("220.462262185", "100")]
    public void ToDisplayWeight_InKg_ConvertsAndRoundsToOneDecimal(string pounds, string expectedKg)
    {
        Assert.Equal(D(expectedKg), UnitConversion.ToDisplayWeight(D(pounds), WeightUnit.Kg));
    }

    [Fact]
    public void ToDisplayWeight_InLb_RoundsToOneDecimal()
    {
        Assert.Equal(135.3m, UnitConversion.ToDisplayWeight(135.25m, WeightUnit.Lb));
        Assert.Equal(135m, UnitConversion.ToDisplayWeight(135m, WeightUnit.Lb));
    }

    [Theory]
    [InlineData("3.1", "4.99")]
    [InlineData("26.2", "42.16")]
    [InlineData("1", "1.61")]
    public void ToDisplayDistance_InKm_ConvertsAndRoundsToTwoDecimals(string miles, string expectedKm)
    {
        Assert.Equal(D(expectedKm), UnitConversion.ToDisplayDistance(D(miles), DistanceUnit.Km));
    }

    [Fact]
    public void ToStored_InStoredUnits_KeepsTheValueExactly()
    {
        Assert.Equal(137.55m, UnitConversion.ToStoredPounds(137.55m, WeightUnit.Lb));
        Assert.Equal(3.333m, UnitConversion.ToStoredMiles(3.333m, DistanceUnit.Miles));
    }

    [Fact]
    public void ToStoredPounds_FromKg_IsNotRounded()
    {
        var pounds = UnitConversion.ToStoredPounds(100m, WeightUnit.Kg);

        Assert.Equal(100m, pounds * UnitConversion.KilogramsPerPound, precision: 20);
        Assert.NotEqual(Math.Round(pounds, 1), pounds);
    }

    [Theory]
    [InlineData("100")]
    [InlineData("62.5")]
    [InlineData("20.4")]
    [InlineData("0.5")]
    public void Weight_EnteredInKg_ShowsBackAsTheSameKg(string kg)
    {
        var entered = D(kg);

        var stored = UnitConversion.ToStoredPounds(entered, WeightUnit.Kg);

        Assert.Equal(entered, UnitConversion.ToDisplayWeight(stored, WeightUnit.Kg));
    }

    [Theory]
    [InlineData("5")]
    [InlineData("10")]
    [InlineData("42.2")]
    [InlineData("3.33")]
    public void Distance_EnteredInKm_ShowsBackAsTheSameKm(string km)
    {
        var entered = D(km);

        var stored = UnitConversion.ToStoredMiles(entered, DistanceUnit.Km);

        Assert.Equal(entered, UnitConversion.ToDisplayDistance(stored, DistanceUnit.Km));
    }

    [Fact]
    public void Weight_SwitchingUnitsBackAndForth_DoesNotDrift()
    {
        // 135 lb shows as 61.2 kg. Saving that form unchanged must keep 135 lb,
        // not 61.2 / 0.45359237 = 134.92 lb.
        var pounds = 135m;

        for (var i = 0; i < 10; i++)
        {
            var shownInKg = UnitConversion.ToDisplayWeight(pounds, WeightUnit.Kg);
            pounds = UnitConversion.ToStoredPounds(shownInKg, WeightUnit.Kg, originalPounds: pounds);
            var shownInLb = UnitConversion.ToDisplayWeight(pounds, WeightUnit.Lb);
            pounds = UnitConversion.ToStoredPounds(shownInLb, WeightUnit.Lb, originalPounds: pounds);
        }

        Assert.Equal(135m, pounds);
    }

    [Fact]
    public void Distance_SwitchingUnitsBackAndForth_DoesNotDrift()
    {
        var miles = 3.1m;

        for (var i = 0; i < 10; i++)
        {
            var shownInKm = UnitConversion.ToDisplayDistance(miles, DistanceUnit.Km);
            miles = UnitConversion.ToStoredMiles(shownInKm, DistanceUnit.Km, originalMiles: miles);
            var shownInMiles = UnitConversion.ToDisplayDistance(miles, DistanceUnit.Miles);
            miles = UnitConversion.ToStoredMiles(shownInMiles, DistanceUnit.Miles, originalMiles: miles);
        }

        Assert.Equal(3.1m, miles);
    }

    [Fact]
    public void ToStoredPounds_WhenTheShownValueWasChanged_ConvertsTheNewValue()
    {
        var pounds = UnitConversion.ToStoredPounds(65m, WeightUnit.Kg, originalPounds: 135m);

        Assert.Equal(65m, UnitConversion.ToDisplayWeight(pounds, WeightUnit.Kg));
        Assert.NotEqual(135m, pounds);
    }

    [Theory]
    [InlineData(WeightUnit.Lb, "135", "135 lb")]
    [InlineData(WeightUnit.Kg, "135", "61.2 kg")]
    [InlineData(WeightUnit.Kg, "220.462262185", "100 kg")]
    [InlineData(WeightUnit.Lb, "1234.5", "1234.5 lb")]
    public void FormatWeight_ShowsValueAndUnit(WeightUnit unit, string pounds, string expected)
    {
        Assert.Equal(expected, UnitConversion.FormatWeight(D(pounds), unit));
    }

    [Theory]
    [InlineData(DistanceUnit.Miles, "3.1", "3.1 mi")]
    [InlineData(DistanceUnit.Km, "3.1", "4.99 km")]
    [InlineData(DistanceUnit.Km, "0", "0 km")]
    public void FormatDistance_ShowsValueAndUnit(DistanceUnit unit, string miles, string expected)
    {
        Assert.Equal(expected, UnitConversion.FormatDistance(D(miles), unit));
    }
}
