using CavesOfOoo.Core;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        const int RillFrames=10;
        readonly Tile[] rill;

        Tile RillItem(Entity item)
        {
            int frame=item.BlueprintName switch
            {
                "WovenBasket"=>item.GetPart<ContainerPart>()?.Contents.Count>0 ? 1 : 0,
                "Waterskin"=>item.GetPart<WaterskinPart>()?.Charges>0 ? 3 : 2,
                "WickrushCandle"=>item.GetPart<TorchLightPart>()?.ControlledFlameActive==true ? 5 : 4,
                "Beehive"=>6,
                "Honeycomb"=>7,
                "BerryBush"=>8,
                "Hatchet"=>9,
                _=>-1
            };
            return frame<0 ? null : rill[frame];
        }

        readonly partial struct Painter
        {
            // Uneven oak boards cross the direction of travel. Keep the
            // splice between adjacent cells free of rails and painted seams.
            internal void RillBoards(UpperLevelLayout plan,int x,int y)
            {
                bool west=!plan.TrySupport(x-1,y,out _),east=!plan.TrySupport(x+1,y,out _);
                bool south=!plan.TrySupport(x,y+1,out _),north=!plan.TrySupport(x,y-1,out _);
                bool across=!west && !east;
                const int cut=0x513224,wood=0xa7693d,glint=0xe6b777;
                if(south)
                {
                    Fill(0,Lift-6,16,6,0x2c1c1b);
                    Fill(0,Lift-4,16,3,0x72432b);
                    Fill(0,Lift-2,16,1,0xb07a47);
                    if((x&1)==0)
                    {
                        Fill(4,2,6,Lift-1,0x38251e);
                        Fill(5,3,3,Lift-2,0x835237);
                        Fill(5,5,1,Lift-5,0xb28557);
                        Fill(4,10,6,2,0x423932);
                    }
                }
                if(west || east)
                {
                    int i=west?0:W-4;
                    Fill(i,4,4,Lift-4,0x39261f);
                    Fill(i+1,5,2,Lift-5,0x855234);
                    Fill(i,8,4,2,0x57423a);
                }
                for(int i=0;i<W;i++)
                for(int j=0;j<24;j++)
                {
                    int u=x*W+i,v=(Zone.Height-y)*24+j;
                    int along=across?u:v, cross=across?v:u;
                    int rim=across ? south?j:north?23-j:24 : west?i:east?15-i:16;
                    int n=Fleck(along/4,cross/6);
                    int tone=(along%4) switch {0=>cut,1=>n%4==0?0xc08950:0xd59b5f,
                                               _=>n%5==0?0x91542e:wood};
                    if(along%4>1 && Fleck(u,v)%11==1)tone=0x875434;
                    if(rim==3 && along%4==2)tone=0x392d28;
                    if(rim<=2)tone=rim==0?cut:rim==1?glint:0x714127;
                    if(rim<3 && along%12<2)tone=along%12==0?0x503120:0xab8f64;
                    Dot(i,j+Lift,tone);
                }
            }

            internal void RillStock(int frame)
            {
                const int rim=0x41271b,wax=0xe4ae4b,light=0xffe6a2;
                if(frame<2){FreightBasket(frame==1);return;}
                if(frame<4){RoadSkin(frame==3);return;}
                if(frame==8){OrchardBush(false);return;}
                if(frame==9){Axe();return;}
                Fill(1,2,14,2,0x311d13,106);
                if(frame<6)
                {
                    // Folded rush leaf, a length of wick above the tallow.
                    Fill(2,3,12,3,rim); Fill(4,4,8,1,0xb98349);
                    Fill(5,5,6,9,rim); Fill(6,5,4,8,0xc49257);
                    Fill(6,6,2,7,light); Fill(5,8,6,2,0x7a592e);
                    Fill(6,9,3,1,0x9ca34a); Fill(7,13,2,3,rim);
                    if(frame==5)
                    {
                        Fill(6,15,5,4,0xd84a15);Fill(7,16,3,4,0xff9425);
                        Fill(7,15,2,3,light);Dot(9,20,wax);
                    }
                    return;
                }
                if(frame==7)
                {
                    // A cut wedge of wax with dark cell mouths and a drip.
                    for(int j=0;j<8;j++)
                    {
                        int k=j<2 ? 2-j : j>5 ? j-5 : 0;
                        Fill(2+k,4+j,12-2*k,1,rim);
                        if(j>0 && j<7)Fill(3+k,4+j,10-2*k,1,j==6?light:wax);
                    }
                    for(int j=0;j<2;j++)
                    for(int i=0;i<3;i++)
                        Fill(4+3*i+j,6+j*2,2,1,0xa3551a);
                    Fill(10,3,2,3,0xbf6411);Dot(10,3,light);
                    return;
                }
                // Bound coils of straw, a low entrance and a projecting board.
                for(int k=0;k<6;k++)
                {
                    int inset=k<3?1:k==3?2:k==4?3:5;
                    int j=4+k*3;
                    Fill(inset,j,16-2*inset,3,rim);
                    Fill(inset+1,j+1,14-2*inset,2,0xb3712b);
                    Fill(inset+2,j+2,11-2*inset,1,wax);
                    Dot(inset+3,j+2,light);
                    if(k<4)Dot(11,j+1,0x85532b);
                }
                Fill(5,5,6,4,0x321f19);Fill(6,9,4,1,rim);
                Fill(2,3,12,2,rim);Fill(3,4,10,1,0xce914c);
            }
        }
    }
}
