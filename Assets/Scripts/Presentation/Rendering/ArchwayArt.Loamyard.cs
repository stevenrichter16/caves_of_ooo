using CavesOfOoo.Core;
using UnityEngine.Tilemaps;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // Four end masks for each of three states of decay and one pocket.
        // The soil is a separate object. A search swaps the pocket for the
        // underlying row without rebuilding the bank or its atlas.
        const int LoamFrames=16;
        readonly Tile[] loam;

        Tile BedTile(Entity e)
        {
            var zone=e.SpatialZone;
            var c=zone?.GetEntityCell(e);
            if(c==null || c.Level!=WalkLevel.Upper) return null;
            int mask=BedLinks(zone,c);
            int phase=(c.X+c.Y*3)%9;
            int variant=e.BlueprintName=="CompostCache" ? 3 : phase==2 ? 2 : phase==0 || phase==5 ? 1 : 0;
            return loam[variant*4+mask];
        }

        internal static int BedLinks(Zone zone, Cell c)
        {
            bool Joined(int x)
            {
                var n=zone.GetCell(x,c.Y,WalkLevel.Upper);
                if(n is not {IsVisible:true,Explored:true}) return false;
                for(int i=0;i<n.Objects.Count;i++)
                    if(n.Objects[i].BlueprintName=="CompostRow" && n.Objects[i].GetPart<RenderPart>()?.Visible==true)
                        return true;
                return false;
            }
            return (Joined(c.X-1)?1:0)|(Joined(c.X+1)?2:0);
        }

        readonly partial struct Painter
        {
            internal void DrawLoam(UpperLevelLayout layout,int x,int y)
            {
                bool west=!layout.TrySupport(x-1,y,out _),east=!layout.TrySupport(x+1,y,out _);
                bool near=!layout.TrySupport(x,y+1,out _),far=!layout.TrySupport(x,y-1,out _);
                bool steps=layout.TryStair(x,y,out var foot);
                for(int i=0;i<W;i++)
                {
                    int u=x*W+i;
                    int side=Min(west?i:W,east?W-1-i:W);
                    int round=side switch {0=>8,1=>6,2=>4,3=>3,4 or 5=>2,6 or 7=>1,_=>0};
                    int roll=near && !steps ? round+(int)(1.6+1.5*Sin(.106*u)) : 0;
                    int rim=Lift+roll;
                    int end=Lift+24-(far ? round+Fleck(u/5,y)%2 : 0);
                    for(int j=rim;j<end;j++)
                    {
                        int v=(Zone.Height-y)*24+j;
                        int n=Fleck(u,v);
                        int mat=Fleck((u+v/2)/5,v/4);
                        int color=(mat%6) switch {0=>0x4d5825,1=>0x555925,2=>0x425224,_=>0x485425};
                        if(n%9==0) color=0x323d1a;
                        if(n%15==3) color=0x73722e;
                        if(n%61==0) color=0xac8744;
                        if(side<=1 || far && j>=end-2) color=n%3==1 ? 0x9a9b3c : 0x344315;
                        if(near && j<rim+2) color=n%3==1 ? 0xb3ab43 : 0x79802b;
                        if(steps && (foot.y!=y ? j<rim+7 : (foot.x<x ? i : W-1-i)<5))
                            color=n%4==0 ? 0xa38648 : 0x806131;
                        Dot(i,j,color);
                    }
                    if(!near) continue;
                    Fill(i,roll,1,4,0x120f10,155);
                    // Horizontal seams of dark leaf mould, split by forked
                    // roots. A ragged green lip hangs down over the cut.
                    int tuft=Fleck(u/3,y)%4;
                    for(int j=3;j<Lift;j++)
                    {
                        int n=Fleck(u,j);
                        int layer=j+Fleck(u/9,y)%3;
                        int color=j<6 ? 0x1f171a : layer%6<2 ? 0x32201c : n%4==0 ? 0x543026 : 0x41271d;
                        if(n%27==0 && j>6) color=0x85553b;
                        int root=(u+Abs(j-10)/3+Fleck(u/24,y)%6)%13;
                        if(root==0) color=0x24171a;
                        if(root==1 && j>5 || root==(14-j)/2+2 && j>=8 && j<=13)
                            color=j>9 ? 0x99582d : 0x663822;
                        if(j>=Lift-2-tuft) color=n%3==2 ? 0x667120 : 0x303d14;
                        Dot(i,j+roll,color);
                    }
                    if(steps || side<3) continue;
                    if(Fleck(u/2,y)%8==1)
                        Fill(i,rim-5-tuft,1,4+tuft,i%2==0 ? 0x313911 : 0x657025);
                    if(i==6 && Fleck(x,y)%4==1) Cups(i,rim);
                }
            }

            void Cups(int x,int y)
            {
                for(int a=0;a<2;a++)
                {
                    int b=x+a*5, h=y+2*a;
                    Fill(b-2,h-1,5,3,0x412015);
                    Fill(b-1,h,4,2,0xb25219);
                    Fill(b-2,h+1,5,1,0xf19b2e);
                    Fill(b-1,h+2,3,1,0xffbc54);
                    Fill(b,h+1,2,1,0x7d3114);
                }
            }

            internal void Compost(int frame)
            {
                // This is soil underfoot. Mottle both margins into the
                // turf with no continuous lip, front face or cast shadow.
                for(int i=0;i<W;i++)
                {
                    int d=Min((frame&1)==0 ? i:W,(frame&2)==0 ? W-1-i:W);
                    if(d<1) continue;
                    int grain=Fleck(i/2,frame/4);
                    int center=12+(i<2 || i>13 ? 0 : grain%3-1);
                    for(int j=-5;j<=5;j++)
                    {
                        int n=Fleck(i,frame/4*13+j+6);
                        int edge=Abs(j)+Max(0,4-d);
                        if(edge>=4 && n%4<edge-2) continue;
                        int soil=n%5==0 ? 0x946047 : n%3==0 ? 0x684034 : 0x563a2c;
                        if(edge>3 || n%13==0) soil=n%2==0 ? 0x7d783d : 0x58562d;
                        Dot(i,center+j,soil);
                    }
                    if(i%6==2) Fill(i,center-2,3,1,0x8c8443);
                }
                switch(frame/4)
                {
                    case 0:
                        Fill(5,12,4,1,0x926c47);
                        Fill(8,13,4,1,0xc89962);
                        Dot(9,11,0xd1ae74);
                        break;
                    case 1:
                        Cups(5,11);
                        break;
                    case 2:
                        for(int i=3;i<=9;i+=3)
                        {
                            int u=15-(i-3)/3;
                            Fill(i,u-1,3,2,0x3c2018);
                            Fill(i,u,2,1,0xe4cc90);
                            Fill(i+2,u-2,1,2,0xe4cc90);
                            Fill(i+3,u-5,1,3,0xad855b);
                        }
                        break;
                    default:
                        // A stitched, honey-coloured pouch among the remains.
                        Fill(3,10,10,9,0x281715);
                        Fill(4,9,8,11,0x281715);
                        Fill(5,10,6,9,0xa45c27);
                        Fill(4,12,8,5,0xc88033);
                        Fill(5,18,6,1,0xffce66);
                        Fill(4,14,8,2,0x5c331a);
                        Fill(7,13,2,3,0xf4bc41);
                        Fill(5,16,2,2,0xebaa4b);
                        Dot(7,15,0xffec9b);
                        break;
                }
            }
        }
    }
}
