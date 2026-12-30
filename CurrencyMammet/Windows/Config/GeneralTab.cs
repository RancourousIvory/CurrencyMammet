using RancourousIvory.Theme;
using CurrencyMammet.Classes;

namespace CurrencyMammet.Windows.Config;

internal class GeneralTab
{
    private static string importResult = "";

    private static void DrawImport()
    {
        if (!SettingsImport.Available) return;
        ImGui.TextWrapped("Replaces all settings here with the ones from Currency Spender. Hold Ctrl to click.");
        ImGui.BeginDisabled(!ImGui.GetIO().KeyCtrl);
        if (ImGui.Button("Import settings from Currency Spender"))
        {
            if (SettingsImport.Import())
            {
                VersionHelper.CheckVersion();
                ECommons.Configuration.EzConfig.Save();
                P.spendingWindow.UpdateData();
                MainTab.Update(true);
                SocietiesTab.Update(true);
                importResult = "Imported.";
            }
            else
            {
                importResult = "The import failed. Your settings are unchanged; see /xllog for details.";
            }
        }
        ImGui.EndDisabled();
        if (importResult != "") ImGui.TextWrapped(importResult);
        ImGui.Separator();
    }

    internal static void Draw()
    {
        ImGui.TextWrapped("Opens the config wizard again for the last version.");
        if (ImGui.Button("Open config wizard"))
        {
            P.configWizard.OpenForCurrentVersion();
        }
        ImGui.Separator();
        DrawImport();
        ImGui.TextWrapped("Shows you if you can buy ventures with it.");
        ImGui.Checkbox("Show ventures", ref C.ShowVentures);
        ImGui.Separator();
        ImGui.TextWrapped("Shows you if you can buy other currencies with it, such as clan mark logs and gemstone vouchers.");
        ImGui.Checkbox("Show other currencies", ref C.ShowBuyableCurrencies);
        ImGui.Separator();
        ImGui.TextWrapped("Shows you if you can buy collectables with it.");
        ImGui.Checkbox("Show collectables", ref C.ShowCollectables);
        if(C.ShowCollectables)
        {
            ImGui.TextWrapped("You can have a little info in the main window when you are still missing collectables from that currency.");
            ImGui.Checkbox("Show missing collectables in the main window", ref C.ShowMissingCollectables);
            ImGui.Checkbox("Show how much more currency you need in the main window", ref C.ShowCurrencyNeeded);
            ImGui.TextWrapped("If you don't want to see specific item you can deselect them here and they won't show up.");
            ImGui.TextWrapped("Select which items you see as collectables:");
            foreach (CollectableType type in Enum.GetValues(typeof(CollectableType)))
            {
                if (type == CollectableType.None || type == CollectableType.Container) continue; // Skip 'None'
                string label = CollectableTypeLabels.TryGetValue(type, out var displayName) ? displayName : type.ToString();
                bool isSelected = C.SelectedCollectableTypes.Contains(type);
                if (ImGui.Checkbox($"##{type}", ref isSelected))
                {
                    if (isSelected)
                    {
                        C.SelectedCollectableTypes.Add(type);
                    }
                    else
                    {
                        C.SelectedCollectableTypes.Remove(type);
                    }
                    P.spendingWindow.UpdateData();
                    MainTab.Update(true);
                }
                ImGui.SameLine();
                ImGui.Text(label);
            }
        }
        ImGui.Separator();
        ImGui.TextWrapped("Will hide items that require an achievement or quest you have not completed yet.");
        if (ImGui.Checkbox("Hide unobtainable items", ref C.HideUnattainableItems))
        {
            P.spendingWindow.UpdateData();
            MainTab.Update(true);
            SocietiesTab.Update(true);
        }
        ImGui.Separator();
        ImGui.Checkbox("Show items eligible for sale", ref C.ShowSellables);
        ImGui.TextWrapped("Minimum average sales per day for the sellable table (0 = disable)");
        ImGui.InputInt("Minimum sales", ref C.MinSales);
        ImGui.TextWrapped("Select the thousand separator");
        string[] items = { "None", "Separator .", "Separator ," };
        if (ImGui.BeginCombo("Select an Option", items[C.Separator]))
        {
            for (int i = 0; i < items.Length; i++)
            {
                bool isSelected = (C.Separator == i);
                if (ImGui.Selectable(items[i], isSelected))
                {
                    C.Separator = i; // Update the selected item
                }

                // Set the initial focus when opening the combo box
                if (isSelected)
                    ImGui.SetItemDefaultFocus();
            }
            ImGui.EndCombo();
        }
        ImGui.Separator();
        ImGui.TextWrapped("For a page or script on this PC: saves the limited tomestones you hold, how many you earned this week and the weekly limit to this plugin's config folder. Nothing is uploaded.");
        if (ImGui.Checkbox("Save my weekly tomestones to a file", ref C.ExportProgress))
            ECommons.Configuration.EzConfig.Save();
        ImGui.Separator();
        // ImGui.Checkbox("Open automatically with the Currency window", ref C.OpenAutomatically);
        // ImGui.Separator();
        ImGui.PushStyleColor(ImGuiCol.Text, MammetTheme.Bad);
        ImGui.TextWrapped("Dont turn it on, unless you know what you are doing...");
        ImGui.Checkbox("Debug Mode", ref C.Debug);
        ImGui.PopStyleColor();
    }
}
