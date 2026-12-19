using System;
using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>After the yards, wildlife, stocks and encounters have all been placed.
    /// Raise an existing pair of grain beds beside a real wagon lane. Never roll new loot.</summary>
    internal sealed class SpreadGrainBankBuilder : IZoneBuilder
    {
        public string Name => "SpreadGrainBank";
        public int Priority => 4900;
        internal const string Turf = "Spread.GrainBank";
        readonly OverworldZoneManager manager;
        readonly SpreadCompositionBuilder source;

        internal SpreadGrainBankBuilder(OverworldZoneManager manager, SpreadCompositionBuilder source)
        {
            this.manager=manager;
            this.source=source;
        }

        public bool BuildZone(Zone z,EntityFactory factory,Random rng)
        {
            if (z==null || z.UpperLayout!=null || source.SourceZone!=z || manager.Factory!=factory ||
                source.Plan?.Working is not SpreadFieldLayout fields || fields.Pattern!=SpreadFieldLayout.Shape.TwoYards ||
                !manager.Exploration.TryGetGenerationEntry(manager,z,out var entry) ||
                entry.Family is not (SpreadExplorationFamily.None or SpreadExplorationFamily.LastGleanings)) return true;

            Entity ripe=null, sack=null;
            int stores=0;
            foreach(var e in z.GetReadOnlyEntities())
            {
                if (e.GetPart<SpreadGrazerPart>()?.Configured==true) return true;
                if (e.BlueprintName=="RipeCropRow")
                {
                    // Leave other ripe patches, reserved harvests and grazer assignments untouched.
                    var site=z.GetEntityCell(e);
                    if (site==null || site.Occupants.Count!=2 || z.GenReservedCells.Contains((site.X,site.Y))
                        || e.GetPart<FieldHarvestPart>() is not { Harvested:false,YieldCount:>0 }) continue;
                    if (ripe==null || site.Y>z.GetEntityCell(ripe).Y) ripe=e;
                }
                if (e.BlueprintName is "Sack" or "Crate" && e.HasPart<ContainerPart>() && !e.HasPart<SpatialFootprintPart>())
                {
                    var site=z.GetEntityCell(e);
                    // Keep one bag by the old load and leave every worn track intact.
                    if (site==null || site.Occupants.Count!=2 || z.GenReservedCells.Contains((site.X,site.Y))) continue;
                    stores++;
                    if (e.BlueprintName!="Sack" || e.HasTag("Owned") || e.HasTag("QuestItem") || e.HasTag("Unique")) continue;
                    // A sack at the end of a worn spur is already doing a job.
                    bool Serves(int x,int y) => z.GetCell(x,y) is Cell c && c.Objects.Exists(
                        g=>g.GetIntProperty(SpreadFarmTracksBuilder.Tread)>0 &&
                           (g.GetIntProperty(SpreadFieldLayout.WearKey)&15) is 1 or 2 or 4 or 8);
                    if (Serves(site.X-1,site.Y) || Serves(site.X+1,site.Y) ||
                        Serves(site.X,site.Y-1) || Serves(site.X,site.Y+1)) continue;
                    if (sack==null || site.X<z.GetEntityCell(sack).X) sack=e;
                }
            }
            if (ripe==null || stores==0) return true;
            // A field with one store keeps it at the loading point. A second
            // bag can serve the harvesters if no footpath depends on it.
            if (stores<2) sack=null;

            // The aisle between two beds leads down to the transverse lane.
            // Prefer a matching field at the west end. The margins stay flat.
            for(int x=10;x<Zone.Width-9;x++)
            {
                if (!Lane(z,x,12) || !Row(z,x-2,6) || !Row(z,x+1,8)) continue;
                if (TryPlot(z,x,10,ripe,sack,source.Plan)) break;
            }
            return true;
        }

        static bool Lane(Zone z,int x,int y)
        {
            foreach(var e in z.GetCell(x,y).Objects)
                if (e.GetIntProperty(SpreadFarmTracksBuilder.Tread)!=0) return true;
            return false;
        }

        static bool Row(Zone z,int x,int y)
        {
            foreach(var e in z.GetCell(x,y).Objects)
                if (e.BlueprintName=="CropRow") return true;
            return false;
        }

        static bool TryPlot(Zone z,int x,int y,Entity ripe,Entity sack,SpreadCompositionPlan plan)
        {
            var layout=new UpperLevelLayout();
            var beds=new List<Entity>();
            Entity swap=null;
            for(int j=0;j<8;j++)
            {
                int inset=j==0 || j==7 ? 2 : j==1 || j==6 ? 1 : 0;
                for(int i=-4+inset;i<=3-inset;i++)
                {
                    var c=z.GetCell(x+i,y-j);
                    if (c.BlocksMovement() || c.Occupants.Count!=c.Objects.Count || z.GenReservedCells.Contains((c.X,c.Y)) ||
                        z.TileState.Get(c.X,c.Y) is { IsEmpty:false }) return false;
                    bool soil=false;
                    foreach(var e in c.Objects)
                    {
                        if(e.BlueprintName=="Grass" && e.GetIntProperty(SpreadFieldLayout.WearKey)==0)
                        { soil=true; continue; }
                        if(e.BlueprintName!="CropRow" || e.HasPart<SpatialFootprintPart>() ||
                            i==0 || i==-3 && j==2 || i==-4 && j==3) return false;
                        beds.Add(e);
                        if(i==1 && j==2) swap=e;
                    }
                    if(!soil || !layout.TryAddSurface(c.X,c.Y,UpperSupport.Solid)) return false;
                }
            }
            if(beds.Count<10 || swap==null || !layout.TryAddStair(x,y+1,x,y)
                || !layout.TryAddStair(x-5,y-3,x-4,y-3)) return false;
            foreach(var at in new[]{(x,y+1),(x,y+2),(x-5,y-3),(x-6,y-3)})
            {
                var c=z.GetCell(at.Item1,at.Item2);
                if(c.Occupants.Count!=1 || c.Occupants[0].BlueprintName!="Grass" || c.BlocksMovement()
                    || z.TileState.Get(c.X,c.Y) is { IsEmpty:false }) return false;
            }
            return z.TryRaiseGrainBank(layout,beds,swap,ripe,sack,x,y,plan);
        }
    }
}
