using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string ProduceMarker = "Morrowfast.ProducePorch";

        public bool HasProducePorch { get; private set; }
        public bool HasBuildingBlocks => HasSkycup || HasProducePorch || HasFarmstead || HasWaypost || HasLarkspur || HasDroversYard;

        // A retaining course on the west bank follows the bend upstream of
        // the bridge. Its southern lip stops short of Nell's entire haul lane.
        static bool InPorch(int x, int y) => y switch
        {
            7 => x >= 12 && x <= 17,
            8 => x >= 12 && x <= 18,
            9 => x >= 12 && x <= 19,
            10 or 11 => x >= 12 && x <= 20,
            12 => x >= 13 && x <= 18,
            _ => false
        };

        static bool BankTurf(Cell c, Entity e)
            => c.ParentZone.ZoneID == MorrowfastSceneRuntime.ZoneID && !c.IsInterior &&
               c.Objects.Count == 1 && c.Objects[0] == e && e?.BlueprintName == "TepuiStone" &&
               e.ID == $"morrowfast-terrain:{c.X}:{c.Y}" && e.HasTag(MorrowfastSceneRuntime.TerrainTag) &&
               !e.HasTag("Solid") && !e.HasTag("Wall") && !e.HasTag("Creature") && !e.HasTag("Plantable") &&
               e.GetPart<PhysicsPart>() is { Solid: false } && !e.HasPart<LiquidPoolPart>();

        internal static bool ProduceFoundation(Cell c, Entity e)
            => InPorch(c.X, c.Y) && e?.GetIntProperty(ProduceMarker) == 1 && BankTurf(c, e);

        // Only called at the end of fresh generation. Never from the scene
        // migration path, which must also work for a previously visited town.
        internal void FinishProducePorch(EntityFactory factory)
        {
            if (UpperLayout != null || !MorrowfastSceneRuntime.IsActive(this) ||
                !GetCell(22,14).Objects.Exists(e => e.HasPart<WestBankProduceOrderPart>())) return;

            var plan = new UpperLevelLayout();
            var bases = new List<Entity>();
            var road = GetCell(21,14);
            if (road.BlocksMovement()) return;
            var before = SurfaceReach(road, dry:true, groundOnly:true);
            // This authored scene reserves *all* 2,000 terrain cells against
            // procedural population. Keep every reservation. Distinguish its
            // empty turf from authored object footprints and bridge supports.
            var occupied = new HashSet<(int,int)>();
            foreach (var owner in MorrowfastSceneDefinition.Load().owners)
            {
                occupied.Add((owner.anchorX,owner.anchorY));
                foreach (var p in owner.footprint) occupied.Add((p.x,p.y));
                foreach (var p in owner.bridgeSupport) occupied.Add((p.x,p.y));
            }
            bool Vacant(Cell c) => before.Contains(c) && !occupied.Contains((c.X,c.Y)) &&
                c.Objects.Count == 1 && BankTurf(c,c.Objects[0]);
            for (int y=7; y<=12; y++)
            for (int x=12; x<=20; x++)
            {
                if (!InPorch(x,y)) continue;
                var c = GetCell(x,y);
                if (!Vacant(c) || !plan.TryAddSurface(x,y,UpperSupport.Solid)) return;
                bases.Add(c.Objects[0]);
            }
            if (!Vacant(GetCell(15,13)) || !Vacant(GetCell(15,14)) ||
                !Vacant(GetCell(21,10)) || !Vacant(GetCell(22,10)) ||
                !plan.TryAddStair(15,13,15,12) || !plan.TryAddStair(21,10,20,10) ||
                !InstallUpperLevel(plan,false,bases)) return;

            var placed = new List<Entity>();
            bool keep = false;
            const WalkLevel top = WalkLevel.Upper;
            bool Place(Entity e,int x,int y)
            {
                if (e == null || !AddEntity(e,x,y,top)) return false;
                placed.Add(e);
                return true;
            }
            try
            {
                var low = SurfaceReach(road, dry:true, groundOnly:true);
                foreach (var c in before)
                    if (!c.IsFoundation && !low.Contains(c)) return;

                var crate = factory.CreateEntity("Crate");
                if (crate?.GetPart<ContainerPart>()?.Contents.Count != 0 ||
                    crate.GetPart<RenderPart>() is not RenderPart label) return;
                label.DisplayName = "produce crate";
                if (crate.GetPart<ExaminablePart>() is ExaminablePart look)
                    look.Text = "A dry place to leave produce. Pell buys hearthbulbs at the counter by the bridge.";
                if (!BuildingBlocks.Room(factory,12,7,Place,
                    "######",
                    "#oooo#",
                    "#ommo#",
                    "#oooo|",
                    "###-##") ||
                    !Place(crate,15,9)) return;

                // Check the completed structure from each landing on its own,
                // including access to the box and the covered sorting floor.
                foreach (var landing in new[] { GetCell(15,12,top), GetCell(20,10,top) })
                {
                    if (landing.BlocksMovement()) return;
                    var reach = SurfaceReach(landing, sameLevel:true);
                    foreach (var c in UpperCells)
                        if (!c.BlocksMovement() && !reach.Contains(c)) return;
                    var work = GetCell(15,10,top);
                    if (!reach.Contains(work) || !ShadePart.CoversFromAbove(this,work)) return;
                }
                foreach (var e in bases) e.SetIntProperty(ProduceMarker,1);
                RegisterSurfaceAccess(plan, produce:true);
                foreach (var p in surfaceAccess) GenReservedCells.Add(p);
                keep = true;
                Diag.Record("worldgen","WestBankPorchOpened",payload:new { zoneId=ZoneID, cells=plan.Count });
            }
            finally
            {
                if (!keep)
                {
                    foreach (var item in placed) RemoveEntity(item);
                    RemoveUnoccupiedSurface(plan);
                }
            }
        }
    }
}
