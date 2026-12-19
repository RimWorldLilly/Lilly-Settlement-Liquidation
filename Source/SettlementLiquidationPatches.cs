using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Lilly.SettlementLiquidation
{
    internal static class SettlementLiquidationCapture
    {
        private static readonly HashSet<Map> GravshipAbandonMapsToSkip = new HashSet<Map>();

        public static void CaptureBeforeGravshipAbandon(Map map)
        {
            if (map == null)
                return;

            // GravshipUtility calls MapParent.Abandon internally. Suppress that nested hook
            // even when gravship liquidation itself has been disabled in the settings.
            GravshipAbandonMapsToSkip.Add(map);

            if (SettlementLiquidationMod.Settings.EnableGravshipDeparture)
                Capture(map);
        }

        public static void CaptureBeforeMapParentAbandon(MapParent mapParent)
        {
            if (mapParent == null || mapParent.Map == null)
                return;

            Map map = mapParent.Map;
            if (GravshipAbandonMapsToSkip.Remove(map))
                return;

            if (SettlementLiquidationMod.Settings.EnableSettlementAbandonment)
                Capture(map);
        }

        public static void ClearGravshipGuard(Map map)
        {
            if (map != null)
                GravshipAbandonMapsToSkip.Remove(map);
        }

        private static bool Capture(Map map)
        {
            if (map == null || !map.IsPlayerHome)
                return false;

            SettlementLiquidationGameComponent component = Current.Game?.GetComponent<SettlementLiquidationGameComponent>();
            if (component == null)
            {
                Log.Warning("[Lilly Settlement Liquidation] Could not find the game component; map value was not captured.");
                return false;
            }

            float payoutValue = SettlementValueCalculator.Calculate(map);
            if (payoutValue <= 0f)
                return false;

            component.AddPendingMarketValue(payoutValue);
            return true;
        }
    }

    [HarmonyPatch(typeof(MapParent), nameof(MapParent.Abandon))]
    internal static class Patch_MapParent_Abandon
    {
        private static void Prefix(MapParent __instance)
        {
            SettlementLiquidationCapture.CaptureBeforeMapParentAbandon(__instance);
        }
    }

    [HarmonyPatch(typeof(GravshipUtility), nameof(GravshipUtility.AbandonMap))]
    internal static class Patch_GravshipUtility_AbandonMap
    {
        private static void Prefix(Map map)
        {
            SettlementLiquidationCapture.CaptureBeforeGravshipAbandon(map);
        }

        private static void Postfix(Map map)
        {
            SettlementLiquidationCapture.ClearGravshipGuard(map);
        }
    }

    [HarmonyPatch(typeof(MapParent), nameof(MapParent.PostMapGenerate))]
    internal static class Patch_MapParent_PostMapGenerate
    {
        private static void Postfix(MapParent __instance)
        {
            if (__instance?.Map == null || !__instance.Map.IsPlayerHome || Current.Game == null)
                return;

            Current.Game.GetComponent<SettlementLiquidationGameComponent>()?.TryDeliverTo(__instance.Map);
        }
    }
}
