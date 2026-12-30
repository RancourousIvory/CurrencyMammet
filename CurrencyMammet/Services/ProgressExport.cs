using System.IO;
using System.Text.Json;
using CurrencyMammet.Classes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace CurrencyMammet.Services;

/// <summary>
/// Writes progress-&lt;character id&gt;.json to the plugin's config folder with this week's limited tomestones, for a page
/// or script on this PC. Off unless the player turns it on, and only written when something changed.
/// </summary>
internal sealed unsafe class ProgressExport : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    private DateTime nextCheck = DateTime.MinValue;
    private (string Path, string Json) last;
    private bool failed;

    public ProgressExport() => Service.Framework.Update += OnUpdate;

    public void Dispose() => Service.Framework.Update -= OnUpdate;

    private void OnUpdate(IFramework framework)
    {
        var now = DateTime.UtcNow;
        if (!C.ExportProgress || now < nextCheck || !Service.ClientState.IsLoggedIn) return;
        nextCheck = now + Interval;
        try
        {
            Write(now);
            failed = false;
        }
        catch (Exception e)
        {
            if (!failed) PluginLog.Error($"Failed to write the progress file: {e}");
            failed = true;
        }
    }

    private void Write(DateTime now)
    {
        var player = PlayerState.Instance();
        var inventory = InventoryManager.Instance();
        if (player == null || player->ContentId == 0 || inventory == null) return;
        // Right after login the counts still read as 0.
        var container = inventory->GetInventoryContainer(InventoryType.Currency);
        if (container == null || !container->IsLoaded) return;
        var tome = P.Currencies?.FirstOrDefault(c => c.Type == CurrencyType.LimitedTomestone);
        if (tome == null) return;

        var json = JsonSerializer.Serialize(new
        {
            limitedTomestone = new
            {
                item = tome.ItemId,
                name = tome.Name,
                held = tome.CurrentCount,
                weekly = inventory->GetWeeklyAcquiredTomestoneCount(),
                weeklyLimit = InventoryManager.GetLimitedTomestoneWeeklyLimit(),
                // The weekly count is for the week ending here. Past this time it is out of date.
                weekEnds = WeekEnd(now),
            },
        });
        var directory = PluginInterface.ConfigDirectory.FullName;
        var path = Path.Combine(directory, $"progress-{player->ContentId}.json");
        if (last == (path, json)) return;
        Directory.CreateDirectory(directory);
        File.WriteAllText(path + ".tmp", json);
        File.Move(path + ".tmp", path, true);
        last = (path, json);
    }

    /// <summary>The next weekly reset, Tuesday 08:00 UTC.</summary>
    internal static DateTime WeekEnd(DateTime now)
    {
        var reset = now.Date.AddDays(((int)DayOfWeek.Tuesday - (int)now.DayOfWeek + 7) % 7).AddHours(8);
        return reset > now ? reset : reset.AddDays(7);
    }
}
