using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
namespace CavesOfOoo.Core
{
    internal static class CampfireWorkActions
    {
        const string DryPrefix = "DryGear|";
        internal const string FeedFullCommand = "FeedCookingFireFull", StokeCommand = "StokeCookingFire";
        internal static bool IsCommand(string command) => command == "FeedCookingFire" || command == "RelightCookingFire" || command == FeedFullCommand || command == StokeCommand
            || command?.StartsWith(DryPrefix, StringComparison.Ordinal) == true || FishBladeActions.IsThawCommand(command) || ClearsFieldFire(command);
        static bool HearthInReach(Entity actor, CampfirePart fire, Zone zone)
        {
            var owner = fire?.ParentEntity;
            return WorldResourceActions.Nearby(actor, owner, zone) && owner.GetPart<CampfirePart>() == fire && !owner.GetPart<PhysicsPart>().Takeable
                && !owner.HasTag("Creature");
        }
        internal static bool Source(Entity actor, CampfirePart fire, Zone zone) => HearthInReach(actor, fire, zone)
            && fire.ParentEntity.GetPart<ThermalPart>() is { } heat && heat.ParentEntity == fire.ParentEntity
            && WorldResourceActions.Finite(heat.Temperature);

        // Town ovens that supply permanent cooking heat have no combustion parts. A hearth
        // with a physical heat or fuel state must still meet its own heat requirements.
        static bool WorkHeat(Entity actor, CampfirePart fire, Zone zone)
        {
            if (!HearthInReach(actor, fire, zone)) return false;
            var owner = fire.ParentEntity;
            if (owner.GetPart<ThermalPart>() is not { } heat)
                return !fire.FiniteCooking && !owner.HasPart<FuelPart>();
            return heat.ParentEntity == owner && WorldResourceActions.Finite(heat.Temperature) && Hot(fire);
        }
        internal static bool Fuel(CampfirePart fire, out FuelPart fuel)
        {
            fuel = fire.ParentEntity.GetPart<FuelPart>();
            return fire.FiniteCooking && fuel?.ParentEntity == fire.ParentEntity && WorldResourceActions.Finite(fuel.FuelMass)
                && WorldResourceActions.Finite(fuel.MaxFuel) && fuel.FuelMass >= 0 && fuel.MaxFuel > 0 && fuel.FuelMass <= fuel.MaxFuel;
        }
        internal static bool ReadyToFeed(Entity actor, CampfirePart fire, Zone zone, out FuelPart fuel)
        {
            fuel = null;
            var hearth = fire?.ParentEntity;
            return RouteWorkMenu.ActorReady(actor, zone) && Source(actor, fire, zone)
                && Fuel(fire, out fuel) && RouteWorkMenu.Visible(zone.GetEntityCell(hearth))
                && !PackableFixturePart.IsInertKit(hearth) && !RepairablePart.BlocksFunction(hearth) && !hearth.HasEffect<BrokenEffect>()
                && hearth.Parts.Count(part => part is CampfirePart) == 1 && hearth.Parts.Count(part => part is FuelPart) == 1
                && hearth.Parts.Count(part => part is ThermalPart) == 1 && hearth.Parts.Count(part => part is PhysicsPart) == 1
                && WorldResourceActions.Finite(fuel.BurnRate) && fuel.BurnRate > 0
                && WorldResourceActions.ExactGround(zone, Uri.EscapeDataString(hearth.ID)) == hearth;
        }

        internal static bool Hot(CampfirePart fire) => fire.ParentEntity.GetPart<ThermalPart>().Temperature >= CookingService.MinimumFiniteCookingTemperature
            && (!fire.FiniteCooking || Fuel(fire, out var fuel) && fuel.FuelMass > 0);
        /// <summary>Salvaged timber carried, counting every stack.</summary>
        internal static int TimberCarried(Entity actor)
            => actor.GetPart<InventoryPart>()?.Objects.Where(e => e.BlueprintName == "SalvagedTimber" && WorldResourceActions.Carried(actor, e, false)).Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1) ?? 0;
        const int FuelPerTimber = 10;
        /// <summary>Count a partial last piece, but never more than is carried.</summary>
        internal static int FeedCount(FuelPart fuel, int carried)
            => carried <= 0 || fuel.FuelMass >= fuel.MaxFuel ? 0 : Math.Min(carried, (int)Math.Ceiling((fuel.MaxFuel - fuel.FuelMass) / FuelPerTimber - 1e-4f));
        internal static float FedLevel(FuelPart fuel, int pieces)
            => Math.Min(fuel.MaxFuel, fuel.FuelMass + (float)FuelPerTimber * pieces);
        static string Units(float value) => value.ToString("G5", System.Globalization.CultureInfo.InvariantCulture);
        internal static string Gain(float added) => "+" + Units(added) + " fuel";

