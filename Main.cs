using System;
using System.Linq;
using System.Reflection;
using Il2CppScheduleOne.Product;
using Il2CppScheduleOne.UI.Phone.ProductManagerApp;
using MelonLoader;
using UnityEngine;

[assembly: MelonAuthorColor(1, 255, 0, 255)]
[assembly: MelonColor(255, 255, 130, 30)]
[assembly: AssemblyMetadata("NexusModID", "1405")]
[assembly: MelonInfo(typeof(ExpandRecipe.Main), "ExpandRecipe-Improved", "1.2.1", "robbmanes, Patched by: MethodNotAllowed, Updated by: Owryn")]
[assembly: MelonGame("TVGS", "Schedule I")]
[assembly: MelonOptionalDependencies("ModManager&PhoneApp")]

namespace ExpandRecipe
{
    public class Main : MelonMod
    {
        public const string TestedGameVersion = "0.4.6f13";

        private const string ModManagerName = "Mod Manager & Phone App";

        private static ProductManager cachedProductManager;

        private bool modManagerFound;

        public static MelonLogger.Instance Log { get; private set; }

        public static ProductManagerApp App { get; set; }

        public static bool RefreshPending { get; set; }

        public static MelonPreferences_Entry<bool> ShowCostAndProfit { get; private set; }

        public static MelonPreferences_Entry<float> MaxIconSize { get; private set; }

        public static MelonPreferences_Entry<float> MinIconSize { get; private set; }

        public static MelonPreferences_Entry<float> IconSpacing { get; private set; }

        public static MelonPreferences_Entry<float> SeparatorRatio { get; private set; }

        public static MelonPreferences_Entry<bool> LogExpansions { get; private set; }

        public static MelonPreferences_Entry<int> MaxDepth { get; private set; }

        public static MelonPreferences_Entry<int> MaxRecipes { get; private set; }

        public static ProductManager ProductManager
        {
            get
            {
                if (cachedProductManager == null)
                {
                    var found = UnityEngine.Object.FindObjectsOfType<ProductManager>();

                    if (found != null && found.Length > 0)
                    {
                        cachedProductManager = found[0];
                    }
                }

                return cachedProductManager;
            }
        }

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;

            CreatePreferences();
            TrySubscribeToModManager();

            Log.Msg($"Tested against Schedule I {TestedGameVersion}");
        }

        public override void OnDeinitializeMelon()
        {
            if (modManagerFound)
            {
                UnsubscribeFromModManager();
            }
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            if (sceneName != "Main")
            {
                return;
            }

            cachedProductManager = null;
            App = null;

            if (ProductManager == null)
            {
                Log.Warning("ProductManager is not present in the Main scene yet; it will be resolved on demand.");
            }
        }

        private void CreatePreferences()
        {
            MelonPreferences_Category display = MelonPreferences.CreateCategory("ExpandRecipe-Improved_01_Display", "Display");
            ShowCostAndProfit = display.CreateEntry("ShowCostAndProfit", true, "Show cost and profit",
                "Adds cost, profit and the ingredient breakdown to the final product tooltip.");

            MelonPreferences_Category layout = MelonPreferences.CreateCategory("ExpandRecipe-Improved_02_Layout", "Layout");
            MaxIconSize = layout.CreateEntry("MaxIconSize", 46f, "Maximum icon size",
                "Icons never grow past this, in pixels.");
            MinIconSize = layout.CreateEntry("MinIconSize", 10f, "Minimum icon size",
                "Icons never shrink below this, so a long recipe overflows instead of going blank.");
            IconSpacing = layout.CreateEntry("IconSpacing", 3f, "Spacing between icons",
                "Gap left between each icon, in pixels.");
            SeparatorRatio = layout.CreateEntry("SeparatorRatio", 0.55f, "Separator width",
                "Width of the + and arrow as a fraction of an icon.");

            MelonPreferences_Category advanced = MelonPreferences.CreateCategory("ExpandRecipe-Improved_03_Advanced", "Advanced");
            MaxRecipes = advanced.CreateEntry("MaxRecipes", 32, "Maximum recipes shown",
                "Caps how many expanded recipes are built for one product.");
            MaxDepth = advanced.CreateEntry("MaxDepth", 12, "Maximum recursion depth",
                "How many recipe levels to follow.");
            LogExpansions = advanced.CreateEntry("LogExpansions", false, "Write expansions to the log",
                "Prints every expanded recipe to the MelonLoader log. Only useful when reporting a problem.");
        }

        private void TrySubscribeToModManager()
        {
            try
            {
                modManagerFound = MelonBase.RegisteredMelons.Any(melon => melon?.Info?.Name == ModManagerName);
            }
            catch (Exception exception)
            {
                Log.Warning($"Could not check for the mod manager: {exception.Message}");
                modManagerFound = false;
            }

            if (!modManagerFound)
            {
                Log.Msg("Mod manager not found, settings come from MelonPreferences.cfg only");
                return;
            }

            SubscribeToModManager();
        }

        private void SubscribeToModManager()
        {
            try
            {
                ModManagerPhoneApp.ModSettingsEvents.OnPhonePreferencesSaved += OnSettingsSaved;
                ModManagerPhoneApp.ModSettingsEvents.OnMenuPreferencesSaved += OnSettingsSaved;
                Log.Msg("Settings are configurable through the mod manager");
            }
            catch (Exception exception)
            {
                Log.Error($"Failed to subscribe to the mod manager: {exception}");
                modManagerFound = false;
            }
        }

        private void UnsubscribeFromModManager()
        {
            try
            {
                ModManagerPhoneApp.ModSettingsEvents.OnPhonePreferencesSaved -= OnSettingsSaved;
                ModManagerPhoneApp.ModSettingsEvents.OnMenuPreferencesSaved -= OnSettingsSaved;
            }
            catch (Exception exception)
            {
                Log.Warning($"Ignoring error while unsubscribing: {exception.Message}");
            }
        }

        private static void OnSettingsSaved()
        {
            RefreshPending = !TryRefreshOpenPanel();
        }

        public static bool TryRefreshOpenPanel()
        {
            if (App == null)
            {
                return false;
            }

            try
            {
                ProductEntry selected = App.selectedEntry;
                ProductAppDetailPanel panel = App.DetailPanel;

                if (selected == null || panel == null || !panel.gameObject.activeInHierarchy)
                {
                    return false;
                }

                RefreshPending = false;
                App.SelectProduct(selected);
                return true;
            }
            catch (Exception exception)
            {
                Log.Warning($"Could not redraw the open panel: {exception.Message}");
                return false;
            }
        }
    }
}
