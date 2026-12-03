using System.Collections;
using System.Linq;
using CavesOfOoo.Core;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        void WestBridgeFieldRecord(string stage, int startTick, Entity frame = null)
        {
            var pack = Player.GetPart<InventoryPart>();
            var gear = pack.Objects.Concat(pack.GetAllEquipped()).Distinct();
            var cell = Zone.GetEntityCell(Player);
            _observations.Add(new {
                phase = "west-bridge-field", stage, tick = Tick, elapsed = Tick - startTick,
                localInputs = _localInputs, zone = Zone.ZoneID, x = cell?.X, y = cell?.Y,
                hp = Player.GetStatValue("Hitpoints"), drams = TradeSystem.GetDrams(Player),
                boards = Packed("SalvagedTimber"), tonics = Packed("HealingTonic"),
                toolsAndStock = gear.Where(e => e.BlueprintName == "Hatchet" || e.BlueprintName == "SalvagedTimber"
                    || e.BlueprintName == "CampBox" || e.BlueprintName == "ChoirIron" || e.BlueprintName == "PeatMalletHeadComponent")
                    .Select(e => new { id = e.ID, blueprint = e.BlueprintName, units = Units(e) }).ToArray(),
                source = frame?.ID, originalFrameOnGround = frame?.SpatialZone?.GetEntityCell(frame) != null,
                wildlife = cell == null ? null : Zone.GetReadOnlyEntities().Where(e => e != Player && e.HasPart<BrainPart>()
                        && !e.HasTag("Humanoid") && SpatialQuery.Distance(Zone, Player, e) <= 10)
                    .OrderBy(e => SpatialQuery.Distance(Zone, Player, e)).Take(8)
                    .Select(e => new { id = e.ID, blueprint = e.BlueprintName, position = Zone.GetEntityPosition(e).ToString(),
                        hp = e.GetStatValue("Hitpoints"), hostile = FactionManager.IsHostile(e, Player),
                        targetingTraveler = e.GetPart<BrainPart>().Target == Player, visible = Zone.GetEntityCell(e)?.IsVisible }).ToArray()
            });
        }

        void WestBridgeFieldStopped(string check, string reason, int started, Entity frame = null)
        {
            _westBridgeStop = _westBridgeStop ?? reason;
            WestBridgeFieldRecord(_westBridgeStop, started, frame);
            if (Manager.CachedZones.TryGetValue(WorldMap.ToZoneID(3, 6, 0), out var town))
            {
                var seller = town.GetReadOnlyEntities().FirstOrDefault(e => e.ID == "morrowfast-owner:southwest-craftsperson"
                    && e.BlueprintName == "MorrowfastOrrit");
                var stock = seller?.GetPart<InventoryPart>()?.Objects.Where(e => e.BlueprintName == "SalvagedTimber")
                    .Select(e => new { id = e.ID, units = Units(e) }).ToArray();
                _observations.Add(new { phase = "field-interruption-market-alternative", seller = seller?.ID,
                    position = seller == null ? null : town.GetEntityPosition(seller).ToString(), stockedBoards = stock,
                    source = "observer read of retained merchant pack, no trade on this arm" });
            }
            Check(check, false);
        }

        IEnumerator WestBridgeFieldArm()
        {
            const string harvested = "west_bridge_field_original_harvest";
            const string returned = "west_bridge_field_boxed_return";
            var originalTown = Zone;
            int started = Tick, startX = At.X, startY = At.Y, purse = TradeSystem.GetDrams(Player);
            var pack = Player.GetPart<InventoryPart>();
            var hatchet = pack.Objects.Concat(pack.GetAllEquipped()).Distinct().FirstOrDefault(e => e.ID == "10179" && e.BlueprintName == "Hatchet");
            var board = pack.Objects.FirstOrDefault(e => e.ID == "28420" && e.BlueprintName == "SalvagedTimber");
            WestBridgeFieldRecord("depart from the earned Tine traveler's loading square", started);
            if (Zone.ZoneID != WorldMap.ToZoneID(3, 6, 0) || startX != 21 || startY != 14 || hatchet == null
                || board == null || Packed("SalvagedTimber") != 1 || Packed("CampBox") != 0)
            { WestBridgeFieldStopped(harvested, "original board, hatchet or west loading square unavailable", started); yield break; }

            yield return WestBridgeWalk(0, 11, "field-west-town-edge");
            if (_westBridgeStop != null || At.X != 0 || At.Y != 11)
            { WestBridgeFieldStopped(harvested, "could not reach the town's west edge", started); yield break; }
            WestBridgeFieldRecord("at town boundary before western crossing", started);
            yield return Paid(Tap(Direction(-1, 0)), "local", "west-bridge-into-allotment");
            if (Zone == originalTown || Zone.ZoneID != RepairCultivationSite.ZoneID)
            { WestBridgeFieldStopped(harvested, "westward local crossing did not enter the neighboring field", started); yield break; }
            var field = Zone;
            var frame = field.GetCell(66, 11).Objects.FirstOrDefault(e => e.ID == "7188" && e.BlueprintName == "RepairTimberPile"
                && e.GetProperty(RepairCultivationSite.RoleKey) == "timber");
            WestBridgeFieldRecord("physical west crossing and actual field arrival", started, frame);
            if (frame == null)
            { WestBridgeFieldStopped(harvested, "retained fallen frame absent on arrival", started); yield break; }
            yield return WestBridgeApproach(frame, "field-fallen-frame");
            if (_westBridgeStop != null || SpatialQuery.Distance(field, Player, frame) > 1
                || !InventorySystem.GetActions(Player, frame).Any(a => a.Command == "Harvest" && !a.IsDisabled))
            { WestBridgeFieldStopped(harvested, "the reachable original frame did not offer dismantling with the earned hatchet", started, frame); yield break; }
            WestBridgeFieldRecord("before dismantling", started, frame);
            yield return Paid(WorldAction(frame, "Harvest"), "local", "west-bridge-dismantle-original-field-frame");
            bool gotBoards = field.GetEntityCell(frame) == null && CountGraphId(frame.ID) == 0
                && Packed("SalvagedTimber") == 5 && pack.Objects.Contains(board) && Owns(Player, hatchet);
            WestBridgeFieldRecord("after dismantling", started, frame);
            if (!gotBoards)
            { WestBridgeFieldStopped(harvested, "original frame or four added boards did not match the harvest", started, frame); yield break; }
            Check(harvested, true);
            yield return Capture("west-bridge-field-boards");

            yield return WestBridgeWalk(79, 11, "field-east-allotment-edge");
            if (_westBridgeStop != null || At.X != 79 || At.Y != 11)
            { WestBridgeFieldStopped(returned, "could not return to the eastern field boundary", started, frame); yield break; }
            yield return Paid(Tap(Direction(1, 0)), "local", "west-bridge-return-to-town-on-foot");
            WestBridgeFieldRecord("physical east crossing and actual town arrival", started, frame);
            if (Zone != originalTown)
            { WestBridgeFieldStopped(returned, "eastward crossing did not return to the original town", started, frame); yield break; }
            yield return WestBridgeWalk(startX, startY, "field-return-to-loading-square");
            if (_westBridgeStop != null || At.X != startX || At.Y != startY)
            { WestBridgeFieldStopped(returned, "could not return the boards to the original loading square", started, frame); yield break; }
            yield return WestBridgeCraftBox("field");
            bool boxed = _westBridgeStop == null && At.X == startX && At.Y == startY && Zone == originalTown
                && pack.Objects.Any(e => e.ID == _westBridgeBoxId && e.BlueprintName == "CampBox")
                && Packed("SalvagedTimber") == 1 && Owns(Player, hatchet) && TradeSystem.GetDrams(Player) == purse;
            WestBridgeFieldRecord("back at loading square after box recipe", started, frame);
            if (!boxed)
            { WestBridgeFieldStopped(returned, "camp box, spare board, original hatchet or purse did not survive the return", started, frame); yield break; }
            WestBridgeObserve("field box and spare board returned");
            Check(returned, true);
            yield return Capture("west-bridge-field-boxed-return");
        }
    }
}
