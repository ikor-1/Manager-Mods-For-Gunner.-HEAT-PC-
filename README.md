# GHPC Mods Menu

Mod manager for **Gunner, HEAT, PC! (GHPC)**.  
Version: **1.1.0**. Author: **ZVerOboy125**.

## Author and links

- Author: **ZVerOboy125**
- Boosty: <https://boosty.to/zveroboy125>
- GitHub: <https://github.com/ikor-1>
- Steam: <https://steamcommunity.com/id/ZVerOboy125>

## What the mod does

- Adds a **Mods** button to the GHPC main menu, next to Credits. The **F7** key also opens and closes the panel.
- **ESC** closes only the mods panel. The game interface and main menu stay open.
- Mod list with search by name, ID and author, category filters and grouping by author.
- Categories: **AI**, **Vehicles**, **Guns**, **Systems**, **Sounds**.
- Enable and disable mods, plus **Enable all** and **Disable all** buttons. Changes apply after a game restart. A disabled mod gets the `.disabled` extension.
- Mod deletion with confirmation (second click or a 4-second wait). Deletes the DLL, `modinfo`, `.cache`, `.cfg` and `.bak` files.
- Mod details page: icon, ID, author, type, update date, version, state, dependencies, "Required by" line, description and the mod page button.
- Auto-detection when data is missing from `modinfo`: author comes from `MelonInfo`, GitHub owner or DLL; category comes from metadata, name, description and DLL type names; version comes from the GitHub release tag when it is available; date comes from the GitHub release date or the file modification date.
- Dependencies: reads `dependencies`, `depends` and `requires` fields from `modinfo`, and DLL assembly references through Mono.Cecil. The manager shows dependencies and warns when you disable a mod that other mods need.
- GitHub update checks: automatically at startup and with the **Check for updates** button. The **Update all mods** button updates all mods in a row with progress.
- Updates create a `.bak` backup, verify SHA-256 (`digest` from GitHub), and show download errors in the panel and in `MelonLoader/Latest.log`.
- **Open Mods folder** button.
- **Russian / English** switch in the main menu when the `GHPC_Russian` localization mod is installed. It works through that mod's API and does not modify the localization mod.
- Custom mod icon: `GHPCModsMenu.png`.

## What it is based on

- **Game:** Gunner, HEAT, PC! (PC, Steam), version `0.1.0-alpha+20261222`, Unity `2022.3.62f2`, MonoBleedingEdge x64.
- **Mod loader:** MelonLoader `0.7.5 Open-Beta`, `net35` runtime.
- **Build:** .NET Framework 4.7.2 library, C# 7.3. Uses Mono.Cecil to read mod DLLs, Newtonsoft.Json, Unity UI/TextMeshPro and Rewired (to block the `Cancel` action while the panel is open).
- The manager does not change game files or game data. It only adds its files to the `Mods` folder and works through MelonLoader and Unity interfaces.
- This mod is not affiliated with Radian Simulations LLC. GHPC, its logo and its materials belong to their respective owners.

## Installation

