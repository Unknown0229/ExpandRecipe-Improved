using System.Collections.Generic;
using System.Text;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Product;
using Il2CppScheduleOne.UI.Phone.ProductManagerApp;
using Il2CppScheduleOne.UI.Tooltips;
using UnityEngine;
using UnityEngine.UI;

namespace ExpandRecipe
{
    public static class RecipePanel
    {
        private const string RowName = "ExpandRecipe_Row";
        private const string SlotName = "ExpandRecipe_Slot";
        private const string HeadingName = "ExpandRecipe_Heading";
        private const string HeadingText = "Expanded Recipe(s)";
        private static float MaxIconSize => Main.MaxIconSize.Value;
        private static float MinIconSize => Main.MinIconSize.Value;
        private static float SeparatorRatio => Main.SeparatorRatio.Value;
        private static float Spacing => Main.IconSpacing.Value;

        public static void Clear(ProductAppDetailPanel panel)
        {
            Transform container = GetRowContainer(panel);

            if (container == null)
            {
                return;
            }

            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Transform child = container.GetChild(i);

                if (child.name == RowName || child.name == HeadingName)
                {
                    Object.Destroy(child.gameObject);
                }
            }
        }

        public static void Build(ProductAppDetailPanel panel, ProductDefinition definition, List<ExpandedRecipe> recipes)
        {
            ProductRecipe template = GetTemplate(panel);
            Transform container = GetRowContainer(panel);

            if (template == null || container == null)
            {
                Main.Log.Warning("Detail panel has no recipe rows to clone from.");
                return;
            }

            GameObject firstRow = null;

            foreach (ExpandedRecipe recipe in recipes)
            {
                if (recipe.Levels == 0 || recipe.Steps.Count == 0 || recipe.Output == null || recipe.Output.Item == null)
                {
                    continue;
                }

                GameObject row = CreateRow(template, container, definition, recipe);

                if (row != null && firstRow == null)
                {
                    firstRow = row;
                }
            }

            if (firstRow != null)
            {
                CreateHeading(panel, container, firstRow.transform.GetSiblingIndex());
            }
        }

        private static void CreateHeading(ProductAppDetailPanel panel, Transform container, int siblingIndex)
        {
            if (panel.RecipesLabel == null)
            {
                return;
            }

            GameObject heading = Object.Instantiate(panel.RecipesLabel.gameObject, container);
            Text label = heading.GetComponent<Text>();

            if (label == null)
            {
                Object.Destroy(heading);
                return;
            }

            heading.name = HeadingName;
            heading.SetActive(true);
            label.text = HeadingText;
            heading.transform.SetSiblingIndex(siblingIndex);
        }

        private static ProductRecipe GetTemplate(ProductAppDetailPanel panel)
        {
            if (panel == null || panel.RecipeEntries == null)
            {
                return null;
            }

            for (int i = 0; i < panel.RecipeEntries.Length; i++)
            {
                ProductRecipe entry = panel.RecipeEntries[i];

                if (entry != null && entry.gameObject != null)
                {
                    return entry;
                }
            }

            return null;
        }

        private static Transform GetRowContainer(ProductAppDetailPanel panel)
        {
            ProductRecipe template = GetTemplate(panel);
            return template == null ? null : template.transform.parent;
        }

