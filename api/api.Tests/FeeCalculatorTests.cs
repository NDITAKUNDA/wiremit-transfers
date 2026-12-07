using System.Globalization;
using api.Classes;

namespace api.Tests;

public class FeeCalculatorTests
{
    // Attribute arguments must be compile-time constants, and C# doesn't treat
    // decimal as one there, so [InlineData(10.00m, 2.00m)] won't compile. Passing
    // doubles would bring back the floating-point error decimal avoids, so the
    // values come in as strings. InvariantCulture keeps "66.67" parsing the same
    // on machines whose locale uses a comma as the decimal separator.
    [Theory]
    [InlineData("10.00", "2.00")]     // 0.30 -> minimum applies
    [InlineData("50.00", "2.00")]     // 1.50 -> minimum applies
    [InlineData("66.67", "2.00")]     // 2.0001 -> rounds to 2.00
    [InlineData("100.00", "3.00")]
    [InlineData("1000.00", "30.00")]
    public void CalculateFee_BriefExamples(string amount, string expectedFee)
    {
        var fee = FeeCalculator.CalculateFee(decimal.Parse(amount, CultureInfo.InvariantCulture));

        Assert.Equal(decimal.Parse(expectedFee, CultureInfo.InvariantCulture), fee);
    }

    [Fact]
    public void CalculateFee_RoundsToCents_NotWholeDollars()
    {
        // 7.50 would become 8 if the fee were rounded to whole dollars.
        Assert.Equal(7.50m, FeeCalculator.CalculateFee(250m));
    }

    [Fact]
    public void CalculateFee_RoundsToNearestCent()
    {
        // 123.45 * 0.03 = 3.7035: below the midpoint, rounds down.
        Assert.Equal(3.70m, FeeCalculator.CalculateFee(123.45m));

        // 100.50 * 0.03 = 3.015: exactly half a cent, rounds up (away from zero).
        // Banker's rounding (MidpointRounding.ToEven, the Math.Round default) would give 3.02 too,
        // because 2 is even, so this case alone doesn't tell the two apart.
        Assert.Equal(3.02m, FeeCalculator.CalculateFee(100.50m));
    }
}
