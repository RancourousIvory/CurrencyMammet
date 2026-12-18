using CurrencyMammet.Classes;
using ECommons.Automation.NeoTaskManager;

namespace CurrencyMammet.Data;

internal static class Generator
{
    public static List<Shop> shops = new ();
    public static List<ShopItem> items = new ();
    public static bool ShopsFinished = false;
    public static bool ItemsFinished = false;
    public static bool AllFinished = false;

    /// <summary>
    /// Rebuilds the shop and item lists for the character that is logging in. The lists depend on Grand Company,
    /// ranks and society reputation, so they can't be built at the title screen or kept between characters.
    /// </summary>
    public static void Rebuild()
    {
        Clear();
        P.TaskManager.Enqueue(CharacterReady, "WaitForCharacter", new TaskManagerConfiguration { TimeLimitMS = 120_000 });
        P.TaskManager.Enqueue(() => { if (LoggedIn) ShopGen.init(); });
        P.TaskManager.Enqueue(() => { if (LoggedIn) ItemGen.init(); });
        P.TaskManager.Enqueue(() => { if (LoggedIn) PlayerHelper.init(); });
    }

    public static void Clear()
    {
        shops = new();
        items = new();
        ShopsFinished = false;
        ItemsFinished = false;
        AllFinished = false;
        ItemGen.FateShopsDone = false;
        ItemGen.GCShopsDone = false;
        ItemHelper.ResetContainers();
        PlayerHelper.reset();
    }

    private static bool LoggedIn => Service.ClientState.IsLoggedIn && Service.ObjectTable.LocalPlayer != null;

    private static bool? CharacterReady() => !Service.ClientState.IsLoggedIn || LoggedIn;
}