        private static GameObject CreateRow(ProductRecipe template, Transform container, ProductDefinition definition, ExpandedRecipe recipe)
        {
            GameObject row = Object.Instantiate(template.gameObject, container);
            row.name = RowName;
            row.SetActive(true);

            ProductRecipe view = row.GetComponent<ProductRecipe>();

            if (view == null)
            {
                Object.Destroy(row);
                return null;
            }

            bool hasBaseProduct = recipe.BaseProduct != null;
            int firstMixer = hasBaseProduct ? 0 : 1;
            ItemDefinition sourceItem = hasBaseProduct ? recipe.BaseProduct : recipe.Steps[0].Item;

            if (sourceItem == null)
            {
                Object.Destroy(row);
                return null;
            }

            float sourceQuantity = hasBaseProduct ? recipe.BaseQuantity : recipe.Steps[0].Quantity;

            view.SetProduct(sourceItem.Icon, Describe(sourceItem, sourceQuantity));

            int mixerCount = recipe.Steps.Count - firstMixer;

            if (mixerCount <= 0)
            {
                Object.Destroy(row);
                return null;
            }

            view.SetMixer(recipe.Steps[firstMixer].Item.Icon, Describe(recipe.Steps[firstMixer]));

            List<GameObject> extraSlots = AddMixerSlots(view, mixerCount - 1);

            for (int i = 0; i < extraSlots.Count; i++)
            {
                ApplySlot(extraSlots[i], recipe.Steps[firstMixer + 1 + i]);
            }

            float cost = RecipeExpander.GetCost(recipe);
            float profit = RecipeExpander.GetProfit(definition, recipe, cost);

            view.SetOutput(recipe.Output.Item.Icon, DescribeOutput(recipe, cost, profit));

            PreserveAspectOfRow(view);
            Fit(view, extraSlots);

            if (Main.LogExpansions.Value)
            {
                Main.Log.Msg($"{definition.Name}: {Summarize(recipe)} (cost ${cost:F2}, profit ${profit:F2})");
            }

            return row;
        }

        private static List<GameObject> AddMixerSlots(ProductRecipe view, int count)
        {
            List<GameObject> slots = new List<GameObject>();

            if (count <= 0 || view._mixerIcon == null)
            {
                return slots;
            }

            GameObject mixer = view._mixerIcon.gameObject;
            Transform parent = mixer.transform.parent;

            if (parent == null)
            {
                return slots;
            }

            int index = mixer.transform.GetSiblingIndex();
            GameObject separator = FindSeparator(view, parent, index);

            for (int i = 0; i < count; i++)
            {
                if (separator != null)
                {
                    GameObject separatorClone = Object.Instantiate(separator, parent);
                    separatorClone.name = SlotName;
                    separatorClone.transform.SetSiblingIndex(++index);
                    separatorClone.SetActive(true);
                    PreserveAspect(separatorClone);
                }

                GameObject slot = Object.Instantiate(mixer, parent);
                slot.name = SlotName;
                slot.transform.SetSiblingIndex(++index);
                slot.SetActive(true);
                PreserveAspect(slot);
                slots.Add(slot);
            }

            return slots;
        }

        private static GameObject FindSeparator(ProductRecipe view, Transform parent, int mixerIndex)
        {
            if (mixerIndex <= 0)
            {
                return null;
            }

            Transform candidate = parent.GetChild(mixerIndex - 1);

            if (IsSame(candidate, view._productIcon) || IsSame(candidate, view._outputIcon))
            {
                return null;
            }

            return candidate.gameObject;
        }

        private static void ApplySlot(GameObject slot, RecipeStep step)
        {
            Image image = slot.GetComponent<Image>();

            if (image != null && step.Item != null)
            {
                image.sprite = step.Item.Icon;
                image.preserveAspect = true;
            }

            Tooltip tooltip = slot.GetComponent<Tooltip>();

            if (tooltip != null)
            {
                tooltip.text = Describe(step);
            }
        }

