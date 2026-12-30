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
        private readonly GrovelandsAtlas atlas;
        public GrovelandsCompositionBuilder(int worldSeed) { seed=worldSeed; }
        internal GrovelandsCompositionBuilder(int worldSeed, GrovelandsAtlas atlas) : this(worldSeed)
            => this.atlas = atlas;
        // Population runs after terrain. Bind to this builder so a fresh
        // layout also starts with fresh encounter spacing.
        public PopulationBuilder CreatePopulation(PopulationTable table) => new PopulationBuilder(table)
        {
            KeepClear = c => (c.Objects.Count>1 && c.Objects.Exists(e=>e.HasPart<StairsDownPart>())) ||
                Plan?.Fen?.CampAccess(c)==true,
            HabitatFilter = (name, cell) => Plan?.Wall?.Habitat(name, cell)
                ?? Plan?.Fen?.Habitat(name, cell) ?? Plan?.Spring?.Habitat(name, cell)
                ?? Plan?.Field?.Habitat(name, cell)
                ?? StumpFaunaHabitat.Allows(name, cell),
            RecordNativePlacement = (zone, e, x, y) => Plan?.Wall?.Record(zone, e, x, y)
        };

        // A second dry survey after bogs and wildlife. A log is solid.
        // Its neighbors must still be joined around the outside of the
        // log, so it cannot plug the only entrance to a pocket.
        internal Func<string,Cell,int> StoreSites(Func<string,Cell,int> rank)
        {
            if (rank==null) return null;
            GrovelandsCompositionPlan survey=null;
            bool[,] dry=null;
            bool Open(int x,int y) => (uint)x<Zone.Width && (uint)y<Zone.Height && dry[x,y];
            bool CanPass(int x,int y)
            {
                bool n=Open(x,y-1), e=Open(x+1,y), s=Open(x,y+1), w=Open(x-1,y);
                int exits=(n?1:0)+(e?1:0)+(s?1:0)+(w?1:0);
                int turns=(n && e && Open(x+1,y-1)?1:0)+(e && s && Open(x+1,y+1)?1:0)
                    +(s && w && Open(x-1,y+1)?1:0)+(w && n && Open(x-1,y-1)?1:0);
                return exits>0 && turns>=exits-1;
            }
            return (name,cell) =>
            {
                int score=rank(name,cell);
                // A wall scores the flanking space at its own fungal bend
                // and requires three open neighbors before accepting a log.
                if (score==int.MinValue || !Plan.Site.Current || Plan.Wall!=null) return score;
                if (survey!=Plan)
                {
                    dry=cell.ParentZone.DryGroveGround(Plan);
                    survey=Plan;
                }
                if (!dry[cell.X,cell.Y] || name=="HollowLog" && !CanPass(cell.X,cell.Y))
                    return int.MinValue;
                return score;
            };
        }

        public bool BuildZone(Zone zone,EntityFactory factory,Random rng)
        {
            if(zone==null||factory==null) return false;
            // Reject non-empty input rather than removing somebody else's objects.
            if(zone.EntityCount!=0) return false;
            Plan=GrovelandsCompositionPlan.Create(zone.ZoneID,seed,FormationOverride,atlas);
            int trees=0,bushes=0,walls=0;
            for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
            {
                var grass=BuilderSpawn.TryPlace(zone,factory,"Grass",x,y);
                if(grass==null)return false;
                if (x==0 && y==0 || x==Zone.Width-1 && y==Zone.Height-1) Plan.Site.Record(grass);
                string bp=Plan.PlantingAt(x,y);
                if(bp=="Tree") trees++;
                else if(bp=="VineWall") walls++;
                else if(bp!=null) bushes++;
                if(bp!=null && BuilderSpawn.TryPlace(zone,factory,bp,x,y)==null)return false;
            }
            Diag.Record("worldgen","GrovelandsCompositionPlanned",payload:new {
                zoneId=zone.ZoneID,seed,formation=Plan.Formation.ToString(),character=Plan.Character,
                layout=Plan.Site.Layout.ToString(),prominence=Plan.Site.Prominence.ToString(),
                focalX=Plan.FocalX,focalY=Plan.FocalY,trees,bushes,walls });
            return true;
        }
    }
}
