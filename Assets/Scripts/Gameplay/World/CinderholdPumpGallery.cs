using System;
using System.Linq;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>A separate worked level. An existing town's natural cave and its saved exit are independent.</summary>
    public sealed class CinderholdPumpGallery : IZoneBuilder
    {
        public const string Gallery = "Cinderhold.PumpGallery";
        const string Town = CinderholdCompositionPlan.ZoneID;
        const string Ladder = "CinderholdPumpLadder";
        const int Left = 27, Top = 7, LandingX = Left + 2, LandingY = Top + 7;

        // The dry upper drift and the trapped crosscut meet at the tool crib.
        static readonly string[] Plan =
        {
            "##########################",
            "##......................##",
            "##..##################..##",
            "##..##################..##",
            "##..##################..##",
            "##..##################..##",
            "#.....##############.....#",
            "#.<.........^.........C..#",
            "#.....##############.....#",
            "##########################"
        };

        public string Name => "Cinderhold pump gallery";
        public int Priority => 1000;

        public bool BuildZone(Zone zone, EntityFactory factory, Random rng)
        {
            if (zone.ZoneID != Gallery) return false;
            for (int y = 0; y < Zone.Height; y++)
            for (int x = 0; x < Zone.Width; x++)
            {
                int px = x - Left, py = y - Top;
                char mark = py >= 0 && py < Plan.Length && px >= 0 && px < Plan[py].Length ? Plan[py][px] : '#';
                var terrain = factory.CreateEntity(mark == '#' ? "SandstoneWall" : "StoneFloor");
                if (terrain == null || !zone.AddEntity(terrain, x, y)) return false;
                if (mark == '^')
                {
                    var plate = factory.CreateEntity("SpikeTrap");
                    if (plate == null) return false;
                    plate.GetPart<ExaminablePart>().Text = "Iron points gleam through a pressure plate. An arrow scratched into its rim points miners toward the dry northern drift.";
                    if (!zone.AddEntity(plate, x, y)) return false;
                }
                if (mark == '<')
                {
                    var ladder = factory.CreateEntity("StairsUp");
                    if (ladder == null) return false;
                    ladder.GetPart<RenderPart>().DisplayName = "pump service ladder";
                    ladder.GetPart<ExaminablePart>().Text = "Iron rungs lead up to the pump even when the water rises. Press < at the foot of the ladder or beside it. A brass plate points north for the dry way to the tool crib and warns of spikes in the east crosscut.";
                    if (!zone.AddEntity(ladder, x, y)) return false;
                }
                if (mark == 'C')
                {
                    var crib = factory.CreateEntity("Crate");
                    var tool = factory.CreateEntity("Hatchet");
                    if (crib == null || tool == null || !crib.GetPart<ContainerPart>().AddExactItem(tool)) return false;
                    crib.GetPart<RenderPart>().DisplayName = "crew tool crib";
                    crib.GetPart<ExaminablePart>().Text = "The crew marked this rack for a timber hatchet, released for village woodcutting. Open the crib from beside it to take what is inside.";
                    if (!zone.AddEntity(crib, x, y)) return false;
                }
            }
            return true;
        }

        internal static string CribLead(Zone gallery)
        {
            // Reading the pump before the first descent must not generate the mine.
            if (gallery == null) return "The crew kept one timber hatchet in the east tool crib.";
            var bay = gallery.GetCell(Left + Plan[LandingY - Top].IndexOf('C'), LandingY);
            bool stocked = bay.Objects.Any(obj => obj.BlueprintName == "Crate"
                && obj.GetPart<ContainerPart>()?.Contents.Any(item => item?.BlueprintName == "Hatchet") == true);
            return stocked ? "The crew kept one timber hatchet in the east tool crib."
                : "The east passage ends at the old tool bay.";
        }

        public static string ArrivalHint(Zone gallery)
        {
            string route = CribLead(gallery) + " The dry passage north leads around the crosscut.";
            return gallery.GetReadOnlyEntitiesWithPart<SpikeTrapTriggerPart>().Count > 0
                ? route + " A spike plate guards the short way east."
                : route;
        }

        public static bool IsPump(Entity entity)
        {
            var site = entity?.GetPart<PlaceSiteObjectPart>();
            return entity?.SpatialZone?.ZoneID == Town && entity.BlueprintName == "MinePump"
                && site?.Place == "Cinderhold" && site.SiteId == "Pump";
        }

        static bool IsDrained(OverworldZoneManager world)
            => world.SettlementManager.HasCondition(Town, "Cinderhold.Sealed")
                || world.SettlementManager.TryGetExistingSite(Town, "Pump", out var site) && site.Stage >= RepairStage.TemporarilyPurified;

        public static string LadderHint(Entity pump)
        {
            if (!IsPump(pump)) return null;
            var world = WorldLocationContext.For(pump.SpatialZone);
            if (world == null) return null;
            return IsDrained(world) ? "Dry service ladder. Press > beside the pump to descend."
                : "Ladder flooded. Mend, patch or seal the seep.";
        }

        public static bool TryUse(Entity actor, Zone zone, bool down, ZoneManager manager, out ZoneTransitionResult result)
        {
            result = default;
            if (!(manager is OverworldZoneManager world) || world.ActiveZone != zone) return false;
            var cell = zone.GetEntityCell(actor);
            if (cell == null) return false;

            if (down && zone.ZoneID == Town)
            {
                // Standing on an existing natural stair still uses that stair.
                foreach (var here in cell.Objects) if (here.HasPart<StairsDownPart>()) return false;
                Entity pump = null;
                foreach (var candidate in zone.GetReadOnlyEntitiesWithPart<PlaceSiteObjectPart>())
                {
                    var p = zone.GetEntityCell(candidate);
                    if (IsPump(candidate) && Math.Abs(p.X - cell.X) <= 1 && Math.Abs(p.Y - cell.Y) <= 1) { pump = candidate; break; }
                }
                if (pump == null) return false;
                if (!IsDrained(world)) { result.ErrorReason = "Water covers the ladder. Mend or patch the pump, or have the seep sealed."; return true; }
                var gallery = manager.GetZone(Gallery);
                if (gallery == null) { result.ErrorReason = "You cannot reach the service landing."; return true; }
                result = Move(actor, zone, gallery, LandingX, LandingY);
                if (result.Success)
                {
                    var pumpCell = zone.GetEntityCell(pump);
                    manager.RegisterConnection(new ZoneConnection { SourceZoneID = Town, SourceX = pumpCell.X, SourceY = pumpCell.Y,
                        TargetZoneID = Gallery, TargetX = LandingX, TargetY = LandingY, Type = Ladder });
                }
                return true;
            }
            if (down || zone.ZoneID != Gallery || Math.Abs(cell.X - LandingX) > 1 || Math.Abs(cell.Y - LandingY) > 1) return false;
            foreach (var link in manager.GetConnections(Gallery))
            {
                if (link.Type != Ladder || link.SourceZoneID != Town || link.TargetZoneID != Gallery) continue;
                var surface = manager.GetZone(Town);
                if (surface != null) result = Move(actor, zone, surface, link.SourceX, link.SourceY, beside: true);
                if (!result.Success && result.ErrorReason == null) result.ErrorReason = "The upper landing is blocked.";
                return true;
            }
            result.ErrorReason = "The upper end of this ladder is missing.";
            return true;
        }

        static ZoneTransitionResult Move(Entity actor, Zone from, Zone to, int x, int y, bool beside = false)
        {
            if (beside || !ZoneTransitionSystem.CanArriveUnoccupied(to, actor, x, y))
                (x, y) = ZoneTransitionSystem.FindAdjacentPassableCell(to, actor, x, y, requireUnoccupiedBody: true);
            if (x < 0 || !from.TryTransferEntityTo(actor, to, x, y))
                return new ZoneTransitionResult { ErrorReason = "Someone or something blocks the service landing." };
            ZoneTransitionSystem.TransitPartyMembers(actor, from, to, x, y);
            return new ZoneTransitionResult { Success = true, NewZone = to, NewPlayerX = x, NewPlayerY = y };
        }
    }
}
