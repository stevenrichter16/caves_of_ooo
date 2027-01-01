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
        internal enum Catch : byte { None, Body, Leaf, Board, Bank, Lid }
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
        struct PoseEdge
        {
            internal RainRim Rim;
            internal int Left, Bottom;
            internal bool Flip;
            internal Catch Kind;
        }
        PoseEdge[] poses = new PoseEdge[128];
        int poseCount;
        bool samplingPoses, posesChanged;
        readonly Strike[] struck = new Strike[Count];
        // Small beads only become legible in the last few pixels above a
        // silhouette. Index those trajectories in groups of four parallel
        // lines. Multiple heads, lids and shoulders can share a single path.
        const int Strips = (Lines+3)/4;
        readonly bool[] occupied = new bool[Strips*Zone.Height];
        readonly ushort[] strips = new ushort[Strips*Zone.Height];
        Strike[] caught;
        int stripCount, fixedStrips;
        WeatherPixels splashes;
        uint showerSeed;
        bool rebuild;

        void ResetContacts()
        {
            splashes?.Hide();
            rims.Clear();
            movingEdges.Clear();
            Array.Clear(struck,0,Count);
            if (caught != null) Array.Clear(caught,0,caught.Length);
            rebuild = true;
        }

        bool PrepareContacts(bool repainted)
        {
            posesChanged = rebuild || repainted;
            if (posesChanged)
            {
                while (stripCount>0) occupied[strips[--stripCount]] = false;
                Array.Clear(decks,0,Count);
                Array.Clear(lines,0,Lines);
                pointCount = 0;
                movingEdges.Clear();
                if (Scenery) Scenery.CatchRain(current,this);
                Array.Copy(lines,fixedLines,Lines);
                fixedCount = pointCount;
                fixedStrips = stripCount;
                rebuild = false;
            }
            // A stride or hit reaction can continue between rain samples.
            // Compare the actual submitted profiles, including when the
            // drop clock is held. A change of tint alone costs no rebuild.
            int previous = poseCount;
            poseCount = 0;
            samplingPoses = true;
            if (movingEdges.Count>0)
            {
                if (Scenery) Scenery.PrepareNearbyBodies(current);
                foreach (var edge in movingEdges) DrawnEdge(edge);
            }
            if (Actors) Actors.CatchRain(current,this);
            samplingPoses = false;
            if (!posesChanged && previous==poseCount) return false;

            while (stripCount>fixedStrips) occupied[strips[--stripCount]] = false;
            Array.Copy(fixedLines,lines,Lines);
            pointCount = fixedCount;
            for (int n=0;n<poseCount;n++)
            {
                ref readonly var p = ref poses[n];
                Index(p.Rim,p.Left,p.Bottom,p.Flip,p.Kind);
            }
            return true;
        }

        void Register(RainRim rim, int left, int bottom, bool flip, Catch kind)
        {
            if (rim.Empty) return;
            if (!samplingPoses) { Index(rim,left,bottom,flip,kind); return; }
            if (poseCount==poses.Length) Array.Resize(ref poses,poses.Length*2);
            ref var previous = ref poses[poseCount++];
            if (previous.Left==left && previous.Bottom==bottom && previous.Flip==flip
                && previous.Kind==kind && previous.Rim.SameAs(rim)) return;
            previous = new PoseEdge { Rim=rim, Left=left, Bottom=bottom, Flip=flip, Kind=kind };
            posesChanged = true;
        }

        void Index(RainRim rim, int left, int bottom, bool flip, Catch kind)
        {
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
                if (kind is not (Catch.Body or Catch.Lid)) continue;
                int strip = y/H*Strips + line/4;
                if (occupied[strip]) continue;
                occupied[strip] = true;
                strips[stripCount++] = (ushort)strip;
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

        void FineRain(long frame)
        {
            if (stripCount==0) return;
            caught ??= new Strike[occupied.Length];
            for (int n=0;n<stripCount;n++)
            {
                // Position and time belong to the world, never to the actor.
                // A traveler can walk out of the path, or into a falling drop.
                int strip = strips[n];
                uint seed = Mix(showerSeed ^ (uint)strip ^ 0x968aa4b9u);
                int period = 45+(int)(seed % 34);
                long clock = frame+(seed>>8)%period;
                uint r = Mix(seed ^ (uint)(clock/period));
                int phase = (int)(clock%period)-18-(int)(r>>24)*(period-31)/256;
                if (phase>11 || phase < -17) continue;
                int line = strip%Strips*4+(int)(r&3);
                int floor = (strip/Strips+1)*H-1;
                var kind = Receiver(line,floor,out int top);
                if (kind is not (Catch.Body or Catch.Lid)) continue;
                int speed = 5+(int)((r>>6)&3);
                int age = phase+(floor-top)*2/speed;
                if (age < -8 || age>11) continue;
                long landing = frame-phase;
                ref var impact = ref caught[strip];
                int weight = 104+(int)((r>>9)&63);
                if (impact.Kind != Catch.None && impact.Landing == landing)
                {
                    if (impact.Kind==kind && impact.Y==top && age>=0)
                        Break(line-top/5,top,age,kind,weight,r);
                    continue;
                }
                if (age<0)
                {
                    int head = floor-(-phase*speed+1)/2;
                    int alpha = weight*Math.Min(6,age+9)/7;
                    if (head>=0) Streak(line,head,3+speed/3,alpha,true);
                }
                else if (age<=1)
                {
                    impact = new Strike { Landing=landing, Y=top, Kind=kind };
                    Break(line-top/5,top,age,kind,weight,r);
                }
            }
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
            else if (age <= 6) Ground(x,y,age,surface,alpha,r);
        }

        void Ground(int x,int y,int age,Surface ground,int weight,uint r)
        {
            // A low tick of light on wet earth. Most of it soaks in.
            // Only the larger drops throw a pair of grains back up.
            if (ground==Surface.Sand) weight=weight*2/3;
            if (ground==Surface.Hard) weight+=22;
            int sign=(r&0x40000)==0 ? -1 : 1;
            if (age<=3)
                Dot(x-(age==1 ? 1 : 0),y,age==1 ? 3 : 2,1,(weight+8)*(4-age)/5);
            if (age==0 || ground==Surface.Sand || (r&0x20000)==0 && ground!=Surface.Hard) return;
            int rise=(age is 2 or 3) && (ground==Surface.Hard || (r&0x80000)!=0) ? 2 : 1;
            Dot(x+sign*(1+age/3),y-rise,1,1,weight*(7-age)/8);
            if (age<4) Dot(x-sign,y-1,1,1,weight*(5-age)/7);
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
            if (surface == Catch.Lid)
            {
                // A hard lip sends one bead sideways and one back up.
                // Keep both away from the front face and its lock.
                if (age<3) Dot(x-(age==1 ? 1 : 0),y,age==1 ? 3 : 1,1,age<2 ? shine : weight,true);
                if (age==0) Dot(x,y-1,1,1,weight,true);
                if (age>0 && age<9)
                {
                    int lift=age<3 || age>6 ? 1 : 2;
                    Dot(x+sign*(1+age/2),y-lift,1,1,shine*(10-age)/10,true);
                    Dot(x-sign*(1+age/3),y-(age<6 ? 2 : 1),1,1,weight*(9-age)/9,true);
                }
                return;
            }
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
            if (surface==Catch.Body && age>=4 && age<=8 && (r&0x1000000)!=0) rise++;
            int a = shine*(13-age)/11;
            Dot(x+sign*step,y-rise,1,1,a,true);
            if (surface == Catch.Leaf)
                Dot(x-sign,y+(age<8 ? 0 : age-7),1,1,a*2/3,true);
            else if (age<9)
            {
                Dot(x-sign*(1+step/2),y-(age<7 ? 2 : 1),1,1,a*4/5,true);
                if (age<=4) Dot(x,y-1,1,1,a/2,true);
            }
        }

        void Dot(int x, int y, int w, int h, int alpha, bool high=false)
        {
            if (alpha<=0 || At(x,y)==Surface.Hidden || At(x+w-1,y+h-1)==Surface.Hidden) return;
            var batch = high ? splashes ??= new WeatherPixels(grid,"Rain on silhouettes",AnimatedEntityRenderer.BodySortingOrder+3) : drops;
            batch.Rect(x,y,w,h,Ink(high ? 0xbde4ec : 0xa6cad8,alpha/255f));
        }
    }
}
