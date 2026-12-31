using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.SettlementLiquidation
{
    internal static class DropPodPayoutUtility
    {
        public static bool TryDropCurrency(Map map, float pendingMarketValue, out float paidMarketValue)
        {
            paidMarketValue = 0f;
            if (map == null || pendingMarketValue <= 0f)
                return false;

            string defName = SettlementLiquidationMod.Settings.CurrencyDefName;
            if (string.IsNullOrWhiteSpace(defName))
            {
                Log.Warning("[Lilly Settlement Liquidation] Currency ThingDef name is empty.");
                return false;
            }

            ThingDef currencyDef = DefDatabase<ThingDef>.GetNamedSilentFail(defName.Trim());
            if (currencyDef == null || currencyDef.category != ThingCategory.Item)
            {
                Log.Warning("[Lilly Settlement Liquidation] Currency ThingDef is missing or is not an item: " + defName);
                return false;
            }

            float unitMarketValue = currencyDef.GetStatValueAbstract(StatDefOf.MarketValue, null);
            if (unitMarketValue <= 0f || currencyDef.stackLimit <= 0)
            {
                Log.Warning("[Lilly Settlement Liquidation] Currency has no positive market value or stack limit: " + defName);
                return false;
            }

            int totalCount = (int)System.Math.Min(
                System.Math.Floor(pendingMarketValue / unitMarketValue),
                SettlementLiquidationMod.Settings.MaxCurrencyItemsPerDelivery);

            if (totalCount <= 0)
                return false;

            List<Thing> stacks = new List<Thing>();
            int remaining = totalCount;
            while (remaining > 0)
            {
                int count = System.Math.Min(remaining, currencyDef.stackLimit);
                Thing stack = ThingMaker.MakeThing(currencyDef);
                stack.stackCount = count;
                stacks.Add(stack);
                remaining -= count;
            }

            List<List<Thing>> groups = new List<List<Thing>> { stacks };
            IntVec3 dropCenter = new IntVec3(map.Size.x / 2, 0, map.Size.z / 2);

            DropPodUtility.DropThingGroupsNear(
                dropCenter,
                map,
                groups,
                SettlementLiquidationMod.Settings.CurrencyDropRadius,
                false,
                false,
                true,
                false,
                true,
                false,
                null);

            paidMarketValue = totalCount * unitMarketValue;
            return true;
        }
    }
}
