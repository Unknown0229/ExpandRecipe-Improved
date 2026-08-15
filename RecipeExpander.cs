using System.Collections.Generic;
using Il2CppScheduleOne.Core.Items.Framework;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Product;
using Il2CppScheduleOne.StationFramework;

namespace ExpandRecipe
{
    public readonly struct RecipeStep
    {
        public RecipeStep(ItemDefinition item, List<ItemDefinition> alternatives, float quantity)
        {
            Item = item;
            Alternatives = alternatives;
            Quantity = quantity;
        }

        public ItemDefinition Item { get; }

        public List<ItemDefinition> Alternatives { get; }

        public float Quantity { get; }

        public RecipeStep Scaled(float factor)
        {
            return new RecipeStep(Item, Alternatives, Quantity * factor);
        }
    }

    public sealed class ExpandedRecipe
    {
        public ExpandedRecipe(ItemDefinition baseProduct, float baseQuantity, List<RecipeStep> steps, StationRecipe.ItemQuantity output, int levels)
        {
            BaseProduct = baseProduct;
            BaseQuantity = baseQuantity;
            Steps = steps;
            Output = output;
            Levels = levels;
        }

        public ItemDefinition BaseProduct { get; }

        public float BaseQuantity { get; }

        public List<RecipeStep> Steps { get; }

        public StationRecipe.ItemQuantity Output { get; }

        public int Levels { get; }
    }

    public static class RecipeExpander
    {
        private sealed class Budget
        {
            public Budget(int limit)
            {
                Remaining = limit;
            }

            public int Remaining { get; private set; }

            public bool Exhausted { get; private set; }

            public bool Take()
            {
                if (Remaining <= 0)
                {
                    Exhausted = true;
                    return false;
                }

                Remaining--;
                return true;
            }
        }

        public static List<ExpandedRecipe> Expand(ProductDefinition definition)
        {
            List<ExpandedRecipe> results = new List<ExpandedRecipe>();

            if (definition == null || definition.Recipes == null || definition.Recipes.Count == 0)
            {
                return results;
            }

            HashSet<string> visited = new HashSet<string> { definition.ID };
            Budget budget = new Budget(Main.MaxRecipes.Value);

            foreach (StationRecipe recipe in definition.Recipes)
            {
                Expand(recipe, visited, 0, results, budget);
            }

            if (budget.Exhausted)
            {
                Main.Log.Warning($"{definition.Name}: stopped after {Main.MaxRecipes.Value} expanded recipes; raise MaxRecipes in MelonPreferences.cfg to see the rest.");
            }

            return results;
        }

        public static float GetCost(ExpandedRecipe recipe)
        {
            float total = 0f;

            foreach (RecipeStep step in recipe.Steps)
            {
                StorableItemDefinition storable = GetStorable(step.Item);

                if (storable != null)
                {
                    total += storable.BasePurchasePrice * step.Quantity;
                }
            }

            return total;
        }

        public static float GetProfit(ProductDefinition definition, ExpandedRecipe recipe, float cost)
        {
            float produced = recipe.Output != null ? recipe.Output.Quantity : 1;
            return definition.MarketValue * produced - cost;
        }

        public static StorableItemDefinition GetStorable(ItemDefinition item)
        {
            return item == null ? null : item.TryCast<StorableItemDefinition>();
        }

        private static void Expand(StationRecipe recipe, HashSet<string> visited, int level, List<ExpandedRecipe> results, Budget budget)
        {
            if (recipe == null || recipe.Ingredients == null || recipe.Ingredients.Count == 0)
            {
                return;
            }

            if (recipe.Product == null || recipe.Product.Item == null || budget.Remaining <= 0)
            {
                return;
            }

            StationRecipe.IngredientQuantity source = null;
            List<RecipeStep> mixers = new List<RecipeStep>();

            foreach (StationRecipe.IngredientQuantity ingredient in recipe.Ingredients)
            {
                ItemDefinition item = ResolvePrimary(ingredient);

                if (item == null)
                {
                    continue;
                }

                if (source == null && item.Category == EItemCategory.Product)
                {
                    source = ingredient;
                }
                else
                {
                    mixers.Add(new RecipeStep(item, ResolveAlternatives(ingredient), ingredient.Quantity));
                }
            }

            if (source == null)
            {
                if (budget.Take())
                {
                    results.Add(new ExpandedRecipe(null, 0f, mixers, recipe.Product, level));
                }

                return;
            }

            ItemDefinition sourceItem = ResolvePrimary(source);
            ProductDefinition sourceDefinition = FindProduct(sourceItem.ID);

            bool expandable = sourceDefinition != null
                && sourceDefinition.Recipes != null
                && sourceDefinition.Recipes.Count > 0
                && level < Main.MaxDepth.Value
                && !visited.Contains(sourceItem.ID);

            if (!expandable)
            {
                if (budget.Take())
                {
                    results.Add(new ExpandedRecipe(sourceItem, source.Quantity, mixers, recipe.Product, level));
                }

                return;
            }

            HashSet<string> branch = new HashSet<string>(visited) { sourceItem.ID };

            foreach (StationRecipe sourceRecipe in sourceDefinition.Recipes)
            {
                List<ExpandedRecipe> nested = new List<ExpandedRecipe>();
                Expand(sourceRecipe, branch, level + 1, nested, budget);

                float produced = sourceRecipe.Product != null && sourceRecipe.Product.Quantity > 0
                    ? sourceRecipe.Product.Quantity
                    : 1f;

                float factor = source.Quantity / produced;

                foreach (ExpandedRecipe expansion in nested)
                {
                    List<RecipeStep> steps = new List<RecipeStep>(expansion.Steps.Count + mixers.Count);

                    foreach (RecipeStep step in expansion.Steps)
                    {
                        steps.Add(step.Scaled(factor));
                    }

                    steps.AddRange(mixers);

                    results.Add(new ExpandedRecipe(
                        expansion.BaseProduct,
                        expansion.BaseQuantity * factor,
                        steps,
                        recipe.Product,
                        expansion.Levels + 1));
                }
            }
        }

        private static ItemDefinition ResolvePrimary(StationRecipe.IngredientQuantity ingredient)
        {
            if (ingredient == null)
            {
                return null;
            }

            if (ingredient.Item != null)
            {
                return ingredient.Item;
            }

            if (ingredient.Items == null)
            {
                return null;
            }

            for (int i = 0; i < ingredient.Items.Count; i++)
            {
                if (ingredient.Items[i] != null)
                {
                    return ingredient.Items[i];
                }
            }

            return null;
        }

        private static List<ItemDefinition> ResolveAlternatives(StationRecipe.IngredientQuantity ingredient)
        {
            List<ItemDefinition> alternatives = new List<ItemDefinition>();

            if (ingredient == null || ingredient.Items == null || ingredient.Items.Count < 2)
            {
                return alternatives;
            }

            for (int i = 0; i < ingredient.Items.Count; i++)
            {
                if (ingredient.Items[i] != null)
                {
                    alternatives.Add(ingredient.Items[i]);
                }
            }

            return alternatives;
        }

        private static ProductDefinition FindProduct(string id)
        {
            ProductManager manager = Main.ProductManager;

            if (manager == null || manager.AllProducts == null || string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (int i = 0; i < manager.AllProducts.Count; i++)
            {
                ProductDefinition candidate = manager.AllProducts[i];

                if (candidate != null && candidate.ID == id)
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
