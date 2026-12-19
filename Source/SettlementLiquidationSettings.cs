using UnityEngine;
using Verse;

namespace Lilly.SettlementLiquidation
{
    public sealed class SettlementLiquidationSettings : ModSettings
    {
        private const float MinimumScrollContentHeight = 900f;

        public bool EnableSettlementAbandonment = true;
        public bool EnableGravshipDeparture = true;

        public bool IncludePlayerBuildings = true;
        public bool IncludePlayerItems = true;
        public bool IncludePlayerPawns = true;
        public bool IncludeTerrain = true;
        public bool IncludeHostileFactionAssets = false;
        public bool IncludeNeutralFactionAssets = false;
        public bool IncludeWildlife = false;
        public bool IncludeTemporaryPawns = false;
        public bool IncludeTemporaryMaps = false;
        public bool IncludeFoggedAssets = true;
        public bool IncludeNaturalRocks = false;
        public bool IncludeTrees = false;

        public bool UseTraderBuyRate = true;
        public float CustomPayoutPercent = 100f;
        public string CurrencyDefName = "Silver";

        private Vector2 scrollPosition;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref EnableSettlementAbandonment, "enableSettlementAbandonment", true);
            Scribe_Values.Look(ref EnableGravshipDeparture, "enableGravshipDeparture", true);

            Scribe_Values.Look(ref IncludePlayerBuildings, "includePlayerBuildings", true);
            Scribe_Values.Look(ref IncludePlayerItems, "includePlayerItems", true);
            Scribe_Values.Look(ref IncludePlayerPawns, "includePlayerPawns", true);
            Scribe_Values.Look(ref IncludeTerrain, "includeTerrain", true);
            Scribe_Values.Look(ref IncludeHostileFactionAssets, "includeHostileFactionAssets", false);
            Scribe_Values.Look(ref IncludeNeutralFactionAssets, "includeNeutralFactionAssets", false);
            Scribe_Values.Look(ref IncludeWildlife, "includeWildlife", false);
            Scribe_Values.Look(ref IncludeTemporaryPawns, "includeTemporaryPawns", false);
            Scribe_Values.Look(ref IncludeTemporaryMaps, "includeTemporaryMaps", false);
            Scribe_Values.Look(ref IncludeFoggedAssets, "includeFoggedAssets", true);
            Scribe_Values.Look(ref IncludeNaturalRocks, "includeNaturalRocks", false);
            Scribe_Values.Look(ref IncludeTrees, "includeTrees", false);
            Scribe_Values.Look(ref UseTraderBuyRate, "useTraderBuyRate", true);
            Scribe_Values.Look(ref CustomPayoutPercent, "customPayoutPercent", 100f);
            Scribe_Values.Look(ref CurrencyDefName, "currencyDefName", "Silver");
        }

        public void DoWindowContents(Rect inRect)
        {
            float contentWidth = Mathf.Max(0f, inRect.width - 16f);
            float contentHeight = Mathf.Max(inRect.height, MinimumScrollContentHeight);
            Rect viewRect = new Rect(0f, 0f, contentWidth, contentHeight);

            Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);

            Listing_Standard listing = new Listing_Standard();
            listing.Begin(viewRect);

            listing.Label("LillySettlementLiquidation.SectionTriggers".Translate());
            listing.CheckboxLabeled("LillySettlementLiquidation.EnableSettlementAbandonment".Translate(), ref EnableSettlementAbandonment);
            listing.CheckboxLabeled("LillySettlementLiquidation.EnableGravshipDeparture".Translate(), ref EnableGravshipDeparture);
            listing.GapLine();

            listing.Label("LillySettlementLiquidation.SectionAssets".Translate());
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludePlayerBuildings".Translate(), ref IncludePlayerBuildings);
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludePlayerItems".Translate(), ref IncludePlayerItems);
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludePlayerPawns".Translate(), ref IncludePlayerPawns);
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludeTerrain".Translate(), ref IncludeTerrain);
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludeFoggedAssets".Translate(), ref IncludeFoggedAssets);
            listing.GapLine();

            listing.Label("LillySettlementLiquidation.SectionAdditionalAssets".Translate());
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludeHostileFactionAssets".Translate(), ref IncludeHostileFactionAssets);
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludeNeutralFactionAssets".Translate(), ref IncludeNeutralFactionAssets);
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludeWildlife".Translate(), ref IncludeWildlife);
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludeTemporaryPawns".Translate(), ref IncludeTemporaryPawns);
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludeTemporaryMaps".Translate(), ref IncludeTemporaryMaps);
            listing.GapLine();

            listing.Label("LillySettlementLiquidation.SectionNaturalResources".Translate());
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludeNaturalRocks".Translate(), ref IncludeNaturalRocks);
            listing.CheckboxLabeled("LillySettlementLiquidation.IncludeTrees".Translate(), ref IncludeTrees);
            listing.GapLine();

            listing.Label("LillySettlementLiquidation.SectionPayout".Translate());
            listing.CheckboxLabeled("LillySettlementLiquidation.UseTraderBuyRate".Translate(), ref UseTraderBuyRate);
            if (!UseTraderBuyRate)
            {
                Rect rateRect = listing.GetRect(28f);
                CustomPayoutPercent = Widgets.HorizontalSlider(
                    rateRect,
                    Mathf.Clamp(CustomPayoutPercent, 0f, 300f),
                    0f,
                    300f,
                    false,
                    "LillySettlementLiquidation.CustomPayoutPercent".Translate(CustomPayoutPercent.ToString("F0")));
            }
            else
            {
                listing.Label("LillySettlementLiquidation.TraderRateInfo".Translate());
            }

            ThingDef selectedCurrency = string.IsNullOrWhiteSpace(CurrencyDefName)
                ? null
                : DefDatabase<ThingDef>.GetNamedSilentFail(CurrencyDefName);

            listing.Label("LillySettlementLiquidation.CurrencyDefName".Translate());
            Rect currencyRect = listing.GetRect(38f);
            Rect iconRect = new Rect(currencyRect.x, currencyRect.y + 2f, 34f, 34f);
            Rect nameRect = new Rect(currencyRect.x + 42f, currencyRect.y, currencyRect.width * 0.58f, currencyRect.height);
            Rect buttonRect = new Rect(currencyRect.xMax - 126f, currencyRect.y + 2f, 126f, 32f);

            if (selectedCurrency != null)
            {
                Widgets.DefIcon(iconRect, selectedCurrency);
                Widgets.Label(nameRect, selectedCurrency.LabelCap.ToString());
            }
            else
            {
                Widgets.Label(nameRect, "LillySettlementLiquidation.CurrencyMissing".Translate(CurrencyDefName ?? "Silver"));
            }

            if (Widgets.ButtonText(buttonRect, "LillySettlementLiquidation.ChooseCurrency".Translate()))
            {
                Find.WindowStack.Add(new Dialog_SelectLiquidationCurrency(CurrencyDefName, selected =>
                {
                    CurrencyDefName = selected.defName;
                    Write();
                }));
            }

            listing.Label("LillySettlementLiquidation.CurrencyInfo".Translate());

            listing.End();
            Widgets.EndScrollView();
        }
    }
}
