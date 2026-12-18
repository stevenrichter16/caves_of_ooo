using System;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Realizes spatial intent with destructible native vegetation.
    /// Used only by the wilderness Grovelands pipeline, before its formations.</summary>
    public sealed class GrovelandsCompositionBuilder : IZoneBuilder
    {
        public string Name => "GrovelandsComposition";
        public int Priority => 2000;
        public Formation FormationOverride=Formation.None;
        public GrovelandsCompositionPlan Plan { get; private set; }
        private readonly int seed;
        public GrovelandsCompositionBuilder(int worldSeed) { seed=worldSeed; }
        // Population runs after terrain. Bind to this builder so a fresh
        // layout also starts with fresh encounter spacing.
        public PopulationBuilder CreatePopulation(PopulationTable table) => new PopulationBuilder(table)
        {
            HabitatFilter = (name, cell) => Plan?.Wall?.Habitat(name, cell)
                ?? Plan?.Fen?.Habitat(name, cell) ?? Plan?.Spring?.Habitat(name, cell)
                ?? Plan?.Field?.Habitat(name, cell)
                ?? StumpFaunaHabitat.Allows(name, cell),
            RecordNativePlacement = (zone, e, x, y) => Plan?.Wall?.Record(zone, e, x, y)
        };

        public bool BuildZone(Zone zone,EntityFactory factory,Random rng)
        {
            if(zone==null||factory==null) return false;
            // Reject non-empty input rather than removing somebody else's objects.
            if(zone.EntityCount!=0) return false;
            Plan=GrovelandsCompositionPlan.Create(zone.ZoneID,seed,FormationOverride);
            var fen=Plan.Fen;
            var wall=Plan.Wall;
            var spring=Plan.Spring;
            var field=Plan.Field;
            int trees=0,bushes=0,walls=0;
            for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
            {
                if(BuilderSpawn.TryPlace(zone,factory,"Grass",x,y)==null)return false;
                if(Plan.IsReserved(x,y))continue;
                double growth=Plan.Canopy(x,y) + (Plan.Character=="young fringe" ? -.04 : Plan.Character=="reclaiming thicket" ? .04 : 0);
                // Discrete masses with quiet margins; no uniformly sprinkled trees.
                // Leave boundary rows open so generated neighbors can always meet.
                if(x<2||y<2||x>=Zone.Width-2||y>=Zone.Height-2)continue;
                string bp=null;
                // The same grove canopy grows in small clumps around the
                // shelves. The open sides of the clumps are flanking lanes.
                if(field?.Margin(x,y) is string planting)
                {
                    bp=planting;
                    if(bp=="Tree") trees++; else bushes++;
                }
                else if(spring!=null && spring.TreeAt(x,y)) { bp="Tree";trees++; }
                else if(fen!=null && fen.Distance(x,y)<=5)
                {
                    int stand=Plan.Roll(x/4,(y+x/4)/3,102);
                    int roll=Plan.Roll(x,y,103);
                    if(stand<48 && roll<26) { bp="Tree";trees++; }
                    else if(stand<55 && roll<51) { bp="Bush";bushes++; }
                }
                else if(wall!=null && wall.Distance(x,y)<=4)
                {
                    // Small canopies on the outside of the returning wall.
                    // The clear first ring leaves an escape around each end.
                    int patch=Plan.Roll(x/4,y/3,181);
                    int fill=Plan.Roll(x,y,182);
                    if(patch<34 && fill<19) { bp="Tree";trees++; }
                    else if(patch<41 && fill<40) { bp="Bush";bushes++; }
                }
                else if(spring!=null && spring.Fringe(x,y))
                {
                    int roll=Plan.Roll(x,y,207);
                    if(roll<13) { bp="Tree";trees++; }
                    else if(roll<44) { bp="Bush";bushes++; }
                }
                else if(growth>.77 && Plan.Roll(x,y,31)<60) { bp="VineWall";walls++; }
                else if(growth>.60 && Plan.Roll(x,y,37)<(wall!=null || spring!=null || field!=null ? 14 : 18)) { bp="Tree";trees++; }
                else if(growth>.49 && Plan.Roll(x,y,41)<10+Plan.Moisture(x,y)*10) { bp="Bush";bushes++; }
                if(bp!=null && BuilderSpawn.TryPlace(zone,factory,bp,x,y)==null)return false;
            }
            Diag.Record("worldgen","GrovelandsCompositionPlanned",payload:new {
                zoneId=zone.ZoneID,seed,formation=Plan.Formation.ToString(),character=Plan.Character,
                focalX=Plan.FocalX,focalY=Plan.FocalY,trees,bushes,walls });
            return true;
        }
    }
}
