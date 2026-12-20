using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        internal SpreadCompositionPlan PendingGleanbank;
        internal Entity KilnHarvest;
        const string GleanMarker="Spread.Gleanbank";
        public bool HasGleanbank { get; private set; }

        // Fit the headland to the standing crop or existing store after the
        // encounter has claimed its rows. Never reroll a harvest or its cargo.
        internal void FinishGleanbank(CavesOfOoo.Data.EntityFactory factory)
        {
            var p=PendingGleanbank;
            PendingGleanbank=null;
            var row=KilnHarvest;
            KilnHarvest=null;
            if(p==null || p.ZoneID!=ZoneID || UpperLayout!=null) return;
            var loads=new List<Entity>();
            var exits=new List<Cell>{GetCell(0,p.WestY),GetCell(Width-1,p.EastY),
                GetCell(p.NorthX,0),GetCell(p.SouthX,Height-1),GetCell(40,12)};
            bool grazed=false;
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.HasPart<StairsDownPart>()) exits.Add(GetEntityCell(e));
                if(e.HasPart<SpreadGrazerPart>()) grazed=true;
                if(e.BlueprintName=="Sack" && e.HasPart<ContainerPart>()) loads.Add(e);
            }

            // Do not put an isolated mound below a sack or a spare crop
            // when there is no actual through route or time-sensitive job.
            if(grazed)
            {
                TryThreshingBarn(p,factory,loads);
                return;
            }
            if(row==null || exits[0].BlocksMovement()) return;
            var dry=SurfaceReach(exits[0],dry:true,groundOnly:true);
            foreach(var c in exits) if(!dry.Contains(c)) return;
            TryKilnRow(p,row,dry,exits);
        }
    }
}
