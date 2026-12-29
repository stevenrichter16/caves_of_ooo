using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class MyceliumStrikeArt
    {
        enum Fruit { Spore, Bead, Lamp, Heart, Cap }

        readonly struct Filament
        {
            internal readonly Vector2 P;
            internal readonly float Time;
            internal readonly int Order;
            internal readonly bool Near;
            internal Filament(Vector2 p,float time,int order,bool near)
                { P=p; Time=time; Order=order; Near=near; }
        }

        readonly struct Bud
        {
            internal readonly Vector2 P;
            internal readonly float Time;
            internal readonly Fruit Kind;
            internal Bud(Vector2 p,float time,Fruit kind) { P=p; Time=time; Kind=kind; }
        }

        // Lay out the complete growth on contact. Each fork starts at
        // the arrival time of its parent at that point. No gameplay RNG.
        sealed class Colony
        {
            internal readonly List<Filament> Threads = new(512);
            internal readonly List<Bud> Tips = new(48);
            internal Entity Target;
            internal Cell At, From;
            internal MyceliumKind Kind;
            internal string Strike;
            internal float Age, Lifetime;
            internal uint Seed;
            internal Vector2 Center, Forward, Edge;

            static readonly Vector2 Foot = new(0,9);
            float Sample()
            {
                Seed=WeatherPixels.Mix(Seed+17);
                return (Seed&65535)/65535f;
            }

            static Vector2 Turn(Vector2 d,float angle)
            {
                float s=Sin(angle),c=Cos(angle);
                return new Vector2(c*d.x-s*d.y,s*d.x+c*d.y);
            }

            static Vector2 Arc(Vector2 p, Vector2 mid, Vector2 q, float u)
                => (1-u)*(1-u)*p+2*u*(1-u)*mid+u*u*q;

            void Vein(Vector2 p,Vector2 mid,Vector2 q,float start,float end,int order,bool near=false)
            {
                int count=Max(2,CeilToInt(1.65f*((mid-p).magnitude+(q-mid).magnitude)));
                Vector2 last=Vector2.negativeInfinity;
                for (int i=0; i<=count; ++i)
                {
                    float t=i/(float)count;
                    var a=Arc(p,mid,q,t);
                    var pixel=new Vector2(Round(a.x),Round(a.y));
                    if (pixel==last) continue;
                    Threads.Add(new Filament(pixel,Lerp(start,end,t),order,near));
                    last=pixel;
                }
            }

            // A tight, alternating comb along the outside of a sword stroke.
            void Fern(Vector2 p,Vector2 d,int side,float start,int depth)
            {
                var mid=p+Turn(d,.42f*side)*.58f;
                var tip=p+d;
                float span=depth==2 ? .31f : depth==1 ? .133f : .065f;
                Vein(p,mid,tip,start,start+span,2-depth);
                if (depth==0) return;
                int pairs=depth==2 ? 3 : 1;
                for (int j=0; j<pairs; ++j)
                for (int k=-1; k<=1; k+=2)
                {
                    float u=(depth==2 ? .21f+.24f*j : .44f)+(k>0 ? .08f : 0);
                    var join=Arc(p,mid,tip,u);
                    var rib=Turn(d,k*(.68f+Sample()*.32f)+side*(.4f-u*.7f));
                    Fern(join,rib*((.39f-.17f*u)*(.84f+.25f*Sample())),k,start+span*u,depth-1);
                }
                Tips.Add(new Bud(tip,start+span,depth==2 ? Fruit.Bead : Fruit.Spore));
            }

            // Coarse feeding roots spread across the floor. Repeated forks
            // shrink and flatten along the same plane as the cell shadows.
            void Root(Vector2 p,Vector2 d,int side,float start,int depth)
            {
                float span=.05f+depth*.034f;
                var q=p+new Vector2(d.x,d.y*.59f);
                var bend=p+Vector2.Scale(Turn(d,side*.49f),new Vector2(.55f,.32f));
                Vein(p,bend,q,start,start+span,3-depth);
                if (depth==0)
                {
                    if (Sample()<.52f) Tips.Add(new Bud(q,start+span,Fruit.Bead));
                    return;
                }
                Root(q,Turn(d,side*(.37f+Sample()*.48f))*.69f,-side,start+span,depth-1);
                float u=.57f+.27f*Sample();
                Root(Arc(p,bend,q,u),Turn(d,-side*(.44f+Sample()*.38f))*.63f,side,start+u*span,depth-1);
            }

            // The outer antler curves inward. Each new tine repeats the
            // fork in miniature, ending in a single golden fruit.
            void Antler(Vector2 p,Vector2 d,int side,float start,int depth)
            {
                var q=p+d;
                var bend=p+Turn(d,-side*.57f)*.59f;
                float span=.059f+.024f*depth;
                Vein(p,bend,q,start,start+span,3-depth);
                if (depth==0)
                {
                    Tips.Add(new Bud(q,start+span,Fruit.Lamp));
                    return;
                }
                float u=.48f+Sample()*.18f;
                Antler(Arc(p,bend,q,u),Turn(d,side*.84f)*.65f,side,start+span*u,depth-1);
                Antler(q,Turn(d,-side*.5f)*.63f,side,start+span,depth-1);
            }

            void Circle()
            {
                Vein(Edge,Edge+new Vector2(Forward.x*6,9),Foot,0,.13f,0,true);
                // Two runners start at the cut and meet at the opposite rim.
                // Each cap waits for its own feeding vein to touch the rim.
                float angle=Atan2(-Forward.y,-Forward.x);
                Vector2 Rim(float a) => Foot+new Vector2(Cos(a)*26,Sin(a)*11);
                Vein(Foot,Foot+new Vector2(5,4),Rim(angle),.11f,.23f,0);
                for (int side=-1; side<=1; side+=2)
                for (int j=0; j<8; j++)
                {
                    float a=angle+side*j*PI/8;
                    var p=Rim(a);
                    var q=Rim(a+side*PI/8);
                    float t=.23f+j*.045f;
                    Vein(p,Rim(a+side*PI/16),q,t,t+.045f,0);
                    var join=Vector2.Lerp(p,Foot,.43f+Sample()*.22f);
                    Vein(p,(p+join)*.5f+new Vector2(-side*3,2),join,t,t+.09f,1);
                    Root(join,(join-p)*.4f,side,t+.09f,1);
                    Root(p,(p-Foot).normalized*(4+Sample()*3),side,t,1);
                    if (j%2==1) Tips.Add(new Bud(p,t+.015f,Fruit.Cap));
                }
            }

            internal void Build()
            {
                switch (Kind)
                {
                    case MyceliumKind.Sporefan:
                        Lifetime=1.14f;
                        Vein(Edge,Edge*.5f,Vector2.zero,0,.035f,0,true);
                        for (int j=-1; j<=1; j++)
                        {
                            var d=Turn(Forward,j*.91f+.11f*(Sample()-.5f));
                            Fern(Vector2.zero,d*(j==0 ? 42 : 33),j>0 ? 1 : -1,.035f+.02f*Abs(j),2);
                        }
                        break;
                    case MyceliumKind.Bloodroot:
                        Lifetime=1.28f;
                        Vein(Edge,Edge+new Vector2(Forward.x*5,7),Foot,0,.12f,0,true);
                        for (int j=0; j<6; ++j)
                        {
                            float a=.24f+j*PI/3+Sample()*.28f;
                            Root(Foot,new Vector2(Cos(a),Sin(a))*(13+Sample()*6),j%2==0 ? -1 : 1,.12f,3);
                        }
                        break;
                    case MyceliumKind.ChoirCrown:
                        Lifetime=1.46f;
                        for (int side=-1; side<=1; side+=2)
                        {
                            var baseTip=new Vector2(11*side,-5);
                            Vein(Edge,new Vector2(9*side,7),baseTip,0,.13f,0,side==Sign(Edge.x));
                            Antler(baseTip,new Vector2(side*7,-17),side,.13f,3);
                            // The two inner curls meet above the wound, then
                            // drop one luminous seed between the tines.
                            var curl=new Vector2(side*12,-25);
                            Vein(baseTip,new Vector2(side*6,-14),curl,.14f,.35f,1);
                            Vein(curl,new Vector2(side*15,-34),new Vector2(0,-31),.35f,.53f,1);
                            Vein(curl,new Vector2(side*5,-16),new Vector2(side*3,-20),.35f,.49f,2);
                        }
                        Vein(new Vector2(0,-31),new Vector2(0,-29),new Vector2(0,-25),.53f,.62f,1);
                        Tips.Add(new Bud(new Vector2(0,-25),.62f,Fruit.Heart));
                        break;
                    case MyceliumKind.FairyRing:
                        Lifetime=1.62f;
                        Circle();
                        break;
                }
            }
        }
    }
}
