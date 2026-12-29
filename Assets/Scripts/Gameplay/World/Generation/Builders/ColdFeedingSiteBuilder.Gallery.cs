using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public sealed partial class ColdFeedingSiteBuilder
    {
        // Deliberate depth-twelve content: at most one 19x5 natural-stone
        // gallery, one new ordinary finite ice deposit and one loose bone.
        // Existing sources, other actors and reservations are never consumed.
        // Two walk-in steps leave more of the finite diversion for work; ordinary
        // wandering and competing prey can still close the opening.
        sealed class GalleryPlan
        {
            public Captured hunter;
            public Cell staging,work,perch,landing,source;
            public List<(Cell cell,Entity owner)> originals;
            public HashSet<Cell> footprint;
            public List<Cell> approach,withdrawal,exit;
            public Entity stairs;public StairsUpPart stairPart;
        }
        static readonly (int x,int y)[] GalleryDirections={(1,0),(0,1),(-1,0),(0,-1)};
        bool TryGallery(Zone zone,Captured[] hunters,out string reason)
        {
            reason="no-gallery-geometry";
            if(WorldMap.FromZoneID(zone.ZoneID).z!=12){reason="gallery-depth-excluded";return false;}
            var materials=SolidEarthBuilder.GetMaterialsForDepth(12);
            if(!factory.Blueprints.ContainsKey(materials.floorBP)||!factory.Blueprints.ContainsKey("IceSheet"))
            {reason="missing-gallery-content";return false;}
            var natural=new Entity[Zone.Width,Zone.Height];
            for(int y=2;y<Zone.Height-2;y++)for(int x=2;x<Zone.Width-2;x++)
                natural[x,y]=NaturalOwner(zone,zone.GetCell(x,y),materials.wallBP,materials.floorBP);
            GalleryPlan plan=null;
            for(int y=2;y<Zone.Height-2&&plan==null;y++)for(int x=2;x<Zone.Width-2&&plan==null;x++)
            foreach(var direction in GalleryDirections)
            {
                int px=-direction.y,py=direction.x;
                Cell At(int u,int v)=>zone.GetCell(x+direction.x*u+px*v,y+direction.y*u+py*v);
                var originals=new List<(Cell cell,Entity owner)>();bool valid=true;
                for(int u=0;u<19&&valid;u++)for(int v=-2;v<=2;v++)
                {
                    var cell=At(u,v);
                    if(cell==null||cell.X<2||cell.Y<2||cell.X>=Zone.Width-2||cell.Y>=Zone.Height-2||natural[cell.X,cell.Y]==null)
                    {valid=false;break;}
                    originals.Add((cell,natural[cell.X,cell.Y]));
                }
                if(!valid){Rejected("gallery-natural-footprint");continue;}
                foreach(var hunter in hunters)
                {
                    var proposed=new GalleryPlan{hunter=hunter,staging=At(0,0),work=At(2,0),perch=At(11,0),landing=At(18,-2),source=At(2,1),
                        originals=originals,footprint=new HashSet<Cell>(originals.Select(p=>p.cell)),
                        approach=Enumerable.Range(1,2).Select(u=>At(u,0)).ToList()};
                    proposed.withdrawal=new List<Cell>();int wx=proposed.perch.X,wy=proposed.perch.Y;
                    while(wx!=proposed.landing.X||wy!=proposed.landing.Y)
                    {wx+=Math.Sign(proposed.landing.X-wx);wy+=Math.Sign(proposed.landing.Y-wy);proposed.withdrawal.Add(zone.GetCell(wx,wy));}
                    if(!OtherSoundHuntersClear(zone,hunter.owner,proposed.staging,proposed.approach))
                    {Rejected("gallery-other-hearing");continue;}
                    proposed.exit=GalleryExit(zone,proposed);
                    if(proposed.exit==null){Rejected("gallery-exit");continue;}
                    proposed.stairs=proposed.exit.Last().Objects.First(e=>e.HasPart<StairsUpPart>());proposed.stairPart=proposed.stairs.GetPart<StairsUpPart>();
                    plan=proposed;break;
                }
                if(plan!=null)break;
            }
            if(plan==null)return false;
            // Constructors and ObjectCreated hooks finish before any terrain,
            // actor, item or reservation is changed by this builder.
            var floors=new List<(Cell cell,Entity owner)>();
            foreach(var old in plan.originals.Where(p=>p.owner.BlueprintName==materials.wallBP))
            {
                var floor=factory.CreateEntity(materials.floorBP);
                if(!NewNaturalFloor(floor,materials.floorBP)){reason="invalid-gallery-floor";return false;}
                floors.Add((old.cell,floor));
            }
            var ice=factory.CreateEntity("IceSheet");var bone=factory.CreateEntity("Bone");
            var physics=bone?.GetPart<PhysicsPart>();
            if(ice==null||ice.BlueprintName!="IceSheet"||ice.SpatialZone!=null||!SingleAnchorBody(ice)||ScraperPart.RimeElement(ice)==null||ice.HasPart<SourceStockPart>()
                ||ice.GetPart<PhysicsPart>().InInventory!=null||ice.GetPart<PhysicsPart>().Equipped!=null
                ||bone==null||bone.BlueprintName!="Bone"||bone.SpatialZone!=null||!SingleAnchorBody(bone)||physics is not {Takeable:true,Solid:false}
                ||physics.ParentEntity!=bone||physics.InInventory!=null||physics.Equipped!=null
                ||(bone.GetPart<StackerPart>()?.StackCount??1)!=1||!ClatteringPart.CanSoundOnLanding(bone)
                ||!HandlingService.IsThrowable(bone)||HandlingService.GetThrowStrengthRequirement(bone)>3)
            {reason="invalid-gallery-content";return false;}
            var identities=new HashSet<string>(zone.GetReadOnlyEntities().Select(e=>e.ID),StringComparer.Ordinal);
            if(floors.Select(p=>p.owner).Concat(new[]{ice,bone}).Any(e=>string.IsNullOrEmpty(e.ID)||!identities.Add(e.ID)))
            {reason="invalid-gallery-identities";return false;}
            if(!floors.All(p=>NewNaturalFloor(p.owner,materials.floorBP))
                ||!GalleryCurrent(zone,plan,materials.wallBP,materials.floorBP))
            {reason="gallery-changed-before-placement";return false;}
            var removed=new List<(Cell cell,Entity owner)>();var added=new List<Entity>();var reservations=new List<(int x,int y)>();
            bool committed=false;reason="gallery-placement-refused";
            try
            {
                foreach(var old in plan.originals.Where(p=>p.owner.BlueprintName==materials.wallBP))
                {removed.Add(old);if(!zone.RemoveEntity(old.owner))return false;}
                foreach(var floor in floors)
                {added.Add(floor.owner);if(!zone.AddEntity(floor.owner,floor.cell.X,floor.cell.Y))return false;}
                added.Add(ice);if(!zone.AddEntity(ice,plan.source.X,plan.source.Y))return false;
                added.Add(bone);if(!zone.AddEntity(bone,plan.staging.X,plan.staging.Y))return false;
                if(!zone.CanPlaceFootprint(plan.hunter.owner,plan.perch.X,plan.perch.Y)
                    ||!zone.MoveEntity(plan.hunter.owner,plan.perch.X,plan.perch.Y))return false;
                foreach(var cell in plan.footprint.Concat(plan.exit))
                    if(zone.GenReservedCells.Add((cell.X,cell.Y)))reservations.Add((cell.X,cell.Y));
                placedBone=bone;Placement=new SiteReceipt(ice,plan.hunter.owner,bone,plan.work,plan.staging,plan.perch,plan.landing,
                    plan.approach,plan.withdrawal,plan.exit);LastReason="gallery-placed";committed=true;
                if(Diag.IsChannelEnabled("worldgen"))Diag.Record("worldgen","ColdFeedingGalleryPlaced",plan.hunter.owner,bone,
                    new{zone=zone.ZoneID,source=ice.ID,addedFiniteDeposit=true,capacity=SourceStockPart.CapacityFor(zone,ice),
                        carvedWalls=removed.Count,footprintCells=plan.footprint.Count,exitSteps=plan.exit.Count,
                        work=new{x=plan.work.X,y=plan.work.Y},staging=new{x=plan.staging.X,y=plan.staging.Y},
                        perch=new{x=plan.perch.X,y=plan.perch.Y},landing=new{x=plan.landing.X,y=plan.landing.Y},
                        otherLandingListeners=OtherSoundHuntersInRange(zone,plan.hunter.owner,plan.landing).Select(e=>e.ID).ToArray(),
                        landingExclusivityGuaranteed=false,exitSafetyGuaranteed=false});
                return true;
            }
            finally
            {
                if(!committed)
                {
                    if(zone.GetEntityCell(plan.hunter.owner)==plan.perch)
                        zone.MoveEntity(plan.hunter.owner,plan.hunter.original.X,plan.hunter.original.Y);
                    foreach(var owner in added)if(owner.SpatialZone==zone)zone.RemoveEntity(owner);
                    foreach(var old in removed)if(old.owner.SpatialZone==null)zone.AddEntity(old.owner,old.cell.X,old.cell.Y);
                    foreach(var p in reservations)zone.GenReservedCells.Remove(p);
                }
            }
        }
        static bool NaturalPartOwner(Entity owner,string wall,string floor)
            =>owner!=null&&(owner.BlueprintName==wall||owner.BlueprintName==floor)&&(owner.HasTag("Terrain")||owner.HasTag("Wall"))
                &&!owner.HasTag("Creature")&&!owner.HasTag("Owned")&&!owner.HasTag("QuestItem")&&!owner.HasTag("Unique")
                &&!owner.HasPart<SpatialFootprintPart>()&&!owner.HasPart<StairsUpPart>()&&!owner.HasPart<StairsDownPart>()
                &&!owner.HasPart<LiquidPoolPart>()&&!owner.HasPart<GasPoolPart>()&&!owner.HasPart<TileStateSourcePart>()
                &&!owner.HasPart<TriggerOnStepPart>()&&!owner.HasEffect<BurningEffect>()
                &&!owner.HasPart<SourceStockPart>()&&!owner.HasPart<ContainerPart>()&&!owner.HasPart<InventoryPart>()&&!owner.HasPart<HarvestablePart>()
                &&owner.GetPart<PhysicsPart>() is {Takeable:false} physics&&physics.ParentEntity==owner
                &&physics.InInventory==null&&physics.Equipped==null&&owner.GetPart<RenderPart>() is {Visible:true};
        static Entity NaturalOwner(Zone zone,Cell cell,string wall,string floor)
        {
            if(cell==null||cell.IsInterior||zone.TileState.Has(cell.X,cell.Y)||zone.GenReservedCells.Contains((cell.X,cell.Y))
                ||cell.Objects.Count!=1||cell.Occupants.Count!=1)return null;
            var owner=cell.Objects[0];
            return NaturalPartOwner(owner,wall,floor)&&owner.SpatialZone==zone&&zone.GetEntityCell(owner)==cell
                &&(owner.BlueprintName==wall?owner.HasTag("Wall")&&owner.GetPart<PhysicsPart>().Solid
                    :owner.HasTag("Terrain")&&!owner.GetPart<PhysicsPart>().Solid&&!owner.HasTag("Solid"))?owner:null;
        }
        static bool NewNaturalFloor(Entity floor,string blueprint)=>NaturalPartOwner(floor,blueprint,blueprint)
            &&floor.SpatialZone==null&&floor.HasTag("Terrain")&&!floor.HasTag("Solid")&&floor.GetPart<PhysicsPart>().Solid==false;
        static bool ProjectedPassable(Zone zone,GalleryPlan p,Cell cell)
            =>cell!=null&&cell!=p.perch&&cell!=p.source&&(p.footprint.Contains(cell)
                ||(cell.Occupants.Any(e=>e.HasTag("Terrain"))&&zone.CanPlaceFootprint(p.hunter.owner,cell.X,cell.Y,ignoring:p.hunter.owner)));
        static List<Cell> GalleryExit(Zone zone,GalleryPlan p)
        {
            var queue=new Queue<Cell>();var previous=new Dictionary<Cell,Cell>{{p.work,null}};var depths=new Dictionary<Cell,int>{{p.work,0}};
            queue.Enqueue(p.work);
            while(queue.Count>0)
            {
                var cell=queue.Dequeue();
                if(!p.footprint.Contains(cell)&&cell.Objects.Any(e=>e.HasPart<StairsUpPart>()))
                {var result=new List<Cell>();for(var at=cell;at!=p.work;at=previous[at])result.Add(at);result.Reverse();return result;}
                if(depths[cell]>=18)continue;
                foreach(var direction in Directions)
                {
                    var next=zone.GetCell(cell.X+direction.x,cell.Y+direction.y);
                    if(next==null||previous.ContainsKey(next)||!ProjectedPassable(zone,p,next))continue;
                    previous[next]=cell;depths[next]=depths[cell]+1;queue.Enqueue(next);
                }
            }
            return null;
        }
        bool GalleryCurrent(Zone zone,GalleryPlan p,string wall,string floor)
            =>Current(p.hunter,zone)&&p.originals.All(old=>NaturalOwner(zone,old.cell,wall,floor)==old.owner)
                &&OtherSoundHuntersClear(zone,p.hunter.owner,p.staging,p.approach)
                &&p.exit.All(cell=>ProjectedPassable(zone,p,cell))&&p.stairs.SpatialZone==zone
                &&zone.GetEntityCell(p.stairs)==p.exit.Last()&&p.exit.Last().Objects.Contains(p.stairs)
                &&p.stairs.GetPart<StairsUpPart>()==p.stairPart&&p.stairPart?.ParentEntity==p.stairs;
    }
}
