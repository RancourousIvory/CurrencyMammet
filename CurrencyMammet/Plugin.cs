using Dalamud.IoC;
using Dalamud.Plugin.Services;
using CurrencyMammet.Windows;
using CurrencyMammet.Classes;
using ECommons.Configuration;
using ECommons.Schedulers;
using ECommons.Automation.NeoTaskManager;
using CurrencyMammet.Data;
using System.IO;
using System.Net.Mime;
using CurrencyMammet.Hooks;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.Command;
using ECommons.Automation.UIInput;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace CurrencyMammet;

public sealed unsafe class Plugin : IDalamudPlugin
{
    public string Name => "CurrencyMammet";
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ITextureProvider TextureProvider { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;

    internal static Plugin P;
    internal static Config C => P.config;

    public Config config;

    internal WindowSystem ws;
    internal MainTabWindow mainTabWindow;
    internal ConfigWindow ConfigWindow;
    internal SpendingWindow spendingWindow;
    internal DebugWindow DebugWindow;
    internal ConfigWizardWindow configWizard;
    internal CurrencyOverlay currencyOverlay;

    internal string? changelogPath;
    public string Version;
    public bool Problem = false;
    internal TaskManager TaskManager;
    public List<TrackedCurrency> Currencies;

    public TrackedCurrency? GetCurrency(uint itemId) =>
        Currencies?.FirstOrDefault(c => c.ItemId == itemId);

    public Plugin(IDalamudPluginInterface pluginInterface)
    {
        pluginInterface.Create<Service>();
        //config = PluginInterface.GetPluginConfig() as Config ?? new Config();
        ECommonsMain.Init(pluginInterface, this, Module.DalamudReflector);
        P = this;
        changelogPath = Path.Combine(PluginInterface.AssemblyLocation.Directory?.FullName!, "CHANGELOG.md");

        CommandManager.AddHandler("/curmam", new CommandInfo(OnCommand)
        {
            HelpMessage = "Short command. Also pairable with all arguments. Arguments: config, c, settings, s, debug, d"
        });

        CommandManager.AddHandler("/currencymammet", new CommandInfo(OnCommand)
        {
            HelpMessage = "Open plugin interface. Also pairable with all arguments. Arguments: config, c, settings, s, debug, d"
        });

        _ = new TickScheduler(delegate
        {
            EzConfig.Migrate<Config>();
            config = EzConfig.Init<Config>();
            var imported = SettingsImport.ImportOnFirstRun();
            ws = new();
            spendingWindow = new();
            DebugWindow = new();
            mainTabWindow = new();
            ConfigWindow = new();
            configWizard = new();
            currencyOverlay = new CurrencyOverlay();
            
            PluginInterface.UiBuilder.Draw += ws.Draw;
            PluginInterface.UiBuilder.OpenConfigUi += OpenConfigUi;
            PluginInterface.UiBuilder.OpenMainUi += OpenMainUi;
            TaskManager = new() { };
            Currencies = TrackedCurrency.GenerateCurrencyList();
            Service.HighlightNpc = new();
            Service.HighlightMenu = new();
            Service.ProgressExport = new();
            
            Service.ClientState.Login += OnLogin;
            Service.ClientState.Logout += OnLogout;
            if (Service.ClientState.IsLoggedIn) Generator.Rebuild();
            //VersionHelper.CheckGameVersion();
            var previousVersion = VersionHelper.CheckVersion();
            if (previousVersion != null)
            {
                configWizard.SetVersion(previousVersion, VersionHelper.GetVersion());
                // Not every version adds options; don't open an empty wizard.
                configWizard.IsOpen = configWizard.HasSteps;
            }
            if (imported)
            {
                EzConfig.Save();
                UiHelper.Notification("Imported your Currency Spender settings.", minimized: false);
            }
            //PluginLog.Debug($"unlocked: {ItemHelper.IsUnlocked(36636)}");
            //mainTabWindow.IsOpen = true;
        });
        // nodeHooker = new CurrencyNodeHooker();
        // nodeHooker.Enable();

        FontHelper.SetupFonts();
        Version = VersionHelper.GetVersion();
        //PluginLog.Information($"Unlocked 38443: {ItemHelper.IsUnlocked(38443)}");
        //PluginLog.Information($"Unlocked 15613: {ItemHelper.IsUnlocked(15613)}");

#if HAS_LOCAL_CS
        FFXIVClientStructs.Interop.Generated.Addresses.Register();
        //Addresses.Register();
        Resolver.GetInstance.Setup(
            Service.sigScanner.SearchBase,
            Service.DataManager.GameData.Repositories["ffxiv"].Version,
            new FileInfo(Path.Join(pluginInterface.ConfigDirectory.FullName, "SigCache.json")));
        Resolver.GetInstance.Resolve();
#endif
    }

    public void Dispose()
    {
        CommandManager.RemoveHandler("/curmam");
        CommandManager.RemoveHandler("/currencymammet");
        Service.ClientState.Login -= OnLogin;
        Service.ClientState.Logout -= OnLogout;
        PluginInterface.UiBuilder.OpenConfigUi -= OpenConfigUi;
        PluginInterface.UiBuilder.OpenMainUi -= OpenMainUi;
        // The windows are created on the first framework tick, so they may not exist yet.
        if (ws != null)
        {
            PluginInterface.UiBuilder.Draw -= ws.Draw;
            ws.RemoveAllWindows();
        }
        Service.HighlightNpc?.Dispose();
        Service.HighlightMenu?.Dispose();
        Service.ProgressExport?.Dispose();
        ECommonsMain.Dispose();
        FontHelper.DisposeFonts();
        // nodeHooker?.Disable();
    }

    private void OpenConfigUi() => ConfigWindow.IsOpen = true;
    private void OpenMainUi() => mainTabWindow.IsOpen = true;

    internal static void ClearHighlights()
    {
        Service.HighlightNpc?.ClearNpcInfo();
        Service.HighlightMenu?.ClearAllInfo();
    }

    private void OnCommand(string command, string args)
    {
        if (args.EqualsIgnoreCase("debug") || args.EqualsIgnoreCase("d"))
        {
            DebugWindow.IsOpen = true;
        }
        else if (args.EqualsIgnoreCase("config") || args.EqualsIgnoreCase("c")
            || args.EqualsIgnoreCase("settings") || args.EqualsIgnoreCase("s"))
        {
            ConfigWindow.IsOpen = true;
        }
        else
        {
            mainTabWindow.IsOpen = !mainTabWindow.IsOpen;
        }
    }
    

    public void ToggleSpendingUI(TrackedCurrency Currency)
    {
        ItemHelper.ResetContainers();
        if(C.ShowSellables) P.TaskManager.Enqueue(() => WebHelper.CheckAll(Currency.ItemId));
        spendingWindow.GetData(Currency);
        spendingWindow.IsOpen = true;
    }

    private void OnLogin()
    {
        PluginLog.Debug("OnLogin");
        Generator.Rebuild();
    }

    private void OnLogout(int type, int code)
    {
        PluginLog.Debug("OnLogout");
        // Everything below belongs to the character that just left.
        TaskManager.Abort();
        Generator.Clear();
        ClearHighlights();
        spendingWindow.Reset();
    }
    
    internal static readonly Dictionary<CollectableType, string> CollectableTypeLabels = new()
    {
        { CollectableType.Mount, "Mounts" },
        { CollectableType.Minion, "Minions" },
        { CollectableType.Scroll, "Orchestration Scrolls" },
        { CollectableType.Emote, "Emotes" },
        { CollectableType.Hairstyle, "Hairstyles" },
        { CollectableType.Barding, "Bardings" },
        { CollectableType.RidingMap, "Riding Maps" },
        { CollectableType.Facewear, "Facewear" },
        { CollectableType.FramersKit, "Framer's Kits" },
        { CollectableType.TTCard, "Triple Triad Cards" },
        { CollectableType.Mahjong, "Mahjong Voices" },
        { CollectableType.MasterRecipes, "Master Recipes" },
        { CollectableType.FashionAccessory, "Fashion Accessories" },
        { CollectableType.Folklore, "Folklore Tomes" },
    };
}
