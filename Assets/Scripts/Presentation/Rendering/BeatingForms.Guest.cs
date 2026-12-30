using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        const int Hair=0x241c36, Fold=0x303054, Warp=0x414677, Selvedge=0x595d94, Slate=0x7778a5,
            Knot=0xf4d69e, Hemp=0xca8e62, Rebound=0x86505b, SeamRed=0xb55149, Cherry=0x773547;

        // One connected cloth. The back hangs from two pegs. Its centre
        // spans the width of a bed, leaving both floor cells below open.
        // A fold always ends on its own tile when the join disappears.
        internal void GuestPanel(int mask, bool torn, int side=0)
        {
            Clear();
            bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
            if (e || w)
            {
                for(int x=0;x<16;x++)
                {
                    int from=e && w ? 16+Math.Min(x,15-x) : (e?x:15-x);
                    int fall=from<7?2:from<12?3:from<17?4:from<20?5:6;
                    int top=n?0:fall;
                    int end=s?23:17+fall;
                    int edge=Math.Min(x,15-x);
                    Rect(x,top,1,end-top+1,Hair);
                    int start=n?0:top+1;
                    Rect(x,start,1,6,n?Warp:Selvedge);
                    P(x,start+1,from<17?Slate:Warp);
                    if(!n && from>=4) P(x,start,from%9==7?Hemp:Knot);
                    for(int y=start+4;y<end;y++)
                    {
                        int b=y-start;
                        int c=b<8?Warp:b<14?Fold:Hair;
                        if(b==9 || b==13)c=Hair;
                        if(b==10)c=Selvedge;
                        if(b==12)c=from%7<3?Cherry:SeamRed;
                        if(b==14 && from%5<2)c=Hemp;
                        P(x,y,c);
                    }
                    if(s && edge>=2)P(x,23,x<8?Warp:Fold);
                }
                if(w && e)
                {
                    // A repair across the central hanging edge.
                    Line(4,13,11,14,Hair);Rect(4,14,7,5,Cherry);
                    Row(5,15,5,SeamRed);Line(5,17,9,18,SeamRed);
                    P(5,13,Knot);P(8,14,Hemp);P(11,17,Hemp);
                    Rect(3,20,1,4,Fold);Rect(11,20,1,3,Hair);
                }
                else
                {
                    if(!e)FlipGuest();
                    Plane(Fold,1,5,6,8,12,17,14,23,1,23);
                    Plane(Warp,2,6,5,7,8,23,2,23);
                    Line(6,6,13,14,Slate);
                    Line(10,20,14,23,Selvedge);
                    Rect(2,0,3,24,Hair);Rect(3,1,1,22,Hemp);
                    Row(1,3,5,Hair);Row(2,4,4,Knot);Row(1,6,4,Hemp);
                    Line(5,7,10,12,Hair);Line(5,6,11,12,Hemp);
                    P(6,8,Knot);P(8,11,Knot);
                    if(!e)FlipGuest();
                }
            }
            else
            {
                // The two skirts pull away from the sand in the middle,
                // then flare low toward the last tie at the entrance.
                for(int y=0;y<24;y++)
                {
                    int l=s?(y<6?1:y<12?2:y<21?3:2):(y<6?2:y<13?1:y<20?0:2);
                    int r=s?(y<9?14:13):(y<5?13:y<10?14:15);
                    if(!n && y<3) continue;
                    if(!s && y>=21)continue;
                    Row(l,y,r-l+1,Hair);
                    Row(l+1,y,r-l-1,Fold);
                    Row(l+1,y,3,Warp);
                    Row(l+2,y,1,Selvedge);
                    int roll=r-3-(s?y:23-y)/8;
                    Row(roll,y,2,Warp);P(roll,y,Selvedge);
                    P(roll-1,y,Hair);
                }
                if(!n)
                {
                    Row(1,2,14,Hair);Row(2,3,12,Slate);Row(3,4,9,Knot);
                }
                if(s)
                {
                    Line(3,10,12,15,Hair);Line(3,11,13,16,SeamRed);
                    Line(2,12,13,17,Cherry);Line(3,14,11,17,Hemp);
                    Rect(5,10,3,6,Hair);Row(5,11,2,Knot);P(6,13,Hemp);
                    Line(6,15,3,22,Hemp);P(3,22,Knot);
                }
                else
                {
                    Plane(Hair,0,13,13,8,15,15,9,21,5,22,0,19);
                    Plane(Warp,0,14,12,10,13,13,9,17,1,20);
                    Line(1,16,12,11,Slate);Line(3,20,13,15,Cherry);
                    Line(2,19,13,14,SeamRed);
                    P(4,19,Hemp);P(7,17,Knot);P(10,16,Hemp);
                    Rect(1,16,3,8,Hair);Rect(2,18,1,5,Hemp);
                    Rect(12,11,3,13,Hair);Rect(13,12,1,10,Hemp);
                    Row(11,13,5,Hair);Row(12,14,4,Knot);Row(11,15,3,Hemp);
                    Line(10,16,8,21,Rebound);
                    P(12,17,Slate);P(14,20,Hemp);
                }
            }
            if(side!=0 && !w && !e)
            {
                if(side==1)
                {
                    // Gather the west tent's entrance back with two loops.
                    if(!s)
                    {
                        Plane(Fold,2,10,12,6,10,16,6,21,2,20);
                        Line(1,11,12,7,Selvedge);Line(1,12,12,8,Hemp);
                        Line(5,12,3,19,Hair);Line(9,11,5,21,Warp);
                        Line(10,9,11,17,Hair);Line(10,12,8,16,Slate);
                        P(8,17,Knot);Row(2,21,5,Hair);
                    }
                    else
                    {
                        Plane(Fold,3,5,10,8,13,15,10,22,4,19);
                        Line(3,8,11,16,Hair);Line(4,8,12,16,Hemp);
                        Line(3,10,9,16,Selvedge);Rect(4,16,2,5,Warp);
                        P(8,13,Knot);P(9,15,Knot);
                    }
                }
                else if(side==2)
                {
                    // A replaced length of madder-coloured tape and a fold
                    // of the younger cloth caught against the front peg.
                    if(!s)
                    {
                        Plane(Hair,1,12,13,4,12,16,6,20,2,18);
                        Plane(Cherry,2,12,12,6,12,14,5,18,2,17);
                        Line(1,12,12,5,SeamRed);Line(1,13,12,6,Rebound);
                        Line(2,17,11,12,Rebound);Line(2,15,12,9,SeamRed);
                        for(int i=0;i<3;i++)P(4+3*i,12-2*i,Knot);
                    }
                    else
                    {
                        Rect(5,4,4,14,Fold);Rect(6,8,6,6,Hair);
                        Rect(7,8,4,5,Cherry);Row(7,8,4,SeamRed);
                        P(6,9,Hemp);P(11,12,Knot);Line(9,17,6,23,Hair);
                    }
                }
                else
                {
                    // A simpler, unsplit end with a broad turned hem.
                    if(!s)
                    {
                        Plane(Hair,0,12,15,12,12,20,4,21,1,20);
                        Plane(Warp,1,10,13,9,13,17,4,19,1,18);
                        Line(2,10,3,18,Selvedge);Line(4,11,6,17,Fold);
                        Line(3,16,12,16,Hair);Row(3,17,9,Selvedge);
                        Line(12,9,14,16,Hair);Line(10,10,13,18,Fold);
                        Row(12,11,3,Hemp);P(13,12,Knot);
                    }
                    else
                    {
                        Plane(Warp,3,6,12,4,12,20,5,23);
                        Line(10,2,7,18,Fold);Line(6,19,11,5,Selvedge);
                        Line(3,16,9,9,Hair);Line(3,17,9,10,Hemp);
                        P(4,16,Knot);P(9,10,Knot);
                    }
                }
                if(side is 1 or 3) FlipGuest();
            }
            if(torn)
            {
                // Fray the sheet toward the ground. Keep a solid dark span
                // between the uprights as long as it still blocks passage.
                Plane(Hair,4,5,12,10,10,11,12,19,8,13,7,15,7,10);
                Line(5,6,9,10,Hemp);Line(5,7,5,11,Rebound);
                Line(9,10,7,15,Slate);P(7,16,Hemp);P(11,14,SeamRed);
                Line(10,13,11,17,Rebound);
            }
        }

        // Only the actual protected cell receives the cool floor. The
        // folded border belongs to the tent, not to a portico or a hut.
        internal void ShelterFloor(int surface,bool tent)
        {
            Clear();
            Rect(0,0,16,24,0x8b6771);
            Rect(0,0,16,4,0x745563);
            Row(0,0,16,0x60495e);
            Row(0,21,16,0x926b72);Row(0,23,16,0xa17774);
            Row(0,19,5,0x825d6b);Row(1,17,4,0x93696a);
            Row(12,8,3,0x845d64);P(13,9,0x9f7a71);
            // Preserve local wear through the worn part of the weave.
            if(!tent) { WearThrough(surface,false);return; }
            // A mat seen from above. Lose the long bright uprights that
            // made this look like a door. Let the loose warp splay at the
            // foot so it still reads on either side of occupied boots.
            for(int y=0;y<21;y++)
            {
                int inset=y<3?3:y<8?2:y<14?1:0;
                Row(inset,y,16-2*inset,y<3?Hair:y<7?Fold:y<12?Warp:0x515988);
            }
            Row(3,6,8,0x39416a);
            Row(2,10,5,Selvedge);Row(9,9,5,Selvedge);
            WearThrough(surface,true);
            Row(1,16,14,Warp);Row(0,17,16,Slate);
            Row(0,18,16,0x3d406c);Row(0,19,16,Cherry);
            Row(0,20,16,Rebound);
            for(int x=0;x<16;x+=3)
            {
                P(x,18,Knot);
                if(x<15) P(x+1,19,Hemp);
                int end=x==3 || x==9?22:23;
                Rect(x,21,1,end-20,x%2==0?Hemp:Slate);
                P(x,21,Knot);
                if(x<15) P(x+1,21,Fold);
            }
            P(1,20,Knot);P(14,20,Knot);
        }

        void WearThrough(int surface,bool tent)
        {
            int trace=tent?Selvedge:0xa47a7a,shadow=tent?Fold:0x775966;
            switch(surface)
            {
                case 1: // a pale packed band
                    Rect(5,3,6,16,trace);
                    Row(5,6,4,shadow);Row(7,13,4,shadow);P(6,14,shadow);
                    break;
                case 2: // clay
                    Line(6,5,8,9,shadow);Line(8,9,6,14,shadow);
                    Line(8,9,12,10,trace);
                    break;
                case 3: // shingle
                    Row(4,7,2,shadow);Row(9,11,3,shadow);
                    P(5,6,trace);P(10,10,trace);P(5,14,shadow);P(7,8,trace);
                    break;
                case 4: // chalk
                    Plane(trace,3,9,5,5,10,6,12,10,7,13);
                    Line(4,11,7,14,shadow);Row(7,14,3,shadow);
                    break;
            }
        }

        void FlipGuest()
        {
            for(int i=0;i<24;i++) Array.Reverse(Pixels,i*16,16);
        }
    }
}
