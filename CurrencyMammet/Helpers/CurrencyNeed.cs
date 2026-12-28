using CurrencyMammet.Classes;

namespace CurrencyMammet.Helpers;

/// <summary>
/// What one of each missing collectable costs, in the currency itself. Items paid for with a voucher or log count
/// as the currency needed to buy the vouchers the player doesn't hold yet.
/// </summary>
/// <param name="Cost">Total cost, before subtracting what the player holds of the currency.</param>
/// <param name="Priced">Number of items in <paramref name="Cost"/>.</param>
/// <param name="Unpriced">Items won from a wheel, which have no fixed cost and are left out.</param>
public readonly record struct CurrencyNeed(long Cost, int Priced, int Unpriced)
{
    public long Missing(long held) => Math.Max(0, Cost - held);

    /// <param name="currencyId">The currency the player spends.</param>
    /// <param name="missing">The items still to buy. The same item from several vendors counts once.</param>
    /// <param name="held">How many of a voucher currency the player holds.</param>
    /// <param name="voucherPrice">What one of a voucher currency costs.</param>
    public static CurrencyNeed Calculate(uint currencyId, IEnumerable<ShopItem> missing, Func<uint, long> held, Func<uint, long> voucherPrice)
    {
        var items = missing
            .GroupBy(item => item.Id)
            .Select(offers => offers.OrderBy(item => item.Gamba).ThenBy(PriceInCurrency).First())
            .ToList();
        var priced = items.Where(item => !item.Gamba).ToList();

        long cost = 0;
        foreach (var group in priced.GroupBy(item => item.Currency))
        {
            var sum = group.Sum(item => (long)item.Price);
            cost += group.Key == currencyId ? sum : Math.Max(0, sum - held(group.Key)) * voucherPrice(group.Key);
        }
        return new CurrencyNeed(cost, priced.Count, items.Count - priced.Count);

        long PriceInCurrency(ShopItem item) => item.Currency == currencyId ? item.Price : item.Price * voucherPrice(item.Currency);
    }

    internal static CurrencyNeed For(TrackedCurrency currency, IEnumerable<ShopItem> missing) =>
        Calculate(currency.ItemId, missing, id => P.GetCurrency(id)?.CurrentCount ?? 0, id => P.GetCurrency(id)?.Price ?? 0);
}
