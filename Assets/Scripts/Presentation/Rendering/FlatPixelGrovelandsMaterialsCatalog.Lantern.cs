using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public sealed partial class FlatPixelGrovelandsMaterialsCatalog
    {
        // The instant of feeding is ephemeral. Only the dust left on the
        // skin is persistent, so returning or loading cannot replay the sip.
        SeasonalStandTile[] wingTiles;
        Texture2D wingSheet;
        Tile dustyFruit;
        const int Hover=4, Dust=9;
        // A second sip must not strand an earlier pair on its last frame.
        // Keep the original cells' coordinates without retaining a zone.
        readonly struct Visit
        {
            readonly System.WeakReference<Entity> visitor, visited;
            internal readonly Vector2Int From, To;
            internal readonly double Finish;
            internal int Direction => (From.y-To.y+1)*3+To.x-From.x+1;

            internal Visit(Entity animal, Entity fruit)
            {
                var zone=animal.SpatialZone;
                var from=zone.GetEntityCell(animal);
                var to=zone.GetEntityCell(fruit);
                From=new Vector2Int(from.X,from.Y);
                To=new Vector2Int(to.X,to.Y);
                visitor=new System.WeakReference<Entity>(animal);
                visited=new System.WeakReference<Entity>(fruit);
                Finish=Time.realtimeSinceStartupAsDouble+.85;
            }

            internal bool Visible(Zone zone, bool animal, out Entity owner)
            {
                var at=animal ? From : To;
                var cell=zone.GetCell(at.x,at.y);
                return (animal ? visitor : visited).TryGetTarget(out owner)
                    && WorldResourceActions.DisclosedGroundOccupant(owner,zone,cell)
                    && zone.GetEntityCell(owner)==cell && cell.GetTopVisibleObject()==owner;
            }
        }

        System.Collections.Generic.List<Visit> visits;
        void Feeding(Entity animal,Entity fruit)
        {
            if(admits(animal.SpatialZone)) visits.Add(new Visit(animal,fruit));
        }

        int VisitRow(Entity subject)
        {
            for(int i=visits.Count-1;i>=0;--i)
            {
                var v=visits[i];
                if(Time.realtimeSinceStartupAsDouble>=v.Finish ||
                    !v.Visible(subject.SpatialZone,true,out var moth) ||
                    !v.Visible(subject.SpatialZone,false,out var fruit)) continue;
                if(subject==moth) return v.Direction;
                if(subject==fruit) return Dust;
            }
            return Hover;
        }

        internal void CancelVisits() => visits?.Clear();

        // LoopOnce holds its last pose. Retire it even between turns using
        // the owning renderer's incremental path, never an overlay write.
        internal void ReconcileVisits(Zone zone, System.Action<int,int,string> dirty, double? now)
        {
            if(visits==null || visits.Count==0) return;
            if(zone==null || WorldLocationContext.For(zone)?.ActiveZone!=zone ||
                !FlatPixelFallbackCatalog.IsCurrentGraph(zone))
            {
                visits.Clear();
                return;
            }
            double time=now ?? Time.realtimeSinceStartupAsDouble;
            for(int i=visits.Count-1;i>=0;--i)
            {
                var v=visits[i];
                bool moth=v.Visible(zone,true,out _), fruit=v.Visible(zone,false,out _);
                if(moth && fruit && time<v.Finish) continue;
                visits.RemoveAt(i);
                if(moth) dirty(v.From.x,v.From.y,"Lantern-moth hover");
                if(fruit) dirty(v.To.x,v.To.y,"Settled wing dust");
            }
        }

        bool Lantern(Entity owner,out Tile tile)
        {
            tile=null;
            if(owner.BlueprintName!="GroveLanternMoth" || Owned<BrainPart>(owner)==null ||
                Owned<RenderPart>(owner) is not { Visible:true,RenderString:"m" } art ||
                !string.IsNullOrEmpty(art.VisualID) || !string.IsNullOrEmpty(art.VisualVariant)) return false;
            PrepareVisit();
            if(wingSheet==null) PaintWings();
            int row=VisitRow(owner);
            if(wingTiles[row]==null)
            {
                var poses=new Sprite[12];
                for(int i=0;i<poses.Length;i++)
                    poses[i]=Frame(wingSheet,new Rect(i*16,row*24,16,24),Vector2.one*.5f);
                wingTiles[row]=Animated(poses,14,row!=Hover);
            }
            tile=wingTiles[row];
            return true;
        }

        // Broad forewings fold toward the body, the lower pair trails behind.
        // Three pale bands on each wing stay legible through the upstroke.
        void PaintWings()
        {
            const int frames=12, stride=16*frames;
            var ink=new Color32[stride*24*9];
            for(int r=0;r<9;r++)
            for(int i=0;i<frames;i++)
            {
                int reach=r==Hover ? 0 : Mathf.Clamp(Mathf.Min(i-1,10-i),0,2);
                int dx=reach*(r%3-1), dy=reach*(r/3-1);
                int t=i%6, fold=reach>0 ? reach : t<3 ? t : 5-t;
                int y=12+2*dy+(reach==0 && i>=3 && i<=8 ? 1 : 0);
                void P(int x,int h,int c)=>ink[(r*24+h)*stride+i*16+x+dx]=Rgb(c);
                const int edge=0x22192e, vein=0x684575, soft=0x9c779a, lamp=0xfff8b7, honey=0xf8c255;
                for(int side=0;side<2;side++)
                {
                    void D(int u,int v,int c)=>P(side==0 ? 7-u : 8+u,y+v,c);
                    for(int u=1;u<=7-fold;u++)
                    {
                        int top=2+(u+1)/2+fold-(u==7-fold?1:0);
                        int bottom=u==7-fold ? 0 : u>=5-fold ? -2 : -3;
                        for(int v=bottom;v<=top;v++)
                        {
                            bool border=v==top || v==bottom || u==7-fold;
                            D(u,v,border ? edge : v==top-1 ? honey : v>=1 ? soft : vein);
                        }
                        if(u>=2 && u<7-fold)
                        {
                            D(u,top-2,lamp);
                            D(u,(u-1)/3,0xffdc7a);
                            D(u,bottom+1,u<4 ? lamp : honey);
                        }
                    }
                    for(int h=-3;h<=3;h++) D(0,h,edge);
                    D(0,-2,vein);D(0,0,0xc77235);D(0,1,honey);
                    D(1,2,edge);D(1,3,edge);D(2,4,edge);D(3,5,lamp);
                    if(reach>0)
                    {
                        // The head follows the real food through any of eight
                        // approaches. Strokes fit the animal's own tile even
                        // with an unrelated occupant in the next square.
                        int facing=dy<0 ? -1 : 1;
                        D(0,2*facing,0xfffaa3);
                        if(dx==0 || (dx>0)==(side==1))
                        {
                            D(1,3*facing,honey);
                            D(2,4*facing,0xffffd9);
                            if(i>=4 && i<=7) D(3+(7-i)/2,5*facing,0xffffd9);
                        }
                    }
                }
            }
            wingSheet=OrchardTexture("Lantern-moth wings",stride,24*9,ink);
        }

        void PrepareVisit()
        {
            if(wingTiles!=null) return;
            wingTiles=new SeasonalStandTile[Dust+1];
            visits=new System.Collections.Generic.List<Visit>(1);
            WindfallJuicePart.Fed+=Feeding;
        }

        Texture2D dustSheet;
        void PaintDust(Color32[] apple)
        {
            PrepareVisit();
            const int frames=12, stride=16*frames;
            var ink=new Color32[stride*24];
            for(int i=0;i<frames;i++)
            {
                for(int y=0;y<24;y++)
                    System.Array.Copy(apple,(y+32)*48+16,ink,y*stride+i*16,16);
                void Dot(int x,int y,int c)=>ink[y*stride+i*16+x]=Rgb(c);
                for(int j=0;j<3;j++)
                {
                    int age=i-1-j;
                    if(age<0) continue;
                    int x=6+j*2, y=11-j;
                    if(age<7)
                    {
                        int u=x+(j-1)*(7-age)/2, v=y+8-age;
                        Dot(u,v,0xffffcd);
                        if(age==2 || age==5)
                        {
                            Dot(u-1,v,0xf2b966);Dot(u+1,v,0xf2b966);
                            Dot(u,v+1,0xffeba4);Dot(u,v-1,0xffeba4);
                        }
                    }
                    else { Dot(x,y,0xfffee1);Dot(x-1,y,0xffdc83); }
                }
            }
            dustSheet=OrchardTexture("Lantern dust on fruit",stride,24,ink);
            var poses=new Sprite[frames];
            for(int i=0;i<frames;i++)poses[i]=Frame(dustSheet,new Rect(i*16,0,16,24),Vector2.one*.5f);
            wingTiles[Dust]=Animated(poses,14,true);
            dustyFruit=ScriptableObject.CreateInstance<Tile>();
            dustyFruit.hideFlags=HideFlags.HideAndDontSave;
            dustyFruit.sprite=poses[frames-1];
            dustyFruit.flags=TileFlags.None;
            dustyFruit.colliderType=Tile.ColliderType.None;
        }
    }
}
