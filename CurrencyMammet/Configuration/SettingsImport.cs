using System.IO;
using ECommons.Configuration;
using Newtonsoft.Json;

namespace CurrencyMammet.Configuration;

/// <summary>Copies the settings of the original plugin, Currency Spender. Its file is only read, never changed.</summary>
public static class SettingsImport
{
    private static readonly JsonSerializerSettings Json = new()
    {
        // Replace lists instead of adding to the ones already there.
        ObjectCreationHandling = ObjectCreationHandling.Replace,
        TypeNameHandling = TypeNameHandling.None,
    };

    private static string SourcePath => Path.Combine(
        Plugin.PluginInterface.ConfigDirectory.Parent!.FullName, "CurrencySpender", "DefaultConfig.json");

    public static bool Available => File.Exists(SourcePath);

    /// <summary>Imports once, when CurrencyMammet has no settings of its own yet.</summary>
    internal static bool ImportOnFirstRun() => C.Version == "0.0.0" && Available && Import();

    /// <summary>Replaces the current settings with Currency Spender's. Changes nothing if the file can't be read.</summary>
    internal static bool Import()
    {
        try
        {
            Apply(Parse(File.ReadAllText(SourcePath)), C);
            return true;
        }
        catch (Exception e)
        {
            PluginLog.Error($"Could not import the Currency Spender settings: {e}");
            return false;
        }
    }

    public static Config Parse(string json)
    {
        var source = JsonConvert.DeserializeObject<Config>(json, Json) ?? throw new InvalidDataException("The settings file is empty.");
        source.Separator = Math.Clamp(source.Separator, 0, 2);
        source.MinSales = Math.Max(source.MinSales, 0);
        if (!Enum.IsDefined(source.GlueSide)) source.GlueSide = GlueSide.Right;
        source.ItemsOfInterest ??= [];
        source.SelectedCollectableTypes ??= [];
        source.SelectedCurrencies ??= [];
        return source;
    }

    public static void Apply(Config source, Config target) =>
        JsonConvert.PopulateObject(JsonConvert.SerializeObject(source, Json), target, Json);
}
