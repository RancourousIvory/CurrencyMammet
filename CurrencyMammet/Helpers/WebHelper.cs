using Newtonsoft.Json;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using CurrencyMammet.Data;


namespace CurrencyMammet.Helpers
{
    public class WebHelper
    {
        private static readonly HttpClient Client = CreateClient();
        private static string HomeWorld = "";

        /// <summary>True when the last price or sales request failed, so the window can say so.</summary>
        internal static bool LastFetchFailed { get; private set; }

        private static HttpClient CreateClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("CurrencyMammet");
            return client;
        }

        internal static async Task CheckPrices(List<uint> itemIds)
        {
            try
            {
                var json = await GetJson($"https://universalis.app/api/v2/aggregated/{HomeWorld}/{string.Join(",", itemIds)}");
                var byId = ParsePrices(json);

                // The request finishes on another thread; touch the item list only on the framework thread.
                await Service.Framework.RunOnFrameworkThread(() =>
                {
                    foreach (var item in Generator.items.Where(i => byId.ContainsKey(i.Id)))
                    {
                        item.CurrentPrice = byId[item.Id];
                        item.GilPerCur = item.Price == 0 ? 0 : (float)item.CurrentPrice / item.Price;
                        item.LastChecked = (uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                        item.Type |= Classes.ItemType.Sellable;
                    }
                    P.spendingWindow.UpdateData();
                });
            }
            catch (Exception e) { Failed(e); }
        }

        internal static async Task CheckSales(List<uint> itemIds)
        {
            try
            {
                var json = await GetJson($"https://universalis.app/api/v2/history/{HomeWorld}/{string.Join(",", itemIds)}");
                var byId = ParseSales(json);

                await Service.Framework.RunOnFrameworkThread(() =>
                {
                    foreach (var item in Generator.items.Where(i => byId.ContainsKey(i.Id)))
                        item.HasSoldWeek = byId[item.Id];
                    P.spendingWindow.UpdateData();
                });
            }
            catch (Exception e) { Failed(e); }
        }

        private static void Failed(Exception e)
        {
            LastFetchFailed = true;
            PluginLog.Error($"Universalis request failed: {e}");
        }

        public static Dictionary<uint, uint> ParsePrices(JObject json)
        {
            var byId = new Dictionary<uint, uint>();
            foreach (var result in (JArray?)json["results"] ?? new JArray())
            {
                uint itemId = result["itemId"]?.Value<uint>() ?? 0;
                if (itemId == 0) continue;
                byId[itemId] = result["nq"]?["minListing"]?["world"]?["price"]?.Value<uint>() ?? 0;
            }
            return byId;
        }

        /// <summary>Average sales per day for each item.</summary>
        public static Dictionary<uint, uint> ParseSales(JObject json)
        {
            var byId = new Dictionary<uint, uint>();
            if (json["items"] is JObject items)
            {
                foreach (var property in items.Properties())
                {
                    if (uint.TryParse(property.Name, out var itemId))
                        byId[itemId] = property.Value["regularSaleVelocity"]?.Value<uint>() ?? 0;
                }
            }
            // Asking for a single item returns that item on its own, without the "items" wrapper.
            else if (json["itemID"]?.Value<uint>() is { } single and not 0)
            {
                byId[single] = json["regularSaleVelocity"]?.Value<uint>() ?? 0;
            }
            return byId;
        }

        private static async Task<JObject> GetJson(string url)
        {
            PluginLog.Verbose(url);
            using var response = await Client.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<JObject>(body) ?? throw new JsonException("Empty response");
        }

        public static bool IsTimestampOlderThan(uint unixTimestamp, int minutes)
        {
            DateTime savedTime = DateTimeOffset.FromUnixTimeSeconds(unixTimestamp).UtcDateTime;
            return (DateTime.UtcNow - savedTime).TotalMinutes > minutes;
        }

        public static bool preCheck()
        {
            if (Service.ObjectTable.LocalPlayer == null)
            {
                PluginLog.Verbose("WebHelper early return");
                PluginLog.Verbose("LocalPlayer: " + (Service.ObjectTable.LocalPlayer == null));
                return false;
            }
            HomeWorld = Service.DataManager.Excel.GetSheet<Lumina.Excel.Sheets.World>().GetRow(
                Service.ObjectTable.LocalPlayer.CurrentWorld.RowId).Name.ExtractText();
            if (HomeWorld == "")
            {
                PluginLog.Verbose("WebHelper early return");
                PluginLog.Verbose("P.homeWorld: " + HomeWorld);
                return false;
            }
            return true;
        }

        public static List<uint> generateLookup(uint currencyId, bool forced = false)
        {
            HashSet<uint> lookup = new();
            foreach (var item in Generator.items)
            {
                if ((item.LastChecked == 0 || IsTimestampOlderThan(item.LastChecked, 30) || forced)
                    && item.Type.HasFlag(Classes.ItemType.Tradeable) && item.Currency == currencyId)
                    lookup.Add(item.Id);
            }
            return lookup.ToList();
        }

        public static void CheckAll(uint currencyId, bool forced = false)
        {
            if (!preCheck()) return;
            LastFetchFailed = false;
            List<uint> lookup = generateLookup(currencyId, forced);
            for (int i = 0; i < lookup.Count; i += 90)
            {
                var batch = lookup.GetRange(i, Math.Min(90, lookup.Count - i));
                P.TaskManager.Enqueue(() => _ = CheckPrices(batch));
                P.TaskManager.Enqueue(() => _ = CheckSales(batch));
            }
        }
    }
}
