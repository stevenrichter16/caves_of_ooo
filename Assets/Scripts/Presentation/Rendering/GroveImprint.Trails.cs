using System;
using System.Buffers;
using CavesOfOoo.Core;
using UnityEngine;
using Landing = CavesOfOoo.Core.GrovelandsCompositionPlan.Landing;
using Traffic = CavesOfOoo.Core.GrovelandsCompositionPlan.Traffic;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        void DrawTrails(GrovelandsCompositionPlan p)
        {
            if (p.West.Use==Traffic.None && p.North.Use==Traffic.None &&
                p.South.Use==Traffic.None && p.East.Use==Traffic.None && LocalUse(p)==Traffic.None) return;
            byte[] wear=ArrayPool<byte>.Shared.Rent(Width*Height);
            try
            {
                Array.Clear(wear,0,Width*Height);
                WalkTrails(p,wear);
                ExposeSoil(p,wear);
            }
            finally { ArrayPool<byte>.Shared.Return(wear); }
        }

        // A cart moving between working plots, a congregation and a picker
        // following the outer shelves can wear a path inside one clearing.
        internal static Traffic LocalUse(GrovelandsCompositionPlan p)
        {
            if (p.Formation==Formation.CompostingField && p.Site.Prominence>=GroveProminence.Minor)
                return Traffic.Cart;
            if (p.Site.Layout==GroveLayout.Procession && p.Site.Prominence!=GroveProminence.Quiet)
                return Traffic.Lane;
            if (p.HasReturn && p.Formation==Formation.FruitingWall) return Traffic.Foot;
            return Traffic.None;
        }

        // Only the worn parts of a crossing survive in the moss. Walk the
        // actual reserved spine between the relevant junctions. Two travelers
        // entering on the same side of the spring can miss the spring entirely.
        internal static void WalkTrails(GrovelandsCompositionPlan p,byte[] wear)
        {
            Span<Landing> ends = stackalloc Landing[4];
            int count=0;
            if (p.West.Use!=Traffic.None) ends[count++]=p.West;
            if (p.North.Use!=Traffic.None) ends[count++]=p.North;
            if (p.South.Use!=Traffic.None) ends[count++]=p.South;
            if (count>=2 && ends[count-2].Join>ends[count-1].Join)
                (ends[count-2],ends[count-1])=(ends[count-1],ends[count-2]);
            if (p.East.Use!=Traffic.None) ends[count++]=p.East;
            if (count==0)
            {
                Traffic use=LocalUse(p);
                if (use==Traffic.None) return;
                int a=p.FocalX, b=p.FocalX;
                if (use==Traffic.Cart)
                {
                    a=p.GetBed(0).X-2;
                    b=p.GetBed(1).X+p.GetBed(1).Width+2;
                }
                else
                {
                    a=p.FlankX+p.LongSide*(use==Traffic.Foot ? p.ReturnWidth+6 : 6);
                    b-=p.LongSide*9;
                }
                Trail(p,wear,Interior(Clamp(a,5,74)),Interior(Clamp(b,5,74)));
            }
            else if (count==1)
            {
                var entry=ends[0];
                // Some visitors stop at a side clearing. Even a well-used
                // approach is almost gone before it reaches the water.
                int stop=p.FocalX;
                if (p.Formation==Formation.Grove && entry.Join>stop)
                    stop+=p.RadiusX+2;
                if (entry.Use==Traffic.Trace && Abs(entry.Join-stop)>21)
                    stop+=(entry.Join-stop)/2;
                Trail(p,wear,entry,Interior(stop));
            }
            else if (count==4)
            {
                // Keep two independent bends instead of an enormous crossroads.
                Trail(p,wear,ends[0],ends[1]);
                Trail(p,wear,ends[2],ends[3]);
            }
            else
            {
                Trail(p,wear,ends[0],ends[count-1],outside:count==2);
                if (count==3) Trail(p,wear,ends[1],Interior(ends[1].Join),spur:true);
            }

            Landing Interior(int x) => new Landing(x,p.SpineY(x),0,0,x,Traffic.None);
        }

        static Vector2 Ground(int x,int y) => new Vector2(x*W+W/2,y*H+H/2);

        // Round each turn within the two shoulders of the dry approach.
        // The strip extends past the boundary to give the facing bank the
        // same width and tangent. No new samples are needed when moving.
        static void Trail(GrovelandsCompositionPlan p,byte[] wear,Landing start,Landing end,
            bool spur=false,bool outside=true)
        {
            // One sample every four columns, plus both entries and the bypass.
            const int maxNodes=Zone.Width/4+16;
            Span<Vector2> nodes=stackalloc Vector2[maxNodes];
            int n=0;
            bool localOnly=start.Use==Traffic.None;
            if (!localOnly) AddLanding(nodes,ref n,start,true);
            if (localOnly || start.Y==0 || start.Y==Zone.Height-1)
                nodes[n++]=Ground(start.Join,p.SpineY(start.Join));
            int sign=Sign(end.Join-start.Join);
            int flank=p.FlankX, radius=p.ReturnWidth;
            bool loop=outside && p.HasReturn &&
                (flank-start.Join)*sign>=radius && (end.Join-flank)*sign>=radius;
            int x=start.Join;
            while (Abs(end.Join-x)>5)
            {
                if (loop && (flank-x)*sign<=radius+4)
                {
                    int a=flank-sign*radius;
                    if (a!=x) nodes[n++]=Ground(a,p.SpineY(a));
                    nodes[n++]=Ground(flank-sign*4,p.ReturnY);
                    nodes[n++]=Ground(flank+sign*4,p.ReturnY);
                    x=flank+sign*radius;
                    loop=false;
                }
                else x+=sign*4;
                if (x!=end.Join) nodes[n++]=Ground(x,p.SpineY(x));
            }
            if (start.Join!=end.Join) nodes[n++]=Ground(end.Join,p.SpineY(end.Join));
            if (end.Use!=Traffic.None) AddLanding(nodes,ref n,end,false);

            Span<Vector2> line=stackalloc Vector2[maxNodes*5];
            int size=RoundBends(nodes.Slice(0,n),line);
            float length=0;
            for (int i=1;i<size;i++) length+=Vector2.Distance(line[i-1],line[i]);
            int key = p.Roll(start.X,start.Y,543);
            float r0=Radius(localOnly ? LocalUse(p) : start.Use);
            float r1=end.Use==Traffic.None ? r0 : Radius(end.Use);
            bool lost=p.Site.Layout==GroveLayout.Overgrowth || p.Site.Layout==GroveLayout.Rupture;
            float run=0, next=0;
            for (int i=1;i<size;i++)
            {
                Vector2 delta=line[i]-line[i-1];
                float extent=delta.magnitude;
                if (extent<.01f) continue;
                Vector2 dir=delta/extent;
                while (next<run+extent)
                {
                    Vector2 at=line[i-1]+dir*(next-run);
                    float edge=Min(Min(at.x,Width-at.x),Min(at.y,Height-at.y));
                    float local=Mathf.SmoothStep(0,1,(edge-20)/65);
                    float t=next/length;
                    float r=Mathf.SmoothStep(r0,r1,(t-.17f)*1.52f);
                    float weave=Noise(next/93,key)*8+Noise(next/27,key+1)*2;
                    at+=new Vector2(-dir.y,dir.x)*(weave*local);
                    float strength=Noise(next/61,key+2);
                    float decay=lost ? 1 : Mathf.Clamp01((12-r)/7);
                    r*=1+local*(.15f*strength+.13f*Noise(next/17,key+3));
                    float weight=1-local*Mathf.Clamp01(decay*.26f-strength*(.32f+.85f*decay));
                    if (!spur && end.Use==Traffic.None)
                    {
                        float distance=localOnly ? Min(next,length-next) : length-next;
                        float fade=Mathf.SmoothStep(0,1,distance/Min(152,length*.43f));
                        weight*=fade;
                        r*=.4f+.6f*fade;
                    }
                    if (weight>.025f) Tread(wear,(int)at.x,(int)at.y,r,weight);
                    // A wide stamp can advance farther without scalloping the
                    // verge. Sample tight turns and thin trails most densely.
                    next+=Min(6,Max(2,r*.25f));
                }
                run+=extent;
            }
        }

        static float Radius(Traffic use) => use switch
        {
            Traffic.Trace => 5, Traffic.Foot => 8, Traffic.Lane => 15, _ => 24
        };

        static float Noise(float t,int key)
        {
            int a=(int)t;
            return (Mathf.SmoothStep(PeatWorksRelief.Pattern(a,key),
                PeatWorksRelief.Pattern(a+1,key),t-a)-15.5f)/15.5f;
        }

        static void AddLanding(Span<Vector2> nodes,ref int n,Landing e,bool forward)
        {
            int dx=e.X==0 ? 1 : e.X==Zone.Width-1 ? -1 : 0;
            int dy=e.Y==0 ? 1 : e.Y==Zone.Height-1 ? -1 : 0;
            var lip=Ground(e.X-2*dx,e.Y-2*dy);
            var throat=Ground(e.X+2*dx,e.Y+2*dy);
            var bend=Ground(e.BendX,e.BendY);
            if (forward) { nodes[n++]=lip; nodes[n++]=throat; }
            if (dy!=0) nodes[n++]=bend;
            if (!forward) { nodes[n++]=throat; nodes[n++]=lip; }
        }

        static int RoundBends(Span<Vector2> nodes,Span<Vector2> line)
        {
            int n=0;
            line[n++]=nodes[0];
            for (int i=1;i<nodes.Length-1;i++)
            {
                Vector2 pivot=nodes[i];
                var a=Vector2.Lerp(pivot,nodes[i-1],.45f);
                var b=Vector2.Lerp(pivot,nodes[i+1],.45f);
                for(int j=0;j<=4;j++)
                {
                    float t=j*.25f;
                    line[n++]=a*((1-t)*(1-t))+pivot*(2*t*(1-t))+b*(t*t);
                }
            }
            line[n++]=nodes[nodes.Length-1];
            return n;
        }

        // A broad soft shoulder, a broken middle and a narrow strip where
        // the moss has worn right through. Accumulate pressure only. Riding
        // over the same sample twice cannot darken a bend or a junction.
        static void Tread(byte[] wear,int cx,int cy,float r,float weight)
        {
            float edge=r*1.58f+3;
            int reach=(int)edge;
            float scale=255*weight/(edge*edge);
            for (int y=Max(0,cy-reach);y<=Min(Height-1,cy+reach);y++)
            {
                int offset=y*Width;
                int dy=(y-cy)*(y-cy);
                float line=255*weight-dy*scale;
                int extent=(int)Sqrt(edge*edge-dy);
                int last=Min(Width-1,cx+extent);
                for (int x=Max(0,cx-extent);x<=last;x++)
                {
                    int pressure=(int)(line-(x-cx)*(x-cx)*scale);
                    if (pressure>wear[offset+x]) wear[offset+x]=(byte)pressure;
                }
            }
        }

        // Cluster exposed clay, leaf mould and small pieces of pale grit.
        // Coordinates continue across the seam. Even the lightest paths can
        // cross a damp patch without the outline of that patch cutting a hole.
        void ExposeSoil(GrovelandsCompositionPlan p,byte[] wear)
        {
            int wx=p.WorldX*Width,wy=p.WorldY*Height;
            for (int i=0;i<Width*Height;i++)
            {
                int weight=wear[i];
                if (weight<26) continue;
                int x=i%Width, y=i/Width, u=x+wx, v=y+wy;
                int sand=PeatWorksRelief.Pattern(u,v);
                int tuft=PeatWorksRelief.Pattern((u+v/3)/4,(v+u/7)/3);
                int patch=PeatWorksRelief.Pattern((u+v/6)/11,(v+u/5)/7);
                int grain=sand/2+tuft+patch-38;
                int a=Min(235,weight+grain*2-24);
                if (a<=0) continue;
                int tint=grain/3;
                int red=216+tint, green=151+tint, blue=134+tint;
                if (weight+grain<148) { red-=28; green-=12; blue-=18; }
                if (tuft<2 && sand<27) { red-=28; green-=23; blue-=20; }
                ref Color32 pixel=ref ink[(Height-1-y)*Width+x];
                int old=(255-a)*pixel.a/255;
                int total=old+a;
                pixel=new Color32((byte)((red*a+pixel.r*old)/total),
                    (byte)((green*a+pixel.g*old)/total),
                    (byte)((blue*a+pixel.b*old)/total),(byte)total);
                if (weight>=132 && sand==0 && tuft<4 && patch<15)
                {
                    // A low chip with its light edge to the north. Never
                    // bright enough to compete with drops or a handhold.
                    Dash(x-1,y-1,2+patch%3,0xd5ab84,168);
                    Dash(x,y,2+patch%2,0x654e3c,151);
                }
            }
        }
    }
}
