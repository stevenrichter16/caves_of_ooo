using Growth = CavesOfOoo.Core.PeatCapPart.Growth;

namespace CavesOfOoo.Rendering
{
    // Transparent growth over the existing, continuous cut. A small puff
    // drifts away from the gills. The count and the roots never animate.
    internal sealed partial class PeatWorksPalette
    {
        const int CapSingle=DistrictEnd+5, CapPair=CapSingle+4, CapEnd=CapPair+4;
        internal static int CapFrame(Growth stage) => stage switch
        {
            Growth.Threads=>DistrictEnd, Growth.Dry=>DistrictEnd+1, Growth.Pins=>DistrictEnd+2,
            Growth.Picked=>DistrictEnd+3, Growth.Dormant=>DistrictEnd+4,
            Growth.Single=>CapSingle, Growth.Pair=>CapPair, _=>-1
        };

        private sealed partial class Painter
        {
            void DrawCaps()
            {
                int ink=dusk?0x110d20:0x1c0f1b, clay=dusk?0x733747:0x943e24,
                    amber=dusk?0xd36a3d:0xea7222, gold=dusk?0xffb54f:0xffbe38,
                    cream=dusk?0xffdf9d:0xfff0bb, gill=dusk?0xa76a72:0xcd8560,
                    stem=dusk?0xd7a181:0xf3c687, web=dusk?0xa99388:0xc9af85;
                void Bed(int color)
                {
                    Stroke(2,18,6,16,color);
                    Stroke(4,17,3,15,color);
                    Stroke(6,16,10,17,color);
                    Stroke(10,17,12,15,color);
                    Stroke(7,17,6,19,color);
                    Dot(13,15,color);
                }
                Start(CapFrame(Growth.Threads),0);
                Bed(web);
                Stroke(4,14,6,13,stem);Dot(6,12,web);Dot(2,19,stem);Dot(11,13,web);
                Dot(8,16,cream);Dot(10,18,stem);Dot(8,19,web);
                Start(CapFrame(Growth.Dry),0);
                Bed(clay);Dot(4,16,gill);Dot(10,16,amber);Dot(5,19,clay);
                Start(CapFrame(Growth.Dormant),0);
                Span(4,17,6,soil[1]);Span(5,16,3,soil[3]);Span(10,15,2,soil[3]);
                Dot(4,16,soil[4]);Dot(9,17,soil[3]);Dot(11,15,soil[4]);
                Start(CapFrame(Growth.Pins),0);
                Bed(gill);
                foreach (int x in new[]{4,7,11})
                {
                    int y=x==7?14:13;
                    Span(x-1,y+1,3,ink);Dot(x,y+2,stem);
                    Span(x-1,y,3,amber);Dot(x,y-1,gold);Dot(x-1,y,cream);
                }
                Start(CapFrame(Growth.Picked),0);
                Span(3,18,8,ink);Span(5,17,3,clay);Span(5,16,2,stem);
                Span(9,16,3,clay);Span(10,15,2,gill);Dot(4,19,soil[3]);
                for(int group=0;group<=1;group++)
                for(int pose=0;pose<4;pose++)
                {
                    Start((group==0?CapSingle:CapPair)+pose,pose);
                    Span(3,18,9,ink);Span(5,19,5,soil[1]);
                    if(group==1)
                    {
                        // The lower cap grows in front, to the left.
                        Rect(9,10,4,7,ink);Span(8,15,4,ink);
                        Rect(10,11,2,4,gill);Dot(11,14,stem);Dot(10,15,cream);
                        Span(8,10,7,ink);Span(8,11,6,ink);Span(9,12,4,ink);
                        Span(8,9,6,clay);Span(9,7,4,ink);Span(8,8,6,ink);
                        Span(9,8,4,amber);Span(9,9,5,amber);Span(9,8,3,gold);
                        Span(9,10,5,gold);Dot(13,10,amber);Dot(10,8,cream);
                        Span(9,11,4,gill);Dot(12,11,stem);Dot(10,11,cream);
                    }
                    Rect(4,14,5,4,ink);Rect(5,14,3,4,gill);
                    Rect(5,15,2,2,stem);Dot(6,17,cream);Dot(7,17,stem);
                    Span(1,13,10,ink);Span(2,14,8,ink);Span(3,15,5,ink);
                    Span(2,13,8,clay);Span(3,14,5,gill);Dot(3,14,stem);
                    Dot(5,14,cream);Dot(7,14,stem);Dot(8,14,gill);
                    Span(2,12,8,ink);Span(2,11,8,ink);Span(3,10,6,ink);Span(4,9,4,ink);
                    Span(3,11,6,amber);Span(3,12,7,amber);Span(2,12,3,gold);
                    Span(4,10,4,gold);Span(3,11,3,gold);Dot(4,10,cream);
                    Span(2,13,6,gold);Dot(8,13,amber);Dot(9,13,clay);
                    Dot(7,11,cream);Dot(3,13,cream);
                    if(pose>0)
                    {
                        Dot(10+pose,15+pose,pose==3?gill:cream);
                        Dot(2-pose/2,14+pose,pose==3?clay:gold);
                        if(group==1)Dot(13+pose/2,11+pose,pose==3?gill:stem);
                    }
                }
            }
        }
    }
}
