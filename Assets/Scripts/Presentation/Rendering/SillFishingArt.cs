using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // A small atlas shared by five gravel beds. Each uses a different phase
    // of the same swim cycle. Unity advances the fins, never the catch.
    internal sealed class SillFishingArt : IDisposable
    {
        const int Poses=16, Width=16, Height=24, AtlasWidth=Poses*Width;
        readonly SeasonalStandTile[] groups=new SeasonalStandTile[10];
        readonly Sprite[] sprites=new Sprite[Poses*2];
        readonly Texture2D sheet;

        public Tile School(int x,bool thin) => groups[x%5+(thin?5:0)];

        internal SillFishingArt()
        {
            var pixels=new Color32[AtlasWidth*Height*2];
            int start=0;
            void Dot(int x,int y,int rgb)
            {
                if((uint)x>=Width || (uint)y>=Height) return;
                pixels[start+x+(Height-1-y)*AtlasWidth] =
                    new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            }
            void Line(int x,int y,int n,int rgb)
            {
                for(int i=0;i<n;i++) Dot(x+i,y,rgb);
            }

            void Perch(int x,int y,int beat,bool surfacing)
            {
                const int shade=0x043332, back=0x176461, fin=0xf29549;
                int scales=surfacing ? 0x9bd9b2 : 0x409c88;
                int belly=surfacing ? 0xffedb4 : 0x88c4a0;
                int tail=surfacing ? fin : 0x64a978;
                Line(x+1,y+3,7,shade);
                Line(x+2,y-2,4,shade);
                Dot(x+4,y-3,back);
                Dot(x+5,y-2,tail);
                Line(x+1,y-1,6,back);
                Line(x,y,8,shade);
                Line(x+1,y,6,scales);
                Line(x+1,y+1,5,belly);
                Line(x+2,y+2,3,shade);
                Dot(x+2,y,0x102832);
                Dot(x+4,y,back);
                Dot(x+6,y,back);
                Dot(x+4,y+2,tail);
                Dot(x+7,y+beat,scales);
                Dot(x+8,y+beat,tail);
                Dot(x+9,y-1+beat,tail);
                Dot(x+9,y+1+beat,tail);
                if(surfacing) Line(x+2,y-1,2,0xf8fde2);
            }

            for(int row=0;row<2;row++)
            for(int frame=0;frame<Poses;frame++)
            {
                start=frame*Width+row*Height*AtlasWidth;
                int beat=(frame%4==1 ? 1 : frame%4==3 ? -1 : 0);
                int x=5-frame/3, y=11+(frame>3 && frame<10?-1:0);
                // Small young fish lag behind the adult, below the surface.
                if(row==0)
                {
                    int u=9-(frame+2)/4;
                    Line(u,18,5,0x043534); Line(u-1,17,5,0x66b6a2);
                    Line(u,16,3,0x258276); Dot(u+4,17-beat,0xd09a59);
                    Dot(u,17,0x163c38);
                    if(frame>6) Line(u+6,18,frame/5,0x4c9985);
                }
                // A rising back tips the surface, followed by a widening wake.
                if(frame<13) Perch(x,y,beat,row==0 && frame>=2 && frame<11);
                if(frame>=4)
                {
                    int radius=2+(frame-4)/2;
                    int light=frame<10 ? 0x9ce5ce : 0x469a95;
                    Line(7-radius,12,2,light); Line(7+radius,12,2,light);
                    Line(5,12-radius/2-1,4,0x408f85);
                    Line(6,12+radius/2,4,light);
                    if(frame==6 || frame==7) { Dot(2,7,0xfff7cc); Dot(11,5,light); }
                }
            }

            sheet=new Texture2D(AtlasWidth,Height*2,TextureFormat.RGBA32,false)
            {
                name="Sill upstream perch",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            sheet.SetPixels32(pixels);
            sheet.Apply(false,true);
            for(int i=0;i<sprites.Length;i++)
            {
                sprites[i]=Sprite.Create(sheet,new Rect(i%Poses*Width,i/Poses*Height,Width,Height),
                    new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
                sprites[i].hideFlags=HideFlags.HideAndDontSave;
            }
            for(int i=0;i<groups.Length;i++)
            {
                var tile=ScriptableObject.CreateInstance<SeasonalStandTile>();
                tile.breeze=new Sprite[Poses];
                for(int f=0;f<Poses;f++)tile.breeze[f]=sprites[(f+i%5*3)%Poses+i/5*Poses];
                tile.sprite=tile.breeze[0];
                tile.flags=TileFlags.None;
                tile.hideFlags=HideFlags.HideAndDontSave;
                tile.colliderType=Tile.ColliderType.None;
                tile.speed=8;
                groups[i]=tile;
            }
        }

        public void Dispose()
        {
            void Release(Object value)
            {
                if(value==null) return;
                if(Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value);
            }
            foreach(var group in groups) Release(group);
            foreach(var sprite in sprites) Release(sprite);
            Release(sheet);
        }
    }

    public sealed partial class FlatPixelFallbackCatalog
    {
        readonly SeasonalStandTile[] _creels = new SeasonalStandTile[4];

        // The smaller cord trap has a red float, the large weir a blue one.
        internal const int CreelRim = 12, CreelTailX = 2;
        Tile FishCreel(bool large,bool ready)
        {
            int index=(large?1:0)+(ready?2:0);
            if (_creels[index]!=null) return _creels[index];
            var image=new Color32[Width*Height];
            const int rim=0x261a23, cane=0xcb8141, tie=0xffdb86, osier=0x78432f;
            void Put(int x,int y,int rgb) =>
                image[x+Width*(Height-y-1)]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            void Line(int x,int y,int n,int rgb) { for(int i=0;i<n;i++) Put(x+i,y,rgb); }
            int size=large?6:5;
            for(int y=0;y<10;y++)
            {
                int r=size-(y==9?2:y==8?1:0);
                Line(8-r,y+11,r*2,rim);
                for(int x=9-r;x<7+r && y<9;x++)
                    Put(x,y+11,y==6 || (x+y*2)%4==0?cane:osier);
            }
            for(int dy=-2;dy<=2;dy++)
            {
                int r=size-(dy*dy/2);
                int row=Height-1-CreelRim+dy;
                Line(8-r,row,r*2,rim);
                Line(9-r,row,r*2-2,dy<0?tie:cane);
                if(Math.Abs(dy)<2) Line(11-size,row,size*2-6,rim);
            }
            for(int y=6;y<=17;y++)
            {
                Put(3,y,rim);Put(4,y,y==14?tie:osier);Put(5,y,rim);
                if(y>=13) Put(10,y,y%2==0?tie:cane);
            }
            Line(2,5,5,rim);Line(2,8,5,rim);
            for(int y=6;y<=7;y++) {Line(1,y,7,rim);Line(2,y,5,large?0x37adbb:0xe45934);}
            Line(3,6,2,0xffedad);
            if(ready)
            {
                // A silver tail breaks the lip, even when seen at 1x.
                Line(8,9,4,rim);Line(8,10,4,rim);
                for(int y=5;y<=9;y++)
                {
                    int x=Width/2+CreelTailX-(y-5)/2;
                    Line(x-1,y,4,rim);Line(x,y,2,0x75c5a4);Put(x+1,y,0xffedb4);
                }
                Line(8,4,6,rim);Line(8,3,2,rim);Line(12,3,2,rim);
                Put(9,4,0xffc057);Put(12,4,0xffc057);
                Line(9,5,4,0xf49240);Line(10,6,2,0xf49240);
            }
            var tex=new Texture2D(Width,Height,TextureFormat.RGBA32,false)
            {
                name="Wicker fish trap",filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            tex.SetPixels32(image);
            tex.Apply(false,true);
            var tile=ScriptableObject.CreateInstance<SeasonalStandTile>();
            tile.sprite=Sprite.Create(tex,new Rect(0,0,Width,Height),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            tile.flags=TileFlags.None;
            tile.hideFlags=tile.sprite.hideFlags=HideFlags.HideAndDontSave;
            tile.colliderType=Tile.ColliderType.None;
            return _creels[index]=tile;
        }

        void ReleaseCreels()
        {
            foreach(var tile in _creels)
            {
                if(tile==null) continue;
                var tex=tile.sprite.texture;
                DestroyOwned(tile.sprite);
                DestroyOwned(tile);
                DestroyOwned(tex);
            }
        }
    }
}
