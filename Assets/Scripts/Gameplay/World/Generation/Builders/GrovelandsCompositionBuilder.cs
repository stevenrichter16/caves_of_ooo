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
            int trees=0,bushes=0,walls=0;
            for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
            {
                if(BuilderSpawn.TryPlace(zone,factory,"Grass",x,y)==null)return false;
                string bp=Plan.PlantingAt(x,y);
                if(bp=="Tree") trees++;
                else if(bp=="VineWall") walls++;
                else if(bp!=null) bushes++;
                if(bp!=null && BuilderSpawn.TryPlace(zone,factory,bp,x,y)==null)return false;
            }
            Diag.Record("worldgen","GrovelandsCompositionPlanned",payload:new {
                zoneId=zone.ZoneID,seed,formation=Plan.Formation.ToString(),character=Plan.Character,
                focalX=Plan.FocalX,focalY=Plan.FocalY,trees,bushes,walls });
            return true;
        }
    }
}
