using System;

namespace CavesOfOoo.Core
{
    // A physical crown can shelter an unseen creature. Look, relief and rain
    // separately require a disclosed provider. No state is stored on the walker.
    internal static class LeafCover
    {
        internal const int ClearRange=3;
        internal static bool At(Zone zone,Cell under,bool observed)
        {
            if(under==null || zone==null || under.ParentZone!=zone || under.IsInterior
                || observed && !CellStatusReadout.IsDisclosedCell(zone,under)
                || zone.GetReadOnlyEntitiesWithPart<FruitingBoughPart>().Count==0)return false;
            for(int dy=-1;dy<=1;dy++)
            for(int dx=-1;dx<=1;dx++)
            {
                var c=zone.GetCell(under.X+dx,under.Y+dy);
                if(c==null)continue;
                for(int i=0;i<c.Objects.Count;i++)
                    if(c.Objects[i].GetPart<FruitingBoughPart>() is { } bough
                        && bough.ParentEntity==c.Objects[i] && bough.Shelters(zone,observed))return true;
            }
            return false;
        }

        // A new visual search can miss a quarry in the dapple. A pursuit,
        // a replacement sense, aimed actions and direct observation are separate.
        internal static bool Screens(Entity observer,Entity quarry,Zone zone,int x,int y)
            => observer.GetPart<BrainPart>() is { } brain && brain.Target!=quarry
                && !quarry.HasPart<SpatialFootprintPart>() && At(zone,zone.GetCell(x,y),false);

        // Reuse the caller's scratch buffer. Only visible summer providers stamp
        // their own 3 x 3 footprint. The nearest wins in an overlap, then the
        // same relative slice always wins, irrespective of load or entity order.
        internal static void Project(Zone zone,byte[] slices)
        {
            Array.Clear(slices,0,slices.Length);
            var owners=zone.GetReadOnlyEntitiesWithPart<FruitingBoughPart>();
            for(int i=0;i<owners.Count;i++)
            {
                var p=owners[i].GetPart<FruitingBoughPart>();
                if(!p.Shelters(zone,true))continue;
                for(int dy=-1;dy<=1;dy++)
                for(int dx=-1;dx<=1;dx++)
                {
                    var c=zone.GetCell(p.RootX+dx,p.RootY+dy);
                    if(c==null || c.IsInterior || !CellStatusReadout.IsDisclosedCell(zone,c))continue;
                    int slot=c.Y*Zone.Width+c.X, slice=5+3*dy+dx;
                    int old=slices[slot];
                    if(old==0 || Priority(slice)<Priority(old))slices[slot]=(byte)slice;
                }
            }
        }
        static int Priority(int slice)=>slice==5?0:slice%2==0?slice:slice+10;
    }
}
