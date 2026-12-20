using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        const int LarkspurFrames=10;
        readonly Tile[] supplies;

        Tile LarkspurItem(Entity e)
        {
            switch(e.BlueprintName)
            {
                case "AlchemyShelf" when e.GetPart<ContainerPart>() is { } shelf:
                    if(shelf.Contents.Count==0)return supplies[0];
                    foreach(var item in shelf.Contents)
                        if(item.BlueprintName=="Antidote")return supplies[1];
                    return supplies[2];
                case "WoodenBarrel" when e.GetPart<ContainerPart>() is { } barrel:
                    return supplies[barrel.Contents.Count==0 ? 3 : 4];
                case "Torch" when e.HasPart<TorchLightPart>():
                    return supplies[e.GetPart<LightSourcePart>()?.Enabled==true ? 6 : 5];
                case "Antidote":return supplies[7];
                case "LanternOil":return supplies[8];
                case "Hatchet":return supplies[9];
                default:return null;
            }
        }

        readonly partial struct Painter
        {
            // Preserve the open slats when the last remedy leaves. A different
            // deposit is shown as a wrapped parcel, never as a replacement dose.
            internal void LarkspurStock(int state)
            {
                const int umber=0x301d1b, iron=0x364040, oak=0x925335, honey=0xdda552;
                if(state<3)
                {
                    Fill(0,2,16,3,0x251417,108);
                    Fill(1,3,14,16,umber);
                    Fill(2,5,12,12,0x57332a);
                    for(int i=2;i<14;i+=4)Fill(i,5,1,11,0x43231d);
                    Fill(2,4,1,13,oak);
                    Fill(13,4,1,13,honey);
                    Fill(1,16,14,2,oak);
                    Fill(2,17,11,1,0xf1bc76);
                    Fill(3,5,10,2,oak);
                    Fill(3,7,10,1,honey);
                    Fill(2,3,2,1,iron);
                    Fill(12,3,2,1,iron);
                    if(state==1)Stoppered(8,8,false);
                    if(state==2)
                    {
                        Fill(4,8,8,6,umber);
                        Fill(5,9,6,4,0xa78356);
                        Fill(5,11,6,1,0xe2bc83);
                        Fill(7,9,1,4,0x65402d);
                    }
                }
                else if(state<5)ReceivingStock(1,state==4);
                else if(state<7)
                {
                    Fill(2,1,10,2,0x211518,102);
                    for(int j=0;j<11;j++)
                    {
                        int i=3+j/3;
                        Fill(i,3+j,4,1,umber);
                        Dot(i+1,3+j,honey);Dot(i+2,3+j,oak);
                    }
                    Fill(5,11,7,6,umber);
                    Fill(6,12,5,4,0x543732);
                    Fill(6,13,5,1,0xcca271);
                    Fill(6,11,5,1,iron);Dot(7,11,0xb8ab8a);
                    if(state==6)
                    {
                        Fill(5,15,7,4,0x972c16);
                        Fill(6,16,5,4,0xd84e16);
                        Fill(7,17,3,4,0xfb9229);
                        Fill(8,19,2,3,0xf7781b);
                        Fill(7,15,3,3,0xffdf58);
                        Dot(8,16,0xfff5ce);
                    }
                }
                else if(state<9)
                {
                    Fill(3,2,10,2,0x251417,110);
                    Stoppered(8,4,state==8);
                }
                else Axe();
            }

            void Stoppered(int x,int j,bool oil)
            {
                int darkest=oil ? 0x442727 : 0x133231;
                Fill(x-4,j+1,8,4,darkest);Fill(x-3,j,6,6,darkest);
                Fill(x-2,j+5,4,3,darkest);
                Fill(x-1,j+6,2,2,0xdd9241);
                Fill(x-3,j+2,6,3,oil ? 0xdf8026 : 0x37b5a2);
                Fill(x-2,j+1,4,2,oil ? 0x9d5015 : 0x127476);
                Fill(x-2,j+3,1,2,0xfff8ce);
                Fill(x,j+2,2,2,0xf2dfad);
                Dot(x+2,j+1,oil ? 0xffbd49 : 0x5df4cc);
            }
        }
    }
}
