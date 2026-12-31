using System;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.SettlementLiquidation
{
    public sealed class SettlementLiquidationGameComponent : GameComponent
    {
        private float pendingMarketValue;

        public SettlementLiquidationGameComponent(Game game)
        {
            SettlementLiquidationCapture.ResetCaptureTracking();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pendingMarketValue, "lillySettlementLiquidationPendingMarketValue", 0f);
        }

        public void AddPendingMarketValue(float value)
        {
            if (value <= 0f)
                return;

            pendingMarketValue += value;
            Messages.Message(
                "LillySettlementLiquidation.PendingAdded".Translate(value.ToString("N0"), pendingMarketValue.ToString("N0")),
                MessageTypeDefOf.PositiveEvent,
                false);
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();

            if (Find.TickManager == null || Find.TickManager.TicksGame % Math.Max(1, SettlementLiquidationMod.Settings.DeliveryCheckIntervalTicks) != 0 || pendingMarketValue <= 0.001f)
                return;

            TryDeliverToAnyPlayerMap();
        }

        public void TryDeliverToAnyPlayerMap()
        {
            if (pendingMarketValue <= 0.001f || Find.Maps == null)
                return;

            Map map = Find.Maps.FirstOrDefault(candidate =>
                SettlementLiquidationCapture.IsPlayerOwnedMap(candidate) &&
                candidate.listerThings != null);

            if (map != null)
                TryDeliverTo(map);
        }

        public void TryDeliverTo(Map map)
        {
            if (!SettlementLiquidationCapture.IsPlayerOwnedMap(map) || pendingMarketValue <= 0.001f)
                return;

            float paidMarketValue;
            if (!DropPodPayoutUtility.TryDropCurrency(map, pendingMarketValue, out paidMarketValue))
                return;

            pendingMarketValue = Math.Max(0f, pendingMarketValue - paidMarketValue);
            Messages.Message(
                "LillySettlementLiquidation.PayoutDelivered".Translate(paidMarketValue.ToString("N0"), pendingMarketValue.ToString("N0")),
                MessageTypeDefOf.PositiveEvent,
                false);
        }
    }
}
