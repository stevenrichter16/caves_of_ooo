namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        // Coordinates are relative to an existing activity. Direction
        // mirrors a plan without moving its owner or the river footpath.
        delegate bool BankRow(Entity owner,int y,int from,int to,int facing);
        delegate bool BankStair(Entity owner,int x,int y,int dx,int dy);

        static bool RiverPlot(Entity owner,int d,BankRow row,BankStair stair,bool longBank)
        {
            bool Turf(int y,int left,int right)=>row(owner,y,left,right,d);
            bool Side(int x,int y,int face)=>stair(owner,d*x,y,d*face,0);
            bool Front(int x,int y)=>stair(owner,d*x,y,0,1);
            switch(owner.BlueprintName)
            {
                case "Grass":
                    // A second way along a wet bend, from the dry bank
                    // to the tongue beside the new plunge pool. The turf
                    // is only accepted if water can really flow here.
                    return Turf(-2,-5,3) && Turf(-1,-6,2) && Turf(0,-2,1)
                        && Side(-6,-1,-1) && Side(3,-2,1);
                case "RiverShrine":
                    // The last bend of the existing path meets the inset
                    // steps. One shoulder hugs the grove and the other
                    // descends to the open meadow beyond the offering stone.
                    return Turf(-1,-4,-2) && Turf(0,-4,4) && Turf(1,0,3)
                        && Front(-2,0) && Side(4,0,1);
                case "StrongBox":
                    if(longBank)
                        return Turf(-2,1,8) && Turf(-1,1,10) && Turf(0,-1,11)
                            && Turf(1,-1,10) && Turf(2,0,6) && Turf(3,1,3)
                            && Side(1,-2,-1) && Front(2,3);
                    // Long dry back above a reed bend. Leave the rear
                    // path end open behind the lock and descend towards water.
                    return Turf(-2,1,4) && Turf(-1,1,5) && Turf(0,-1,5)
                        && Turf(1,-1,4) && Turf(2,0,3)
                        && Side(1,-2,-1) && Front(2,2);
                case "Crate":
                case "Sack":
                    if(longBank)
                        return Turf(-3,5,9) && Turf(-2,2,10) && Turf(-1,1,10)
                            && Turf(0,0,11) && Turf(1,0,9) && Turf(2,1,7) && Turf(3,3,5)
                            && Side(11,0,1) && Front(2,2);
                    // Cargo is on the short end, off the line between exits.
                    return Turf(-2,2,4) && Turf(-1,1,5) && Turf(0,0,6)
                        && Turf(1,0,5) && Turf(2,1,4)
                        && Side(6,0,1) && Front(2,2);
                case "BerryBush":
                    // Follow the reed line. The near tongue meets the river,
                    // while a long dry route goes all the way across the back.
                    if(longBank)
                        return Turf(-1,-9,3) && Turf(0,-12,6) && Turf(1,-12,5)
                            && Turf(2,-10,2) && Turf(3,-5,-2)
                            && Side(-12,0,-1) && Side(6,0,1);
                    // Tight bends without room for the long walk.
                    return Turf(-1,-2,2) && Turf(0,-3,3) && Turf(1,-1,2)
                        && Side(-3,0,-1) && Side(3,0,1);
                default: return false;
            }
        }
    }
}
