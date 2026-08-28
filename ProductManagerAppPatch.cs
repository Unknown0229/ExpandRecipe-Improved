using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using MelonLoader;
using Il2CppScheduleOne.Product;
using Il2CppScheduleOne.UI.Phone.ProductManagerApp;

namespace ExpandRecipe
{
    [HarmonyPatch(typeof(ProductManagerApp), nameof(ProductManagerApp.SelectProduct))]
    public static class ProductManagerAppPatch
    {
        public static void Postfix(ProductManagerApp __instance, ProductEntry entry)
        {
            try
            {
                if (__instance == null)
                {
                    return;
                }

                Main.App = __instance;
                Main.RefreshPending = false;

                ProductAppDetailPanel panel = __instance.DetailPanel;

                if (panel == null)
                {
                    return;
                }

                RecipePanel.Clear(panel);

                if (entry == null || entry.Definition == null)
                {
                    return;
                }

                List<ExpandedRecipe> expanded = RecipeExpander.Expand(entry.Definition);

                if (expanded.Count == 0)
                {
                    return;
                }

                RecipePanel.Build(panel, entry.Definition, expanded);
            }
            catch (Exception exception)
            {
                Main.Log.Error($"Failed to expand recipes for the selected product: {exception}");
            }
        }
    }

    [HarmonyPatch(typeof(ProductManagerApp), nameof(ProductManagerApp.SetOpen))]
    public static class ProductManagerAppOpenPatch
    {
        private const int FramesToWait = 30;

        public static void Postfix(ProductManagerApp __instance, bool open)
        {
            if (!open || __instance == null || !Main.RefreshPending)
            {
                return;
            }

            Main.App = __instance;
            MelonCoroutines.Start(RefreshWhenVisible());
        }

        private static IEnumerator RefreshWhenVisible()
        {
            for (int frame = 0; frame < FramesToWait; frame++)
            {
                yield return null;

                if (!Main.RefreshPending || Main.TryRefreshOpenPanel())
                {
                    yield break;
                }
            }

            Main.RefreshPending = false;
        }
    }
}
