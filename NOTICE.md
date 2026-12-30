# Notice

CurrencyMammet is a modified version of **Currency Spender**
(https://github.com/Blackcatz1911/CurrencySpender), written by Blackcatz1911
and licensed under the GNU Affero General Public License v3.0 or later.

This fork was created on 2026-12-17 from upstream version 1.3.1
(commit 7455d5d). It is distributed under the same license; see LICENSE.md.

## Changes from upstream

2026-12-17, RancourousIvory:

- Renamed the plugin, project, assembly and C# namespace from CurrencySpender
  to CurrencyMammet, so it can be installed next to the original.
- Changed the chat commands from `/cur` and `/currencyspender` to `/curmam` and
  `/currencymammet`.
- Updated the plugin manifest and project metadata (author, repository URL,
  description) for the fork.
- Updated the About tab to credit the original author and link to the
  original project.
- Removed the upstream GitHub workflow that submits manifests to the Dalamud
  plugin repository, and upstream IDE settings folders.
- Rewrote the README for the fork.

2026-12-18, RancourousIvory (version 1.3.3):

- Applied the shared Mammet theme to the windows.
- Removed the Ko-fi links and banner, and the original logo.
- Shop and item lists are rebuilt for each character at login.
- Fixed the Twin Adder and Immortal Flames quartermasters being swapped.
- Rewrote the menu highlighting, and made NPC and menu highlights clear.
- Fixed Universalis error handling, emote sorting, cleanup on unload and
  several smaller bugs. CHANGELOG.md has the list.
- Added folklore tomes to the collectables.
- Shortened the special thanks in the About tab to the original author.
- Added a settings import from Currency Spender and a release workflow.

2026-12-28, RancourousIvory (version 1.4.0):

- Items sold by several vendors are listed once, with all their vendors.
- Fixed the main-currency price of items paid for with logs or vouchers.
- Added how much more of each currency is needed for the missing collectables.
- Added a list of other currencies that a currency can buy (version 1.4.1).

2026-12-30, RancourousIvory (version 1.4.2):

- Added an optional file with this week's limited tomestones.

All other code is the original work of Blackcatz1911 and contributors.
