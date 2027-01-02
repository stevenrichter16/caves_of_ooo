namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void SlipWell(bool dry)
            {
                int top=dusk?0x95858e:0xe0b975;
                int rim=dusk?0x655a69:0x958366;
                int bottom=dusk?0x3b3546:0x665039;
                Shadow();
                int dark=dusk?0x0c1322:0x181620;
                // Slack rope hangs from a red timber spindle above a
                // generous, open mouth. Keep the handle off the masonry.
                for(int j=0;j<2;j++)
                {
                    int x=j==0?0:13;
                    Rect(x,2,3,14,dark);Rect(x+1,3,1,11,wood[4]);
                    Dot(x+1,2,top);Span(x,5,3,dark);Dot(x+1,5,top);
                }
                Rect(1,2,14,4,dark);Span(2,3,12,dusk?0x8f5d59:0xc47743);
                Span(2,4,12,dusk?0x542f39:0x862f20);
                for(int x=5;x<11;x+=2)
                {
                    Rect(x,1,2,5,dark); Rect(x,2,1,4,wood[5]);Dot(x,2,top);
                }
                Rect(14,4,1,4,Brass);Span(13,7,3,wood[3]);
                Span(3,10,10,dark);Rect(1,11,14,9,dark);Rect(0,13,16,6,dark);Rect(3,20,10,2,dark);
                Span(3,11,10,rim);Span(2,12,3,top);Span(11,12,3,top);
                Rect(1,13,2,4,rim);Rect(13,13,2,4,rim);
                Rect(3,13,10,4,dry?0x231a20:dusk?0x184061:0x17616a);
                if(!dry)
                {
                    Span(4,14,4,dusk?0x85b5ca:0x95e4d5);Span(8,15,4,0x41aead);
                    Dot(11,13,0xb4ece2);
                }
                Rect(8,5,1,9,dusk?0x948071:0xdbb47d);Dot(8,12,wood[2]);
                Span(1,16,4,top);Span(11,16,4,top);
                Span(3,17,10,top);Span(2,18,12,bottom);
                Span(2,19,12,rim);Span(4,20,8,bottom);
                Rect(4,18,1,2,dark);Rect(11,18,1,2,dark);Rect(7,17,1,2,dark);
                Dot(1,17,rim);Dot(14,17,rim);Dot(5,17,rim);Dot(9,19,top);
            }

            void OilGuard(int phase,bool watch)
            {
                bool burning=phase!=3;
                int bronze=dusk?0x6d5359:0x89664c;
                int edge=dusk?0xbba47c:0xdfbc7a;
                int glass=dusk?0x8aaad7:0xa4c4b9;
                Shadow();
                Rect(6,11,4,10,Ink);Rect(7,12,1,8,bronze);
                Span(5,19,6,Ink);Span(4,20,8,Ink);Span(4,21,8,Ink);Span(5,20,6,bronze);
                Span(6,16,4,Ink);Dot(7,16,edge);
                Rect(3,4,10,10,Ink);Span(4,13,8,bronze);Span(5,13,3,edge);
                Rect(4,5,8,7,burning?0xc55a26:dusk?0x1f293b:0x292834);
                Rect(5,5,6,6,burning?0xffad35:glass);
                if(burning)
                {
                    Rect(6,7-phase%2,4,4+phase%2,0xffe46b);
                    Rect(7,8,2,3,0xfffadd);
                    Dot(7+(phase==1?1:0),phase==2?6:7,0xfffadd);
                }
                else
                {
                    Rect(6,6,5,6,dusk?0x343c57:0x374145);
                    Rect(5,6,1,4,0xe3f6e1);Span(7,10,3,glass);
                    Rect(10,6,1,4,glass);Dot(7,7,glass);
                    Span(7,11,2,Ink);
                }
                Rect(2,3,12,3,Ink);Span(3,4,10,bronze);Span(4,4,4,edge);
                Rect(4,2,8,2,Ink);Rect(6,1,4,2,Ink);Span(7,1,2,edge);
                if(!burning)
                {
                    Span(4,3,8,glass);Span(3,4,4,edge);
                    Span(6,2,4,glass);Span(6,13,5,glass);
                    Rect(7,14,1,5,glass);Span(5,20,5,glass);
                }
                if(watch)
                {
                    Rect(7,4,1,9,Ink);Span(3,9,9,Ink);
                    Rect(12,10,2,7,dusk?0x67444b:0xa0493a);Span(12,15,2,Brass);
                }
                else
                {
                    Rect(4,5,1,7,bronze);
                    Dot(11,10,edge);
                }
            }

            void RoadSmith()
            {
                Shadow();
                int steel=dusk?0x798093:0xb8b6a1;
                int low=dusk?0x41445c:0x695e59;
                // A horn, high heel and a visibly narrow waist. A bright
                // rail behind it would turn the anvil back into a desk.
                Rect(1,14,14,7,Ink);Rect(2,15,12,5,wood[1]);
                Rect(3,16,10,4,Ink);Span(2,15,12,low);Span(1,19,3,low);
                Rect(5,16,6,3,dusk?0xc7442a:0xbd3722);
                Span(4,18,8,0xe06522);Span(6,17,4,0xffc043);
                Dot(8,16,0xffdf76);Dot(10,18,0xffdd6e);
                Rect(4,4,11,5,Ink);Rect(6,8,7,5,Ink);Rect(3,12,12,2,Ink);
                Span(0,5,8,Ink);Span(1,6,9,Ink);Span(2,7,9,Ink);Span(3,8,8,Ink);
                Span(4,9,9,Ink);
                Span(1,6,8,steel);Span(3,7,7,low);Span(5,8,5,low);
                int white=dusk?0xa8baed:0xebe2be;
                Rect(5,5,9,3,steel);Span(5,5,9,white);Span(5,7,9,low);
                Span(10,6,4,low);Span(7,9,5,low);Dot(12,8,low);
                Rect(7,8,4,4,low);Rect(7,8,1,4,steel);Span(6,11,6,steel);
                Span(4,12,10,steel);Span(5,13,8,low);
                Dot(2,11,0xd68134);Dot(4,10,0xfaaf42);
            }

            void SunkenSteps()
            {
                int rock=dusk?0x665c6c:0x9c8568;
                int sun=dusk?0x9d8e9e:0xe3c382;
                Shadow();
                Rect(1,4,14,17,Ink);Span(2,4,12,rock);
                for(int i=0;i<4;i++)
                {
                    int y=9+3*i;
                    Span(6-i,y,4+2*i,rock);
                    Span(6-i,y,3+i,i==0?rock:sun);
                    Span(6-i,y+1,4+2*i,wood[1]);
                    Rect(4-i,y-4,2,4,rock);Rect(10+i,y-4,2,4,rock);
                }
                Span(1,20,14,sun);Span(3,21,10,wood[1]);
            }

            void ChalkWall()
            {
                Shadow();
                int chalk=dusk?0xd8d3bc:0xfff5c5;
                int old=dusk?0x817b87:0xb99f82;
                Rect(0,4,16,18,Ink);Rect(1,5,14,15,old);
                Span(1,5,14,chalk);Span(1,19,14,wood[2]);
                Span(1,20,14,wood[3]);Span(2,20,5,chalk);
                for(int j=0;j<3;j++)
                {
                    int y=9+j*3;
                    for(int x=2;x<14;x+=3)
                    {
                        Span(x,y,j==1?2:1+N(2),chalk);
                        if(x<10||j==1)Dot(x+1,y-1,chalk);
                    }
                }
                Span(3,17,5,chalk);Dot(1,18,wood[4]);Dot(12,16,wood[4]);
            }
        }
    }
}
