using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Lilly.SettlementLiquidation
{
    internal static class SettlementValueCalculator
    {
        public static float Calculate(Map sourceMap)
        {
            if (sourceMap == null || sourceMap.listerThings == null)
                return 0f;

            SettlementLiquidationSettings settings = SettlementLiquidationMod.Settings;
            float total = CalculateSingleMap(sourceMap, settings);

            if (settings.IncludeTemporaryMaps && Find.World != null)
            {
                List<PocketMapParent> pocketMaps = Find.World.pocketMaps.ToList();
                foreach (PocketMapParent pocketMapParent in pocketMaps)
                {
                    if (pocketMapParent != null &&
                        pocketMapParent.HasMap &&
                        pocketMapParent.sourceMap == sourceMap &&
                        pocketMapParent.Map != null)
                    {
                        total += CalculateSingleMap(pocketMapParent.Map, settings);
                    }
                }
            }

            return Math.Max(0f, total);
        }

        private static float CalculateSingleMap(Map map, SettlementLiquidationSettings settings)
        {
            if (map == null || map.listerThings == null)
                return 0f;

            float total = 0f;

            if (settings.IncludePlayerBuildings || settings.IncludeHostileFactionAssets || settings.IncludeNeutralFactionAssets)
            {
                List<Thing> buildings = map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial);
                for (int i = 0; i < buildings.Count; i++)
                {
                    Thing building = buildings[i];
                    if (building == null || building.Destroyed || !ShouldIncludeFaction(building.Faction, settings))
                        continue;

                    if (building.Faction == Faction.OfPlayer && !settings.IncludePlayerBuildings)
                        continue;

                    float marketValue = building.GetStatValue(StatDefOf.MarketValueIgnoreHp, true, -1);
                    total += ApplyPayoutRate(building, marketValue, settings);
                }
            }

            if (settings.IncludePlayerItems || settings.IncludeHostileFactionAssets || settings.IncludeNeutralFactionAssets ||
                settings.IncludeWildlife || settings.IncludeTemporaryPawns)
            {
                List<Thing> items = new List<Thing>();
                ThingOwnerUtility.GetAllThingsRecursively<Thing>(
                    map,
                    ThingRequest.ForGroup(ThingRequestGroup.HaulableEver),
                    items,
                    false,
                    new Predicate<IThingHolder>(holder => ShouldIncludeHolder(holder, settings)),
                    true);

                for (int i = 0; i < items.Count; i++)
                {
                    Thing item = items[i];
                    if (item == null || item.Destroyed || !item.SpawnedOrAnyParentSpawned)
                        continue;

                    if (!settings.IncludeFoggedAssets && item.PositionHeld.Fogged(map))
                        continue;

                    if (item.Faction != null && !ShouldIncludeFaction(item.Faction, settings))
                        continue;

                    // Loose/unowned things on the map are treated as player-colony items.
                    if (!settings.IncludePlayerItems &&
                        (item.Faction == Faction.OfPlayer || (item.Faction == null && item.Spawned)))
                        continue;

                    float marketValue = item.MarketValue * item.stackCount;
                    total += ApplyPayoutRate(item, marketValue, settings);
                }
            }

            if (settings.IncludePlayerPawns || settings.IncludeHostileFactionAssets ||
                settings.IncludeNeutralFactionAssets || settings.IncludeWildlife || settings.IncludeTemporaryPawns)
            {
                IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn pawn = pawns[i];
                    if (pawn == null || pawn.Destroyed || !ShouldIncludePawn(pawn, settings))
                        continue;

                    if ((pawn.Faction == Faction.OfPlayer || pawn.HostFaction == Faction.OfPlayer) && !settings.IncludePlayerPawns)
                        continue;

                    total += ApplyPayoutRate(pawn, pawn.MarketValue, settings);
                }
            }

            if (settings.IncludeTerrain)
                total += CalculateTerrainValue(map, settings);

            if (settings.IncludeNaturalRocks)
                total += CalculateNaturalRockValue(map, settings);

            if (settings.IncludeTrees)
                total += CalculateTreeValue(map, settings);

            return total;
        }

        private static bool ShouldIncludeHolder(IThingHolder holder, SettlementLiquidationSettings settings)
        {
            if (holder == null || holder is PassingShip || holder is MapComponent)
                return false;

            Pawn pawn = holder as Pawn;
            if (pawn != null)
                return ShouldIncludePawnItems(pawn, settings);

            Thing thing = holder as Thing;
            if (thing != null)
            {
                if (thing.Faction == Faction.OfPlayer || thing.Faction == null)
                    return settings.IncludePlayerItems;

                return ShouldIncludeFaction(thing.Faction, settings);
            }

            return true;
        }

        private static bool ShouldIncludePawnItems(Pawn pawn, SettlementLiquidationSettings settings)
        {
            if (pawn.Faction == Faction.OfPlayer || pawn.HostFaction == Faction.OfPlayer)
                return settings.IncludePlayerItems;

            if (pawn.IsAnimal && settings.IncludeWildlife)
                return true;

            if (pawn.Faction != null)
                return ShouldIncludeFaction(pawn.Faction, settings);

            return settings.IncludeTemporaryPawns;
        }

        private static bool ShouldIncludePawn(Pawn pawn, SettlementLiquidationSettings settings)
        {
            if (pawn.Faction == Faction.OfPlayer || pawn.HostFaction == Faction.OfPlayer)
                return settings.IncludePlayerPawns;

            if (pawn.IsAnimal && settings.IncludeWildlife)
                return true;

            if (pawn.Faction != null)
                return ShouldIncludeFaction(pawn.Faction, settings);

            return settings.IncludeTemporaryPawns;
        }

        private static bool ShouldIncludeFaction(Faction faction, SettlementLiquidationSettings settings)
        {
            if (faction == null || faction == Faction.OfPlayer)
                return true;

            if (faction.HostileTo(Faction.OfPlayer))
                return settings.IncludeHostileFactionAssets;

            return settings.IncludeNeutralFactionAssets;
        }

        private static float CalculateNaturalRockValue(Map map, SettlementLiquidationSettings settings)
        {
            // Natural rock walls and resource-rock deposits are not in BuildingArtificial.
            // Value the resource that mining would yield, rather than the rock wall itself.
            List<Thing> allThings = map.listerThings.AllThings;
            float total = 0f;

            for (int i = 0; i < allThings.Count; i++)
            {
                Building rock = allThings[i] as Building;
                if (rock == null || rock.Destroyed || rock.def.building == null)
                    continue;

                if (!rock.def.building.isNaturalRock && !rock.def.building.isResourceRock)
                    continue;

                ThingDef minedThingDef = rock.def.building.mineableThing;
                if (minedThingDef == null)
                    continue;

                if (!settings.IncludeFoggedAssets && rock.Position.Fogged(map))
                    continue;

                float expectedYield = rock.def.building.EffectiveMineableYield *
                                      Mathf.Clamp01(rock.def.building.mineableDropChance);
                if (expectedYield <= 0f)
                    continue;

                float resourceValue = minedThingDef.GetStatValueAbstract(StatDefOf.MarketValue, null) * expectedYield;
                total += ApplyPayoutRate(minedThingDef, resourceValue, settings);
            }

            return total;
        }

        private static float CalculateTreeValue(Map map, SettlementLiquidationSettings settings)
        {
            // Trees are non-haulable plants, so their future wood/harvest yield is not part of item wealth.
            // Mirror Plant.YieldNow() without its random rounding to keep valuation deterministic.
            List<Thing> plants = map.listerThings.ThingsInGroup(ThingRequestGroup.Plant);
            float total = 0f;

            for (int i = 0; i < plants.Count; i++)
            {
                Plant plant = plants[i] as Plant;
                if (plant == null || plant.Destroyed || plant.def.plant == null || !plant.def.plant.IsTree)
                    continue;

                if (!settings.IncludeFoggedAssets && plant.Position.Fogged(map))
                    continue;

                ThingDef harvestedThingDef = plant.def.plant.harvestedThingDef;
                if (harvestedThingDef == null || !plant.CanYieldNow())
                    continue;

                float yield = plant.def.plant.harvestYield;
                float growthFactor = Mathf.InverseLerp(plant.def.plant.harvestMinGrowth, 1f, plant.Growth);
                growthFactor = 0.5f + growthFactor * 0.5f;
                yield *= growthFactor;
                yield *= Mathf.Lerp(0.5f, 1f, (float)plant.HitPoints / Mathf.Max(1f, plant.MaxHitPoints));

                if (plant.def.plant.harvestYieldAffectedByDifficulty && Find.Storyteller != null)
                    yield *= Find.Storyteller.difficulty.cropYieldFactor;

                if (yield <= 0f)
                    continue;

                float harvestValue = harvestedThingDef.GetStatValueAbstract(StatDefOf.MarketValue, null) * yield;
                total += ApplyPayoutRate(harvestedThingDef, harvestValue, settings);
            }

            return total;
        }

        private static float CalculateTerrainValue(Map map, SettlementLiquidationSettings settings)
        {
            TerrainDef[] topGrid = map.terrainGrid.topGrid;
            TerrainDef[] foundationGrid = map.terrainGrid.foundationGrid;
            if (topGrid == null || foundationGrid == null)
                return 0f;

            int cellCount = map.Size.x * map.Size.z;
            float total = 0f;
            float rate = GetTerrainPayoutRate(settings);

            for (int i = 0; i < cellCount; i++)
            {
                IntVec3 cell = new IntVec3(i % map.Size.x, 0, i / map.Size.x);
                if (!settings.IncludeFoggedAssets && cell.Fogged(map))
                    continue;

                TerrainDef top = topGrid[i];
                if (top != null)
                    total += top.GetStatValueAbstract(StatDefOf.MarketValue, null) * rate;

                TerrainDef foundation = foundationGrid[i];
                if (foundation != null)
                    total += foundation.GetStatValueAbstract(StatDefOf.MarketValue, null) * rate;
            }

            return total;
        }

        private static float GetTerrainPayoutRate(SettlementLiquidationSettings settings)
        {
            if (!settings.UseTraderBuyRate)
                return Math.Max(0f, settings.CustomPayoutPercent) / 100f;

            float difficultyLoss = Find.Storyteller?.difficulty?.tradePriceFactorLoss ?? 0f;
            return TradeUtility.PriceFactorSell_Global * Math.Max(0f, 1f - difficultyLoss);
        }

        private static float ApplyPayoutRate(Thing thing, float marketValue, SettlementLiquidationSettings settings)
        {
            if (marketValue <= 0f)
                return 0f;

            if (!settings.UseTraderBuyRate)
                return marketValue * Math.Max(0f, settings.CustomPayoutPercent) / 100f;

            float sellPriceFactor = thing.GetStatValue(StatDefOf.SellPriceFactor, true, -1);
            float difficultyLoss = Find.Storyteller?.difficulty?.tradePriceFactorLoss ?? 0f;
            float rate = TradeUtility.PriceFactorSell_Global * Math.Max(0f, 1f - difficultyLoss) * sellPriceFactor;
            return marketValue * rate;
        }

        private static float ApplyPayoutRate(ThingDef thingDef, float marketValue, SettlementLiquidationSettings settings)
        {
            if (marketValue <= 0f)
                return 0f;

            if (!settings.UseTraderBuyRate)
                return marketValue * Math.Max(0f, settings.CustomPayoutPercent) / 100f;

            float sellPriceFactor = thingDef.GetStatValueAbstract(StatDefOf.SellPriceFactor, null);
            float difficultyLoss = Find.Storyteller?.difficulty?.tradePriceFactorLoss ?? 0f;
            float rate = TradeUtility.PriceFactorSell_Global * Math.Max(0f, 1f - difficultyLoss) * sellPriceFactor;
            return marketValue * rate;
        }
    }
}
