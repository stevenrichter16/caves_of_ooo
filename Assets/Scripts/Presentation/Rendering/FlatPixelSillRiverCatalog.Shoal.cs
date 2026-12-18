using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public sealed partial class FlatPixelSillRiverCatalog
    {
        SeasonalStandTile[] banks;
        Texture2D banksSheet;

        Tile RiverShelfTile(Zone zone, int x, int y)
        {
            if (y != RiverClayShelfPart.BankY || zone.ZoneID != WorldMap.StartingZoneID) return null;
            var world = WorldLocationContext.For(zone);
            if (world == null) return null;
            int cx = RiverClayShelfPart.BankX(world.WorldSeed);
            int side = x - cx;
            if (side < -1 || side > 1 || !RouteWorkMenu.Visible(zone.GetCell(cx,y))) return null;
            var sources = zone.GetReadOnlyEntitiesWithPart<RiverClayShelfPart>();
            if (sources.Count != 1) return null;
            var shelf = sources[0].GetPart<RiverClayShelfPart>();
            var state = shelf.Read(zone);
            if (state == RiverClayShelfPart.Exposure.None) return null;
            if (banks == null) DrawBanks();
            return banks[((int)state-1)*3+side+1];
        }

        // This separate, pre-existing pocket has its own stock. Its appearance
        // follows actual water removal, never the nearby river's calendar.
        internal bool TryPocket(Zone zone, int x, int y, Entity owner, out Tile tile)
        {
            tile=null;
            if (water==null || !ReadyCell(zone,x,y,out _) ||
                owner.GetPart<SillSettlingDepositPart>() is not { } pocket || pocket.ParentEntity!=owner
                || owner.GetPart<RenderPart>() is not { Visible:true, RenderString:"~" } render
                || !string.IsNullOrEmpty(render.VisualID) || !string.IsNullOrEmpty(render.VisualVariant)
                || !string.IsNullOrEmpty(render.GlyphVariants)) return false;
            int index = pocket.Appearance(zone).Glyph switch { "~"=>9, ":"=>10, "_"=>11, _=>-1 };
            if (index<0) return false;
            if (banks==null) DrawBanks();
            tile=banks[index];
            return true;
        }

        // Each horizontal run is drawn in a single 48 px coordinate space before
        // slicing. The water curls round low clay and pebbles, with no cliff face.
        void DrawBanks()
        {
            const int poses=4, width=48*poses, height=24*4;
            const int waterColor=0x0c4344, ripple=0x197260, wash=0x388872, foam=0x91ce99;
            const int dark=0x62332b, iron=0xa44927, terra=0xd2763e, ochre=0xf1ab55, sun=0xffda86;
            var pixels=new Color32[width*height];
            int start=0;
            void Dot(int x,int y,int rgb)
            {
                if ((uint)x>=48 || (uint)y>=24) return;
                pixels[start+(23-y)*width+x]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            }
            void Bar(int x,int y,int n,int rgb)
            {
                for(int k=0;k<n;k++) Dot(x+k,y,rgb);
            }
            void Stone(int x,int y,int shade,int face,int light)
            {
                Bar(x,y,4,shade);Bar(x+1,y-1,2,face);
                Dot(x+1,y-1,light);Dot(x+1,y,face);
            }
            int[] limit={0,0,0,1,1,1,2,2,3,3,3,4,5,5,6,7,7,8,9,10,10,11,11,11,
                11,12,12,12,11,11,10,9,8,8,7,6,6,5,5,4,3,3,2,2,1,1,0,0};
            for(int phase=0;phase<4;phase++)
            for(int f=0;f<poses;f++)
            {
                start=phase*24*width+f*48;
                int wave=f==1?1:f==3?-1:0;
                if (phase==3)
                {
                    for (int k=0;k<3;k++)
                    {
                        int left=16*k;
                        for (int y=0;y<24;y++) Bar(left,y,16,0x344639);
                        Bar(left+2,8,12,0x253b2a);
                        for(int y=9;y<=16;y++)
                        {
                            int margin=(y==16||y==9)?3:y==15?2:1;
                            Bar(left+margin,y,16-2*margin,y==16?0x435538:0x312c24);
                            if (y<16) Bar(left+margin+1,y,14-2*margin,k==0?0x046358:k==1?0xb1915b:0x604332);
                        }
                        Stone(left+2,9,0x45382b,0x89785b,0xb5986a);
                        if (k==0)
                        {
                            Bar(left+4,11,6,0x38856a);Bar(left+7+wave,12,4,0x9edbb1);
                            Bar(left+3+f,14,2,ripple);Dot(left+12,12,0x60ad80);
                        }
                        if (k==1)
                        {
                            Bar(left+5,12,5,0xe8d39b);Bar(left+7,13,4,0xc1c8a3);
                            Stone(left+9,10,dark,0x756b64,0xc4b8a4);
                            Dot(left+5+f,12,0xfff9e1);Dot(left+9,14,0xfff6d6);
                        }
                        if (k==2)
                        {
                            Bar(left+5,12,6,0x392926);Bar(left+4,13,5,0x382d2b);
                            Bar(left+7,14,4,0x85553a);Bar(left+8,15,3,0x9f7952);
                        }
                        Dot(left+3,17,0x548047);Dot(left+13,9,0x668548);
                    }
                    continue;
                }
                for(int y=0;y<24;y++) Bar(0,y,48,waterColor);
                Bar(0,0,48,0x294935);
                for(int x=2;x<46;x++)
                {
                    int d=limit[x];
                    if(d==0) continue;
                    int line=(phase==0 ? d/3 : d);
                    if(phase==2 && x>=18 && x<=30)
                        line-=x==18||x==30?2:x==19||x==29?4:x==20||x==28?5:7;
                    for(int j=0;j<line;j++)
                    {
                        int pigment=phase==0 ? 0x265b46 : j<2 ? 0x796038 : j<line-2 ? 0xc38345 : 0x946139;
                        if (phase==2 && x>=19 && x<=29) pigment=0x624637;
                        Dot(x,j,pigment);
                    }
                    Dot(x,line,phase==0 ? 0x236451 : 0x5a6944);
                    int q=(x+f*2)%13;
                    Dot(x,line+1,q<5?wash:ripple);
                    if(q==3||q==4) Dot(x,line+1,phase==0?0x539e80:foam);
                    if(q<3) Dot(x,line+2,ripple);
                }
                if(phase==0)
                {
                    Bar(18,3,11,0x75694a);Bar(20,4,8,0x55674a);
                    Stone(19,5,0x174e44,0x497054,0x7e875d);
                    Stone(25,4,0x245e49,0x65754f,0x9b8956);
                    Bar(17+f,6,5,wash);Bar(21+f,6,3,foam);
                    Bar(28+wave,7,3,ripple);
                }
                else
                {
                    Stone(11,3,0x62472d,0x9b855b,0xd3ae77);
                    Stone(32,5,0x60402f,0x907d61,0xe4be80);
                    Dot(16,4,ochre);Dot(29,2,0x67432c);Dot(10,1,0xb99b64);
                    if(phase==1)
                    {
                        // Two distinct broken lumps with a thread of fine grit.
                        Bar(17,6,9,dark);Bar(18,5,9,iron);Bar(19,4,6,terra);
                        Bar(19,3,4,ochre);Bar(20,3,2,sun);Dot(18,5,ochre);
                        Bar(22,9,9,dark);Bar(21,8,10,iron);Bar(23,7,7,terra);
                        Bar(25,6,5,ochre);Bar(26,5,3,sun);Dot(24,7,ochre);
                        Dot(22,7,dark);Dot(26,8,iron);Dot(27,7,iron);
                        Dot(27,2,ochre);Dot(23,2,terra);Dot(30,5,sun);Dot(20,8,sun);
                        Dot(25,10,0xd9a46b);Dot(30,7,0x9a4529);
                    }
                    else
                    {
                        Bar(21,3,7,0x432f28);Bar(23,2,4,0x533a2e);
                        Bar(22+f,9,4,ripple);Dot(24+f,9,wash);
                        Bar(20,14,3,0x0c6154);Dot(18,6,0x8b713f);
                    }
                }
                // Keep the two ends and last rows exactly the color of the channel.
                Bar(7+f,10,4,ripple);Dot(8+f,10,f==2?foam:wash);
                Bar(29+f,16,5,0x106555);Bar(30+f,16,2,f==3?wash:ripple);
                Bar(18+wave,18,4,0x0b564c);Dot(21+wave,18,ripple);
                Bar(37+wave,10,3,ripple);Dot(38+wave,10,wash);
            }
            banksSheet=new Texture2D(width,height,TextureFormat.RGBA32,false)
            {
                name="Sill shallows", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            banksSheet.SetPixels32(pixels);
            banksSheet.Apply(false,true);
            banks=new SeasonalStandTile[12];
            for(int i=0;i<banks.Length;i++)
            {
                var frames=new Sprite[i==11 ? 1 : poses];
                for(int j=0;j<frames.Length;j++)
                {
                    frames[j]=Sprite.Create(banksSheet,new Rect(j*48+i%3*16,i/3*24,16,24),
                        new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
                    frames[j].hideFlags=HideFlags.HideAndDontSave;
                }
                var tile=ScriptableObject.CreateInstance<SeasonalStandTile>();
                tile.sprite=frames[0];
                tile.flags=TileFlags.None;
                tile.hideFlags=HideFlags.HideAndDontSave;
                tile.colliderType=Tile.ColliderType.None;
                tile.speed=4f;
                tile.breeze=frames.Length==1 ? null : frames;
                banks[i]=tile;
            }
        }

        void DisposeBanks()
        {
            if (banks==null) return;
            foreach (var tile in banks)
            {
                if (tile.breeze==null) DestroyOwned(tile.sprite);
                else foreach (var frame in tile.breeze) DestroyOwned(frame);
                DestroyOwned(tile);
            }
            DestroyOwned(banksSheet);
        }
    }
}
