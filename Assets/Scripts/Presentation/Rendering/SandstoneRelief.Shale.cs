using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class SandstoneRelief
    {
        internal static bool CaveSubstrate(Entity e)
            => OrdinaryFloor(e) || FlatPixelLimestoneCavesCatalog.OrdinaryRubble(e);

        bool TryVent(Zone zone,int x,int y,Entity top,out Tile vent)
        {
            vent=null;
            var cell=zone.GetCell(x,y);
            if(cell==null || !cell.Explored || !cell.IsVisible || cell.GetTopVisibleObject()!=top) return false;
            Entity mouth=null;
            foreach(var entity in cell.Occupants)
            {
                if(entity.BlueprintName!="FrostVent") continue;
                if(mouth!=null || !FlatPixelFallbackCatalog.CurrentOwner(zone,cell,entity,out _)
                    || !FlatPixelFrostVentCatalog.Eligible(entity)) return false;
                mouth=entity;
            }
            if(mouth==null) return false;
            foreach(var e in cell.Occupants)
            {
                if(e==mouth || !FlatPixelFallbackCatalog.CurrentOwner(zone,cell,e,out _)) continue;
                if(!Above(e) && !CaveSubstrate(e)) return false;
            }
            vent=Frame(Vent+((x+y)&1));
            return true;
        }

        sealed partial class Painter
        {
            // Long, interrupted bedding lines in the path. Broken tips are
            // short and dark so loose stone remains distinct from equipment.
            void ShaleFloor(int ox,int oy)
            {
                const float turn=2*Mathf.PI;
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int i=ox+x,j=oy+y;
                    float u=i*turn/(12*W),v=j*turn/(12*H);
                    float fold=3*v+u+.17f*Mathf.Sin(4*u+v)+.08f*Mathf.Cos(3*u-4*v);
                    int bed=(int)(fold*13f+1000);
                    int grain=Salt(i/6,bed/2);
                    int d=3*(int)(2*Mathf.Sin(fold)+1.4f*Mathf.Cos(2*u-3*v));
                    if(bed%11<=1 && grain%5>1) d+=bed%11==0?-7:6;
                    if(grain%22==1 && i%6<4) d+=bed%2==0?-7:12;
                    if(Salt(i/3,j)%11==1) d+=4;
                    Dot(x,y,new Color32((byte)(49+d),(byte)(61+d),(byte)(83+d),255));
                }
            }

            // Bent stacks of plates. Keep the outer break bright, leave a
            // blue-black overhang under each separating sheet.
            void ShaleFace(int m,int v)
            {
                bool left=(m&West)==0,right=(m&East)==0,top=(m&North)==0,face=(m&South)==0;
                for(int x=0;x<W;x++)
                for(int y=0;y<H;y++)
                {
                    int fold=v==0 ? (15-x)/6 : (x+1)/7;
                    int cut=(x+v*5)%11;
                    int lip=5+fold+(cut<2?1:0), f=y-lip;
                    int offset=y+(v==0?x/5:(15-x)/6);
                    int grain=Salt(x/4+v,offset/3);
                    Color32 ink;
                    if((left && x==0) || (right && x==15) || (top && y==0)) ink=Ink;
                    else if(!face || f<0)
                    {
                        ink=grain%4==0 ? C(0x46516b) : C(0x39415c);
                        if(offset%9==0 && grain%3!=0) ink=C(0x596682);
                        if(offset%9==1) ink=C(0x292b44);
                        if(top && y==1) ink=C(0x7d91aa);
                        if(left && x==1 || right && x==14) ink=C(0xa6b8c4);
                        if(left && x==2 || right && x==13) ink=offset%5>2?C(0x7084a4):C(0x506183);
                    }
                    else if(y>=22) ink=Ink;
                    else if(f==0) ink=cut>3 ? C(0xc1d5d9) : C(0x859eb8);
                    else if(f==1) ink=C(0x6e829e);
                    else
                    {
                        int band=(y+fold+v)%5;
                        ink=band switch
                        {
                            0 => grain%3==0 ? C(0x485470) : C(0x647c9a),
                            1 => C(0x404860),
                            2 => C(0x292940),
                            _ => C(0x1b1b2e)
                        };
                        if(cut==3 && y<14 || cut==8 && y>15) ink=Ink;
                        if(y>=20) ink=C(0x232133);
                    }
                    Dot(x,y,ink);
                }
            }

            // Their shared anatomy follows the original cave bestiary. The
            // long face has a jaw and no eye. Bent wrists frame the open space
            // below the ribs, clear of the raised tail.
            void PaleStalker()
            {
                const string figure=
                    "............###."+
                    "...........#w..#"+
                    "..........#b#..."+
                    "..........#s#..."+
                    "......#####bb#.."+
                    ".....#wwww##wb#."+
                    "....#wbwwbw##bs#"+
                    "...#wwbsbbww#bs#"+
                    "..#wwbsbssbbbs#."+
                    ".#wwwbbss#bwb#.."+
                    "#wwwbbs#s#sbb#.."+
                    "#wbbbs#s#.#bs#.."+
                    "#brr#bb#..#s#..."+
                    ".#w#sb#....#b#.."+
                    "..#b#s#....#s#.."+
                    ".#bs#s#...#bw#.."+
                    ".#s#.#b#..###..."+
                    "#wb##bw#........"+
                    "#w###w##........";
                Foot(7,20,6);
                for(int i=0;i<figure.Length;i++)
                {
                    char c=figure[i];
                    if(c=='.') continue;
                    Dot(i%W,3+i/W,c switch
                    {
                        'w' => C(0xfff4d2), 'b' => C(0xbbcdbe),
                        's' => C(0x757790), 'r' => C(0xb24853), _ => Ink
                    });
                }
            }

            void FrostMouth(int v)
            {
                var ice=C(0x98e9f6); var white=C(0xe7fffa);
                var blue=C(0x468eb7); var rim=C(0x27485d);
                Foot(8,19,6);
                Run(2,14,12,Ink);Run(1,15,14,Ink);Run(2,16,12,Ink);
                Run(3,17,10,rim);Run(4,18,7,rim);
                Run(2,13,11,blue);Run(5,12,6,ice);
                Run(4,14,7,C(0x135073));Run(6,14,4,C(0x50ccdc));
                Run(1,15,3,ice);Run(3,16,3,white);Run(6,17,5,ice);Run(11,16,3,blue);
                Run(12,14,2,white);Run(13,13,2,ice);Dot(14,12,blue);
                for(int i=0;i<3;i++)
                {
                    int a=i*4+3;
                    for(int k=0;k<3+i;k++)
                    {
                        Dot(a,17+k,blue); Dot(a+1,16+k,k<2?white:ice);
                    }
                }
                // Split wisps, brighter where the vapor leaves the crevice.
                for(int k=0;k<10;k++)
                {
                    int a=6+(v==0?1:-1)*((k+1)/3%2==0?1:-1);
                    Run(a,13-k,3,C(0x99eeff,205-k*14));
                    if(k<7) Run(10-k/3,12-k,2,C(0xbdfffc,175-k*14));
                }
                Dot(10+v,3,ice);Dot(3,8-v,white);Dot(12,10+v,ice);
            }
        }
    }
}
