using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            private void DrawSill()
            {
                SillFinds();
                for(int state=0;state<4;state++)
                {
                    for(int phase=0;phase<4;phase++)
                    {
                        Start(TDraw+4*state+phase,3581);
                        StoneRing(state,true,phase);
                    }
                    Start(TBeam+state,3582);
                    Rect(6,15,4,9,wood[0]);Rect(7,13,2,11,wood[3]);
                    Span(5,15,6,wood[0]); Span(6,16,4,Brass);
                    Span(5,20,6,wood[1]);Span(5,19,6,state>=2?CordMint:wood[5]);
                    if(state==3)
                    {
                        Stroke(8,17,13,12,CordDark,2);Span(11,12,4,CordMint);
                    }
                    for(int side=0;side<4;side++)
                    {
                        Start(TDais+4*state+side,3627+side);
                        // Ground marks, all below boot height. Never put
                        // another well body on a cell a reader can stand in.
                        int l=side==1?0:side==3?8:3;
                        int v=side==0?17:side==2?0:10;
                        int width=side%2==0?10:8;
                        Rect(l,v+1,width,5,Granite(1));
                        Span(l+1,v,width-2,Granite(4));
                        Rect(l+1,v+1,width-2,3,Granite(3));
                        Span(l+1,v+1,3,Granite(5));
                        Span(l+3,v+3,width-4,state==0?WarmGrass(2):state==1?Granite(5):water[4]);
                        if(side%2==1)
                        {
                            int u=side==1?2:10;
                            Span(u,v-2,4,Granite(2));Span(u+1,v-3,3,Granite(4));
                            Span(u,v+7,3,Granite(3));
                            // Two stone shoes support the heavy rim. Their
                            // bevels turn back to the real, solid centre.
                            int start=side==1?0:12;
                            Rect(start,13,4,6,Granite(0));
                            Span(start,12,4,Granite(4));
                            Span(start,13,4,Granite(6));
                            Span(start,14,4,Granite(5));
                            Span(start,15,4,Granite(3));
                            Span(start,17,4,Granite(2));
                            if(side==3)
                            {
                                Rect(7,14,5,7,wood[0]);Rect(8,14,3,6,wood[4]);
                                Span(7,14,5,wood[6]);Span(7,17,5,wood[1]);
                                Span(7,19,5,wood[2]);
                            }
                        }
                        if(state==3)Dot(l+3,v+2,CordMint);
                    }
                }
                for(int i=0;i<8;i++)
                {
                    Start(TMat+i,3684+i);
                    for(int k=0;k<12;k++)
                    {
                        int x=N(13),y=4+N(16);
                        Span(x,y,2+N(3),i==0?stone[1]:i>=5?wood[4]:stone[2]);
                        if(k%2==0)Span(x+1,y-1,2,i>=4?wood[5]:stone[3]);
                    }
                }
            }

            void StoneRing(int state,bool lift,int phase=0)
            {
                int metal=state>1?CordMint:Brass;
                Span(0,19,16,Ink);Span(1,21,14,Ink);
                Span(3,22,11,Granite(1));
                if(lift)
                {
                    for(int x=0;x<=12;x+=12)
                    {
                        Rect(x,4,4,16,wood[0]); Rect(x+1,4,2,15,wood[3]);
                        Rect(x+1,4,1,11,wood[5]);
                        Span(x,7,4,wood[1]);Span(x,8,4,metal);
                    }
                    // Asymmetric lever and pinned axle. Keep the pulley
                    // below the actor's feet even if the crest is occluded.
                    Stroke(0,4,13,1,Ink,2);Stroke(0,6,13,3,Ink,2);
                    Stroke(0,5,13,2,wood[5],2);Stroke(0,6,13,3,wood[2],2);
                    Rect(6,3,5,6,Ink);Rect(7,4,3,4,metal);
                    Span(8,5,2,wood[2]);Rect(7,8,2,6,wood[1]);Rect(8,8,1,6,wood[5]);
                    Span(1,4,4,Brass);Span(10,2,4,Brass);
                    Span(6,3,5,wood[0]);Span(7,4,3,wood[6]);
                    Span(7,7,3,wood[5]);Dot(8,6,wood[0]);
                    Rect(0,9,4,3,wood[0]);Span(0,10,4,CordRed);
                    Rect(12,7,4,3,wood[0]);Span(12,8,4,CordRed);
                }
                Rect(2,12,12,10,Granite(0));
                Rect(0,14,16,6,Granite(0));
                Rect(1,13,14,8,Granite(2));
                Span(3,21,10,Granite(1));
                Span(4,11,8,Granite(1));Span(4,12,8,Granite(4));
                Rect(1,14,14,4,Granite(4));Span(2,14,12,Granite(5));
                int waterLine=state==0?WarmGrass(2):water[3];
                Span(3,14,10,Ink);Span(2,15,12,Ink);Span(4,13,8,Ink);
                Rect(3,15,10,2,waterLine);
                Span(4,14,8,Ink);
                Span(3+phase,16,3,state==0?WarmGrass(5):state==1?Granite(6):water[6]);
                Span(10-phase,15,2,state==0?WarmGrass(3):water[4]);
                Span(2,17,12,Granite(6));Span(4,18,8,Granite(5));Span(3,20,10,Granite(3));
                for(int i=1;i<14;i+=5) Dot(i,17,Granite(2));
                if(state<2)
                {
                    Span(5,17,2,Granite(1));Span(6,18,2,Granite(0));
                    Dot(7,19,Granite(0));Span(6,20,2,Granite(0));Dot(6,21,Granite(0));
                    if(state==1){Span(9,17,4,stone[5]);Rect(11,18,2,2,CordMint);}
                    else {Span(11,18,3,WarmGrass(3));Dot(12,17,WarmGrass(5));}
                }
                else
                {
                    Span(2,19,12,CordDark);Span(3,19,9,CordMint);
                    Rect(6,18,3,3,wood[1]);Dot(7,19,Brass);
                }
                if(state==3)
                {
                    Rect(12,2,4,6,CordRed);Span(12,2,4,Brass);
                    Dot(13,5,CordLight);Span(11,10,4,CordMint);
                }
            }
        }
    }
}
