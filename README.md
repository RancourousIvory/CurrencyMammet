# CurrencyMammet

> [!NOTE]
> **AI disclosure:** The changes in this fork were made with the use of AI (Anthropic's Claude). The original Currency Spender was written by Blackcatz1911.

A Dalamud plugin to figure out what the heck to do with all the different currencies. Just click the currency and get a list of what you can still unlock and what to sell on the Market Board.

CurrencyMammet is a fork of [Currency Spender](https://github.com/Blackcatz1911/CurrencySpender) by **Blackcatz1911**. All credit for the original plugin goes to them. If you want the actively maintained original, install Currency Spender from the official Dalamud repository. See [NOTICE.md](NOTICE.md) for what this fork changes.

## What it does

- Lists your currencies: Grand Company seals, MGP, Wolf Marks, tomestones, scrips, hunt and society currencies, bicolor gemstones, Cosmic Exploration credits and more.
- For each one, shows the collectables you haven't unlocked yet, ventures, and what sells on the market board.
- Shows how much more of each currency you need to buy one of each collectable you're missing.
- Gets current prices and average daily sales from [Universalis](https://universalis.app).
- **Flag** marks the vendor on your map. **TP** teleports you to the nearest aetheryte. With the optional Lifestream and vnavmesh plugins it can also use the aethernet and walk you to the vendor.

## Commands

- `/curmam`: open or close the main window. `/currencymammet` does the same.
- `/curmam config`: open the settings.

## Progress file

Tick **Save my weekly tomestones to a file** in **Settings** > **General** to have the plugin write `progress-<character id>.json` to its config folder whenever something changes, for a page or script on your PC that follows along. It holds the limited tomestones you have, how many you earned this week, the weekly limit and when the week ends. It's off by default and nothing is uploaded.

## Coming from Currency Spender

The first time CurrencyMammet starts, it copies your Currency Spender settings if it finds them. You can copy them again from **Settings** > **General**. Currency Spender's own settings file is never changed.

## Language support

English game clients only, for now. Want another language? [Open an issue](https://github.com/RancourousIvory/CurrencyMammet/issues/new) and say which one you play in.

## Install

CurrencyMammet isn't in the official Dalamud plugin list. Add its custom repository instead:

1. In game, type `/xlsettings` and open the **Experimental** tab.
2. Under **Custom Plugin Repositories**, paste this URL into an empty row, click **+**, tick **Enabled**, and **Save**:
   ```
   https://raw.githubusercontent.com/RancourousIvory/CurrencyMammet/main/repo.json
   ```
3. Type `/xlplugins`, search for **CurrencyMammet** and install it. Updates arrive through the plugin installer like any other plugin.

Custom repositories aren't reviewed by the Dalamud team. Only add repositories you trust.

## Building from source

1. Build: `dotnet build CurrencyMammet/CurrencyMammet.csproj -c Release` (needs the .NET 10 SDK and XIVLauncher installed).
2. In game: `/xlsettings` > **Experimental** > **Dev Plugin Locations** > add the full path to `CurrencyMammet\bin\Release\CurrencyMammet.dll` in your clone > Save.
3. `/xlplugins` > **Dev Tools** > **Installed Dev Plugins** > enable **CurrencyMammet**.

## Releasing

First add a `## <version>` section to [CHANGELOG.md](CHANGELOG.md) saying what changed for players. They see it in Dalamud's plugin installer, and a release without one fails.

Push a version tag such as `v1.3.3.0`. The Release workflow builds the plugin with that version, attaches `latest.zip` to a GitHub release, and updates `repo.json` on `main`.

Versions continue from Currency Spender's and must stay above 1.3.1. A lower number would turn every currency and collectable type back on at each start.

## License

CurrencyMammet is licensed under the GNU Affero General Public License v3.0 or later, the same license as the original Currency Spender. See [LICENSE.md](LICENSE.md).

Copyright (C) Blackcatz1911 (original Currency Spender code).
Modifications copyright (C) 2026 RancourousIvory.
