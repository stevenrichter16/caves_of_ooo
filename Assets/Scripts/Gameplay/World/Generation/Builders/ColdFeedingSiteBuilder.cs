using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>One optional cold feeding place using an exact native population
    /// roll. Existing deposits come first; explicit depth-twelve galleries add
    /// bounded ordinary content. No extra hunter, AI rewrite or shared random draw.</summary>
    public sealed partial class ColdFeedingSiteBuilder : IZoneBuilder
    {
        public string Name=>"ColdFeedingSite";
        public int Priority=>4050;
        readonly EntityFactory factory;
        readonly bool allowGallery;
        readonly List<Captured> captured=new List<Captured>();
        Entity placedBone;
        Dictionary<string,int> rejections;
        static readonly (int x,int y)[] Directions={(1,0),(0,1),(-1,0),(0,-1),(1,1),(-1,1),(-1,-1),(1,-1)};
        sealed class Captured
        {
            public Zone zone;public Entity owner;public Cell original;
            public PhysicsPart physical;public BrainPart brain;public HuntsBySoundPart hearing;
        }
        sealed class Plan
        {
            public Entity source,holder;public Cell sourceCell;public ProofingElement element;public Captured hunter;
            public Cell work,bone,perch,landing;
            public List<Cell> approach,withdraw,exit;
            public HashSet<(int x,int y)> protect;
        }
        /// <summary>Transient diagnostics only. Saved world owners carry the site;
        /// this receipt grants no gameplay or later generation authority.</summary>
        public sealed class SiteReceipt
        {
            public readonly Entity Source,Hunter,Bone;
            public readonly Cell Work,Staging,Perch,Landing;
            public readonly IReadOnlyList<Cell> Approach,Withdrawal,Exit;
            internal SiteReceipt(Entity source,Entity hunter,Entity bone,Cell work,Cell staging,Cell perch,Cell landing,
                List<Cell> approach,List<Cell> withdrawal,List<Cell> exit)
            {Source=source;Hunter=hunter;Bone=bone;Work=work;Staging=staging;Perch=perch;Landing=landing;Approach=approach;Withdrawal=withdrawal;Exit=exit;}
        }
        public SiteReceipt Placement{get;private set;}
        public string LastReason{get;private set;}
        public ColdFeedingSiteBuilder(EntityFactory factory,bool allowGallery=false){this.factory=factory;this.allowGallery=allowGallery;}

        internal void RecordNativePlacement(Zone zone,Entity owner,int x,int y)
        {
            if(zone==null||owner?.BlueprintName!="PaleStalker"||zone.GetEntityCell(owner)!=zone.GetCell(x,y))return;
            captured.Add(new Captured{zone=zone,owner=owner,original=zone.GetCell(x,y),physical=owner.GetPart<PhysicsPart>(),
                brain=owner.GetPart<BrainPart>(),hearing=owner.GetPart<HuntsBySoundPart>()});
        }
        bool Current(Captured c,Zone zone)=>zone!=null&&c.zone==zone&&c.owner?.BlueprintName=="PaleStalker"&&c.original!=null
            &&c.owner.SpatialZone==zone&&zone.GetCell(c.original.X,c.original.Y)==c.original
            &&zone.GetEntityCell(c.owner)==c.original&&c.original.Objects.Contains(c.owner)
            &&c.owner.GetPart<PhysicsPart>()==c.physical&&c.physical?.ParentEntity==c.owner&&c.physical.InInventory==null&&c.physical.Equipped==null
            &&c.owner.GetPart<BrainPart>()==c.brain&&c.brain?.ParentEntity==c.owner&&c.brain.SightRadius==10
            &&c.brain.Target==null&&c.brain.GoalCount==0&&c.brain.PartyLeader==null&&c.brain.Wanders&&c.brain.WandersRandomly
            &&c.owner.GetPart<HuntsBySoundPart>()==c.hearing&&c.hearing?.ParentEntity==c.owner
            &&!c.owner.HasPart<SpatialFootprintPart>()&&!CombatSystem.IsDeathHandled(c.owner)
            &&c.owner.GetStatValue("Hitpoints")>0&&!c.owner.HasTag("Player")&&!c.owner.HasTag("Owned")&&!c.owner.HasTag("Pet")
            &&!c.owner.HasTag("QuestItem")&&!c.owner.HasTag("Unique")&&!zone.GenReservedCells.Contains((c.original.X,c.original.Y))
            &&zone.GetReadOnlyEntities().Count(e=>e.ID==c.owner.ID)==1;

        public bool BuildZone(Zone zone,EntityFactory suppliedFactory,Random rng)
        {
            Placement=null;rejections=Diag.IsChannelEnabled("worldgen")?new Dictionary<string,int>():null;
            var candidates=captured.Where(c=>Current(c,zone)).OrderBy(c=>c.original.Y).ThenBy(c=>c.original.X)
                .ThenBy(c=>c.owner.ID,StringComparer.Ordinal).ToArray();captured.Clear();
            if(zone==null||factory==null||suppliedFactory!=factory)return NoFit(zone,"wrong-zone-or-factory");
            if(placedBone!=null&&zone.GetEntityCell(placedBone)!=null)return NoFit(zone,"already-placed");
            if(candidates.Length==0)return NoFit(zone,"no-native-stalker");
            if(!factory.Blueprints.ContainsKey("Bone"))return NoFit(zone,"missing-bone-content");
            var sources=zone.GetReadOnlyEntities().Where(e=>(e.BlueprintName=="IceSheet"||e.BlueprintName=="FrostVent")
                &&e.SpatialZone==zone&&zone.GetEntityCell(e) is { } at&&at.Objects.Contains(e)
                &&!zone.GenReservedCells.Contains((at.X,at.Y))&&ScraperPart.RimeElement(e)!=null).OrderBy(e=>zone.GetEntityCell(e).Y).ThenBy(e=>zone.GetEntityCell(e).X)
                .ThenBy(e=>e.ID,StringComparer.Ordinal).ToArray();
            if(sources.Length==0&&!allowGallery)return NoFit(zone,"no-existing-cold-source");
            Plan plan=null;
            foreach(var source in sources)
            {
                foreach(var hunter in candidates){plan=Find(zone,source,hunter);if(plan!=null)break;}
                if(plan!=null)break;
            }
            if(plan==null)
            {
                if(allowGallery)
                {
                    if(TryGallery(zone,candidates,out string reason))return true;
                    return NoFit(zone,reason);
                }
                return NoFit(zone,"no-complete-geometry");
            }
            // No entity is created during search. Recheck after creation hooks,
            // before either exact physical owner changes custody or position.
            var bone=factory.CreateEntity("Bone");
            var bonePhysics=bone?.GetPart<PhysicsPart>();
            if(bone==null||bone.SpatialZone!=null||!SingleAnchorBody(bone)||bonePhysics is not {Takeable:true,Solid:false}
                ||bonePhysics.ParentEntity!=bone||bonePhysics.InInventory!=null||bonePhysics.Equipped!=null
                ||(bone.GetPart<StackerPart>()?.StackCount??1)!=1||!ClatteringPart.CanSoundOnLanding(bone)
                ||!HandlingService.IsThrowable(bone)||HandlingService.GetThrowStrengthRequirement(bone)>3)
                return NoFit(zone,"invalid-bone-content");
            if(!Current(plan.hunter,zone)||ScraperPart.RimeElement(plan.source)==null
                ||!SamePlanStillClear(zone,plan))return NoFit(zone,"changed-before-placement");
            var additions=new List<(int x,int y)>();
            bool moved=false,added=false;
            try
            {
                if(!zone.CanPlaceFootprint(plan.hunter.owner,plan.perch.X,plan.perch.Y))return NoFit(zone,"perch-refused");
                moved=zone.MoveEntity(plan.hunter.owner,plan.perch.X,plan.perch.Y);
                if(!moved)return NoFit(zone,"hunter-placement-refused");
                added=zone.AddEntity(bone,plan.bone.X,plan.bone.Y);
                if(!added)return NoFit(zone,"bone-placement-refused");
                foreach(var cell in plan.protect)if(zone.GenReservedCells.Add(cell))additions.Add(cell);
                placedBone=bone;
                Placement=new SiteReceipt(plan.source,plan.hunter.owner,bone,plan.work,plan.bone,plan.perch,plan.landing,
                    plan.approach,plan.withdraw,plan.exit);LastReason="placed";
                if(Diag.IsChannelEnabled("worldgen"))Diag.Record("worldgen","ColdFeedingSitePlaced",plan.hunter.owner,bone,
                    new{zone=zone.ZoneID,source=plan.source.ID,work=new{x=plan.work.X,y=plan.work.Y},staging=new{x=plan.bone.X,y=plan.bone.Y},
                        perch=new{x=plan.perch.X,y=plan.perch.Y},landing=new{x=plan.landing.X,y=plan.landing.Y},reserved=additions.Count,
                        otherLandingListeners=OtherSoundHuntersInRange(zone,plan.hunter.owner,plan.landing).Select(e=>e.ID).ToArray(),
                        landingExclusivityGuaranteed=false});
                return true;
            }
            finally
            {
                if(Placement==null)
                {
                    if(zone.GetEntityCell(bone)==plan.bone)zone.RemoveEntity(bone);
                    if(zone.GetEntityCell(plan.hunter.owner)==plan.perch)
                        zone.MoveEntity(plan.hunter.owner,plan.hunter.original.X,plan.hunter.original.Y);
                    foreach(var cell in additions)zone.GenReservedCells.Remove(cell);
                }
            }
        }

        // These plans reserve one cell per new object. An explicit equivalent
        // footprint is valid; a larger or offset body needs its own spatial plan.
        static bool SingleAnchorBody(Entity owner)
        {
            var footprint = owner.GetPart<SpatialFootprintPart>();
            if (footprint == null) return true;
            var offsets = footprint.Offsets;
            return footprint.ParentEntity == owner && offsets.Length == 1
                && offsets[0].x == 0 && offsets[0].y == 0;
        }

        Plan Find(Zone zone,Entity source,Captured hunter)
        {
            var at=zone.GetEntityCell(source);
            foreach(var direction in Directions)foreach(int sourceSide in new[]{-1,1})
            {
                int px=-direction.y,py=direction.x;
                var work=zone.GetCell(at.X+px*sourceSide,at.Y+py*sourceSide);
                if(!KeyCell(zone,work,hunter.owner)){Rejected("work-key");continue;}
                foreach(int distance in new[]{6,7,5})foreach(int margin in new[]{13,12})foreach(int landingSide in new[]{-1,1})
                {
                    int back=distance==5?6:5,forward=direction.x!=0&&direction.y!=0?margin-2:margin;
                    var bone=zone.GetCell(work.X-direction.x*back,work.Y-direction.y*back);
                    var perch=zone.GetCell(work.X+direction.x*distance,work.Y+direction.y*distance);
                    var landing=zone.GetCell(work.X+direction.x*forward+px*landingSide*2,work.Y+direction.y*forward+py*landingSide*2);
                    if(!KeyCell(zone,bone,hunter.owner)){Rejected("bone-key");continue;}
                    if(!KeyCell(zone,perch,hunter.owner)){Rejected("perch-key");continue;}
                    if(!KeyCell(zone,landing,hunter.owner)){Rejected("landing-key");continue;}
                    if(Distance(bone,perch)<=10||Distance(work,landing)<=10||Distance(bone,landing)>18||Distance(perch,landing)>8){Rejected("distances");continue;}
                    var approach=StraightDry(zone,bone,work,hunter.owner);
                    var withdraw=StraightDry(zone,perch,landing,hunter.owner);
                    if(approach==null||approach.Count>8){Rejected("approach-dry");continue;}
                    if(withdraw==null||withdraw.Count>8){Rejected("withdrawal-dry");continue;}
                    if(!OtherSoundHuntersClear(zone,hunter.owner,bone,approach)){Rejected("other-hearing");continue;}
                    // The intended first withdrawal plus walk-in remains outside
                    // ten-cell hearing at every step, not merely at its endpoints.
                    bool outside=true;
                    for(int i=0;i<=approach.Count;i++)
                        if(Distance(i==0?bone:approach[i-1],withdraw[Math.Min(i,withdraw.Count-1)])<=10){outside=false;break;}
                    if(!outside){Rejected("timing-gap");continue;}
                    var protect=new HashSet<(int x,int y)>();
                    if(!ClearSegment(zone,bone,landing,hunter.owner,perch,protect)
                        ||!ClearSegment(zone,bone,perch,hunter.owner,null,protect)
                        ||!ClearSegment(zone,work,landing,hunter.owner,null,protect)
                        ||!AIHelpers.HasLineOfSight(zone,work.X,work.Y,at.X,at.Y)){Rejected("flight-sight");continue;}
                    var exit=ExitPath(zone,work,hunter.owner,perch);
                    if(exit==null){Rejected("exit");continue;}
                    foreach(var cell in approach.Concat(withdraw).Concat(exit).Concat(new[]{work,bone,perch,landing}))protect.Add((cell.X,cell.Y));
                    var element=ScraperPart.RimeElement(source);
                    return new Plan{source=source,sourceCell=at,element=element,holder=ProofingSources.StockHolder(zone,source,element),hunter=hunter,work=work,bone=bone,perch=perch,landing=landing,
                        approach=approach,withdraw=withdraw,exit=exit,protect=protect};
                }
            }
            return null;
        }
        // Other listeners keep their actual position, hearing radius and AI. A
        // clear worksite is insufficient if the carried-bone approach is heard.
        // The landing can still draw several listeners; it grants no exclusivity.
        static IEnumerable<Entity> OtherSoundHuntersInRange(Zone zone,Entity selected,Cell at)
        {
            foreach(var owner in zone.GetReadOnlyEntitiesWithPart<HuntsBySoundPart>())
            {
                if(owner==selected||owner.GetPart<HuntsBySoundPart>() is not { } sound
                    ||sound.ParentEntity!=owner||owner.GetPart<BrainPart>() is not { } brain||brain.ParentEntity!=owner)continue;
                foreach(var body in zone.GetOccupiedCells(owner))
                    if(body!=null&&Distance(body,at)<=brain.SightRadius){yield return owner;break;}
            }
        }
        static bool OtherSoundHuntersClear(Zone zone,Entity selected,Cell staging,IReadOnlyList<Cell> approach)
            =>!OtherSoundHuntersInRange(zone,selected,staging).Any()
                &&approach.All(cell=>!OtherSoundHuntersInRange(zone,selected,cell).Any());
        static int Distance(Cell a,Cell b)=>Math.Max(Math.Abs(a.X-b.X),Math.Abs(a.Y-b.Y));
        static bool Dry(Zone zone,Cell cell,Entity ignored)=>cell!=null&&!cell.IsInterior&&!cell.BlocksMovement(ignored)
            &&!zone.TileState.Has(cell.X,cell.Y)&&cell.Occupants.Any(e=>e.HasTag("Terrain"))
            &&!cell.Occupants.Any(e=>e!=ignored&&(e.HasTag("Creature")||e.HasPart<LiquidPoolPart>()||e.HasPart<GasPoolPart>()
                ||e.HasPart<TriggerOnStepPart>()||e.HasEffect<BurningEffect>()||e.GetPart<TileStateSourcePart>() is {Cold:>0} or {Heat:>0}));
        static bool KeyCell(Zone zone,Cell cell,Entity ignored)=>Dry(zone,cell,ignored)&&cell.X>1&&cell.Y>1
            &&cell.X<Zone.Width-2&&cell.Y<Zone.Height-2&&!zone.GenReservedCells.Contains((cell.X,cell.Y))
            &&!cell.Occupants.Any(e=>e.HasPart<StairsUpPart>()||e.HasPart<StairsDownPart>()||e.HasTag("Owned")||e.HasTag("QuestItem")||e.HasTag("Unique"));
        static List<Cell> StraightDry(Zone zone,Cell from,Cell to,Entity ignored)
        {
            var path=new List<Cell>();int x=from.X,y=from.Y;
            while(x!=to.X||y!=to.Y)
            {
                x+=Math.Sign(to.X-x);y+=Math.Sign(to.Y-y);var cell=zone.GetCell(x,y);
                if(!Dry(zone,cell,ignored))return null;path.Add(cell);
            }
            return path;
        }
        static List<Cell> ExitPath(Zone zone,Cell start,Entity ignored,Cell blocked)
        {
            var queue=new Queue<Cell>();var parent=new Dictionary<Cell,Cell>{{start,null}};queue.Enqueue(start);
            while(queue.Count>0)
            {
                var cell=queue.Dequeue();
                if(cell.Occupants.Any(e=>e.HasPart<StairsUpPart>()))
                {var result=new List<Cell>();for(var p=cell;p!=start;p=parent[p])result.Add(p);result.Reverse();return result;}
                foreach(var d in Directions)
                {
                    var next=zone.GetCell(cell.X+d.x,cell.Y+d.y);
                    if(next==blocked||next==null||parent.ContainsKey(next)||!Dry(zone,next,ignored))continue;
                    parent[next]=cell;queue.Enqueue(next);
                }
            }
            return null;
        }
        // Conservative two-dimensional swept corridor. Unlike a centre-only
        // sight ray this includes radius/corner contacts and the proposed body.
        // No temporary actor or item is created to probe a throw.
        static bool ClearSegment(Zone zone,Cell from,Cell to,Entity ignored,Cell proposedBody,HashSet<(int x,int y)> protect)
        {
            for(int y=Math.Min(from.Y,to.Y)-1;y<=Math.Max(from.Y,to.Y)+1;y++)
            for(int x=Math.Min(from.X,to.X)-1;x<=Math.Max(from.X,to.X)+1;x++)
            {
                double lo=0,hi=1;
                if(!Slab(from.X,to.X-from.X,x-.55,x+.55,ref lo,ref hi)||!Slab(from.Y,to.Y-from.Y,y-.55,y+.55,ref lo,ref hi))continue;
                var cell=zone.GetCell(x,y);if(cell==null||cell==proposedBody)return false;
                if(cell.Occupants.Any(e=>e!=ignored&&ThrowProfile.For(e).Intercepts))return false;
                protect.Add((x,y));
            }
            return true;
        }
        static bool Slab(double origin,double direction,double min,double max,ref double lo,ref double hi)
        {
            if(Math.Abs(direction)<.00001)return origin>=min&&origin<=max;
            double a=(min-origin)/direction,b=(max-origin)/direction;if(a>b)(a,b)=(b,a);
            lo=Math.Max(lo,a);hi=Math.Min(hi,b);return lo<=hi;
        }
        bool SamePlanStillClear(Zone zone,Plan p)=>p.source.SpatialZone==zone&&zone.GetEntityCell(p.source)==p.sourceCell
            &&zone.GetCell(p.sourceCell.X,p.sourceCell.Y)==p.sourceCell&&p.sourceCell.Objects.Contains(p.source)
            &&!zone.GenReservedCells.Contains((p.sourceCell.X,p.sourceCell.Y))&&ScraperPart.RimeElement(p.source)==p.element
            &&ProofingSources.StockHolder(zone,p.source,p.element)==p.holder
            &&KeyCell(zone,p.work,p.hunter.owner)&&KeyCell(zone,p.bone,p.hunter.owner)
            &&KeyCell(zone,p.perch,p.hunter.owner)&&KeyCell(zone,p.landing,p.hunter.owner)
            &&p.approach.Concat(p.withdraw).Concat(p.exit).All(c=>Dry(zone,c,p.hunter.owner))
            &&OtherSoundHuntersClear(zone,p.hunter.owner,p.bone,p.approach)
            &&ClearSegment(zone,p.bone,p.landing,p.hunter.owner,p.perch,new HashSet<(int,int)>())
            &&ClearSegment(zone,p.bone,p.perch,p.hunter.owner,null,new HashSet<(int,int)>())
            &&ClearSegment(zone,p.work,p.landing,p.hunter.owner,null,new HashSet<(int,int)>())
            &&AIHelpers.HasLineOfSight(zone,p.work.X,p.work.Y,p.sourceCell.X,p.sourceCell.Y);
        void Rejected(string gate)
        {if(rejections!=null){rejections.TryGetValue(gate,out int count);rejections[gate]=count+1;}}
        bool NoFit(Zone zone,string reason)
        {
            LastReason=reason;Rejected(reason);
            if(Diag.IsChannelEnabled("worldgen"))Diag.Record("worldgen","ColdFeedingSiteSkipped",payload:new{zone=zone?.ZoneID,reason,rejections});
            return true;
        }
    }
}
