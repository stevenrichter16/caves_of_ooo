using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Bone is porous. Dipped in any liquid, or in venom, a bone weapon leaves some of it in the next few wounds. What the
    /// liquid then does is its own business: oil burns, acid eats, brine carries a charge. Nothing else soaks it up.
    /// One dip takes one measure from a flask or a pool beside you, or one whole supply (Docs/SYSTEMIC-DEPTH.md S49).
    /// </summary>
    internal static class BoneDipping
    {
        internal const string Venom = "venom";
        internal const int Hits = 3;
        /// <summary>Blueprint tag on a supply that is not a flask: the liquid it is, or venom.</summary>
        internal const string DipTag = "Dip";
        const string Prefix = "DipWeapon|", Verb = "DipWeapon";
        // Enough to be felt. How long it stays is up to the liquid: acid runs off within a turn, oil clings for three.
        const int Dose = 15, PoisonTurns = 4;
        const string PoisonDice = "1d3";

        internal static string About => "Bone is porous: dip it in oil, venom or acid and its next " + Hits + " hits carry some.";

        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        internal static bool IsPorous(Entity item) => item?.HasPart<MeleeWeaponPart>() == true && !item.HasTag("Creature")
            && item.GetPart<MaterialPart>()?.HasMaterialTag("Bone") == true;

        /// <summary>What a weapon still carries; null when it is dry.</summary>
        internal static DippedWeaponPart On(Entity weapon) => weapon?.GetPart<DippedWeaponPart>() is { Hits: > 0 } dip ? dip : null;

        static string NameOf(string carries) => carries == Venom ? Venom : LiquidRegistry.Get(carries)?.DisplayName ?? carries;
        internal static string Prefixed(DippedWeaponPart dip, string name) => NameOf(dip.Carries) + "-soaked " + name;
        static string Leaves(string carries) => carries == Venom ? "poisons the target" : "leaves " + NameOf(carries) + " on the target";
        internal static string Describe(Entity weapon) => On(weapon) is { } dip
            ? "Next " + (dip.Hits == 1 ? "hit" : dip.Hits + " hits") + ": " + Leaves(dip.Carries) + "." : null;

        // ── the dip ─────────────────────────────────────────────────────

        static IEnumerable<Entity> Weapons(Entity actor)
        {
            var pack = actor.GetPart<InventoryPart>();
            return pack == null ? Enumerable.Empty<Entity>() : pack.GetAllEquipped().Concat(pack.Objects).Where(item => IsPorous(item) && Held(actor, item));
        }

        static bool Held(Entity actor, Entity item)
        {
            var physics = item?.GetPart<PhysicsPart>();
            return physics?.Equipped == actor ? physics.InInventory == null && item.SpatialZone == null && actor.GetPart<InventoryPart>()?.EquippedItems.ContainsValue(item) == true
                : WorldResourceActions.Carried(actor, item, single: false);
        }

        /// <summary>What a carried supply would soak a weapon in; null when it holds nothing to dip into.</summary>
        static string Supply(Entity actor, Entity item)
        {
            if (LiquidTransferActions.Vessel(actor, item, out var vessel)) return vessel.Volume > 0 ? vessel.LiquidId : null;
            return item != null && item.Tags.TryGetValue(DipTag, out string carries) && WorldResourceActions.Carried(actor, item, single: false)
                && actor.GetPart<InventoryPart>().CanConsumeOne(item) && !item.HasTag("Rentable") && !item.HasPart<RentalPart>()
                && !CompanionLoans.Borrowed(item) && !CraftingMarkPart.IsMarked(item)
                && (carries == Venom || LiquidRegistry.Get(carries) != null) ? carries : null;
        }

        static string PoolOf(Entity actor, Entity source, Zone zone)
        {
            var pool = source.GetPart<LiquidPoolPart>();
            return pool != null && LiquidVesselService.ValidSource(zone, actor, source, pool, null) == null ? pool.LiquidId : null;
        }

        static string Refusal(Entity weapon, string carries, out string why)
        {
            why = null;
            if (LiquidRegistry.Get(carries)?.PerTurnDamage is { Amount: > 0, Type: "Heat" }) { why = "It would burn the bone."; return "too-hot"; }
            if (On(weapon) is { Hits: >= Hits } full && full.Carries == carries) { why = "It holds all the " + NameOf(carries) + " it can."; return "full"; }
            return null;
        }

        static string Command(Entity weapon, Entity source, string carries)
            => Prefix + Uri.EscapeDataString(weapon.ID) + "|" + Uri.EscapeDataString(source.ID) + "|" + Uri.EscapeDataString(carries) + "|" + On(weapon)?.Carries;

        internal static void AddActions(Entity actor, Entity item, Zone zone, InventoryActionList actions)
        {
            if (actions == null || item == null || !LiquidRegistry.IsInitialized || !PreparationActions.CurrentActor(actor, zone)) return;
            if (!IsPorous(item))
            {
                string holds = Supply(actor, item);
                if (holds != null) foreach (var weapon in Weapons(actor)) Add(actions, actor, weapon, item, holds, "dip " + InventoryPart.GetUnitDisplayName(weapon), null);
                return;
            }
            if (!Held(actor, item)) return;
            foreach (var source in actor.GetPart<InventoryPart>().Objects)
                if (Supply(actor, source) is { } carries) Add(actions, actor, item, source, carries, "dip in " + InventoryPart.GetUnitDisplayName(source), null);
            foreach (var source in zone.GetReadOnlyEntitiesWithPart<LiquidPoolPart>())
                if (PoolOf(actor, source, zone) is { } carries && zone.GetEntityCell(source) is { } at && WorldResourceActions.DisclosedGroundOccupant(source, zone, at))
                {
                    var here = zone.GetEntityCell(actor);
                    Add(actions, actor, item, source, carries, "dip in " + NameOf(carries) + " (" + (at == here ? "underfoot" : SoundingRodPart.Bearing(at.X - here.X, at.Y - here.Y)) + ")", zone);
                }
        }

        static void Add(InventoryActionList actions, Entity actor, Entity weapon, Entity source, string carries, string label, Zone ground)
        {
            InventoryAction row;
            if (Refusal(weapon, carries, out string why) is { } refusal) row = actions.AddDisabled(Verb, label, refusal, why, '\0', 19);
            else
            {
                string takes = ground == null && !source.HasPart<LiquidVesselPart>() ? "Uses it up. " : "Takes 1 " + NameOf(carries) + ". ";
                string replaces = On(weapon) is { } old && old.Carries != carries ? "Replaces the " + NameOf(old.Carries) + ". " : "";
                row = actions.AddActionWithHint(Verb, label, Command(weapon, source, carries),
                    takes + replaces + "Each of the next " + Hits + " hits " + Leaves(carries) + ".", '\0', 19, false, ActionTime.OneAction);
            }
            if (ground != null) row.AtVisibleEntity(ground, source).InGroup("dip a weapon");
        }

        internal static bool TryAct(Entity actor, Entity item, Zone zone, string command, InventoryTransaction tx)
        {
            var words = command.Split('|');
            if (tx == null || words.Length != 5 || !PreparationActions.CurrentActor(actor, zone)
                || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return Reject(actor, item, "unavailable");
            string weaponId = WorldResourceActions.Decode(words[1]), carries = WorldResourceActions.Decode(words[3]);
            var pack = actor.GetPart<InventoryPart>();
            var weapon = pack.GetAllEquipped().Concat(pack.Objects).FirstOrDefault(e => e?.ID == weaponId && Held(actor, e));
            if (weapon == null || !weapon.HasPart<MeleeWeaponPart>()) return Reject(actor, item, "no-weapon");
            if (!IsPorous(weapon)) return Reject(actor, weapon, "not-porous", "It runs straight off the " + InventoryPart.GetUnitDisplayName(weapon) + ".");
            var carried = WorldResourceActions.ExactCarried(actor, words[2]);
            var source = carried ?? WorldResourceActions.ExactGround(zone, words[2]);
            if (source == null || source == weapon || item != weapon && item != source
                || (carried != null ? Supply(actor, source) : PoolOf(actor, source, zone)) != carries) return Reject(actor, weapon, "no-liquid");
            if (Refusal(weapon, carries, out string why) is { } refusal) return Reject(actor, weapon, refusal, why);
            if (command != Command(weapon, source, carries)) return Reject(actor, weapon, "selection-changed");
            if (!tx.TryClaim(actor, actor, command) || !tx.TryClaim(weapon, actor, command) || !tx.TryClaim(source, actor, command)) return Reject(actor, weapon, "in-progress");

            if (!Pay(actor, source, carried == null, carries, zone, command, tx)) return Reject(actor, weapon, "not-paid");
            // Only one of a stack is dipped, and it is then its own piece.
            var piece = Unstack(pack, weapon, tx);
            if (piece == null || !Soak(piece, carries, tx) || piece != weapon && !pack.AddObject(piece)) return Reject(actor, weapon, "not-applied");
            string name = Plain(piece);
            tx.AfterCommit(() =>
            {
                Diag.Record("liquid", "WeaponDipped", actor, piece, new { carries, hits = Hits, source = source.BlueprintName });
                MessageLog.Add("You dip the " + name + " in " + NameOf(carries) + ". The next " + Hits + " hits will carry it.");
            });
            return true;
        }

        static bool Pay(Entity actor, Entity source, bool ground, string carries, Zone zone, string command, InventoryTransaction tx)
        {
            if (ground)
            {
                var pool = source.GetPart<LiquidPoolPart>(); var cell = zone.GetEntityCell(source); int before = pool.Volume;
                tx.Do(() => pool.Volume = before - 1, () => pool.Volume = before);
                tx.AfterCommit(() => LiquidVesselService.PublishCommittedPoolDraw(zone, source, pool, cell));
                return true;
            }
            if (source.GetPart<LiquidVesselPart>() is { } flask)
            {
                int before = flask.Volume;
                tx.Do(() => { flask.Volume = before - 1; if (flask.Volume == 0) flask.LiquidId = ""; }, () => { flask.Volume = before; flask.LiquidId = carries; });
                return true;
            }
            var pack = actor.GetPart<InventoryPart>();
            if (source.GetPart<TonicPart>() is { } tonic && !tonic.StageTreatmentVessel(zone, pack, tx)) return false;
            var receipt = InventoryTransferSnapshot.Capture(pack, source);
            tx.Do(null, receipt.Restore);
            return receipt.Apply(() => pack.TryConsumeOne(source)) && receipt.ClaimChanges(tx, actor, command);
        }

        static Entity Unstack(InventoryPart pack, Entity weapon, InventoryTransaction tx)
        {
            var stack = weapon.GetPart<StackerPart>(); int before = stack?.StackCount ?? 1;
            if (before <= 1) return weapon;
            Entity one = null;
            tx.Do(null, () => { if (one != null) pack.Objects.Remove(one); stack.StackCount = before; pack.RefreshHandlingCarryPenalty(); });
            return one = stack.RemoveOne();
        }

        static bool Soak(Entity weapon, string carries, InventoryTransaction tx)
        {
            var old = weapon.GetPart<DippedWeaponPart>(); string before = old?.Carries; int left = old?.Hits ?? 0;
            var dip = old ?? new DippedWeaponPart();
            tx.Do(() => { dip.Carries = carries; dip.Hits = Hits; if (old == null) weapon.AddPart(dip); },
                () => { if (old == null) weapon.RemovePart(dip); else { dip.Carries = before; dip.Hits = left; } });
            return On(weapon) == dip;
        }

        static string Plain(Entity weapon) => weapon.GetPart<RenderPart>()?.DisplayName ?? weapon.BlueprintName;

        static bool Reject(Entity actor, Entity weapon, string reason, string why = null)
        {
            Diag.Record("liquid", "WeaponDipRefused", actor, weapon, new { reason });
            if (actor?.HasTag("Player") == true) MessageLog.Add(why ?? "You cannot dip that now; nothing is spent.");
            return false;
        }

        // ── the wound ───────────────────────────────────────────────────

        /// <summary>A blow that drew blood leaves some behind, whoever swung or threw the weapon. One that kills wastes none.</summary>
        internal static void OnWound(Entity weapon, int actualDamage, Entity target, Entity attacker, Zone zone, Random rng)
        {
            if (actualDamage <= 0 || target == null || !(On(weapon) is { } dip) || CombatSystem.IsDeathHandled(target) || target.GetStatValue("Hitpoints", 1) <= 0) return;
            string carries = dip.Carries;
            Effect effect = carries == Venom ? new PoisonedEffect(PoisonTurns, PoisonDice, rng)
                : LiquidRegistry.Get(carries) != null ? new LiquidCoveredEffect(carries, Dose) { SourceActorId = attacker?.ID ?? "" } : null;
            bool took = effect != null && target.ApplyEffect(effect, attacker, zone);
            dip.Hits--;
            if (dip.Hits <= 0)
            {
                weapon.RemovePart(dip);
                if (attacker?.HasTag("Player") == true) MessageLog.Add("There is no " + NameOf(carries) + " left in the " + Plain(weapon) + ".");
            }
            if (Diag.IsChannelEnabled("liquid")) Diag.Record("liquid", "DipDelivered", attacker, target, new { carries, took, left = Math.Max(0, dip.Hits) });
        }
    }
}
