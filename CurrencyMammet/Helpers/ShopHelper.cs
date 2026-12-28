using CurrencyMammet.Classes;
using CurrencyMammet.Data;

namespace CurrencyMammet.Helpers
{
    internal static class ShopHelper
    {
        internal static bool IsAttainable(ShopItem item)
        {
            return !C.HideUnattainableItems || ItemHelper.IsPrereqMet(item);
        }

        /// <summary>
        /// Lists every item once, even when several vendors sell it for the same price (hunt and gemstone shops are
        /// shared between cities). The vendors that aren't listed themselves end up in <see cref="ShopItem.OtherVendors"/>.
        /// </summary>
        public static List<ShopItem> MergeVendors(IEnumerable<ShopItem> items)
        {
            var merged = new List<ShopItem>();
            foreach (var offers in items.GroupBy(item => (item.Id, item.Currency, item.Price)))
            {
                var ordered = offers
                    .OrderBy(item => item.Disabled || item.Shop.Disabled)
                    .ThenBy(item => item.Shop.Location == null)
                    .ToList();
                var first = ordered[0];
                first.OtherVendors = ordered.Skip(1)
                    .Where(item => !item.Disabled && !item.Shop.Disabled && item.Shop.Location != null)
                    .DistinctBy(item => item.Shop.NpcId)
                    .ToList();
                merged.Add(first);
            }
            return merged;
        }

        /// <summary>Where to buy a voucher currency with its main currency, as one item with all its vendors.</summary>
        public static List<ShopItem> GetVoucherSources(uint voucherId, uint currencyId)
        {
            return MergeVendors(Generator.items
                .Where(item => item.Id == voucherId && item.Currency == currencyId && !item.Disabled && !item.Shop.Disabled));
        }

        public static List<ShopItem> GetSellableItems(TrackedCurrency currency)
        {
            return MergeVendors(Generator.items
                .Where(item => item.Currency == currency.ItemId && item.Type.HasFlag(ItemType.Tradeable)
                               && !item.Disabled && !item.Shop.Disabled
                               && item.HasSoldWeek >= C.MinSales && IsAttainable(item)));
        }
        public static List<ShopItem> GetCollectableItems(TrackedCurrency currency)
        {
            List<ShopItem> items;
            bool showAll = false;
            if (!showAll)
            {
                items = Generator.items
                                 .Where(item => (item.Currency == currency.ItemId || (currency.Children != null && currency.Children.Contains(item.Currency))) && item.Type.HasFlag(ItemType.Collectable) && !item.Disabled &&
                                                C.SelectedCollectableTypes.Contains((CollectableType)item.CollectableType) && !ItemHelper.IsUnlocked(item.Id) && IsAttainable(item))
                                 .ToList();
            }
            else
            {
                items = Generator.items
                                 .Where(item => (item.Currency == currency.ItemId || (currency.Children != null && currency.Children.Contains(item.Currency))) && item.Type.HasFlag(ItemType.Collectable) && !item.Disabled &&
                                                C.SelectedCollectableTypes.Contains((CollectableType)item.CollectableType) && IsAttainable(item))
                                 .ToList();
            }
            return MergeVendors(items);
        }
        public static List<ShopItem> GetVentures(TrackedCurrency currency)
        {
            return MergeVendors(Generator.items
                .Where(item => item.Currency == currency.ItemId && item.Type.HasFlag(ItemType.Venture) && IsAttainable(item)));
        }
        /// <summary>Other tracked currencies sold for this one, such as clan mark logs, vouchers and tokens.</summary>
        public static List<ShopItem> GetBuyableCurrencies(TrackedCurrency currency)
        {
            return MergeVendors(Generator.items
                .Where(item => item.Currency == currency.ItemId && item.Type.HasFlag(ItemType.Currency)
                               && !item.Disabled && !item.Shop.Disabled && IsAttainable(item)));
        }
        public static List<ShopItem> GetItemsOfInterest(TrackedCurrency currency)
        {
            return MergeVendors(Generator.items
                .Where(item => item.Currency == currency.ItemId && C.ItemsOfInterest.Contains(item.Id) && !item.Shop.Disabled && IsAttainable(item)));
        }
    }
}
