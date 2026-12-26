using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// What a thing does for being made of what it is made of: one trait to a material, asked of the piece itself, so
    /// bought, found and home-made gear answer alike, whoever wears it. A creature whose own body is that stuff has the
    /// trait too, which is where a player can first see it (Docs/SYSTEMIC-DEPTH.md S47).
    /// </summary>
    internal static class MaterialTraits
    {
        /// <summary>Each worn piece of metal makes shocks this many percent worse.</summary>
        internal const int ShockPerPiece = 15;
        const string Shell = "Chitinous", ChoirIron = "ChoirIron";
        // Smaller pieces of shell each turn away a third of a liquid; the body piece turns away all of it.
        const int ShedByPiece = 34;
        const int QuietTicks = 5 * TurnManager.ActionThreshold / 100;

        /// <summary>Metal through and through, by its material or by its blueprint when it carries no material of its own.</summary>
        internal static bool IsMetal(Entity item)
        {
            if (item == null) return false;
            var material = item.GetPart<MaterialPart>();
            // A swapped material is the truth of the piece, whatever the ordinary one is made of.
            if (GearPlan.SwapOf(item) == null && item.Tags.TryGetValue(GearDismantling.MadeOf, out string made)) return made == "Metal";
            return material?.HasMaterialTag("Metal") == true || item.GetPart<WeaponAssemblyPart>()?.HeadConducts == true;
        }

        internal static bool IsMetal(Blueprint blueprint)
            => blueprint.Tags.TryGetValue(GearDismantling.MadeOf, out string made) ? made == "Metal"
                : blueprint.Parts.TryGetValue("Material", out var fields) && fields.TryGetValue("MaterialTagsRaw", out string tags) && HasTag(tags, "Metal");

        internal static bool HasTag(string tags, string tag) => tags != null && System.Array.IndexOf(tags.Split(','), tag) >= 0;

        /// <summary>Iron and steel are what every smith knows. Choir-iron is metal but not that.</summary>
        internal static bool IsPlainMetal(Entity item) => IsMetal(item) && item.GetPart<MaterialPart>()?.MaterialID != ChoirIron;

        /// <summary>How many times workmanship can improve this piece.</summary>
        internal static int Improvements(Entity item) => IsPlainMetal(item) ? 2 : 1;

        // ── worn metal ──────────────────────────────────────────────────

        internal static bool DrawsShock(Entity item) => item?.HasPart<ArmorPart>() == true && IsMetal(item);

        internal static int WornMetal(Entity wearer, out Entity piece)
        {
            piece = null; int count = 0;
            var pack = wearer?.GetPart<InventoryPart>();
            if (pack == null || pack.EquippedItems.Count == 0) return 0;
            foreach (var item in pack.GetAllEquipped())
                if (DrawsShock(item)) { piece ??= item; count++; }
            return count;
        }

        /// <summary>The points of shock resistance that worn metal takes away.</summary>
        internal static int ShockPenalty(Entity wearer) => ShockPerPiece * WornMetal(wearer, out _);

        /// <summary>Says why a shock was worse, once, as it takes hold.</summary>
        internal static void ReportShock(Entity wearer)
        {
            int count = WornMetal(wearer, out var piece);
            if (count == 0) return;
            bool player = wearer.HasTag("Player");
            MessageLog.AddObserved(wearer, count > 1 ? "The shock runs through all the metal " + (player ? "you are" : Name(wearer) + " is") + " wearing."
                : "The shock runs through " + Whose(wearer) + " " + piece.GetDisplayName() + ".");
        }

        // ── shell and liquids ───────────────────────────────────────────

        static bool IsShell(Entity thing) => thing?.GetPart<MaterialPart>()?.HasMaterialTag(Shell) == true;

        /// <summary>The percentage of a liquid that runs off this creature. 100 stays dry.</summary>
        internal static int Shedding(Entity target, out Entity piece)
        {
            piece = null;
            if (target == null || !target.HasTag("Creature")) return 0;
            if (IsShell(target)) return 100;
            var pack = target.GetPart<InventoryPart>();
            if (pack == null || pack.EquippedItems.Count == 0) return 0;
            int shed = 0;
            foreach (var item in pack.GetAllEquipped())
            {
                if (!item.HasPart<ArmorPart>() || !IsShell(item)) continue;
                bool body = item.GetPart<EquippablePart>()?.Slot == "Body";
                if (piece == null || body) piece = item;
                shed += body ? 100 : ShedByPiece;
            }
            return System.Math.Min(100, shed);
        }

        /// <summary>Sticky things cling to anything, and what burns or corrodes bites into shell instead of running off.</summary>
        static bool RunsOff(LiquidDefinition liquid) => liquid != null && !liquid.Sticky && !(liquid.PerTurnDamage?.Amount > 0);

        /// <summary>Takes from an incoming coat whatever runs off. True when none of it stays.</summary>
        internal static bool Sheds(Effect effect, Entity target)
        {
            if (effect is not LiquidCoveredEffect coat || !LiquidRegistry.IsInitialized || !RunsOff(LiquidRegistry.Get(coat.LiquidId))) return false;
            int shed = Shedding(target, out var piece);
            if (shed == 0) return false;
            coat.Amount = (coat.Amount * (100 - shed) + 50) / 100;
            if (coat.Amount > 0) return false;
            ReportShed(coat, target, piece);
            return true;
        }

        // Wading through a pool is one thing happening, not one for each step.
        static readonly System.WeakReference<Entity> ShedFrom = new System.WeakReference<Entity>(null); static string _shedLiquid; static int _shedTurn;
        static void ReportShed(LiquidCoveredEffect coat, Entity target, Entity piece)
        {
            bool player = target.HasTag("Player");
            // Wild things cross puddles all day; that is not news.
            if (!player && coat.LiquidId == "water") return;
            int turn = TurnManager.Active?.TickCount ?? 0;
            bool said = ShedFrom.TryGetTarget(out var last) && last == target && coat.LiquidId == _shedLiquid && turn >= _shedTurn && turn - _shedTurn <= QuietTicks;
            ShedFrom.SetTarget(target); _shedLiquid = coat.LiquidId; _shedTurn = turn;
            if (said) return;
            string liquid = coat.LiquidName;
            MessageLog.AddObserved(target, char.ToUpperInvariant(liquid[0]) + liquid.Substring(1) + " runs off " + Whose(target) + " "
                + (piece?.GetDisplayName() ?? "shell") + ".");
        }

        // ── choir-iron and spores ───────────────────────────────────────

        /// <summary>The worn piece that spores cannot take hold through, or null.</summary>
        internal static Entity SporeWard(Entity target)
        {
            var pack = target?.GetPart<InventoryPart>();
            if (pack == null || pack.EquippedItems.Count == 0) return null;
            foreach (var item in pack.GetAllEquipped())
                if (item.HasPart<ArmorPart>() && item.GetPart<MaterialPart>()?.MaterialID == ChoirIron) return item;
            return null;
        }

        /// <summary>Spores that would have taken hold did not. Says so, and names what stopped them.</summary>
        internal static bool TurnsSpores(Entity target)
        {
            var ward = SporeWard(target);
            if (ward == null) return false;
            MessageLog.AddObserved(target, "The spores find no hold on " + Whose(target) + " " + ward.GetDisplayName() + ".");
            return true;
        }

        // ── words ───────────────────────────────────────────────────────

        static string Name(Entity creature) => "the " + creature.GetDisplayName();
        static string Whose(Entity creature) => creature.HasTag("Player") ? "your" : Name(creature) + "'s";

        /// <summary>What wearing or holding it does, for a look at the thing. Null when its material does nothing more.</summary>
        internal static string Describe(Entity item)
        {
            if (item?.HasPart<ArmorPart>() != true) return null;
            string shock = DrawsShock(item) ? "worn metal makes shocks worse" : null;
            string own = item.GetPart<MaterialPart>()?.MaterialID == ChoirIron ? "spores find no hold on it"
                : IsShell(item) ? "liquids run off it" : null;
            return own == null ? shock : shock == null ? own : own + "; " + shock;
        }
    }
}
