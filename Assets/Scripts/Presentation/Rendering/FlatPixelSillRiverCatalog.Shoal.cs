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
            int strip=(int)state-1;
            if (state==RiverClayShelfPart.Exposure.Submerged && sources[0].GetPart<RiverFrostLichenPart>() is { } colony)
            {
                strip=colony.Stage(zone,WorldClock.CurrentTick,out _) switch
                {
                    RiverFrostLichenPart.Growth.Fronds=>4, RiverFrostLichenPart.Growth.Cut=>5,
                    RiverFrostLichenPart.Growth.Buds=>6, RiverFrostLichenPart.Growth.Bloom=>7,
                    _=>strip
                };
            }
            return banks[strip*3+side+1];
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
        const int poses=4, strips=9, width=48*poses, height=24*strips;
        internal static Color32[] BankPixels()
        {
            const int waterColor=0x093947, ripple=0x14525a, wash=0x32716b, foam=0x91ce99;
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
            for(int phase=0;phase<strips;phase++)
            for(int f=0;f<poses;f++)
            {
                start=phase*24*width+f*48;
                int wave=f==1?1:f==3?-1:0;
                if (phase==3)
                {
                    for (int k=0;k<3;k++)
                    {
                        int left=16*k;
                        for (int y=0;y<24;y++) Bar(left,y,16,0x405525);
                        Bar(left+1,7,8,0x364924);Bar(left+11,18,3,0x4e6029);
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
                if(phase==8)
                {
                    // Three states of one ice sheet. Water shows through
                    // widening cracks, leaving small moving floes at expiry.
                    void Floe(int x,int y,int size)
                    {
                        for(int j=0;j<size;j++)
                        {
                            int edge=Mathf.Min(j,size-1-j);
                            int w=Mathf.Min(2+2*edge,size);
                            Bar(x+(size-w)/2,y+j,w,j==0 ? 0xc8f7ed : j==size-1 ? 0x326e80
                                : j==size-2 ? 0x4e99af : 0x78c4d3);
                        }
                        Bar(x+1,y+size/2,2,0x9ee5eb);
                        Dot(x+size/2,y+1,f==1?0xffffff:0xd3fdf3);
                    }
                    for(int k=0;k<3;k++)
                    {
                        int left=k*16;
                        Bar(left+1+wave,20,5,ripple);Bar(left+9+wave,2,5,ripple);
                        if(k==0)
                        {
                            for(int y=2;y<=20;y++)
                            {
                                int edge=y<4?5-y:y>17?y-16:1;
                                Bar(left+edge,y,16-2*edge,y>18?0x336886:y<5?0xacede7:0x68aec7);
                            }
                            for(int j=0;j<16;j++)
                            {
                                int x=left+5+(j<6?j/2:j<10?8-j/2:j-7);
                                Dot(x,j+3,0x33758d);Dot(x+1,j+3,0x96edee);
                            }
                            Bar(left+2,7,4,0xacf4f1);Bar(left+8,15,4,0x93d4e9);
                            Bar(left+9+wave,6,3,0xecffff);Dot(left+4,14,f==2?0xf8ffff:0xadf6ff);
                        }
                        else
                        {
                            Floe(left+1,4+wave,k==1?8:5);Floe(left+9,6-wave,k==1?6:4);
                            Floe(left+4+wave,13,k==1?8:5);
                            Bar(left+10,16,3,wash);Dot(left+12,17,0xa7e9d8);
                        }
                    }
                    continue;
                }
                // Keep a dark through-line behind the clay, even when only
                // the centre of this three-cell bar is visible.
                for(int y=0;y<6;y++)Bar(0,y,48,0x082f38);
                Bar(7+f,15,9,0x105158);Bar(31+f,20,8,0x105158);
                bool wet=phase==0 || phase>=4;
                for(int x=2;x<46;x++)
                {
                    int d=limit[x];
                    if(d==0) continue;
                    int line=(wet ? d/3 : d);
                    if(phase==2 && x>=18 && x<=30)
                        line-=x==18||x==30?2:x==19||x==29?4:x==20||x==28?5:7;
                    for(int j=0;j<line;j++)
                    {
                        int pigment=wet ? 0x265b46 : j<2 ? 0x796038 : j<line-2 ? 0xc38345 : 0x946139;
                        if (phase==2 && x>=19 && x<=29) pigment=0x624637;
                        Dot(x,j,pigment);
                    }
                    Dot(x,line,wet ? 0x236451 : 0x5a6944);
                    int q=(x+f*2)%13;
                    Dot(x,line+1,q<5?wash:ripple);
                    if(q==3||q==4) Dot(x,line+1,wet?0x539e80:foam);
                    if(q<3) Dot(x,line+2,ripple);
                }
                if(wet)
                {
                    Bar(18,3,11,0x75694a);Bar(20,4,8,0x55674a);
                    Stone(19,5,0x174e44,0x497054,0x7e875d);
                    Stone(25,4,0x245e49,0x65754f,0x9b8956);
                    Bar(17+f,6,5,wash);Bar(21+f,6,3,foam);
                    Bar(28+wave,7,3,ripple);
                    if(phase>=4)
                    {
                        // Small fans grow from the pebbles into flowing water.
                        // The tips follow the current and the reflection trails them.
                        const int ink=0x102e39, root=0x386873, blue=0x408fa2, sky=0x72cbd5;
                        const int mint=0xbaf1de, white=0xfffeeb;
                        Stone(12,4,0x164749,0x477365,0x73a082);
                        Stone(30,5,0x173f42,0x527874,0x8fb795);
                        Bar(17,6,14,ink);Bar(19,7,10,0x12404a);
                        Bar(20,4,8,root);Bar(21,5,6,blue);
                        Dot(19,5,sky);Dot(23,4,mint);Dot(27,4,sky);
                        if(phase==5)
                        {
                            Bar(19,6,3,root);Bar(24,6,3,root);
                            Dot(21,6,sky);Dot(26,6,sky);Dot(28,5,blue);
                            Bar(20+f,8,4,wash);Dot(22+f,8,mint);
                        }
                        else
                        {
                            // Draw the shadow first so all three lobes meet.
                            void Frond(int x,int y,int lean,int length,int sway,int glint)
                            {
                                for(int j=0;j<length;j++)
                                {
                                    int k=x+lean*((j+1)/2)+(j>=length-2?sway:0);
                                    Bar(k-1,y+j,3,blue);Dot(k,y+j,j>1?mint:sky);
                                    if(j==length-1)Dot(k,y+j,glint);
                                    if(j==1 || j==length-3)
                                    {
                                        Bar(k-2,y+j,5,sky);
                                        Dot(k-2,y+j+1,mint);Dot(k+2,y+j+1,glint);
                                    }
                                }
                            }
                            for(int j=0;j<6;j++)Bar(16+j/3,7+j,16-j,0x123243);
                            Bar(21,13,7,0x164a54);Bar(22+wave,15,5,0x257376);
                            Frond(21,5,-1,6,wave,f==3?white:mint);
                            Frond(26,5,1,6,-wave,f==1?white:mint);
                            Frond(24,6,0,8,wave,white);
                            Dot(23,7,white);Dot(25,10,white);Dot(24+wave,14,sky);
                            Bar(20+f,16,2,blue);Dot(26+wave,17,0x24857e);
                            if(phase>=6)
                            {
                                void Bud(int x,int y,bool flash)
                                {
                                    if(phase==7)
                                    {
                                        Bar(x-2,y,5,0xcb9ddd);Bar(x-1,y-1,3,0xf3bff1);
                                        Dot(x-1,y+1,0xae7ec5);Dot(x+1,y+1,0xe3aaef);
                                        Dot(x,y-2,white);Dot(x,y+2,mint);
                                    }
                                    else Bar(x-1,y,3,0x965d98);
                                    Dot(x,y,flash?white:0xffda83);Dot(x,y-1,0xffedc5);
                                }
                                Bud(18+wave,9,f==1);Bud(29-wave,8,f==3);
                                if(phase==7)
                                {
                                    Bud(24+wave,12,f==0);
                                    Dot(15+f,12+f,0xd5adf2);Dot(32+f,11+f,0xfeefcf);
                                }
                            }
                        }
                    }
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
            return pixels;
        }

        internal static int BankStrip(Tile tile)
        {
            if(tile is not SeasonalStandTile || !tile.sprite || tile.sprite.texture.name!="Sill shallows")return -1;
            var rect=tile.sprite.rect;
            return 3*((int)rect.y/24)+(int)rect.x/16;
        }

        void DrawBanks()
        {
            var pixels=BankPixels();
            banksSheet=new Texture2D(width,height,TextureFormat.RGBA32,false)
            {
                name="Sill shallows", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            banksSheet.SetPixels32(pixels);
            banksSheet.Apply(false,true);
            banks=new SeasonalStandTile[3*strips];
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
