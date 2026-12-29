using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
namespace CavesOfOoo.Core
{
    /// <summary>Realizes recovered-country land use once, using native entities.
    /// Explicitly selected only for ordinary Spread surface generation.</summary>
    public sealed class SpreadCompositionBuilder : IZoneBuilder
    {
        public string Name=>"SpreadComposition";
        public int Priority=>2000;
        public Formation FormationOverride=Formation.None;
        /// <summary>Opt-in new-world interior grammar; default preserves legacy saves.</summary>
        public SpreadExplorationTopology Topology=SpreadExplorationTopology.Legacy;
        public SpreadCompositionPlan Plan {get;private set;}
        /// <summary>Exact successful cold-build graph; cleared before every attempt.</summary>
        public Zone SourceZone {get;private set;}
        /// <summary>Opt-in exact Hedge provenance for new-world FieldPassage or HeavySalvage.
        /// This must be enabled before the cold build; it grants no live rewrite authority.</summary>
        public bool CapturePassageSources;
        internal bool MarketLanding;
        readonly Dictionary<Entity,SpreadGenerationReceipt> passageSources=new Dictionary<Entity,SpreadGenerationReceipt>();
        EntityFactory passageFactory; SpreadCompositionPlan passagePlan; int passageRevision;
        internal IReadOnlyList<SpreadGenerationReceipt> PassageSources=>passageSources.Values.ToArray();
        internal bool OwnsPassageReceipt(SpreadGenerationReceipt receipt)=>CapturePassageSources&&receipt!=null
            &&SourceZone==receipt.Zone&&passageFactory==receipt.Factory&&passageRevision==receipt.Revision
            &&ReferenceEquals(Plan,passagePlan)&&receipt.Owners.Count==1
            &&passageSources.TryGetValue(receipt.Owners[0],out var current)&&ReferenceEquals(current,receipt);
        internal SpreadGenerationReceipt PassageSource(Entity hedge)=>hedge!=null&&passageSources.TryGetValue(hedge,out var receipt)&&OwnsPassageReceipt(receipt)?receipt:null;
        /// <summary>Exact original finite rows, captured only for a selected cold
        /// cooking patch. This does not authorize live source discovery or harvest.</summary>
        public bool CaptureCookingSources;
        readonly Dictionary<Entity,SpreadGenerationReceipt> cookingSources=new Dictionary<Entity,SpreadGenerationReceipt>();
        internal IReadOnlyList<SpreadGenerationReceipt> CookingSources=>cookingSources.Values.ToArray();
        internal bool OwnsCookingReceipt(SpreadGenerationReceipt receipt)=>CaptureCookingSources&&receipt!=null
            &&SourceZone==receipt.Zone&&passageFactory==receipt.Factory&&passageRevision==receipt.Revision
            &&ReferenceEquals(Plan,passagePlan)&&receipt.Owners.Count==1
            &&cookingSources.TryGetValue(receipt.Owners[0],out var current)&&ReferenceEquals(current,receipt);
        internal SpreadGenerationReceipt CookingSource(Entity row)=>row!=null&&cookingSources.TryGetValue(row,out var receipt)&&OwnsCookingReceipt(receipt)?receipt:null;
        /// <summary>Opt-in exact original opaque Trees for a selected cold hunt.
        /// Read/use authority only; this slice does not move or add terrain.</summary>
        public bool CaptureCoverSources;
        readonly Dictionary<Entity,SpreadGenerationReceipt> coverSources=new Dictionary<Entity,SpreadGenerationReceipt>();
        internal IReadOnlyList<SpreadGenerationReceipt> CoverSources=>coverSources.Values.ToArray();
        internal bool OwnsCoverReceipt(SpreadGenerationReceipt receipt)=>CaptureCoverSources&&receipt!=null
            &&SourceZone==receipt.Zone&&passageFactory==receipt.Factory&&passageRevision==receipt.Revision
            &&ReferenceEquals(Plan,passagePlan)&&receipt.Owners.Count==1
            &&coverSources.TryGetValue(receipt.Owners[0],out var current)&&ReferenceEquals(current,receipt);
        internal SpreadGenerationReceipt CoverSource(Entity tree)=>tree!=null&&coverSources.TryGetValue(tree,out var receipt)&&OwnsCoverReceipt(receipt)?receipt:null;
        internal bool ArrangeWorkingField,ArrangeRiver;
        // Apply to every step of a wet patch and its conductor, not
        // just the first tile. A crop is walkable, but not empty land.
        internal int FieldMarginScore(string bp,Cell cell)
        {
            if(SourceZone!=cell.ParentZone || Plan?.Working==null)return 0;
            if(cell.Occupants.Count!=1 || cell.Occupants[0].BlueprintName!="Grass"
                || cell.IsInterior || Plan.IsLawn(cell.X,cell.Y) || SourceZone.TileState.Get(cell.X,cell.Y) is { IsEmpty:false })
                return int.MinValue;
            return 0;
        }

        internal int FieldSupplyScore(string bp,Cell cell)
            => SourceZone==cell.ParentZone && Plan?.Working!=null ? Plan.Working.SupplyScore(bp,cell) : 0;