        // The action adds fuel before the world advances. The normal burn can
        // use the entire top-up that same turn, especially on a nearly full fire.
        internal static string TimberHint(CampfirePart fire, FuelPart fuel, int pieces, bool stoke = false, bool strike = false)
        {
            float added = FedLevel(fuel, pieces) - fuel.FuelMass;
            float lost = FuelPerTimber * pieces - added;
            string amount = $"{pieces} timber: {Gain(added)}." + (lost > 0 ? " " + Units(lost) + " lost." : "");
            if (!stoke) return amount + FeedEffect(fire, fuel, FedLevel(fuel, pieces));
            if (fire.ParentEntity.GetPart<ThermalPart>().Temperature >= CookingService.MinimumFiniteCookingTemperature)
                return amount + " The coals are still hot. No flame needed.";
            return amount + " Adds all the timber shown and lights it." + (strike ? " Uses 1 strike." : "");
        }

        internal static string FeedEffect(CampfirePart fire, FuelPart fuel, float filled)
        {
            if (!Hot(fire))
                return fire.ParentEntity.GetPart<ThermalPart>().Temperature >= CookingService.MinimumFiniteCookingTemperature
                    ? " The coals are still hot. No flame needed." : " Light the coals afterward.";
            int? extra = CellStatusReadout.ExtraFlameTurns(fire, fuel, filled);
            if (!extra.HasValue) return " Fire already lit.";
            if (extra == 0) return " Fire already lit. No extra flame time.";
            return $" Fire already lit, about {extra} extra " + (extra == 1 ? "turn." : "turns.");
        }

        internal static string TimberResult(CampfirePart fire, float added)
            => " (" + Gain(added) + ")." + (Hot(fire) ? "" : " The fuel still needs flame.");
        static Entity Timber(Entity actor) => actor.GetPart<InventoryPart>()?.Objects.FirstOrDefault(e => e.BlueprintName == "SalvagedTimber" && WorldResourceActions.Carried(actor, e, false));
        static bool Gear(Entity actor, Entity gear) => WorldResourceActions.Carried(actor, gear) && gear.GetEffect<WetEffect>() is WetEffect wet
            && WorldResourceActions.Finite(wet.Moisture) && wet.Moisture > 0 && wet.Moisture <= 1 && wet.Duration != 0
            && !(gear.GetEffect<FrozenEffect>()?.Cold > 0);
        static float DryingReduction(float moisture) => Math.Min(moisture, 0.25f);

        static string DryLabel(string target, float before, float after)
            => $"dry {target} ({Math.Round(before * 100)}% to {Math.Round(after * 100)}%)";

        // Both ends of the interaction use the same gear, heat and receipt.
        // Only the pack must discover a separate, visible object in the world.
        internal static RouteWorkMenu.Entry DryingChoice(Entity actor, CampfirePart fire, Zone zone,
            Entity gear, bool fromPack)
        {
            if (!WorkHeat(actor, fire, zone) || !Gear(actor, gear)) return null;
            var hearth = fire.ParentEntity;
            var cell = zone.GetEntityCell(hearth);
            var origin = zone.GetEntityCell(actor);
            var wet = gear.GetEffect<WetEffect>();
            var effects = gear.GetPart<StatusEffectsPart>();
            var sameGear = RouteWorkMenu.Identity(gear);
            var sameFire = RouteWorkMenu.Identity(hearth);
            var pack = actor.GetPart<InventoryPart>();
            int duration = wet.Duration;
            float before = wet.Moisture, removed = DryingReduction(before), after = before - removed;
            bool disclosed = WorldResourceActions.DisclosedGroundOccupant(hearth, zone, cell);
            bool Context() => sameGear() && sameFire() && fire.ParentEntity == hearth
                && WorkHeat(actor, fire, zone) && zone.GetEntityCell(hearth) == cell && zone.GetEntityCell(actor) == origin
                && (!(fromPack || disclosed) || WorldResourceActions.DisclosedGroundOccupant(hearth, zone, cell))
                && actor.GetPart<InventoryPart>() == pack && WorldResourceActions.Carried(actor, gear)
                && !(gear.GetEffect<FrozenEffect>()?.Cold > 0);
            bool SameWet() => gear.GetEffect<WetEffect>() == wet && wet.Owner == gear && wet.Duration == duration;
            string direction = origin == cell ? "here" : SoundingRodPart.Bearing(cell.X - origin.X, cell.Y - origin.Y);
            return new RouteWorkMenu.Entry
            {
                Actor = actor, Zone = zone, Cell = cell, Claims = new[] { fromPack ? hearth : gear },
                Key = fromPack ? FairWeatherDryingPart.PackPrefix + "heat|" + Uri.EscapeDataString(hearth.ID)
                    : DryPrefix + Uri.EscapeDataString(gear.ID),
                Label = DryLabel(fromPack ? "by " + hearth.GetDisplayName() + " " + direction
                    : gear.GetDisplayName(), before, after),
                Hint = "One action. The item stays in your pack.",
                Before = () => Context() && SameWet() && wet.Moisture == before,
                After = () => Context() && (after == 0 ? !gear.HasEffect<WetEffect>() : SameWet() && wet.Moisture == after),
                Apply = tx =>
                {
                    string cause = wet.LastRemovalCause;
                    int index = 0;
                    while (index < effects.EffectCount && effects.GetAllEffects()[index] != wet) index++;
                    tx.Do(null, () =>
                    {
                        if (gear.GetPart<StatusEffectsPart>() != effects || effects.ParentEntity != gear) return;
                        var current = gear.GetEffect<WetEffect>();
                        // A partial dry never removes an effect. Leave a later
                        // replacement alone. A full dry can trigger fresh exposure
                        // on removal, in which case the two amounts must merge.
                        if (current == wet || (after == 0 && current != null))
                            current.Moisture = Math.Min(1f, current.Moisture + removed);
                        else if (after == 0)
                        {
                            wet.Moisture = before;
                            effects.RestoreRemovedEffectForInventoryUndo(wet, index);
                        }
                        if (after == 0) wet.LastRemovalCause = cause;
                    });
                    wet.Moisture = after;
                    return after != 0 || effects.RemoveEffect(wet);
                },
                Publish = () => MessageLog.Add("You dry " + gear.GetDisplayName() + " beside the heat.")
            };
        }

