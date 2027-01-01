using System;
using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.WeatherPixels;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalRain
    {
        // A drop drifts left one pixel in five. x + floor(y/5) is the
        // same at the head, at a caught bead and at its intended landing.
        // Index silhouettes by those slanted paths, not by camera position.
        const int Lines = W*Zone.Width + H*Zone.Height/5;
        internal enum Catch : byte { None, Body, Leaf, Board, Bank }
        struct EdgePoint
        {
            internal int Next, Y;
            internal Catch Kind;
        }
        struct Strike
        {
            internal long Landing;
            internal int Y;
            internal Catch Kind;
        }
        readonly int[] fixedLines = new int[Lines], lines = new int[Lines];
        EdgePoint[] points = new EdgePoint[1024];
        int fixedCount, pointCount;
        readonly Strike[] struck = new Strike[Count];
        WeatherPixels splashes;
        uint showerSeed;
        bool rebuild;

        void ResetContacts()
        {
            splashes?.Hide();
            rims.Clear();
            Array.Clear(struck,0,Count);
            rebuild = true;
        }

        void PrepareContacts(bool repainted)
        {
            if (rebuild || repainted)
            {
                Array.Clear(decks,0,Count);
                Array.Clear(lines,0,Lines);
                pointCount = 0;
                if (Scenery) Scenery.CatchRain(current,this);
                Array.Copy(lines,fixedLines,Lines);
                fixedCount = pointCount;
                rebuild = false;
            }
            else
            {
                Array.Copy(fixedLines,lines,Lines);
                pointCount = fixedCount;
            }
            if (Actors) Actors.CatchRain(current,this);
            splashes?.Begin();
        }

        void Register(RainRim rim, int left, int bottom, bool flip, Catch kind)
        {
            if (rim.Empty) return;
            for (int i=0;i<W;++i)
            {
                int height = rim.Height(flip ? W-1-i : i);
                if (height == 0) continue;
                int x = left+i, y = bottom-height;
                if (At(x,y) == Surface.Hidden) continue;
                int line = x+y/5;
                if (++pointCount == points.Length) Array.Resize(ref points,points.Length*2);
                points[pointCount] = new EdgePoint { Y=y, Next=lines[line], Kind=kind };
                lines[line] = pointCount;
            }
        }

        internal Catch Receiver(int line, int y, out int top)
        {
            // Only the same depth slice can catch this drop. A crown above
            // and behind a patch of open water must not stop all rain on it.
            top = y;
            Catch kind = Catch.None;
            for (int n=lines[line]; n!=0; n=points[n].Next)
            {
                ref readonly var p = ref points[n];
                if (p.Y > top || y-p.Y >= H) continue;
                if (p.Y == top && kind == Catch.Leaf) continue;
                top = p.Y;
                kind = p.Kind;
            }
            return kind;
        }

        Catch DeckAt(int x, int y)
        {
            int row = (y+ArchwayArt.Lift)/H;
            return row < Zone.Height ? decks[row*Zone.Width+x/W] : Catch.None;
        }

        // The head collides before the original ground time. Latch that
        // decision for this pass only. The two released flecks stay in world
        // space when the owner steps away and there is no second splash.
        void Drop(int cell, long frame)
        {
            uint seed = Mix(((uint)cell + 121u) ^ showerSeed);
            int period = 65 + (int)(seed % 66);
            long local = frame + (seed >> 8) % period;
            uint r = Mix(seed ^ (uint)(local / period));
            // Keep a whole fall and its last ripple in the same pass. Vary
            // the unused interval so each spot avoids a metronomic repeat.
            int delay = (int)(r >> 24) * (period-38) / 256;
            int age = (int)(local % period) - 20 - delay;
            if (age < -20 || age >= 18) return;
            int x = cell % Zone.Width * W + (int)(r & 15);
            int y = cell / Zone.Width * H + (int)((r >> 4) % H);
            int line = x+y/5;
            int speed = 5 + (int)((r >> 16)&3); // half-pixels per sixtieth
            int alpha = 67 + (int)((r >> 9)&47) + 15*(speed-5);
            long landing = frame-age;

            ref var impact = ref struck[cell];
            if (impact.Kind != Catch.None && impact.Landing == landing)
            {
                int elapsed = age+(y-impact.Y)*2/speed;
                if (elapsed >= 0)
                {
                    if (elapsed <= 11 && Receiver(line,y,out int point)==impact.Kind && point==impact.Y)
                        Break(line-impact.Y/5,impact.Y,elapsed,impact.Kind,alpha,r);
                    return;
                }
            }
            var hit = Receiver(line,y,out int contact);
            int ahead = (y-contact)*2/speed;
            if (hit != Catch.None && age+ahead >= 0)
            {
                // A passing shoulder cannot catch a bead that is already
                // below it. This also prevents a late flash on sight return.
                if (age+ahead <= 1)
                {
                    impact = new Strike { Landing=landing, Y=contact, Kind=hit };
                    Break(line-contact/5,contact,age+ahead,hit,alpha,r);
                }
                return;
            }
            if (age < 0)
            {
                int head = y - (-age*speed+1)/2;
                int length = speed-2+(int)((r>>22)&3);
                // Fade the top of the fall. The drop travels all the way
                // to the contour, with no last-frame gap above a hood.
                int strength = alpha * Math.Min(4,age+21) / 4;
                if (head >= 0) Streak(line,head,length,strength,hit != Catch.None && contact <= head+9);
                return;
            }
            Surface surface = At(x,y);
            if (surface == Surface.Hidden) return;
            var deck = DeckAt(x,y);
            if (deck != Catch.None)
            {
                if (deck == Catch.Board) Break(x,y,age,deck,alpha,r);
                else if (age<3) Dot(x,y,age==0 ? 2 : 1,1,alpha*(3-age)/6,true);
                return;
            }
            if (surface is Surface.Water or Surface.Inlet) Ring(x,y,age,alpha,r);
            else if (age <= 4)
            {
                // Earth drinks a drop. Only the hardest ground sheds one.
                int weight = surface == Surface.Hard ? alpha : alpha*2/3;
                Dot(x,y,age < 2 ? 2 : 1,1,weight*(5-age)/6);
                if (age > 0 && speed >= 7 && surface != Surface.Sand)
                    Dot(x-1-age/3,y-1,1,1,weight*(5-age)/8);
            }
        }

        void Streak(int line, int head, int length, int alpha, bool near)
        {
            int tail = Math.Max(0,head-length+1);
            for (int v=head;v>=tail;)
            {
                int top = Math.Max(tail,v/5*5);
                if (v==head) top = Math.Max(top,head-1);
                int value = alpha*(length-head+v)/length;
                Dot(line-v/5,top,1,v-top+1,value,near);
                v=top-1;
            }
        }

        void Ring(int x, int y, int age, int alpha, uint r)
        {
            if (age < 2)
            {
                Dot(x-1,y,3,1,alpha);
                Dot(x,y-1-age,1,1,alpha*2/3);
                return;
            }
            int radius = 1+age/3, rise = 1+age/10;
            int value = alpha*(20-age)/23;
            // Break the ellipse up as it expands. Each arc must remain
            // on disclosed, open liquid, including beside a raised span.
            int sign = (r & 0x8000) == 0 ? 1 : -1;
            if (age < 13) WetDot(x-radius*sign,y,value);
            WetDot(x+radius*sign,y,value);
            if (radius>=4) WetDot(x+sign*(radius-1),y-1,value*2/3);
            for (int i=1-radius;i<radius;++i)
            {
                if (age<9 || i*sign <= 0) WetDot(x+i,y-rise,value*3/4);
                if (age<11 && i*sign>=-1) WetDot(x+i,y+rise,value/2);
            }
        }

        void WetDot(int x,int y,int alpha)
        {
            if ((At(x,y) is Surface.Water or Surface.Inlet) && DeckAt(x,y)==Catch.None)
                Dot(x,y,1,1,alpha);
        }

        void Break(int x, int y, int age, Catch surface, int weight, uint r)
        {
            if (age>11 || At(x,y)==Surface.Hidden) return;
            int sign = (r & 0x200000) != 0 ? 1 : -1;
            int shine = Math.Min(225,weight+78);
            if (surface == Catch.Board)
            {
                if (age<4) Dot(x-1,y,age<2 ? 3 : 2,1,weight*(4-age)/5,true);
                if (age>0 && age<6) Dot(x-age/3,y-1,1,1,weight*(6-age)/7,true);
                return;
            }
            if (age<3)
            {
                // A drop flattens for two frames before separating. Preserve
                // the face by keeping the flash on or above the outer edge.
                Dot(x,y,1,1,age==2 ? weight : shine,true);
                if (age==0) Dot(x,y-1,1,1,weight,true);
                else
                {
                    Dot(x+sign,y+1-age,1,1,shine*3/4,true);
                    Dot(x-sign,y,1,1,shine*2/3,true);
                }
                return;
            }
            // Cloth sheds two short beads with unequal arcs. A softer leaf
            // holds the second bead, then slips it off its edge.
            int step = (age+1)/3+1;
            int rise = age<=4 ? 2 : age<=7 ? 3 : age<=9 ? 2 : 1;
            int a = shine*(13-age)/12;
            Dot(x+sign*step,y-rise,1,1,a,true);
            if (surface == Catch.Leaf)
                Dot(x-sign,y+(age<8 ? 0 : age-7),1,1,a*2/3,true);
            else if (age<9)
                Dot(x-sign*(1+step/2),y-(age<7 ? 1 : 0),1,1,a*3/4,true);
        }

        void Dot(int x, int y, int w, int h, int alpha, bool high=false)
        {
            if (alpha<=0 || At(x,y)==Surface.Hidden || At(x+w-1,y+h-1)==Surface.Hidden) return;
            var batch = high ? splashes ??= new WeatherPixels(grid,"Rain on silhouettes",AnimatedEntityRenderer.BodySortingOrder+3) : drops;
            batch.Rect(x,y,w,h,Ink(high ? 0xbde4ec : 0xa6cad8,alpha/255f));
        }
    }
}
