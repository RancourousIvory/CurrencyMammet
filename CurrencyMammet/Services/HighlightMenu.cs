using CurrencyMammet.Classes;
using Dalamud.Interface.Colors;
using Dalamud.Plugin.Services;
using Dalamud.Utility.Numerics;
using FFXIVClientStructs.FFXIV.Client.Graphics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Text.ReadOnly;

namespace CurrencyMammet.Services;

/// <summary>Colours the menu entries and the shop row that lead to the item the player picked.</summary>
internal unsafe class HighlightMenu : IDisposable
{
    private static readonly ByteColor Red = ImGuiColors.DalamudRed.ToByteColor();

    private ShopItem? item;

    // Text nodes coloured by this class and the colour each had before. The game reuses rows while scrolling, so a
    // row that no longer matches has to get its own colour back. The addresses are only compared, never followed.
    private readonly Dictionary<nint, ByteColor> painted = [];

    public HighlightMenu()
    {
        Service.Framework.Update += Framework_OnUpdate;
    }

    public void SetItemInfo(ShopItem newItem)
    {
        item = newItem;
        PluginLog.Debug("Highlighting: " + newItem.Name);
    }

    /// <summary>Stops highlighting. Open menus get their colours back on the next update.</summary>
    public void ClearAllInfo() => item = null;

    private void Framework_OnUpdate(IFramework framework) => Update(C.HighlightMenu ? item : null);

    private void Update(ShopItem? target)
    {
        if (target == null && painted.Count == 0) return;

        var anyOpen = Shop(target);
        anyOpen |= SelectMenu("SelectIconString", target);
        anyOpen |= SelectMenu("SelectString", target);
        anyOpen |= InclusionShop(target);
        anyOpen |= ItemTree("ShopExchangeCurrency", [19, 20], [3, 8], target);
        anyOpen |= ItemTree("ShopExchangeItem", [20], [7], target);
        anyOpen |= ItemTree("CollectablesShop", [28], [4], target, allowSuffix: true);

        if (target == null || !anyOpen) painted.Clear();
    }

    private static AtkUnitBase* GetAddon(string name)
    {
        var addon = (AtkUnitBase*)Service.GameGui.GetAddonByName(name).Address;
        return addon != null && GenericHelpers.IsAddonReady(addon) ? addon : null;
    }

    private static string ReadText(AtkTextNode* text) => ((ReadOnlySeStringSpan)text->NodeText.AsSpan()).ExtractText();

    /// <param name="refresh">Item lists only show a new colour after their text is set again.</param>
    private void Paint(AtkTextNode* text, bool match, bool refresh)
    {
        if (match)
        {
            painted.TryAdd((nint)text, text->TextColor);
            text->TextColor = Red;
        }
        else if (painted.Remove((nint)text, out var original))
        {
            text->TextColor = original;
        }
        else
        {
            return;
        }
        if (refresh) text->SetText(ReadText(text));
    }

    private bool Shop(ShopItem? target)
    {
        var addon = GetAddon("Shop");
        if (addon == null) return false;
        var list = (AtkComponentList*)addon->GetComponentByNodeId(16);
        if (list == null) return true;

        // Long names are cut off with "...", so fall back to the row whose visible part fits.
        var match = -1;
        for (var i = 0; i < list->ListLength && target != null; i++)
        {
            var text = RowText(list, i, 3);
            if (text == null) continue;
            var name = ReadText(text);
            if (name == target.Name)
            {
                match = i;
                break;
            }
            if (name.EndsWith("...") && target.Name.StartsWith(name.TrimEnd('.'))) match = i;
        }
        for (var i = 0; i < list->ListLength; i++)
        {
            var text = RowText(list, i, 3);
            if (text != null) Paint(text, i == match, refresh: true);
        }
        return true;
    }

    private bool SelectMenu(string addonName, ShopItem? target)
    {
        var addon = GetAddon(addonName);
        if (addon == null) return false;
        PaintShopName(addon->GetComponentListById(3), 2, target);
        return true;
    }

    private bool InclusionShop(ShopItem? target)
    {
        var addon = GetAddon("InclusionShop");
        if (addon == null) return false;
        var category = (AtkComponentDropDownList*)addon->GetComponentByNodeId(7);
        var subcategory = (AtkComponentDropDownList*)addon->GetComponentByNodeId(9);
        if (category != null) PaintShopName(category->List, 4, target);
        if (subcategory != null) PaintShopName(subcategory->List, 4, target);
        PaintItemName((AtkComponentTreeList*)addon->GetComponentByNodeId(19), [5], target, false);
        return true;
    }

    private bool ItemTree(string addonName, ReadOnlySpan<uint> listIds, ReadOnlySpan<uint> textIds, ShopItem? target, bool allowSuffix = false)
    {
        var addon = GetAddon(addonName);
        if (addon == null) return false;
        foreach (var id in listIds)
        {
            var list = (AtkComponentTreeList*)addon->GetComponentByNodeId(id);
            if (list == null) continue;
            PaintItemName(list, textIds, target, allowSuffix);
            break;
        }
        return true;
    }

    private static AtkTextNode* RowText(AtkComponentList* list, int index, uint textId)
    {
        var row = list->ItemRendererList[index].AtkComponentListItemRenderer;
        return row == null ? null : (AtkTextNode*)row->GetTextNodeById(textId);
    }

    private void PaintShopName(AtkComponentList* list, uint textId, ShopItem? target)
    {
        if (list == null) return;
        var shopName = target?.Shop.ShopName;
        var found = string.IsNullOrEmpty(shopName);
        for (var i = 0; i < list->ListLength; i++)
        {
            var text = RowText(list, i, textId);
            if (text == null) continue;
            var match = !found && ReadText(text) == shopName;
            found |= match;
            Paint(text, match, refresh: false);
        }
    }

    private void PaintItemName(AtkComponentTreeList* list, ReadOnlySpan<uint> textIds, ShopItem? target, bool allowSuffix)
    {
        if (list == null) return;
        var found = target == null;
        foreach (var entry in list->Items)
        {
            if (entry.Value == null || entry.Value->Renderer == null) continue;
            AtkTextNode* text = null;
            foreach (var id in textIds)
            {
                text = (AtkTextNode*)entry.Value->Renderer->GetTextNodeById(id);
                if (text != null) break;
            }
            if (text == null) continue;
            var name = ReadText(text);
            // Some lists add details after the name.
            var match = !found && (name == target!.Name || (allowSuffix && name.StartsWith(target.Name + " ")));
            found |= match;
            Paint(text, match, refresh: true);
        }
    }

    public void Dispose()
    {
        Service.Framework.Update -= Framework_OnUpdate;
        // Give open menus their colours back; the game's UI may only be touched on the framework thread.
        if (Service.Framework.IsInFrameworkUpdateThread) Update(null);
        else Service.Framework.RunOnFrameworkThread(() => Update(null)).Wait(1000);
    }
}
