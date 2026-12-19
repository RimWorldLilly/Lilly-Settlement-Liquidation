using HarmonyLib;
using Verse;

namespace Lilly.SettlementLiquidation
{
    public sealed class SettlementLiquidationMod : Mod
    {
        public static SettlementLiquidationSettings Settings { get; private set; }

        public SettlementLiquidationMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<SettlementLiquidationSettings>();
            Harmony harmony = new Harmony("RimWorldLilly.SettlementLiquidation");
            harmony.PatchAll(typeof(SettlementLiquidationMod).Assembly);
        }

        public override string SettingsCategory()
        {
            return "LillySettlementLiquidation.SettingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(UnityEngine.Rect inRect)
        {
            Settings.DoWindowContents(inRect);
        }
    }
}
