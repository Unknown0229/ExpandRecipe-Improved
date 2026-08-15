using System.Reflection;
using Il2CppScheduleOne.Product;
using MelonLoader;
using UnityEngine;

[assembly: MelonAuthorColor(1, 255, 0, 255)]
[assembly: MelonColor(255, 255, 130, 30)]
[assembly: AssemblyMetadata("NexusModID", "1405")]
[assembly: MelonInfo(typeof(ExpandRecipe.Main), "ExpandRecipe-Improved", "1.1.0", "robbmanes, Patched by: MethodNotAllowed, Updated by: Owryn")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace ExpandRecipe
{
    public class Main : MelonMod
    {
        public const string TestedGameVersion = "0.4.6f13";

        private static ProductManager cachedProductManager;

        public static MelonLogger.Instance Log { get; private set; }

        public static MelonPreferences_Entry<bool> LogExpansions { get; private set; }

        public static MelonPreferences_Entry<int> MaxDepth { get; private set; }

        public static MelonPreferences_Entry<int> MaxRecipes { get; private set; }

        public static ProductManager ProductManager
        {
            get
            {
                if (cachedProductManager == null)
                {
                    var found = Object.FindObjectsOfType<ProductManager>();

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

            MelonPreferences_Category category = MelonPreferences.CreateCategory("ExpandRecipe");
            LogExpansions = category.CreateEntry("LogExpansions", true, "Write every expanded recipe to the log");
            MaxDepth = category.CreateEntry("MaxDepth", 12, "Maximum number of recipe levels to follow");
            MaxRecipes = category.CreateEntry("MaxRecipes", 32, "Maximum number of expanded recipes to build per product");

            Log.Msg($"Tested against Schedule I {TestedGameVersion}");
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            if (sceneName != "Main")
            {
                return;
            }

            cachedProductManager = null;

            if (ProductManager == null)
            {
                Log.Warning("ProductManager is not present in the Main scene yet; it will be resolved on demand.");
            }
        }
    }
}