        /// <summary>
        /// "What can I do here?": one plain line of what the rows of this fire would offer the viewer right now (feed it, light it, dry wet gear), or null when it would offer nothing.
        /// It is a read of the same conditions the rows use, never a promise; the rows themselves are the authority.
        /// </summary>
        internal static string Affordance(Entity actor, CampfirePart fire, Zone zone)
        {
            if (actor == null || fire == null || zone == null || !Source(actor, fire, zone) || !Fuel(fire, out var fuel)) return null;
            var parts = new System.Collections.Generic.List<string>();
            int feedN = FeedCount(fuel, TimberCarried(actor)); if (feedN >= 1) parts.Add("feed it (" + feedN + " timber)");
            if (StoredTimberFeed.Choices(actor, fire, zone).Any()) parts.Add("feed it from your camp box");
            var oilChoices = LiquidHearthFuel.Choices(actor, fire, zone).ToArray();
            if (oilChoices.Any(choice => !LiquidHearthFuel.IsStoredCommand(choice.Key))) parts.Add("feed it from a carried oil flask");
            if (oilChoices.Any(choice => LiquidHearthFuel.IsStoredCommand(choice.Key))) parts.Add("feed it from an oil flask in your adjacent camp box");
            if (fuel.FuelMass > 0 && !Hot(fire) && IgnitionSources.Find(actor, zone, fire.ParentEntity) != null) parts.Add("light it");
            if (Hot(fire) && actor.GetPart<InventoryPart>() is InventoryPart pack)
            {
                int wet = 0; foreach (var gear in pack.Objects) if (Gear(actor, gear)) wet++;
                if (wet > 0) parts.Add("dry " + wet + " wet " + (wet == 1 ? "thing" : "things"));
                int blades = FishBladeActions.Blades(actor).Count();
                if (blades > 0) parts.Add("thaw " + blades + " frozen " + (blades == 1 ? "fish" : "fish"));
            }
            return parts.Count == 0 ? null : "Here you can: " + string.Join(", ", parts) + ".";
        }

        internal static bool ClearsFieldFire(string command)
            => command?.StartsWith("ClearFieldFire|", StringComparison.Ordinal) == true;