        private static void Fit(ProductRecipe view, List<GameObject> extraSlots)
        {
            if (view._mixerIcon == null)
            {
                return;
            }

            Transform parent = view._mixerIcon.transform.parent;

            if (parent == null)
            {
                return;
            }

            float width = ResolveWidth(parent);

            if (width <= 0f)
            {
                return;
            }

            HashSet<int> icons = new HashSet<int>();
            AddInstance(icons, view._productIcon);
            AddInstance(icons, view._mixerIcon);
            AddInstance(icons, view._outputIcon);

            foreach (GameObject slot in extraSlots)
            {
                icons.Add(slot.transform.GetInstanceID());
            }

            HorizontalLayoutGroup layout = parent.GetComponent<HorizontalLayoutGroup>();

            if (layout == null)
            {
                layout = parent.gameObject.AddComponent<HorizontalLayoutGroup>();
            }

            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = Spacing;

            int iconCount = 0;
            int separatorCount = 0;

            for (int i = 0; i < parent.childCount; i++)
            {
                if (icons.Contains(parent.GetChild(i).GetInstanceID()))
                {
                    iconCount++;
                }
                else
                {
                    separatorCount++;
                }
            }

            int total = iconCount + separatorCount;

            if (total == 0)
            {
                return;
            }

            float usable = width - Spacing * (total - 1) - layout.padding.horizontal;
            float weight = iconCount + separatorCount * SeparatorRatio;

            if (usable <= 0f || weight <= 0f)
            {
                return;
            }

            float iconSize = Mathf.Clamp(usable / weight, MinIconSize, MaxIconSize);
            float separatorSize = Mathf.Max(iconSize * SeparatorRatio, MinIconSize * SeparatorRatio);

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                bool isIcon = icons.Contains(child.GetInstanceID());

                LayoutElement element = child.GetComponent<LayoutElement>();

                if (element == null)
                {
                    element = child.gameObject.AddComponent<LayoutElement>();
                }

                element.preferredWidth = isIcon ? iconSize : separatorSize;
                element.minWidth = isIcon ? MinIconSize : MinIconSize * SeparatorRatio;
                element.flexibleWidth = 0f;
            }
        }

        private static float ResolveWidth(Transform start)
        {
            for (Transform current = start; current != null; current = current.parent)
            {
                RectTransform rect = current.TryCast<RectTransform>();

                if (rect != null && rect.rect.width > 0f)
                {
                    return rect.rect.width;
                }
            }

            return 0f;
        }

        private static void PreserveAspectOfRow(ProductRecipe view)
        {
            if (view._mixerIcon == null)
            {
                return;
            }

            Transform parent = view._mixerIcon.transform.parent;

            if (parent == null)
            {
                return;
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                PreserveAspect(parent.GetChild(i).gameObject);
            }
        }

        private static void PreserveAspect(GameObject target)
        {
            Image image = target.GetComponent<Image>();

            if (image != null)
            {
                image.preserveAspect = true;
            }
        }

        private static void AddInstance(HashSet<int> ids, Image image)
        {
            if (image != null)
            {
                ids.Add(image.transform.GetInstanceID());
            }
        }

        private static bool IsSame(Transform candidate, Image image)
        {
            return image != null && candidate.GetInstanceID() == image.transform.GetInstanceID();
        }

        private static string Describe(RecipeStep step)
        {
            return Describe(step.Item, step.Quantity);
        }

        private static string Describe(ItemDefinition item, float quantity)
        {
            return $"{item.Name} (x{quantity.ToString("0.##")})";
        }

        private static string DescribeOutput(ExpandedRecipe recipe, float cost, float profit)
        {
            StringBuilder text = new StringBuilder();
            text.Append(recipe.Output.Item.Name);

            if (!Main.ShowCostAndProfit.Value)
            {
                return text.ToString();
            }

            text.Append("\nCost: $").Append(cost.ToString("F2"));
            text.Append("\nProfit: $").Append(profit.ToString("F2"));
            text.Append("\n-- Breakdown --");

            foreach (RecipeStep step in recipe.Steps)
            {
                StorableItemDefinition storable = RecipeExpander.GetStorable(step.Item);

                if (storable == null)
                {
                    continue;
                }

                text.Append('\n').Append(step.Item.Name).Append(": $");
                text.Append((storable.BasePurchasePrice * step.Quantity).ToString("F2"));
                text.Append(" (x").Append(step.Quantity.ToString("0.##"));
                text.Append(" @ $").Append(storable.BasePurchasePrice).Append(')');
            }

            return text.ToString();
        }

        private static string Summarize(ExpandedRecipe recipe)
        {
            StringBuilder text = new StringBuilder();

            if (recipe.BaseProduct != null)
            {
                text.Append(recipe.BaseProduct.Name);
            }

            foreach (RecipeStep step in recipe.Steps)
            {
                if (text.Length > 0)
                {
                    text.Append(" + ");
                }

                text.Append(step.Item.Name).Append(" x").Append(step.Quantity.ToString("0.##"));
            }

            return text.Append(" -> ").Append(recipe.Output.Item.Name).ToString();
        }
    }
}
