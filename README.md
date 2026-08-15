# ExpandRecipe-Improved

ExpandRecipe-Improved is a MelonLoader mod for the game **Schedule I**. It is an updated and heavily patched version of the original `Schedule1_ExpandRecipe` mod created by *robbmanes*. 

This mod enhances the in-game Product Manager App on your phone by expanding recipe trees, allowing you to see all base ingredients required for a product at a glance, while also injecting vital cost and profit calculations.

Built and tested against Schedule I **0.4.6f13** (IL2CPP) on MelonLoader 0.7.3.

## ✨ Features

* **Full Recipe Expansion:** Instantly view the entire crafting tree for any product on your phone, bypassing the need to click through multiple sub-menus.
* **Profit & Cost Breakdown:** Hovering over the final product in the expanded recipe now displays a detailed tooltip showing the total base cost of all ingredients and your calculated net profit.
* **Infinite Loop Protection (Cycle Detection):** Fixes a critical bug from the original mod where cyclical recipes (recipes that loop back into themselves) would cause infinite recursion, crashing the game or UI.
* **UI & Aspect Ratio Fixes:** Automatically cleans up the expanded UI to prevent overlapping icons when clicking between products, and forces image aspect ratios to be preserved so icons are no longer stretched.

## 📥 Installation

1. Ensure you have [MelonLoader](https://melonwiki.xyz/#/) installed for your game.
2. Download the latest `.rar` release file from the Releases tab.
3. Locate your game's main installation folder (`Schedule I`).
4. Drop the `.rar` file directly into folder (`Schedule I`).
5. Right-click the `.rar` file and select **"Extract Here"** (this will automatically place the mod files into your `Mods` folder).
6. Launch the game!

## ⚙️ Settings

The first launch writes an `[ExpandRecipe]` section to `UserData\MelonPreferences.cfg`:

* `LogExpansions` (default `true`): write every expanded recipe to the MelonLoader log.
* `MaxDepth` (default `12`): how many recipe levels to follow before an ingredient is treated as a leaf.
* `MaxRecipes` (default `32`): how many expanded recipes to build for a single product. Deep trees can produce far more rows than the panel can usefully show. When the cap is reached it is written to the log rather than dropped silently.

## 🔨 Building

You need the .NET SDK and a copy of the game that has been launched at least once with MelonLoader installed, so that `MelonLoader\Il2CppAssemblies` has been generated.

The project needs to know where the game is. Create a `Directory.Build.props` next to the `.csproj`:

```xml
<Project>
  <PropertyGroup>
    <GameDir>C:\Program Files (x86)\Steam\steamapps\common\Schedule I</GameDir>
  </PropertyGroup>
</Project>
```

That file is gitignored, so nobody's local path ends up in a commit. A `SCHEDULE_I_DIR` environment variable or `-p:GameDir="..."` on the command line work just as well, and take precedence in that order.

```
dotnet build -c Release
```

Add `-p:DeployToGame=true` to drop the built DLL straight into the game's `Mods` folder. Close the game first, otherwise the copy fails on a locked file.

## 📜 Credits

* **Original Mod Creator:** robbmanes
* **Improved & Patched By:** MethodNotAllowed (Unknown0229)
* **Updated for 0.4.6f13 By:** [Owryn](https://github.com/Owryn)