        // Only the free field fire. Leave permanent hearths, portable kits and
        // any remaining heat or fuel in the world. Keep the ground underneath.
        static string ClearOffer(Entity actor, CampfirePart fire, Zone zone)
        {
            var owner = fire.ParentEntity;
            if (owner?.BlueprintName != "FieldCampfire" || !actor.HasTag("Player")
                || !ReadyToFeed(actor, fire, zone, out var fuel) || fuel.FuelMass != 0
                || owner.HasPart<InstallationMarkerPart>() || owner.HasPart<ContainerPart>()
                || owner.HasPart<SpatialFootprintPart>() || owner.HasPart<InstallablePart>()
                || owner.HasEffect<BurningEffect>() || owner.HasEffect<FrozenEffect>()
                || owner.HasEffect<ElectrifiedEffect>() || owner.GetPart<LightSourcePart>()?.Enabled != false)
                return null;
            var heat = owner.GetPart<ThermalPart>();
            var origin = zone.GetEntityCell(actor);
            var site = zone.GetEntityCell(owner);
            if (heat.IsAflame || heat.Temperature != heat.AmbientTemperature
                || heat.Temperature >= CookingService.MinimumFiniteCookingTemperature
                || zone.GetCell(site.X, site.Y) != site || zone.LevelOf(actor) != WalkLevel.Ground
                || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, site)) return null;
            return $"ClearFieldFire|{zone.ZoneID}|{actor.ID}|{origin.X},{origin.Y}|{site.X},{site.Y}|{owner.ID}";
        }

        static bool Clear(Entity actor, CampfirePart fire, Zone zone, string command, InventoryTransaction tx)
        {
            if (ClearOffer(actor, fire, zone) != command) return false;
            var owner = fire.ParentEntity;
            var site = zone.GetEntityCell(owner);
            bool removed = false;
            // A veto or a late addition of fuel must leave the fire untouched.
            bool Current() => fire.ParentEntity == owner && zone.GetEntityCell(owner) == site
                && ClearOffer(actor, fire, zone) == command;
            tx.BeforeCommit(Current);
            tx.ApplyAtCommit(() =>
            {
                if (!Current() || !(removed = zone.RemoveEntity(owner)))
                    throw new InvalidOperationException("The campfire changed before it could be cleared.");
            }, () =>
            {
                if (removed && owner.SpatialZone == null) zone.AddEntity(owner, site.X, site.Y);
            });
            tx.AfterCommit(() =>
            {
                ZoneRenderHooks.MarkCellDirty(site, "FieldFireCleared");
                MessageLog.Add("You clear away the empty campfire.");
            });
            return true;
        }

        internal static void AddActions(Entity actor, CampfirePart fire, Zone zone, InventoryActionList actions)
        {
            if (actions == null) return;
            bool heatForWork = WorkHeat(actor, fire, zone);
            if (heatForWork && actor.GetPart<InventoryPart>() is InventoryPart pack)
                foreach (var gear in pack.Objects) if (Gear(actor, gear))
                {
                    float before = gear.GetEffect<WetEffect>().Moisture;
                    float after = before - DryingReduction(before);
                    var row = actions.AddAction("DryGear", DryLabel(gear.GetDisplayName(), before, after),
                        DryPrefix + Uri.EscapeDataString(gear.ID), '\0', 17, time: ActionTime.OneAction);
                    row.WorldMenuInput = gear;
                    row.WorldMenuItemAside = $"{Math.Round(before * 100)}% → {Math.Round(after * 100)}% wet";
                }
            // A thing frozen through is thawed at the same heat that dries a wet coat.
            if (heatForWork) FishBladeActions.AddThawRows(actor, zone, actions);
            else if (Source(actor, fire, zone) && FishBladeActions.Blades(actor).Any())
                actions.AddDisabled("ThawFishBlade", "thaw frozen cutlass perch", "no_work_heat",
                    "Thawing needs real heat. Try hot coals or a working oven. You can keep the blade in hand.", '\0', 17);
            if (!Source(actor, fire, zone) || !Fuel(fire, out var fuel)) return;
            if (ClearOffer(actor, fire, zone) is string clear)
                actions.AddActionWithHint("ClearFieldFire", "clear away empty campfire", clear,
                    "Leave the ground clear. No materials are returned.", '\0', 1, time: ActionTime.OneAction);
            int feedN = FeedCount(fuel, TimberCarried(actor));
            if (feedN >= 1)
            {
                var single = actions.AddActionWithHint("FeedCookingFire", "feed coals (1 salvaged timber, " + Gain(FedLevel(fuel, 1) - fuel.FuelMass) + ")", "FeedCookingFire",
                    TimberHint(fire, fuel, 1), 'f', 18, time: ActionTime.OneAction);
                if (feedN >= 2)
                {
                    string gain = Gain(FedLevel(fuel, feedN) - fuel.FuelMass);
                    var load = actions.AddActionWithHint("FeedCookingFireFull", $"feed coals ({feedN} timber, {gain})", FeedFullCommand,
                        TimberHint(fire, fuel, feedN), 'u', 18, time: ActionTime.OneAction);
                    actions.PairWorldChoices("add salvaged timber", ("1 timber", single), ("Up to capacity", load));
                }
            }
            var flame = IgnitionSources.Find(actor, zone, fire.ParentEntity);
            // A fire that is already burning is not relit: the light rows appear only for a fire that is out (cold, or out of fuel), so nothing offers to spend a strike on a flame.
            bool burning = Hot(fire);
            // A flint striker pays a strike for every lighting, so the row says so and how many are left.
            string strike = flame?.GetPart<FlintStrikerPart>() is FlintStrikerPart striker ? " (1 strike, " + striker.Strikes + " left)" : "";
            if (!burning && fuel.FuelMass > 0 && flame != null)
                actions.AddActionWithHint("RelightCookingFire", "relight coals from flame" + strike, "RelightCookingFire", "Lights the coals from a flame you carry or stand beside." + (strike.Length > 0 ? " Spends 1 strike." : ""), 'l', 18, time: ActionTime.OneAction);
            else if (!burning)
                // A fire that is out says what stops it from being lit instead of offering nothing.
                actions.AddDisabled("RelightCookingFire", "relight coals from flame", fuel.FuelMass <= 0 ? "no_fuel" : "no_flame",
                    fuel.FuelMass <= 0 ? "Add fuel first. Gather kindling from clean, dry brush, or use salvaged timber or dry knotflax chaff."
                        : "Bring a flame from a nearby fire or a lit torch in your pack or hand. A flint striker also works."
                            + (FlintStrikerPart.WornHint(actor) ?? ""), '\0', 18);
            if (feedN >= 1 && flame != null && !burning)
            {
                bool needsLight = fire.ParentEntity.GetPart<ThermalPart>().Temperature < CookingService.MinimumFiniteCookingTemperature;
                actions.AddActionWithHint("StokeCookingFire", "stoke: feed " + feedN + " timber" + (needsLight ? " and light it" + strike : " to hot coals"), StokeCommand,
                    TimberHint(fire, fuel, feedN, stoke: true, strike: strike.Length > 0), 't', 18, time: ActionTime.OneAction);
            }
        }
        /// <summary>
        /// Feed to full, or stoke (feed to full, then light it from a flame in reach), as one action in the caller's transaction: every timber, the fuel, the strike and the heat
        /// return together on any failure. Stoke refuses when it could do neither half; feed to full refuses with no timber or no room.
        /// </summary>
        static bool FeedFullOrStoke(Entity actor, CampfirePart fire, FuelPart fuel, Zone zone, string command, InventoryTransaction tx)
        {
            var owner = fire.ParentEntity; var pack = actor.GetPart<InventoryPart>(); var heat = owner.GetPart<ThermalPart>(); bool stoke = command == StokeCommand;
            int count = FeedCount(fuel, TimberCarried(actor)); float fuelBefore = fuel.FuelMass, heatBefore = heat.Temperature; int fed = 0;
            if (!stoke && count < 1) return WorldResourceActions.Reject(actor, owner, command, "timber_or_fuel_room_unavailable");
            Entity flame = stoke ? IgnitionSources.Find(actor, zone, owner) : null;
            if (stoke && flame == null) return WorldResourceActions.Reject(actor, owner, command, "fuel_or_ignition_unavailable");
            if (count >= 1)
            {
                var receipt = InventoryTransferSnapshot.Capture(pack);
                tx.Do(null, () => { receipt.Restore(); fuel.FuelMass = fuelBefore; });
                if (!receipt.Apply(() =>
                {
                    for (int i = 0; i < count; i++)
                    {
                        var timber = Timber(actor);
                        if (timber == null || !tx.TryClaim(timber, actor, command) || !pack.TryConsumeOne(timber)) return false;
                        fed++;
                    }
                    return true;
                }) || !receipt.ClaimChanges(tx, actor, command)) return false;
                if (!Source(actor, fire, zone) || !Fuel(fire, out var current) || current != fuel || fuel.FuelMass != fuelBefore) return WorldResourceActions.Reject(actor, owner, command, "fire_changed_during_payment");
                fuel.FuelMass = FedLevel(fuel, fed);
            }
            bool lit = false;
            if (stoke && fuel.FuelMass > 0 && heat.Temperature < CookingService.MinimumFiniteCookingTemperature)
            {
                if (!tx.TryClaim(flame, actor, command)) return false;
                if (!IgnitionSources.Consume(actor, flame, tx, "coals")) return WorldResourceActions.Reject(actor, owner, command, "fuel_or_ignition_unavailable");
                tx.Do(() => heat.Temperature = 450, () => heat.Temperature = heatBefore); lit = true;
            }
            if (fed == 0 && !lit) return WorldResourceActions.Reject(actor, owner, command, "nothing_to_do");
            int piled = fed;
            float added = fuel.FuelMass - fuelBefore;
            tx.AfterCommit(() =>
            {
                owner.GetPart<HearthGlowPart>()?.SyncLight(); ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(owner), "CookingFed");
                MessageLog.Add((piled > 0 ? "You pile " + piled + " salvaged timber on the coals" : "You tend the coals")
                    + (lit ? " and light them" : "") + TimberResult(fire, added));
            });
            return true;
        }

        internal static bool TryAct(Entity actor, CampfirePart fire, Zone zone, string command, InventoryTransaction tx)
        {
            if (!IsCommand(command)) return false;
            bool needsHeat = FishBladeActions.IsThawCommand(command) || command.StartsWith(DryPrefix, StringComparison.Ordinal);
            if (needsHeat ? !WorkHeat(actor, fire, zone) : !Source(actor, fire, zone))
                return WorldResourceActions.Reject(actor, fire?.ParentEntity, command, "invalid_fire_context");
            bool own = tx == null; tx ??= new InventoryTransaction();
            try
            {
                var owner = fire.ParentEntity;
                if (!tx.TryClaim(actor, actor, command) || !tx.TryClaim(owner, actor, command)) return false;
                if (needsHeat) tx.BeforeCommit(() => WorkHeat(actor, fire, zone));
                if (ClearsFieldFire(command))
                {
                    if (!Clear(actor, fire, zone, command, tx)) return false;
                }
                else if (FishBladeActions.IsThawCommand(command))
                {
                    var fields = command.Split('|'); if (fields.Length != 2) return WorldResourceActions.Reject(actor, owner, command, "malformed_selection");
                    var blade = FishBladeActions.ExactBlade(actor, fields[1]);
                    if (blade == null) return WorldResourceActions.Reject(actor, blade, command, "heat_or_blade_unavailable");
                    if (!FishBladeActions.Thaw(actor, blade, zone, command, tx)) return false;
                }
                else if (command.StartsWith(DryPrefix, StringComparison.Ordinal))
                {
                    var fields = command.Split('|'); if (fields.Length != 2) return WorldResourceActions.Reject(actor, owner, command, "malformed_selection");
                    var gear = WorldResourceActions.ExactCarried(actor, fields[1]);
                    var choice = DryingChoice(actor, fire, zone, gear, false);
                    if (choice == null || !choice.Before())
                        return WorldResourceActions.Reject(actor, gear, command, "heat_or_dryable_gear_unavailable");
                    if (!tx.TryClaim(gear, actor, command) || !choice.Apply(tx) || !choice.After()) return false;
                    tx.BeforeCommit(choice.After);
                    tx.AfterCommit(choice.Publish);
                }
                else
                {
                    if (!Fuel(fire, out var fuel)) return WorldResourceActions.Reject(actor, owner, command, "invalid_finite_fuel");
                    if (command == FeedFullCommand || command == StokeCommand)
                    {
                        if (!FeedFullOrStoke(actor, fire, fuel, zone, command, tx)) return false;
                    }
                    else if (command == "FeedCookingFire")
                    {
                        var timber = Timber(actor);
                        if (timber == null || fuel.FuelMass >= fuel.MaxFuel) return WorldResourceActions.Reject(actor, owner, command, "timber_or_fuel_room_unavailable");
                        if (!tx.TryClaim(timber, actor, command)) return false;
                        var pack = actor.GetPart<InventoryPart>(); var receipt = InventoryTransferSnapshot.Capture(pack); float before = fuel.FuelMass;
                        tx.Do(null, () => { receipt.Restore(); fuel.FuelMass = before; });
                        if (!receipt.Apply(() => pack.TryConsumeOne(timber)) || !receipt.ClaimChanges(tx, actor, command)) return false;
                        if (!Source(actor, fire, zone) || !Fuel(fire, out var current) || current != fuel || fuel.FuelMass != before) return WorldResourceActions.Reject(actor, owner, command, "fire_changed_during_payment");
                        fuel.FuelMass = FedLevel(fuel, 1);
                        float added = fuel.FuelMass - before;
                        tx.AfterCommit(() => MessageLog.Add("You feed one salvaged timber to the coals" + TimberResult(fire, added)));
                    }
                    else
                    {
                        var heat = owner.GetPart<ThermalPart>(); var source = IgnitionSources.Find(actor, zone, owner);
                        if (heat.Temperature >= CookingService.MinimumFiniteCookingTemperature && fuel.FuelMass > 0) return WorldResourceActions.Reject(actor, owner, command, "already_burning");
                        if (fuel.FuelMass <= 0 || source == null) return WorldResourceActions.Reject(actor, owner, command, "fuel_or_ignition_unavailable");
                        if (!tx.TryClaim(source, actor, command)) return false;
                        if (!IgnitionSources.Consume(actor, source, tx, "coals")) return WorldResourceActions.Reject(actor, owner, command, "fuel_or_ignition_unavailable");
                        float before = heat.Temperature; tx.Do(() => heat.Temperature = 450, () => heat.Temperature = before);
                        tx.AfterCommit(() => { owner.GetPart<HearthGlowPart>()?.SyncLight(); ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(owner), "CookingRelit"); MessageLog.Add("You relight the cooking coals from the flame."); });
                    }
                }
                if (own) tx.Commit(); return true;
            }
            finally { if (own) tx.Rollback(); }
        }
    }

    // The pack already identifies the source. Quote one destination per fire,
    // without contributing the pack rows to the fire's own fuel menu.
    internal static class CarriedFireFuel
    {
        const string Prefix = "FuelFromPack|";
        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        internal static bool Handle(Part source, GameEvent e)
        {
            var item = source.ParentEntity;
            if (e.ID == "InventoryAction" && IsCommand(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(item, e, packSource: source))
            {
                e.Handled = true;
                return true;
            }
            if (e.ID != "GetInventoryActions" || e.GetParameter<Cell>("WorldToolCell") != null) return false;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = PreparationActions.ZoneFor(e, actor);
            if (WorldResourceActions.Carried(actor, item, false) && RouteWorkMenu.ActorReady(actor, zone))
                RouteWorkMenu.Rows(item, actor, zone, e.GetParameter<InventoryActionList>("Actions"),
                    Choices(actor, item, source, zone), true, packSource: source);
            return false;
        }

        static System.Collections.Generic.IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, Entity item, Part source, Zone zone)
        {
            var origin = zone.GetEntityCell(actor);
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var cell = zone.GetCell(origin.X + dx, origin.Y + dy);
                if (!RouteWorkMenu.Visible(cell)) continue;
                foreach (var hearth in cell.Objects)
                {
                    if (hearth.GetPart<CampfirePart>() is not { } fire
                        || !WorldResourceActions.DisclosedGroundOccupant(hearth, zone, cell)
                        || !CampfireWorkActions.ReadyToFeed(actor, fire, zone, out var fuel)
                        || fuel.FuelMass >= fuel.MaxFuel) continue;
                    string direction = cell == origin ? "here" : SoundingRodPart.Bearing(dx, dy);
                    string destination = "feed " + hearth.GetDisplayName() + " " + direction;
                    var entry = source switch
                    {
                        LiquidVesselPart _ => LiquidHearthFuel.Choices(actor, fire, zone, item, destination).SingleOrDefault(),
                        ReagentPart _ => ReagentFireFuel.PackChoice(actor, fire, zone, item, destination),
                        _ => Timber(actor, fire, zone, item, fuel, destination)
                    };
                    if (entry == null) continue;
                    var sameHearth = RouteWorkMenu.Identity(hearth);
                    var sameItem = RouteWorkMenu.Identity(item);
                    bool Current() => sameHearth() && sameItem() && zone.GetEntityCell(actor) == origin
                        && zone.GetEntityCell(hearth) == cell && WorldResourceActions.DisclosedGroundOccupant(hearth, zone, cell)
                        && CampfireWorkActions.ReadyToFeed(actor, fire, zone, out var live) && live == fuel;
                    var before = entry.Before;
                    var after = entry.After;
                    entry.Before = () => Current() && before();
                    entry.After = () => Current() && after();
                    entry.Actor = actor;
                    entry.Zone = zone;
                    entry.Cell = cell;
                    entry.Claims = new[] { hearth };
                    entry.Key = Prefix + Uri.EscapeDataString(hearth.ID) + "|" + entry.Key;
                    yield return entry;
                }
            }
        }

        static RouteWorkMenu.Entry Timber(Entity actor, CampfirePart fire, Zone zone, Entity item, FuelPart fuel, string destination)
        {
            var factory = ForgePart.Factory;
            var payload = MaterialProcessTemplate.CaptureTimberFuel(factory)?.Snapshot(item, allowInstances: true);
            if (payload == null || CampfireWorkActions.FeedCount(fuel, 1) != 1) return null;
            var hearth = fire.ParentEntity;
            var heat = hearth.GetPart<ThermalPart>();
            float before = fuel.FuelMass, maximum = fuel.MaxFuel, rate = fuel.BurnRate, temperature = heat.Temperature;
            float filled = CampfireWorkActions.FedLevel(fuel, 1);
            double gain = (double)filled - before;
            if (gain <= 0 || gain > 10) return null;
            var physics = item.GetPart<PhysicsPart>();
            var stack = item.GetPart<StackerPart>();
            var pack = actor.GetPart<InventoryPart>();
            int count = stack?.StackCount ?? 1;
            bool Current(float level) => ForgePart.Factory == factory && payload.Matches() && actor.GetPart<InventoryPart>() == pack
                && heat.Temperature == temperature && fuel.MaxFuel == maximum && fuel.BurnRate == rate && fuel.FuelMass == level
                && !zone.GetReadOnlyEntities().Any(e => e.ID == item.ID);
            bool StillCarried(int amount) => WorldResourceActions.Carried(actor, item, false) && (stack?.StackCount ?? 1) == amount;
            return new RouteWorkMenu.Entry
            {
                Key = "timber",
                Label = destination + " (1 timber, " + CampfireWorkActions.Gain((float)gain) + ")",
                Hint = CampfireWorkActions.TimberHint(fire, fuel, 1),
                Before = () => Current(before) && StillCarried(count) && pack.CanConsumeOne(item),
                After = () => Current(filled) && (count > 1 ? StillCarried(count - 1)
                    : !pack.Objects.Any(e => e.ID == item.ID) && physics.InInventory == null && physics.Equipped == null
                        && item.SpatialZone == null && (stack?.StackCount ?? 1) == 1),
                Apply = tx =>
                {
                    if (!MaterialProcessService.ReserveInput(item, tx)
                        || !MaterialProcessPayment.Spend(actor, item, actor, zone, tx, payload.Matches)
                        || !Current(before)) return false;
                    tx.Do(() => fuel.FuelMass = filled, () =>
                    {
                        if (hearth.GetPart<FuelPart>() == fuel && fuel.ParentEntity == hearth
                            && WorldResourceActions.Finite(fuel.FuelMass) && WorldResourceActions.Finite(fuel.MaxFuel) && fuel.MaxFuel >= 0)
                            fuel.FuelMass = (float)Math.Max(0, Math.Min(fuel.MaxFuel, fuel.FuelMass - gain));
                    });
                    return true;
                },
                Publish = () =>
                {
                    hearth.GetPart<HearthGlowPart>()?.SyncLight();
                    ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(hearth), "TimberFed");
                    MessageLog.Add("You feed one salvaged timber to the coals" + CampfireWorkActions.TimberResult(fire, (float)gain));
                }
            };
        }
    }

    internal static class StoredTimberFeed
    {
        const string Timber = "SalvagedTimber";
        const string Prefix = "FeedStoredTimber|";

        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        internal static System.Collections.Generic.IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, CampfirePart fire, Zone zone)
        {
            if (!RouteWorkMenu.ActorReady(actor, zone) || !CampfireWorkActions.Source(actor, fire, zone)
                || !CampfireWorkActions.Fuel(fire, out var fuel)) yield break;
            var hearth = fire.ParentEntity;
            var hearthCell = zone.GetEntityCell(hearth);
            var actorCell = zone.GetEntityCell(actor);
            if (!RouteWorkMenu.Visible(hearthCell) || hearth.HasEffect<BrokenEffect>()) yield break;
            var heat = hearth.GetPart<ThermalPart>();
            var maximum = fuel.MaxFuel;
            var before = fuel.FuelMass;
            var filled = CampfireWorkActions.FedLevel(fuel, 1);
            double gain = (double)filled - before;
            if (gain <= 0 || gain > 10) yield break;
            var temperature = heat.Temperature;
            var sameHearth = RouteWorkMenu.Identity(hearth);
            var factory = ForgePart.Factory;
            var template = MaterialProcessTemplate.CaptureTimberFuel(factory);
            if (template == null) yield break;

            foreach (var box in InventorySystem.GetDepositContainers(actor, zone))
            {
                var stock = MaterialProcessStock.Resolve(actor, box, zone);
                if (stock == null) continue;
                var timber = stock.Container.Contents.FirstOrDefault(item => item.BlueprintName == Timber
                    && stock.Contains(item) && template.Snapshot(item, allowInstances: true) != null);
                if (timber == null) continue;
                var payload = template.Snapshot(timber, allowInstances: true);
                var physics = timber.GetPart<PhysicsPart>();
                var stack = timber.GetPart<StackerPart>();
                int count = stack?.StackCount ?? 1;
                string timberId = timber.ID;
                var boxCell = zone.GetEntityCell(box);

                bool FireCurrent(float expected) => ForgePart.Factory == factory && RouteWorkMenu.ActorReady(actor, zone)
                    && CampfireWorkActions.Source(actor, fire, zone) && sameHearth()
                    && zone.GetEntityCell(actor) == actorCell && zone.GetEntityCell(hearth) == hearthCell
                    && RouteWorkMenu.Visible(hearthCell) && !hearth.HasEffect<BrokenEffect>() && hearth.GetPart<ThermalPart>() == heat
                    && heat.Temperature == temperature && CampfireWorkActions.Fuel(fire, out var current)
                    && current == fuel && fuel.MaxFuel == maximum && fuel.FuelMass == expected;
                bool Before() => FireCurrent(before) && stock.Contains(timber) && payload.Matches()
                    && (stack?.StackCount ?? 1) == count;
                bool After() => FireCurrent(filled) && stock.Current() && payload.Matches()
                    && (count > 1 ? stock.Contains(timber) && stack.StackCount == count - 1
                        : stock.ExcludesPaidItem(timber) && timber.SpatialZone == null
                            && physics.InInventory == null && physics.Equipped == null && (stack?.StackCount ?? 1) == 1);
                bool Refundable() => count == 1 ? stock.ExcludesPaidItem(timber)
                    : stock.CanRefundRemainingUnit(timber);
                string key = Prefix + Uri.EscapeDataString(box.ID) + "|" + Uri.EscapeDataString(timberId);
                string fuelText = gain.ToString("G5", System.Globalization.CultureInfo.InvariantCulture);
                yield return new RouteWorkMenu.Entry
                {
                    Actor = actor, Zone = zone, Cell = hearthCell, Key = key, Claims = new[] { box, timber },
                    Label = "feed from camp box at " + boxCell.X + "," + boxCell.Y + " (+" + fuelText + " fuel)",
                    Hint = "From your camp box. " + CampfireWorkActions.TimberHint(fire, fuel, 1),
                    Before = Before, After = After,
                    Apply = tx =>
                    {
                        // Pay against the same timber snapshot that admitted the offer.
                        // Generic recipe stock would re-check the newest recipe list.
                        if (!MaterialProcessService.ReserveInput(timber, tx) || !stock.Contains(timber)
                            || !MaterialProcessPayment.Spend(actor, timber, box, zone, tx, payload.Matches, refundAllowed: Refundable)
                            || !FireCurrent(before)) return false;
                        tx.Do(() => fuel.FuelMass = filled, () =>
                        {
                            if (hearth.GetPart<FuelPart>() == fuel && fuel.ParentEntity == hearth
                                && WorldResourceActions.Finite(fuel.FuelMass) && WorldResourceActions.Finite(fuel.MaxFuel) && fuel.MaxFuel >= 0)
                                fuel.FuelMass = (float)Math.Max(0, Math.Min(fuel.MaxFuel, fuel.FuelMass - gain));
                        });
                        return true;
                    },
                    Publish = () =>
                    {
                        hearth.GetPart<HearthGlowPart>()?.SyncLight();
                        ZoneRenderHooks.MarkCellDirty(hearthCell, "StoredTimberFed");
                        MessageLog.Add("You feed one salvaged timber from the camp box to the coals" + CampfireWorkActions.TimberResult(fire, (float)gain));
                    }
                };
            }
        }
    }
}