        private readonly int seed;
        public SpreadCompositionBuilder(int worldSeed){seed=worldSeed;}
        public bool BuildZone(Zone zone,EntityFactory factory,Random rng)
        {
            Plan=null;SourceZone=null;passageSources.Clear();cookingSources.Clear();coverSources.Clear();passageFactory=null;passagePlan=null;int revision=++passageRevision;
            if(zone==null||factory==null||zone.EntityCount!=0)
            {
                Diag.Record("worldgen","SpreadCompositionRejected",payload:new{reason=zone==null?"missing-zone":factory==null?"missing-factory":"nonempty-zone"});
                return false;
            }
            Plan=SpreadCompositionPlan.Create(zone.ZoneID,seed,FormationOverride,Topology);
            if(ArrangeRiver)Plan.ArrangeRiver();
            var ripe=SelectGleanings(Plan);
            if(ArrangeWorkingField)
            {
                if(Plan.Formation==Formation.Hedgerow)Plan.ArrangeHedges();
                else Plan.ArrangeFields(ripe);
            }
            if(ripe.Count>0&&!factory.Blueprints.ContainsKey("RipeCropRow"))return Reject("missing-ripe-row");
            int objects=0,water=0;
            for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
            {
                if (MarketLanding && MarketLandingSite.Contains(x, y))
                {
                    if (!MarketLandingSite.PlaceGround(zone, factory, x, y)) return Reject("missing-landing-ground");
                    continue;
                }
                var floor=BuilderSpawn.TryPlace(zone,factory,Plan.GroundAt(x,y),x,y);
                if(floor==null)return Reject("missing-ground");
                int wear=Plan.Working?.Wear(x,y)??0;
                // Keep the same clearance for planting and stock. Only
                // actual routes through the completed yards get wheel marks.
                if(wear!=0||Plan.IsWater(x,y)||Plan.IsApproach(x,y))zone.GenReservedCells.Add((x,y));
                if(Plan.IsWater(x,y))
                {
                    if(Plan.River!=null)floor.SetIntProperty(SpreadRiverMeadowBuilder.Channel,Plan.River.Shape);
                    zone.TileState.WriteCoating(x,y,"water",ZoneTileState.Permanent);
                    water++;
                }
                string bp=Plan.ObjectAt(x,y);
                if(bp==null)continue;
                if(ripe.Contains(y*Zone.Width+x))bp="RipeCropRow";
                var created=BuilderSpawn.TryPlace(zone,factory,bp,x,y);
                if(created==null)return Reject("missing-object");
                if(Plan.River!=null && bp=="Reeds")
                    created.SetIntProperty(SpreadRiverMeadowBuilder.Reed,Plan.River.Shape);
                if(Plan.Hedges!=null && bp=="Hedge")
                    created.SetIntProperty(SpreadHedgerowLayout.WovenKey,Plan.Hedges.HeightAt(x,y));
                string context=Plan.LandscapeContext(bp);
                if(context!=null&&created.GetPart<ExaminablePart>() is ExaminablePart examine)
                    examine.Text=examine.Text+" "+context;
                if(CapturePassageSources&&bp=="Hedge"&&created.BlueprintName==bp)
                    passageSources.Add(created,new SpreadGenerationReceipt(this,zone,factory,revision,new[]{created},1));
                if(CaptureCookingSources&&bp=="RipeCropRow"&&created.BlueprintName==bp)
                    cookingSources.Add(created,new SpreadGenerationReceipt(this,zone,factory,revision,new[]{created},1));
                if(CaptureCoverSources&&bp=="Tree"&&created.BlueprintName==bp)
                    coverSources.Add(created,new SpreadGenerationReceipt(this,zone,factory,revision,new[]{created},1));
                objects++;
            }
            if (MarketLanding && !MarketLandingSite.Furnish(zone, factory)) return Reject("missing-landing-fixture");
            SourceZone=zone;passageFactory=factory;passagePlan=Plan;
            Diag.Record("worldgen","SpreadCompositionPlanned",payload:new{zoneId=zone.ZoneID,seed,
                formation=Plan.Formation.ToString(),condition=Plan.Condition,landscape=Plan.Landscape,objects,water});
            return true;
        }
        // Rank the existing planned rows, never alter their footprint or consume
        // caller RNG. The same seed retains its few gleanings after regeneration.
        private static HashSet<int> SelectGleanings(SpreadCompositionPlan plan)
        {
            var candidates=new List<int>();
            for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
                if(plan.ObjectAt(x,y)=="CropRow")candidates.Add(y*Zone.Width+x);
            candidates.Sort((a,b)=>
            {
                int rank=plan.Roll(a%Zone.Width,a/Zone.Width,409).CompareTo(plan.Roll(b%Zone.Width,b/Zone.Width,409));
                return rank!=0?rank:a.CompareTo(b);
            });
            int budget=plan.Condition=="tended"?3:plan.Condition=="returning scrub"?2:1;
            var result=new HashSet<int>();
            for(int i=0;i<Math.Min(budget,candidates.Count);i++)result.Add(candidates[i]);
            return result;
        }
        private static bool Reject(string reason)
        {Diag.Record("worldgen","SpreadCompositionRejected",payload:new{reason});return false;}
    }
}
