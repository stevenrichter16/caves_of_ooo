using System;
using CavesOfOoo.Core;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // The pattern of the pavement survives the goods. Read only room
        // offsets from the seeded plan. Never consult a hidden resident,
        // crate, remaining wall, message, water stock or light to draw it.
        int postLine=56;
        const int SouthTurn=302, NorthTurn=480;
        const int CounterSpring=470, CounterAltar=472, CounterJars=473, PostBed=474, PostBox=476;

        void SetCounter(int worldSeed)
        {
            var post=LastCounterCompositionPlan.Create(LastCounterCompositionPlan.ZoneID,worldSeed);
            postLine=post.Profile[3].X;
            shelters=new Shelter[post.Rooms.Count];
            for(int i=0;i<shelters.Length;i++)
            {
                var t=post.Rooms[i];
                shelters[i]=new Shelter(t.X,t.Y,t.Width,t.Height,t.DoorX,t.DoorY,i);
            }
        }

        // 23 × 6, 16 × 5, 13 × 6 at their largest. The shared
        // fittings begin at 352 on this page.
        int CounterPaving(int x,int y)
        {
            int i=WorkAt(x,y);
            if(i<0)return -1;
            var t=shelters[i];
            int u=x-t.X-1,v=y-t.Y-1;
            if((uint)u>=t.W-2 || (uint)v>=t.H-2)return -1;
            return (i==0?0:i==1?144:224)+v*(t.W-2)+u;
        }

        // The east return has its short foot to the south. The long
        // return of the stepped yard leaves its passable shoulder north.
        // Reconstruct wear from the original layout even after a breach.
        int WornTurn(int x,int y)
        {
            var post=shelters[0];
            int east=post.X+post.W+1,west=post.X-1;
            int col=x-east+6;
            if((uint)col<12 && y is >=12 and <=14 && x<=postLine && (x<37 || x>43))
                return SouthTurn+(y-12)*12+col;
            col=x-west+6;
            if(west>16 && (uint)col<12 && y is >=10 and <=12)
                return NorthTurn+(y-10)*12+col;
            return -1;
        }

        void DrawCounter()
        {
            foreach(var t in shelters)
            for(int j=1;j<t.H-1;j++)
            for(int i=1;i<t.W-1;i++)
            {
                AtLoom(CounterPaving(t.X+i,t.Y+j));
                CounterRoom(t,i-1,j-1);
            }
            for(int y=10;y<=14;y++)
            for(int x=0;x<=postLine;x++)
            {
                int slot=WornTurn(x,y);
                if(slot<0)continue;
                AtLoom(slot);
                StoneLine(x,y,false,true,slot>=NorthTurn?-1:1);
            }
            OutfitWellmeet();
            AtLoom(CounterSpring);Curb(false);
            AtLoom(CounterSpring+1);Curb(true);
            AtLoom(IndexSack);TieSack();
            AtLoom(CounterAltar);LedgerStone();
            AtLoom(CounterJars);BottleRack();
            for(int i=0;i<2;i++){AtLoom(PostBed+i);PostCot(i);}
            for(int i=0;i<4;i++){AtLoom(PostBox+i);Bale(i);}
        }

        void CounterRoom(Shelter t,int i,int j)
        {
            int w=(t.W-2)*W,h=(t.H-2)*H;
            int end=(t.EntryX-t.X-1)*W+8;
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int u=i*W+x,v=j*H+y;
                int side=Math.Min(u,w-u-1),d=Math.Min(side,Math.Min(v,h-v-1));
                int course=v/6;
                int stride=u+(course%2)*7;
                int tone=((stride/15*129+course*47)%9-4)*2;
                int clay=t.Job==0?0xa05a42:t.Job==1?0xa76348:0x955244;
                int c=Tone(clay,tone);
                if(v%6==0 || stride%15==0)c=Mix(c,0x5b3232,49);
                else if(v%6==1 && stride%15>1)c=Tone(c,10);
                else if(v%6==5 && stride%15<14)c=Tone(c,-5);
                bool mat;
                if(t.Job==0)
                {
                    // Two folded ends in bond. Leave one worn tile between
                    // them. The centre aisle is for traffic and the right
                    // hand strip belongs to the outgoing packages.
                    mat=Runner(u,v,61,10,46,h-16,ref c,0x46354e,0xca824a) ||
                        Runner(u,v,111,16,31,h-28,ref c,0x893939,0xe1a351) ||
                        Runner(u,v,w-101,25,81,58,ref c,0x49334a,0xac6e47);
                    if(!mat && (side==5 || side==9))c=0xc18156;
                }
                else if(t.Job==1)
                {
                    // Paired sleeping places with an ember-coloured hearth.
                    mat=Runner(u,v,18,5,41,62,ref c,0x783735,0xd68a47) ||
                        Runner(u,v,68,5,41,62,ref c,0x783735,0xd68a47) ||
                        Runner(u,v,w-79,7,63,h-14,ref c,0x704042,0xcf9156);
                }
                else
                {
                    mat=Runner(u,v,5,6,40,61,ref c,0x4b4747,0xbb8554) ||
                        Runner(u,v,w-84,16,65,h-29,ref c,0x854233,0xd9884d);
                    if(!mat && (v==9 || v==h-12) && u%9>2)c=0xd89754;
                }
                if(mat && (u*23+v*59)%37==0)c=Tone(c,-12);
                int fromDoor=t.EntryY==t.Y?v:h-1-v;
                if(fromDoor<16 && Math.Abs(u-end)<24)
                {
                    c=Mix(c,0xe9ae66,42-fromDoor*2);
                    if(fromDoor==3)c=0xc08350;
                }
                else if(d<5)c=Mix(c,0x482539,42-d*8);
                Dot(x,y,Tone(c,N(7)-3));
            }
        }

        int PostFurniture(Entity e,RenderPart r,int x,int y) => e.BlueprintName switch
        {
            "Bed" when r.RenderString=="=" && r.ColorString=="&W" &&
                e.GetPart<BedPart>()?.ParentEntity==e => PostBed+(WorkAt(x,y)==2?1:0),
            "Shrine" when r.RenderString=="_" && r.ColorString=="&Y" && r.RenderLayer==2 &&
                e.GetPart<SanctuaryPart>()?.ParentEntity==e => CounterAltar,
            "Chair" when r.RenderString=="h" && r.ColorString=="&w" => RushSeat,
            _=>-1
        };

        Tile DispatchBody(Zone z,int x,int y,in FlatPixelGreyboxCell flat,RenderPart r)
        {
            var e=flat.Owner;
            if(e.HasTag("Creature"))return ShelterBody(z,x,y,flat,r);
            int settled=PostFurniture(e,r,x,y);
            if(settled>=0)return ShelterPiece(settled);
            switch(e.BlueprintName)
            {
                case "Well" when r.RenderString=="O" && !e.HasPart<WellSitePart>() &&
                        e.GetPart<WellPart>() is {} well && well.ParentEntity==e:
                    var water=e.GetPart<LiquidPoolPart>();
                    if(water!=null && (water.ParentEntity!=e || water.LiquidId!="water"))return null;
                    return ShelterPiece(CounterSpring+((water?.Volume??well.Stock)==0?1:0));
                case "Crate" when r.RenderString=="0" && r.ColorString=="&y" && r.RenderLayer==1 &&
                        e.GetPart<ContainerPart>()?.ParentEntity==e:
                    return ShelterPiece(PostBox+(x+3*y)%4);
                case "Sack" when r.RenderString=="u" && r.ColorString=="&w" && r.RenderLayer==1 &&
                        e.GetPart<ContainerPart>()?.ParentEntity==e:
                    return ShelterPiece(IndexSack);
                case "AlchemyShelf" when r.RenderString=="n" && r.ColorString=="&G" && r.RenderLayer==1 &&
                        e.GetPart<ContainerPart>()?.ParentEntity==e:
                    return ShelterPiece(CounterJars);
                case "Oven" when r.RenderString=="#" && r.ColorString=="&K" && r.RenderLayer==1 &&
                        !e.HasPart<OvenSitePart>():
                    return ShelterPiece(Flue+2);
                case "WatchLantern" when r.RenderString=="!" && r.ColorString=="&K" && r.RenderLayer==1 &&
                        !e.HasPart<LanternSitePart>() && e.GetPart<LightSourcePart>()?.ParentEntity==e:
                    return ShelterPiece(Lantern+(PeatWorksRelief.WarmLamp(z,e,out _)?2:0));
                case "Oven": case "WatchLantern": case "WoodenBarrel":
                    return ShelterBody(z,x,y,flat,r);
                default:return null;
            }
        }
    }
}
