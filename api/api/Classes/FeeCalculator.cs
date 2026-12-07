namespace api.Classes;

/// <summary>
/// Calculates the fee for a transfer: 3% of the amount, rounded to cents
/// (midpoints away from zero), with a minimum of 2.00 USD.
/// </summary>
public static class FeeCalculator
{
    public const decimal FeeRate = 0.03m;
    public const decimal MinimumFee = 2.00m;

    public static decimal CalculateFee(decimal amount)
    {
        var fee = Math.Round(amount * FeeRate, 2, MidpointRounding.AwayFromZero);
        return Math.Max(fee, MinimumFee);
    }
}
