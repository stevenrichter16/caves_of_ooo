using System;

namespace CavesOfOoo.Core
{
    /// <summary>Cold placement only. Keep the old shelter and protected lanes,
    /// and join the actual border ports with two ways through the holding.</summary>
    internal sealed class SpreadHedgerowLayout : SpreadWorkingLayout
    {
        internal const string WovenKey="Spread.WovenHedge";
        readonly bool gate;

        internal static bool Eligible(string id,SpreadExplorationTopology topology)
            => topology!=SpreadExplorationTopology.Legacy && id!="Overworld.12.11.0"
                && id!="Overworld.1.6.0" && id!="Overworld.11.8.0" && id!=ReferenceGladePlan.ZoneID
                && SpreadCompositionPlan.IsWildernessZone(id)
                && FormationSelector.For(BiomeType.Spread,id)==Formation.Hedgerow;

        // Only the screen at the turn is high enough to hide someone.
        // Keep the outer enclosures low so their outlines can be read.
        internal int HeightAt(int x,int y)
        {
            bool tall = x==40 && (y>=7 && y<=10 || y>=14 && y<=17)
                || !gate && y==5 && x>=40 && x<=50;
            return tall ? 2 : 1;
        }

        internal SpreadHedgerowLayout(SpreadCompositionPlan plan) : base(plan)
        {
            for(int y=0;y<H;y++) for(int x=0;x<W;x++)
            {
                string old=plan.ObjectAt(x,y);
                if(old!="Hedge")land[x,y]=old;
            }

            // The outer strips are always clear. Turn before entering the
            // old timber stands rather than cutting trees to fit the road.
            gate=Math.Abs(plan.WestY-plan.EastY)<=3;
            Track(1,(1,plan.WestY),(1,12),(27,12));
            Track(1,(52,12),(78,12),(78,plan.EastY));
            if(gate)SharedGate();
            else LongCorner();

            // A side return can meet an existing copse in another seed.
            // Trim only the outer runs near those trees, never the timber.
            if(!Connected())
                for(int y=2;y<H-2;y++) for(int x=2;x<W-2;x++)
                    if((x<27 || x>52) && land[x,y]=="Hedge")land[x,y]=null;
        }

        void SharedGate()
        {
            // Join the nearer point of the return rather than laying
            // parallel tracks a single cell apart along the south edge.
            int join=Math.Clamp(plan.SouthX,27,47);
            Track(2,(plan.NorthX,1),(27,1),(27,12));
            Track(2,(plan.SouthX,23),(join,23),(join,22));
            Track(1,(27,12),(52,12));
            Track(2,(27,12),(27,22),(47,22),(47,12));
            Track(2,(37,12),(37,9));
            Track(2,(47,17),(50,17));
            // The central post has a short direct opening. Its long
            // southern return ends two tiles before the path behind it.
            Fence(28,4,40,4); Fence(40,4,40,10);
            Fence(40,14,40,20); Fence(29,20,40,20);
            Fence(7,4,21,4); Fence(7,4,7,9);
            Fence(7,16,7,20); Fence(7,20,20,20);
            Fence(44,5,59,5); Fence(59,5,59,9);
            Fence(59,15,59,20); Fence(53,20,59,20);
            Fence(65,5,73,5); Fence(73,5,73,9);
            Fence(65,20,73,20); Fence(73,16,73,20);
        }

        void LongCorner()
        {
            int join=Math.Clamp(plan.NorthX,27,52);
            Track(2,(plan.NorthX,1),(join,1),(join,2));
            Track(2,(27,8),(27,2),(52,2),(52,12));
            Track(2,(plan.SouthX,23),(52,23),(52,12));
            Track(1,(27,12),(27,8),(37,8),(37,18),(48,18),(48,9),(52,9));
            Track(2,(48,9),(43,9));
            // The north walk looks along the crown. The inside walk folds
            // around the tall corner and opens onto the back of the yard.
            Fence(20,5,40,5); Fence(40,5,40,16); Fence(40,16,46,16);
            Fence(41,5,50,5);
            Fence(11,5,11,14); Fence(11,14,23,14); Fence(6,5,11,5);
            Fence(29,10,34,10); Fence(34,10,34,19); Fence(18,19,34,19);
            Fence(55,5,67,5); Fence(67,5,67,10); Fence(59,10,67,10);
            Fence(50,16,57,16); Fence(57,16,57,21);
            Fence(66,15,73,15); Fence(73,15,73,21); Fence(65,21,73,21);
        }

        void Fence(int left,int top,int right,int bottom)
        {
            for(int y=top;y<=bottom;y++) for(int x=left;x<=right;x++)
                if(path[x,y]==0 && land[x,y]==null && !plan.IsApproach(x,y) && !plan.IsLawn(x,y))
                    land[x,y]="Hedge";
        }

        // The stock builder retains its count, spacing, loot and receipts.
        // Give rolled containers a standing place beside the loading spur.
        internal override int SupplyScore(string bp,Cell cell)
        {
            if(bp!="Sack" && bp!="Crate")return 0;
            int x=cell.X,y=cell.Y;
            if(land[x,y]!=null || path[x,y]!=0 || cell.Occupants.Count!=1
                || cell.Occupants[0].BlueprintName!="Grass" || plan.IsLawn(x,y))return -1;
            int Distance(int a,int b)=>Math.Abs(x-a)+Math.Abs(y-b);
            int left=gate?Distance(38,9):Distance(42,9);
            int right=gate?Distance(49,18):Distance(46,8);
            return 100-Math.Min(left+(bp=="Sack"?1:0),right+(bp=="Crate"?1:0));
        }
    }
}
