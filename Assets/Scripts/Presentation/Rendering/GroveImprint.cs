using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    // Only native, uncovered moss and stone receive the print. In particular
    // the same coordinate in a remembered view, an ice patch, a pool or a
    // replacement sprite must not acquire it.
    internal sealed class ForestFloorTile : Tile
    {
        internal bool Stone;
    }

    // One world-registered, point-sampled stain per surface. This is a material
    // on the existing terrain pass, never a decal stack, occupant or light.
    // It is independent of the passage of turns and of the moving camera.
    internal sealed partial class GroveImprint : IDisposable
    {
        const int W=16, H=24, Width=W*Zone.Width, Height=H*Zone.Height;
        Texture2D plate;
        Color32[] ink;
        uint seed;
        bool active;
        bool mouth;
        internal bool Accepts(ForestFloorTile tile) => active && tile.Stone==mouth;
        internal Texture2D Texture => active ? plate : null;
        internal byte[] Canopy { get; private set; }
        internal float RayFilter { get; private set; }

        internal void Prepare(GrovelandsCompositionPlan plan, int site, bool fold = false)
        {
            bool wild=plan!=null && GrovelandsCompositionPlan.IsWildernessZone(plan.ZoneID);
            mouth=site>=0;
            active=wild || mouth;
            Canopy=null;
            Clearing=Vector4.zero;
            RayFilter=0;
            if (!active) return;
            if (!plate)
            {
                plate=new Texture2D(Width,Height,TextureFormat.RGBA32,false,true)
                {
                    name="Grovelands soil", filterMode=FilterMode.Point,
                    wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave
                };
                ink=new Color32[Width*Height];
            }
            else Array.Clear(ink,0,ink.Length);
            seed=unchecked((uint)(wild ? plan.Seed*139 ^ plan.WorldX*563 ^ plan.WorldY*59 : site+781));
            if (fold && plan.ZoneID == LooseEndPlan.ZoneID) DrawLooseEnd(plan);
            else if (fold && plan.ZoneID == BroadstepPlan.ZoneID) DrawBroadstep(plan);
            else if (fold) DrawEarfold(plan);
            else if(wild)
            {
                if (plan.Site.Current) Subsoil(plan);
                WeatheredGround(plan);
                if (plan.Site.Current)
                {
                    DrawTrails(plan);
                    TraceWood(plan);
                }
                if(plan.Formation==Formation.Grove)
                {
                    if (!plan.Site.Current) SpringLight(plan);
                    DrawSpring(plan);
                }
                else if(plan.Formation==Formation.TendrilFen) DrawFen(plan);
                else if(plan.Formation==Formation.FruitingWall) DrawWall(plan);
                else if(plan.Formation==Formation.CompostingField) DrawField(plan);
                if (plan.Site.Current)
                {
                    CanopyLight(plan);
                    ShapeWall(plan);
                    ShapeField(plan);
                    DrawRoof(plan);
                }
            }
            else DrawMouth(site);
            plate.SetPixels32(ink);
            plate.Apply(false,false);
        }

        public void Dispose()
        {
            PeatWorksPalette.Release(plate);
            PeatWorksPalette.Release(roof);
            roof=null;
            branches=null;
            shelves=null;
            Clearing=Vector4.zero;
            plate=null;
            ink=null;
            Canopy=null;
        }

        // The canopy is stored in tilemap order, like the lighting texture.
        // Keep the young aisle open, shelter the mature west approach and
        // close the thicket in around a pool of light. Use only the broad
        // composition, never the location or state of an undisclosed plant.
        void SpringLight(GrovelandsCompositionPlan p)
        {
            Canopy=new byte[Zone.Width*Zone.Height];
            bool young=p.Character=="young fringe", old=p.Character=="reclaiming thicket";
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
            {
                float dx=x-p.FocalX, dy=(y-p.FocalY)*1.5f;
                float lane=dx-.43f*dy;
                float radius=Mathf.Sqrt(dx*dx+.95f*dy*dy);
                float weight=Mathf.Clamp01((23-radius)*.13f);
                float cover;
                if(young)
                    cover=24+30*Mathf.Sin(.68f*lane+1)+10*Mathf.Abs(dy);
                else if(old)
                    cover=205*Mathf.Clamp01((radius-5)*.16f)+15*Mathf.Sin(.7f*lane);
                else
                    cover=175*Mathf.Clamp01((Mathf.Abs(lane-2)-2)*.21f)+(lane<-2 ? 36 : 0);
                Canopy[(Zone.Height-y-1)*Zone.Width+x]=(byte)Mathf.Clamp(cover*weight,0,220);
            }
        }

        // All art coordinates are north-down native pixels. Pigments are
        // ratios against the underlying plate, with 0x808080 neutral.
        const int Cut=0x463948, Umber=0x976655, Root=0xb49168, Wet=0x416c7c,
            Mould=0x5c544a, Silk=0xbcb7a0, Moss=0x74945f, Leaf=0xc78749;

        int N(int max)
        {
            seed=unchecked(seed*1664525u+1013904223u);
            return (int)((seed>>16)%(uint)max);
        }
        void Mark(int x,int y,int tone,int opacity)
        {
            if ((uint)x>=Width || (uint)y>=Height || opacity<=0) return;
            ink[(Height-y-1)*Width+x]=new Color32((byte)(tone>>16),(byte)(tone>>8),
                (byte)tone,(byte)Min(opacity,255));
        }
        void Dash(int x,int y,int length,int tone,int opacity)
        {
            for(int i=0;i<length;i++)Mark(x+i,y,tone,opacity);
        }
        void Line(int x,int y,int u,int v,int tone,int opacity)
        {
            int steps=Max(1, Max(Abs(x-u),Abs(y-v)));
            for(int i=0;i<=steps;i++)
                Mark(x+(u-x)*i/steps,y+(v-y)*i/steps,tone,opacity);
        }
        // Uneven edges and a darker base. Keep adjacent marks in clumps.
        void Patch(int x,int y,int rx,int ry,int tone,int opacity)
        {
            for(int j=-ry;j<=ry;j++)
            {
                int r=(int)(rx*Mathf.Sqrt(1-(float)(j*j)/(ry*ry)));
                int left=-r-N(3),right=r+N(3);
                for(int i=left;i<=right;i++)
                {
                    int feather=Min(8,Min(ry-Abs(j)+1,Min(i-left,right-i)+1));
                    Mark(x+i,y+j,tone,opacity*feather*(10+N(4))/104);
                }
            }
        }
        void Litter(int x,int y,int amount,int tone)
        {
            for(int i=0;i<amount;i++)
            {
                int dx=x+N(25)-N(25), dy=y+N(13)-N(13);
                int w=2+N(4), side=N(2)==0 ? -1:1;
                Dash(dx,dy+1,w,Cut,132);
                Dash(dx,dy,w,tone,130+N(100));
                Dash(dx+side,dy-1,w-1,i%3==0 ? Moss : Root,130);
                Mark(dx+(side==1?w:-1),dy-2,Mould,160);
            }
        }

        // A root tapers into two thin impressions. The warm ridge always
        // sits on the north edge, even on the return side of a fork.
        void Rootlet(int x,int y,int u,int v,int width,int tone=Root)
        {
            int dx=u-x,dy=v-y, length=Max(1,Max(Abs(dx),Abs(dy)));
            int bend=N(2)==0 ? 1:-1, phase=N(50);
            for(int j=0;j<=length;j++)
            {
                float t=j/(float)length;
                float wave=(float)(bend*Sin(t*PI)*(6*Sin(t*6+phase)+2*Sin(t*15)));
                int a=x+dx*j/length+(int)(wave*dy/length);
                int b=y+dy*j/length-(int)(wave*dx/length);
                int h=(int)(width*(1-t)), fade=(int)(200-98*t);
                for(int k=-h;k<=h+1;k++)
                {
                    int px=a+(Abs(dy)>Abs(dx)?k:0);
                    int py=b+(Abs(dy)>Abs(dx)?0:k);
                    // A broken interior fold avoids a solid tube on long roots.
                    int grain=width<3 ? Umber : (k+h+2+(int)(wave*.4f))%5;
                    int color=k==h+1 ? Cut : k==-h ? tone : k==h ? Mould :
                        grain==0 ? 0x694743 : grain==1 ? 0xab8456 : Umber;
                    Mark(px,py,color,fade-N(25));
                }
                if(j==length/2 && width>=2)
                    Rootlet(a,b,a+dx/3+bend*dy/3,b+dy/3-bend*dx/3,width/2,tone);
                if(j==length*3/4 && width>0)
                    Line(a,b,a+dx/5-bend*dy/5,b+dy/5+bend*dx/5,tone,128);
            }
        }
    }
}
