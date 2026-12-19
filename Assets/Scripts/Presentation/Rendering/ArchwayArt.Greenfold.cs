using CavesOfOoo.Core;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        const int BedFrames=1+6*6;
        readonly Tile[] beds;

        Tile GreenfoldItem(Entity owner)
        {
            if(owner.BlueprintName=="OverwritGround")
                return owner.HasPart<CultivatedSoilPart>() ? beds[0] : null;
            if(owner.GetPart<CropPart>() is not CropPart plant || plant.ParentEntity!=owner ||
                plant.GrowthStage<0 || plant.GrowthStage>2)return null;
            int type=owner.BlueprintName switch
            {
                "HollowchimeCrop"=>0,"GreybladderCrop"=>1,"AbsentmintCrop"=>2,
                "MargincressCrop"=>3,"BinderrootCrop"=>4,_=>5
            };
            return beds[1+6*type+2*plant.GrowthStage+(plant.MoistureTicks>0?1:0)];
        }

        readonly partial struct Painter
        {
            internal void DrawGreenfold(UpperLevelLayout layout,int x,int y)
                => DrawGrassBank(layout,x,y,false,-3);

            // Clods meet the surrounding moss. Water collects in the narrow
            // furrows and disappears with the real moisture on the plant.
            internal void GrowingBed(int frame)
            {
                int ink=0x2b2424,green=0x486e32,light=0xb4ca5e;
                bool wet=frame>0 && frame%2==0;
                for(int j=2;j<13;j++)
                {
                    int inset=j==2 || j==12 ? 4 : j==3 || j==11 ? 2:1;
                    for(int i=inset;i<W-inset;i++)
                    {
                        int n=Fleck(i,j);
                        int hue=j==2 ? 0x443325 : (j+i/8)%3==1 ? 0x60432d : (n%5==0?0x99744a:0x805738);
                        if(wet)hue=(j+i/8)%3==1 ? (n%3==1 ? 0x83b8bd:0x4d787c) : 0x4c3932;
                        Dot(i,j,hue);
                    }
                }
                if(frame==0)return;
                int kind=(frame-1)/6,stage=((frame-1)/2)%3;
                int top=9+stage*5;
                Fill(7,6,3,top-5,ink);
                Fill(8,7,1,top-6,light);
                for(int side=0;side<2;side++)
                for(int pair=0;pair<=stage;pair++)
                {
                    int dy=7+pair*3+side;
                    int width=kind==3?3:4+pair;
                    for(int i=1;i<=width;i++)
                    {
                        int x=8+(side==0?-i:i);
                        int y=dy+(kind==2?i:i/2);
                        Fill(x,y-1,1,3,ink);
                        Dot(x,y,i==width?light:green);
                        if(i>1 && i<width)Dot(x,y+1,light);
                    }
                }
                if(stage!=2)return;
                switch(kind)
                {
                    case 0: // Hollowchime, a pair of hanging bells.
                        Fill(4,19,8,1,ink);
                        foreach(int x in new[]{4,11})
                        {
                            int y=x==4?15:14;
                            Fill(x-1,y,3,20-y,ink); Fill(x-2,y-1,5,3,ink);
                            Fill(x,y,1,18-y,0xf8cf7c);Fill(x-1,y,3,1,0xffe1a1);
                            Dot(x,y-2,0xdb8f56);
                        }
                        break;
                    case 1: // Greybladder, pale cup with a hollow mouth.
                        Fill(5,14,7,6,ink);Fill(4,16,9,5,ink);
                        Fill(6,15,5,5,0x879d98);Fill(5,17,7,3,0xaec4ad);
                        Fill(5,20,7,1,0xf2e6b5);Fill(6,19,5,1,0x435562);Dot(6,17,0xf7f0da);
                        break;
                    case 2:
                        Fill(7,17,3,5,0xd8deb7);Fill(8,18,1,3,green);
                        break;
                    case 3:
                        for(int i=0;i<7;i++)Fill(6+i%3,15+i,3,1,i%2==0?0xe0b696:0xbb5863);
                        break;
                    case 4:
                        Fill(4,6,9,4,ink);Fill(5,7,7,2,0xd09865);
                        for(int i=0;i<3;i++)Fill(5+i*3,5,1,4,0xe8ca93);
                        break;
                    default:
                        Fill(7,17,3,4,0xe7b24e);
                        break;
                }
            }
        }
    }
}
