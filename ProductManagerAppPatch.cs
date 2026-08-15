using System;
using System.Collections.Generic;
using HarmonyLib;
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
}