1. Install MelonLoader `0.7.5` (or a compatible version) for GHPC.
2. Copy these files to `Gunner, HEAT, PC\Mods\`:
   - `GHPCModsMenu.dll`
   - `GHPCModsMenu.modinfo.json`
   - `GHPCModsMenu.png`
3. Start the game. A **Mods** button appears in the main menu. The **F7** key also opens the panel.
4. Restart the game after enabling or disabling other mods.

## Mod files

- `GHPCModsMenu.dll` — the mod manager itself.
- `GHPCModsMenu.modinfo.json` — mod description for the manager.
- `GHPCModsMenu.png` — mod icon.
- `README.md` — this file.
- `LICENSES.txt` — license and third-party notices.
- `Source/` — manager source code (`Main.cs`, `GHPCModsMenu.csproj`, `build.rsp`).

## For mod developers

The manager reads the `<DLLName>.modinfo.json` file next to the mod DLL. A `modinfo.json` file in the mod folder also works. All fields are optional: when data is missing, the manager tries to detect it.

### Example `modinfo.json`

```json
{
  "id": "MyMod",
  "name": "My Mod",
  "category": "vehicles",
  "version": "1.2.0",
  "author": "YourName",
  "description": "Short mod description for the details page.",
  "updated": "30.12.2026",
  "github": "https://github.com/owner/repo",
  "steam": "1234567890",
  "image": "MyMod.png",
  "dependencies": ["CoreLib", "OtherMod"]
}
```

### `modinfo.json` fields

| Field | Meaning |
| --- | --- |
| `id` | Unique mod ID. Used for dependencies, release asset selection and display. Best to use the same ID as the DLL or assembly name. |
| `name` | Mod name in the list. |
| `category` | Mod type: `ai`, `vehicles`, `guns`, `systems`, `sounds`. If omitted, the manager detects the type itself. |
| `version` | Mod version. Compared with the GitHub release version. |
| `author` | Author. `authors`, `createdby` and `author_name` also work; a string or an array is accepted. |
| `description` | Description. `desc` and `about` also work. |
| `updated` | Update date. `update_date`, `last_updated`, `updated_at` and `date` also work. Formats: `dd.MM.yyyy`, `dd.MM.yy`, `yyyy-MM-dd` and other standard formats. |
| `github` | GitHub link or `owner/repo`. Links with `tree/...`, `releases/tag/...` and `.git` endings are normalized to `owner/repo`. |
| `steam` | Numeric Workshop ID or a link with `?id=...`. Used as the mod page link. Steam auto-updates are not supported. |
| `image` | Image file name. The `icon` field also works. |
| `dependencies` | Dependencies. `depends` and `requires` also work. A string or a JSON array is accepted. |

If `modinfo` has no author, the manager takes it from the `MelonInfo` attribute, then from the GitHub repository owner. Category is searched in metadata, name, description, then in DLL type and method names. Version comes from `modinfo`, then from the GitHub release tag when a check is available. The date comes from `modinfo`, then from the GitHub release date, then from the DLL modification date.

### How to attach an image

Put the image next to the mod DLL and set its name in the `image` field:

```text
Mods/
  MyMod.dll
  MyMod.modinfo.json
  MyMod.png
```

```json
{
  "name": "My Mod",
  "image": "MyMod.png"
}
```

The path in `image` is relative to the DLL folder. An absolute path also works. PNG and JPG are supported. The image is shown on the details page (150×150 area, aspect ratio preserved). A square image of 512×512 or larger is recommended.

If `image` is not set, the manager looks for these files next to the DLL: `icon.png`, `image.png`, `thumbnail.png`, `logo.png`, `cover.png`.

### How to attach links

**GitHub.** Set the repository in the `github` field:

```json
{
  "github": "owner/repo"
}
```

Full links also work:

```text
https://github.com/owner/repo
https://github.com/owner/repo/tree/main
https://github.com/owner/repo/releases/tag/1.2.0
```

The manager shows a "Mod page" link and an update check button. For automatic updates, publish a GitHub release:

- the release tag or name must look like a version (`1.2.0`, `v1.2.0`);
- attach a ZIP or DLL to the release. The manager selects the file by ID, mod name or DLL name match; the ZIP must contain a DLL;
- if GitHub provides SHA-256 (`digest`), the manager verifies the file hash;
- `version` in `modinfo.json` must match the release version, or the manager will offer an update.

**Steam.** Set the Workshop item ID:

```json
{
  "steam": "1234567890"
}
```

You can also paste a full link like `https://steamcommunity.com/sharedfiles/filedetails/?id=1234567890`. The manager shows a link to the Steam page. Automatic update downloads from Steam are not available.

The "Mod page" button opens GitHub and Steam links only. Other links, including Boosty, are not supported in `modinfo`.

### Dependencies

```json
{
  "dependencies": ["CoreLib", "MyTextures"]
}
```

Dependencies can be a comma-separated string or an array. The manager matches them by ID, DLL name, mod name, assembly name and `MelonInfo`. If a required mod is disabled or missing, the details page shows a warning. When you disable a mod, the manager warns if other mods depend on it.

### Full mod structure example

```text
Mods/
  MyMod/
    MyMod.dll
    MyMod.modinfo.json
    MyMod.png
```

Or without a subfolder:

```text
Mods/
  MyMod.dll
  MyMod.modinfo.json
  MyMod.png
```

## Compatibility

- GHPC `0.1.0-alpha+20261222` (PC, Steam), Unity `2022.3.62f2`.
- MelonLoader `0.7.5 Open-Beta` (`net35`, x64).
- Windows 10/11.
- Tested with the `GHPC_Russian` localization mod version `1.0.0`. The localization mod is not part of this mod and is not modified.

## License

The manager code and files are created by **ZVerOboy125** and released under the **MIT** license. See `LICENSES.txt` for the full text and third-party notices.
