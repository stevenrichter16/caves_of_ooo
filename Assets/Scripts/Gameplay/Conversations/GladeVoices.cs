using System;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>What the people of Gleaners' Well say about their own place. Speech
    /// is read-only and drawn from current state: a raider the speaker can see, a
    /// neighbour they lost, and the well. The one thing written is a survivor's own
    /// memory of a neighbour's death, saved on that survivor, so it outlasts the body.</summary>
    public static class GladeVoices
    {
        public const string StewardConversation = "GleanersWellSteward_1";
        private const string LossProperty = "GladeLoss", LossKillerProperty = "GladeLossKiller";
        private const int Earshot = 20;

        private static bool Neighbour(Entity e)
            => e?.BlueprintName is "Villager" or "Warden" or "GleanersPorter" or GleanersBuyerSite.BuyerBlueprint;

        /// <summary>Each surviving neighbour remembers who died here and by whose hand.</summary>
        internal static void OnDeath(Entity dead, Entity killer, Zone zone)
        {
            if (!Neighbour(dead) || !ReferenceGladePlan.IsActive(zone)) return;
            string name = dead.GetProperty("LocalPersonalName", dead.GetDisplayName());
            foreach (var survivor in zone.GetAllEntities())
            {
                if (survivor == dead || !Neighbour(survivor) || CombatSystem.IsDeathHandled(survivor)) continue;
                // A later raid doesn't displace what the traveler did.
                if (survivor.GetProperty(LossKillerProperty) == "player") continue;
                survivor.Properties[LossProperty] = name;
                survivor.Properties[LossKillerProperty] = killer == null ? ""
                    : killer.HasTag("Player") ? "player" : killer.GetTag("Faction") ?? "";
            }
        }

        /// <summary>The neighbour this speaker most recently lost, or null.</summary>
        public static string Loss(Entity speaker)
            => speaker?.GetProperty(LossProperty) is { Length: > 0 } name ? name : null;

        public static string Describe(Entity speaker, Entity listener, string conversation, string node, string fallback)
        {
            if (conversation != StewardConversation || speaker == null || !ReferenceGladePlan.IsActive(speaker.SpatialZone)) return fallback;
            var well = Well(speaker.SpatialZone);
            bool mended = well?.Repaired == true;
            switch (node)
            {
                case "Start":
                    if (RaiderBearing(speaker) is { } bearing)
                        return "Keep your voice down. There's a marlback " + bearing + " of us.";
                    if (FightBearing(speaker) is { } fight)
                        return "Can't you hear it? Marlbacks, " + fight + " of us. Somebody's in trouble.";
                    string greeting = Loss(speaker) is { } lost
                        ? lost + " is dead. You'll forgive me if I'm short with you." : "I keep the well here.";
                    if (well == null) return greeting;
                    return greeting + (!mended ? " The lining's split and it won't hold water."
                        : listener != null && well.RepairedBy == listener
                            ? " The lining's holding. That was your work, and I'll not forget it." : " The lining's holding.");
                case "Well":
                    if (well == null) return "There's no well left to mend.";
                    if (mended) return "Nothing today. Drink if you're dry, and fill what you carry.";
                    return "The lining wants " + RepairablePart.FormatBill(RepairRecipeRegistry.Get(well.RecipeId))
                        + ". We kept some in the old store, under the ruin southwest of here. Something's been scratching down there since."
                        + " Set the clay in the well yourself, or see the marker by the cellar steps if you'd rather sell me a measure.";
                case "Loss":
                    if (Loss(speaker) is not { } name) return fallback;
                    return speaker.GetProperty(LossKillerProperty) switch
                    {
                        "player" => "You were there when " + name + " died. I've nothing more to say about it.",
                        "OutlandRaiders" => "The marlbacks got to " + name + " first. Nobody was close enough. Don't carry it as if you were.",
                        _ => name + " died here. I'd sooner talk about the well."
                    };
            }
            return fallback;
        }

        /// <summary>The glade warden's greeting: what they can see, then whom they lost.</summary>
        internal static string WardenGreeting(Entity warden)
        {
            if (RaiderBearing(warden) is { } bearing) return "Marlback, " + bearing + " of here. Say it quickly.";
            if (FightBearing(warden) is { } fight) return "There's fighting " + fight + " of here. Say it quickly.";
            if (Loss(warden) is { } name && warden.GetProperty(LossKillerProperty) != "player")
                return "I was too slow for " + name + ". What do you need?";
            return "I keep watch over Gleaners' Well. Passing through, or looking for somewhere to go?";
        }

        private static RepairablePart Well(Zone zone) => zone.GetReadOnlyEntities()
            .FirstOrDefault(e => e.GetProperty(GleanersDistrict.RoleKey) == "well")?.GetPart<RepairablePart>();

        // Only a living raider this speaker can actually see.
        private static string RaiderBearing(Entity speaker)
            => NearestRaider(speaker, (raider, cell, distance) => HouseDramaPart.CanWitness(speaker, raider, cell));

        // A fight carries past sight: a raider at blows with someone, within earshot.
        private static string FightBearing(Entity speaker) => NearestRaider(speaker, (raider, cell, distance) =>
            distance <= Earshot && raider.GetPart<BrainPart>()?.Target is { } victim && !CombatSystem.IsDeathHandled(victim)
            && speaker.SpatialZone.GetEntityCell(victim) is { } at && AIHelpers.ChebyshevDistance(at.X, at.Y, cell.X, cell.Y) <= 1);

        private static string NearestRaider(Entity speaker, Func<Entity, Cell, int, bool> noticed)
        {
            var zone = speaker.SpatialZone;
            var here = zone?.GetEntityCell(speaker);
            if (here == null) return null;
            Cell nearest = null;
            int best = int.MaxValue;
            foreach (var e in zone.GetReadOnlyEntities())
            {
                if (!e.HasTag("Creature") || e.GetTag("Faction") != "OutlandRaiders" || CombatSystem.IsDeathHandled(e)) continue;
                var cell = zone.GetEntityCell(e);
                int distance = AIHelpers.ChebyshevDistance(here.X, here.Y, cell.X, cell.Y);
                if (distance < best && noticed(e, cell, distance)) { best = distance; nearest = cell; }
            }
            return nearest == null ? null : SoundingRodPart.Bearing(nearest.X - here.X, nearest.Y - here.Y);
        }
    }
}
