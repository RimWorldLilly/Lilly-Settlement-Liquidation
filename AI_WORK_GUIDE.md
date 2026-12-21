# AI Work Guide — Lilly Settlement Liquidation

## Project identity
- Mod: Lilly Settlement Liquidation
- PackageId: `RimWorldLilly.SettlementLiquidation`
- Assembly: `LillySettlementLiquidation.dll`
- Root namespace: `Lilly.SettlementLiquidation`
- Target: RimWorld 1.7 / .NET 10
- Harmony ID: `RimWorldLilly.SettlementLiquidation`

## Read first
1. This file.
2. `README.MD`.
3. The common rules in [RimWorldModBase README.MD](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD).

## Source layout
- `Source/SettlementLiquidationMod.cs`: mod entry, Harmony initialization, settings category.
- `Source/SettlementLiquidationSettings.cs`: persisted settings, scrollable options UI, selected payout item.
- `Source/Dialog_SelectLiquidationCurrency.cs`: searchable scrollable item picker for payout selection.
- `Source/SettlementLiquidationPatches.cs`: map abandonment, gravship departure and map-generation hooks.
- `Source/SettlementValueCalculator.cs`: asset classification and liquidation value.
- `Source/SettlementLiquidationGameComponent.cs`: save-persistent pending value and delivery retry.
- `Source/DropPodPayoutUtility.cs`: payout item creation and drop-pod delivery.
- `About/About.xml`: metadata.
- `Languages/English/Keyed` and `Languages/Korean/Keyed`: UI translations.

## Design decisions
- Normal settlement abandonment and gravship departure have independent settings.
- Capture value before `MapParent.Abandon(bool)` removes the world object.
- Ordinary settlement abandonment remains restricted to `Map.IsPlayerHome`.
- Gravship departure must be captured before `GravshipUtility.AbandonMap(Map)` destroys/forgets pawns remaining on that map. For this path, allow a player-faction-owned map even when `Map.IsPlayerHome` is false (for example, space-platform map parents whose defs cannot be player homes).
- Also inspect the `wasGravshipLaunch` argument of `MapParent.Abandon(bool)` as a fallback when a launch path reaches the parent directly. Keep the HashSet guard so the utility hook and nested parent hook never double-count.
- Payout delivery may target any player-owned map (`Map.IsPlayerHome` or `Map.Parent.Faction == Faction.OfPlayer`), not only player-home maps.
- The gravship prefix marks the map as being abandoned; the nested `MapParent.Abandon` hook is suppressed even when gravship liquidation is disabled.
- Ordinary save/load and silent map unloads (`notifyPlayer == false`) are not liquidation triggers.
- Map-removal triggers are opt-in and run in a Prefix on `Game.DeinitAndRemoveMap(Map, bool)`, before the map is disposed. Only capture when `notifyPlayer` is true.
- Independent map categories: player-owned non-home maps; hostile-faction maps; neutral/allied-faction maps; `Site` mission/quest maps; `PocketMapParent` maps; factionless maps; and other/unclassified map-parent types (including parentless maps).
- Categories use OR semantics. A map can match multiple categories (for example, a factionless Site) and is captured only once.
- Existing player-home settlement abandonment and gravship-departure hooks remain separate. A map captured by either hook must not be counted again by `DeinitAndRemoveMap`.
- The player-owned non-home category includes space-platform/special maps that are not `IsPlayerHome`.
- Native mission/quest detection identifies `Site`; mod-added custom map parents remain selectable through their faction category or the other/unclassified category.
- To count assets owned by a hostile faction, `IncludeHostileFactionAssets` must also be enabled. Map-type selection and asset-owner filters are independent.
- If `IncludeTemporaryMaps` is enabled when a source map is captured, connected pocket maps already counted in that calculation must not be valued again by their own removal hook.
- Pending value is stored in a `GameComponent`, not a static field, so it persists in save games.
- The `GameComponent` subclass constructor must accept a `Game` argument for RimWorld's component creation, but do not call `base(game)`; the RimWorld 1.7 `GameComponent` base class does not expose that constructor.
- Harmony patches must be applied with an explicit assembly: `harmony.PatchAll(typeof(SettlementLiquidationMod).Assembly)`. Avoid `PatchAll()` because it is obsolete, and avoid `Assembly.GetExecutingAssembly()` from the mod constructor because other Harmony patches can affect that call.
- Payout is converted to the selected item's market value. Unpayable fractional value remains pending.
- The default trader rate is the vanilla base sell factor (60%) combined with the item's SellPriceFactor and storyteller difficulty trade loss. It intentionally excludes trader-specific and negotiator-specific modifiers.
- The settings window's scroll container must use `Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect)` and `Widgets.EndScrollView()`. Draw the contents inside it with ordinary `Listing_Standard.Begin(viewRect)` / `Listing_Standard.End()`. RimWorld 1.7's `Listing_Standard` does not provide `BeginScrollView` or `EndScrollView`.
- Payout item selection uses `Dialog_SelectLiquidationCurrency`, which lists loaded item ThingDefs with positive market value and a positive stack limit. It shows each item's icon, display label, DefName, and source mod, with text filtering and vertical scrolling.
- Keep `CurrencyDefName` as the persisted DefName string for save compatibility. Do not revert the settings UI to raw text input.

## Asset calculation options
- Player buildings/items/pawns.
- Hostile faction assets.
- Neutral faction assets.
- Wildlife.
- Factionless temporary pawns.
- Connected pocket maps.
- Terrain and fogged cells.
- Natural rocks/resource rocks: expected value of mineable output, adjusted by mine yield difficulty and drop chance.
- Trees: deterministic expected value of current harvest yield, adjusted by plant growth, health, and crop yield difficulty.

Natural rock and tree estimates must not also be added through the ordinary building/item wealth passes. The natural-rock query traverses the map's registered things and filters natural/resource rock definitions. Tree valuation uses the plant's harvested ThingDef and mirrors `Plant.YieldNow()` without the random rounding step.

`IncludeTemporaryMaps` covers pocket maps whose `sourceMap` is the source map being calculated. The separate pocket-map exit trigger handles independent pocket-map removals; avoid double counting when the source map already included the connected pocket map.
- The mission/quest category identifies native `Site` map parents. Custom map-parent types remain selectable under faction or other/unclassified categories.

## Validation
- Keep all game and Harmony paths relative.
- Do not add `RimWorldWin64_Data/Managed` or `UnityEngine.CoreModule.dll`.
- The game install and Harmony assemblies are not available in the GitHub editing environment, so a successful build or in-game test must never be claimed without running the local Build.bat.
- Update About version and CHANGELOG for every commit according to RimWorldModBase README.
