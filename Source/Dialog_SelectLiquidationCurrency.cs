using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.SettlementLiquidation
{
    public sealed class Dialog_SelectLiquidationCurrency : Window
    {
        private const float RowHeight = 48f;

        private readonly Action<ThingDef> onSelected;
        private readonly List<ThingDef> availableDefs;
        private readonly string currentlySelectedDefName;

        private Vector2 scrollPosition;
        private string searchText = string.Empty;

        public override Vector2 InitialSize => new Vector2(620f, 660f);

        public Dialog_SelectLiquidationCurrency(string selectedDefName, Action<ThingDef> onSelected)
        {
            currentlySelectedDefName = selectedDefName ?? string.Empty;
            this.onSelected = onSelected;

            availableDefs = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(IsSelectableCurrency)
                .OrderBy(def => def.defName == "Silver" ? 0 : 1)
                .ThenBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.defName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            doCloseX = true;
            doCloseButton = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width, 34f), "LillySettlementLiquidation.CurrencyPickerTitle".Translate());
            Text.Font = GameFont.Small;

            Widgets.Label(new Rect(0f, 39f, 72f, 28f), "LillySettlementLiquidation.CurrencySearch".Translate());
            Rect searchRect = new Rect(78f, 39f, inRect.width - 78f, 28f);
            string updatedSearch = Widgets.TextField(searchRect, searchText);
            if (updatedSearch != searchText)
            {
                searchText = updatedSearch;
                scrollPosition = Vector2.zero;
            }

            List<ThingDef> filteredDefs = GetFilteredDefs();
            Rect listRect = new Rect(0f, 75f, inRect.width, inRect.height - 108f);
            float contentHeight = Mathf.Max(listRect.height, filteredDefs.Count * RowHeight);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, contentHeight);

            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);
            if (filteredDefs.Count == 0)
            {
                Widgets.Label(new Rect(8f, 8f, viewRect.width - 16f, 28f), "LillySettlementLiquidation.CurrencyNoResults".Translate());
            }
            else
            {
                for (int i = 0; i < filteredDefs.Count; i++)
                    DrawCurrencyRow(filteredDefs[i], i, viewRect.width);
            }
            Widgets.EndScrollView();

            Text.Font = GameFont.Tiny;
            Widgets.Label(
                new Rect(0f, inRect.height - 27f, inRect.width, 22f),
                "LillySettlementLiquidation.CurrencyCount".Translate(filteredDefs.Count, availableDefs.Count));
            Text.Font = GameFont.Small;
        }

        private List<ThingDef> GetFilteredDefs()
        {
            if (string.IsNullOrWhiteSpace(searchText))
                return availableDefs;

            string query = searchText.Trim();
            return availableDefs.Where(def =>
                    def.LabelCap.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    def.defName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (def.modContentPack != null &&
                     def.modContentPack.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                .ToList();
        }

        private void DrawCurrencyRow(ThingDef def, int index, float width)
        {
            Rect rowRect = new Rect(0f, index * RowHeight, width, RowHeight - 1f);

            if (def.defName == currentlySelectedDefName)
                Widgets.DrawHighlightSelected(rowRect);
            else
                Widgets.DrawHighlightIfMouseover(rowRect);

            if (Widgets.ButtonInvisible(rowRect))
            {
                if (onSelected != null)
                    onSelected(def);
                Close();
                return;
            }

            Rect iconRect = new Rect(rowRect.x + 5f, rowRect.y + 6f, 36f, 36f);
            Widgets.DefIcon(iconRect, def);

            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(rowRect.x + 49f, rowRect.y + 4f, rowRect.width - 56f, 21f), def.LabelCap.ToString());

            Text.Font = GameFont.Tiny;
            string sourceMod = def.modContentPack != null ? def.modContentPack.Name : string.Empty;
            string details = def.defName + (sourceMod.NullOrEmpty() ? string.Empty : "  ·  " + sourceMod);
            Widgets.Label(new Rect(rowRect.x + 49f, rowRect.y + 25f, rowRect.width - 56f, 18f), details);
            Text.Font = GameFont.Small;
        }

        private static bool IsSelectableCurrency(ThingDef def)
        {
            return def != null &&
                   def.category == ThingCategory.Item &&
                   def.stackLimit > 0 &&
                   def.GetStatValueAbstract(StatDefOf.MarketValue, null) > 0f;
        }
    }
}
