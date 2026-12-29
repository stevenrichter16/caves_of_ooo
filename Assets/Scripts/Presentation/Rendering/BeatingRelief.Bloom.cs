using UnityEngine;
using UnityEngine.Tilemaps;
using Growth=CavesOfOoo.Core.RainShootPart.Growth;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        Texture2D desertSheet;
        Sprite[] desertFrames;
        SeasonalStandTile[] desertTiles;

        Tile RainTip(Growth stage,int style)
        {
            if(stage==Growth.Dry)return Get(Briar+style%6);
            if(Polished && LoadPolish())return PolishedTile(StaticFrames+((int)stage-1)*2+(style&1));
            if(!desertSheet)DrawRainTips();
            return desertTiles[((int)stage-1)*2+(style&1)];
        }

        // Twin flowering fans on the same woody fork. The root and the
        // snipped stump stay fixed. Only the exposed tips answer the breeze.
        void DrawRainTips()
        {
            const int poses=4, width=W*poses, rows=10;
            const int edge=0x282032, wood=0x653d3c, bark=0xc78253, green=0x1e5252,
                blade=0x349574, tip=0xaad859, glint=0xe4ff9e, rose=0xb22e5b,
                coral=0xff5771, pink=0xffb6ad, light=0xfff2d0, fire=0xff9129;
            var sheet=new Color32[width*H*rows];
            for(int row=0;row<rows;row++)
            for(int pose=0;pose<poses;pose++)
            {
                var stage=(Growth)(row/2+1);
                bool mirror=(row&1)!=0;
                int sway=pose==1?1:pose==3?-1:0;
                int top=mirror?7:6;
                void P(int x,int y,int rgb,int alpha=255)
                {
                    if((uint)x>=W || (uint)y>=H)return;
                    sheet[(row*H+H-1-y)*width+pose*W+(mirror?W-1-x:x)]=
                        new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)alpha);
                }
                void Line(int x,int y,int n,int rgb)
                { for(int i=0;i<n;i++)P(x+i,y,rgb); }
                void Leaf(int x,int y,int side,bool fresh)
                {
                    for(int i=0;i<4;i++)
                    {
                        int u=x+side*i, v=y-i+(i==3?1:0);
                        P(u,v+1,edge);P(u,v,green);
                        P(u,v-1,fresh?blade:0x65806a);
                        if(i>0)P(u,v-2,fresh?(i==3?glint:tip):0xb9aa7c);
                    }
                }
                void Bloom(int x,int y,bool open)
                {
                    Line(x-2,y+2,5,edge);Line(x-3,y+1,7,rose);
                    Line(x-4,y,9,edge);Line(x-4,y-1,3,rose);Line(x+2,y-1,3,rose);
                    Line(x-3,y-1,7,coral);Line(x-3,y,7,coral);
                    Line(x-2,y-2,5,rose);Line(x-1,y-3,3,pink);
                    Line(x-1,y-2,3,light);Line(x-3,y-1,2,pink);Line(x+2,y-1,2,pink);
                    if(open)
                    {
                        P(x-4,y-2,light);P(x+4,y-2,light);
                        P(x-3,y-2,pink);P(x+3,y-2,pink);
                        Line(x-2,y+1,5,pink);Line(x-1,y+2,3,coral);
                    }
                    Line(x-1,y-1,3,wood);Line(x-1,y,3,fire);P(x,y,light);
                }
                for(int x=2;x<14;x++)P(x,20,Ink,104);
                for(int x=5;x<12;x++)P(x,21,Ink,55);
                for(int i=0;i<9;i++)
                {
                    int u=7-i/3,v=19-i;
                    Line(u-1,v,4,edge);P(u,v,wood);P(u+1,v,bark);
                    int r=8+i/2;
                    P(r+1,v,edge);P(r,v,green);P(r-1,v,blade);
                }
                Leaf(7,19,-1,false);Leaf(9,19,1,false);Leaf(5,16,-1,false);
                P(3,15,Chalk);P(13,16,Chalk);P(5,19,Straw);
                if(stage==Growth.Clipped)
                {
                    Line(4,11,3,light);Line(11,11,2,Straw);
                    P(3,19,coral);P(12,20,pink);continue;
                }
                for(int y=12;y>=top;y--)
                {
                    int u=6+(y<10?sway:0);
                    P(u-1,y,edge);P(u,y,green);P(u+1,y,tip);
                }
                Leaf(6,13,-1,true);Leaf(8,13,1,true);
                Leaf(12,13,1,false);P(11,12,tip);
                switch(stage)
                {
                    case Growth.Tender:
                        Leaf(6+sway,10,1,true);Leaf(6+sway,9,-1,true);
                        Line(6+sway,top-2,2,glint);
                        if(pose!=3)P(3,10+pose,0xa3ffff);
                        break;
                    case Growth.Buds:
                        Line(4+sway,top-1,5,edge);Line(5+sway,top-2,3,rose);
                        Line(5+sway,top-1,3,coral);Line(5+sway,top,3,rose);
                        P(5+sway,top-2,light);P(6+sway,top-3,pink);
                        Line(11,10,3,rose);Line(11,9,2,coral);P(11,8,light);
                        break;
                    case Growth.Flowers:
                        Bloom(6+sway,top,pose!=3);
                        Bloom(11,11,pose==1 || pose==2);
                        P(2,12+2*pose,pose==3?rose:pink);
                        if(pose!=0)P(3,12+2*pose,coral);
                        break;
                    case Growth.Ripe:
                        int x=7+sway;
                        Leaf(x,top+1,1,true);Line(x-1,top,3,green);
                        Line(x,top+1,2,wood);
                        for(int j=0;j<7;j++)
                        {
                            int half=j==0||j==6?2:3;
                            Line(x-half,top+2+j,2*half+1,edge);
                            if(j<6)Line(x-half+1,top+2+j,2*half-1,j<4?0xf64321:0xad2334);
                        }
                        Line(x-1,top+2,3,fire);Line(x-2,top+3,3,fire);
                        P(x-1,top+3,light);P(x-2,top+4,0xffcd5f);
                        Line(x-1,top+7,3,0xff7523);P(x,top+8,rose);
                        break;
                }
            }
            desertSheet=new Texture2D(width,H*rows,TextureFormat.RGBA32,false)
            {
                name="Saltbriar after rain",filterMode=FilterMode.Point,
                wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave
            };
            desertSheet.SetPixels32(sheet);
            desertSheet.Apply(false,true);
            desertTiles=new SeasonalStandTile[rows];
            desertFrames=new Sprite[rows*poses];
            for(int row=0;row<rows;row++)
            {
                int start=row*poses;
                var tile=desertTiles[row]=ScriptableObject.CreateInstance<SeasonalStandTile>();
                tile.name="Saltbriar "+(Growth)(1+row/2);
                tile.flags=TileFlags.None;tile.colliderType=Tile.ColliderType.None;
                tile.hideFlags=HideFlags.HideAndDontSave;
                for(int i=0;i<(row>=8?1:poses);i++)
                {
                    var frame=Sprite.Create(desertSheet,new Rect(i*W,row*H,W,H),new Vector2(.5f,.5f),W,0,SpriteMeshType.FullRect);
                    frame.name=tile.name+" "+i;
                    frame.hideFlags=HideFlags.HideAndDontSave;
                    desertFrames[start+i]=frame;
                }
                tile.sprite=desertFrames[start];
                if(row>=8)continue;
                tile.speed=(row&1)==0?5f:4f;
                tile.breeze=System.Array.ConvertAll(new[]{0,0,1,1,2,3,2,0,0},i=>desertFrames[start+i]);
            }
        }
    }
}
