using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Exposure=CavesOfOoo.Core.ScouredCampPart.Exposure;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        Texture2D driftSheet;
        Sprite[] driftFrames;
        SeasonalStandTile[] drifts;

        Tile Sherds(Zone zone,Entity owner,int style)
        {
            var stage=owner.GetPart<ScouredCampPart>()?.Stage(zone,WorldClock.CurrentTick)??Exposure.Buried;
            if(stage==Exposure.Buried)return Get(Shards+style%4);
            if(!driftSheet)DrawDrift();
            return drifts[(int)stage-1];
        }

        // The blue glaze stays put. A line of airborne grains splits at
        // the jar lip. The mouth of the flask emerges from the same hollow.
        void DrawDrift()
        {
            const int frames=8, width=frames*W, rows=3;
            const int shadow=0x432436, rim=0x693235, glaze=0x29c1c1, white=0xfff4bf,
                clay=0xe37637, ochre=0xc07442, gold=0xffc966, dark=0x914826;
            var sheet=new Color32[width*H*rows];
            for(int row=0;row<rows;row++)
            for(int f=0;f<(row==2?1:frames);f++)
            {
                void P(int x,int y,int c,int alpha=255)
                {
                    if((uint)x>=W || (uint)y>=H)return;
                    sheet[(row*H+H-1-y)*width+f*W+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)alpha);
                }
                void L(int x,int y,int n,int c,int a=255){for(int i=0;i<n;i++)P(x+i,y,c,a);}

                L(2,20,8,shadow,54);L(4,21,3,shadow,40);
                L(4,15,8,ochre);L(3,16,10,dark);L(6,17,7,rim);
                L(5,18,9,ochre);L(6,19,3,gold);
                // An upright shard on the west, smaller chips downwind.
                L(1,15,3,shadow);L(2,14,2,0x14506b);L(1,13,2,glaze);P(1,12,white);
                L(12,14,3,shadow);L(12,13,2,0x14506b);P(13,12,glaze);P(14,12,white);
                int neck=row==0?7:3;
                if(row!=2)
                {
                    L(6,neck,4,shadow);L(6,neck+1,4,rim);L(7,neck+1,2,gold);
                    L(5,neck+2,6,shadow);L(5,neck+3,6,shadow);
                    L(6,neck+3,4,glaze);P(6,neck+3,white);
                    L(6,neck+4,4,shadow);L(7,neck+4,2,clay);
                    if(row==1)
                    {
                        for(int j=0;j<10;j++)
                        {
                            int half=j==0||j==9?3:j==1||j==8?4:5;
                            int y=8+j;
                            L(8-half,y,half*2,shadow);
                            L(9-half,y,half*2-2,j>6?rim:dark);
                            if(j<=6)L(9-half,y,half*2-4,j>4?0xb9432d:clay);
                            if(j<4)P(9-half,y,gold);
                        }
                        L(4,11,8,0x184052);L(4,12,8,glaze);L(5,12,2,0xccffff);
                        P(5,10,white);P(6,9,white);L(5,15,4,clay);
                    }
                }
                else
                {
                    L(5,15,6,shadow);L(4,16,8,rim);L(5,17,6,dark);P(7,16,shadow);
                }
                if(row==0)
                {
                    L(5,12,6,shadow);L(6,12,4,clay);P(6,11,white);
                    L(4,13,7,dark);L(4,14,9,ochre);L(3,15,7,0xe79a4d);
                    L(4,14,4,gold);L(8,13,5,gold);L(5,16,6,ochre);
                }
                L(2,20,4,shadow);L(3,19,3,glaze);P(4,18,white);
                L(10,18,4,shadow);L(10,17,3,0x206984);L(11,16,3,glaze);P(12,16,white);
                P(14,20,dark);P(13,19,0x206984);
                if(row==2)continue;
                int dx=3*f-4;
                L(dx,16,4,0xffdc85,190);P(dx+4,15,white);P(dx-1,17,gold);
                P(dx+1,18,white);P(dx-3,19,gold);
                if(f<4)L(dx+1,12-f,2,white,180);
                if(f==4 || f==5)P(6,neck+2,white);
            }
            driftSheet=new Texture2D(width,H*rows,TextureFormat.RGBA32,false){
                name="Wind at the broken jar",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave};
            driftSheet.SetPixels32(sheet);driftSheet.Apply(false,true);
            drifts=new SeasonalStandTile[rows];
            driftFrames=new Sprite[frames*2+1];
            for(int row=0;row<rows;row++)
            {
                var tile=drifts[row]=ScriptableObject.CreateInstance<SeasonalStandTile>();
                tile.name="Jar "+(Exposure)(row+1);
                tile.flags=TileFlags.None;tile.colliderType=Tile.ColliderType.None;
                tile.hideFlags=HideFlags.HideAndDontSave;
                int start=row*frames;
                for(int i=0;i<(row==2?1:frames);i++)
                {
                    var sprite=Sprite.Create(driftSheet,new Rect(i*W,row*H,W,H),new Vector2(.5f,.5f),W,0,SpriteMeshType.FullRect);
                    sprite.name=tile.name+" "+i;sprite.hideFlags=HideFlags.HideAndDontSave;
                    driftFrames[start+i]=sprite;
                }
                tile.sprite=driftFrames[start];
                if(row==2)continue;
                tile.speed=9f;
                tile.breeze=System.Array.ConvertAll(new[]{0,1,2,3,4,5,6,7,7,7,7,7,7,7},i=>driftFrames[start+i]);
            }
        }
    }
}
