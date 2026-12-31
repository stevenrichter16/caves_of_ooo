using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // One bounded sheet for the visible combat queue. Each strip is a single
    // tile so a number, word or phrase never loses individual letters.
    internal sealed class FieldReadouts : IDisposable
    {
        private const int Height=24;
        private const int Width=((AsciiFxBus.MaxEventTextLength*6+6+15)/16)*16;
        private readonly Texture2D sheet;
        private readonly Tile[] tiles;
        private readonly Color32[] pixels = new Color32[Width*Height];
        private readonly (string value,string color,bool number,int pointer,bool above,bool incoming)[] keys;
        private bool dirty;

        internal FieldReadouts(int capacity)
        {
            tiles=new Tile[capacity+4];
            keys=new (string,string,bool,int,bool,bool)[capacity];
            sheet=new Texture2D(Width,tiles.Length*Height,TextureFormat.RGBA32,false)
            {
                name="Field readouts",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
        }

        // Damage uses hand-set 7x11 numerals. Stretching the smaller HUD
        // digits made the stems alternate between one and two pixels.
        private static readonly byte[,] Digits =
        {
            { 0x1c,0x3e,0x63,0x63,0x63,0x63,0x63,0x63,0x63,0x3e,0x1c },
            { 0x0c,0x1c,0x3c,0x0c,0x0c,0x0c,0x0c,0x0c,0x0c,0x3f,0x3f },
            { 0x3e,0x7f,0x63,0x03,0x07,0x0e,0x1c,0x38,0x70,0x7f,0x7f },
            { 0x3e,0x7f,0x63,0x03,0x0e,0x0e,0x03,0x03,0x63,0x7f,0x3e },
            { 0x06,0x0e,0x1e,0x36,0x66,0x66,0x7f,0x7f,0x06,0x06,0x06 },
            { 0x7f,0x7f,0x60,0x60,0x7e,0x3f,0x03,0x03,0x63,0x7f,0x3e },
            { 0x1e,0x3e,0x60,0x60,0x7e,0x7f,0x63,0x63,0x63,0x7f,0x3e },
            { 0x7f,0x7f,0x03,0x06,0x06,0x0c,0x0c,0x18,0x18,0x30,0x30 },
            { 0x3e,0x7f,0x63,0x63,0x3e,0x3e,0x63,0x63,0x63,0x7f,0x3e },
            { 0x3e,0x7f,0x63,0x63,0x63,0x7f,0x3f,0x03,0x03,0x3e,0x3c }
        };

        private static int Advance(char c) => c=='i' || c=='l' || c==' ' ? 4 : 6;
        private static int InkWidth(string value,bool number)
        {
            if (number) return value.Length*8-1;
            int width=-1;
            foreach(char c in value) width+=Advance(c);
            return width;
        }
        // Reserve the actual ink and padding, rounded out to whole cells on
        // either side of the centre. One digit fits in its owner's column.
        internal static int Span(string value,bool number)
            => 1+2*((InkWidth(value,number)+4+15)/32);

        // If a centered value would hide a neighboring body, reserve only
        // its ink plus padding. Pair even widths across a tile boundary.
        internal static int TightSpan(string value,bool number)
            => (InkWidth(value,number)+4+15)/16;

        internal void Draw(Tilemap map,int index,int x,int y,int recipientX,bool above,
            string value,string color,bool number,bool incoming,int shift=0,int stepY=0,int stepX=0)
        {
            if (!tiles[index])
            {
                var sprite=Sprite.Create(sheet,new Rect(0,Height*index,Width,Height),
                    new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
                sprite.name="Combat label"; sprite.hideFlags=HideFlags.HideAndDontSave;
                var tile=ScriptableObject.CreateInstance<Tile>();
                tile.sprite=sprite; tile.colliderType=Tile.ColliderType.None;
                tile.hideFlags=HideFlags.HideAndDontSave;
                tiles[index]=tile;
            }
            int pointer=(recipientX-x)*16-shift;
            var key=(value,color,number,pointer,above,incoming);
            if (keys[index]!=key)
            {
                keys[index]=key;
                tiles[index].name=value;
                Paint(value,color,number,pointer,above,incoming);
                sheet.SetPixels32(0,Height*index,Width,Height,pixels);
                dirty=true;
            }
            var pos=new Vector3Int(x,Zone.Height-1-y,0);
            map.SetTile(pos,tiles[index]);
            map.SetTileFlags(pos,TileFlags.None);
            // Translate the pointer and its text together. Only a layout
            // adjustment changes the pointer's position within the sprite.
            map.SetTransformMatrix(pos,shift+stepX==0 && stepY==0 ? Matrix4x4.identity :
                Matrix4x4.Translate(new Vector3((shift+stepX)/16f,stepY/16f,0)));
            map.SetColor(pos,Color.white);
        }

        internal Tile Venom()
        {
            int index=tiles.Length-2;
            if (tiles[index]) return tiles[index];
            Array.Clear(pixels,0,pixels.Length);
            void Drop(int x,int y)
            {
                var rim=new Color32(40,36,50,255);
                for(int j=-1;j<=1;j++)
                for(int i=-1;i<=1;i++)
                    pixels[(y+j)*Width+x+i]=rim;
                pixels[(y+2)*Width+x]=rim;
                pixels[(y+1)*Width+x]=new Color32(222,244,117,255);
                pixels[y*Width+x]=new Color32(110,191,56,255);
            }
            Drop(1,9);
            Drop(3,4);
            sheet.SetPixels32(0,Height*index,Width,Height,pixels);
            dirty=true;
            var sprite=Sprite.Create(sheet,new Rect(0,Height*index,16,Height),
                new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            sprite.name="Venom"; sprite.hideFlags=HideFlags.HideAndDontSave;
            var tile=ScriptableObject.CreateInstance<Tile>();
            tile.name=sprite.name; tile.sprite=sprite;
            tile.colliderType=Tile.ColliderType.None;
            tile.hideFlags=HideFlags.HideAndDontSave;
            return tiles[index]=tile;
        }

        // A newly alerted creature announces itself in the cell above.
        // At close range that cell can be the traveler's whole silhouette.
        internal Tile Alert(bool occupied)
        {
            int index=tiles.Length-(occupied?4:3);
            if(tiles[index])return tiles[index];
            Array.Clear(pixels,0,pixels.Length);
            int l=occupied?0:5, w=occupied?3:6, h=occupied?10:13;
            var edge=new Color32(73,21,33,255);
            var fire=new Color32(253,78,64,255);
            var glint=new Color32(255,181,104,255);
            for(int row=0;row<h;row++)
            {
                if(row==3)continue;
                int taper=!occupied && row<8?1:0;
                for(int i=taper;i<w-taper;i++)
                {
                    bool border=i==taper || i==w-1-taper || row==0 || row==2 || row==4 || row==h-1;
                    pixels[Width*(3+row)+l+i]=border?edge:row==h-2?glint:fire;
                }
            }
            return CornerMark(index,"Alert");
        }

        // The ordinary dash spans the whole torso. In the desert keep
        // it in the upper corner of the recipient's cell, rimmed for glare.
        internal Tile Miss()
        {
            int index=tiles.Length-1;
            if (tiles[index]) return tiles[index];
            Array.Clear(pixels,0,pixels.Length);
            var shadow=new Color32(39,28,44,255);
            var silver=new Color32(228,234,218,255);
            for(int y=21;y<=23;y++)
            for(int x=9;x<=15;x++)
                pixels[Width*y+x]=y==22 && x>9 && x<15 ? silver : shadow;
            return CornerMark(index,"Miss");
        }

        private Tile CornerMark(int index,string name)
        {
            sheet.SetPixels32(0,Height*index,Width,Height,pixels);
            dirty=true;
            var sprite=Sprite.Create(sheet,new Rect(0,Height*index,16,Height),
                new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            sprite.name=name; sprite.hideFlags=HideFlags.HideAndDontSave;
            var tile=ScriptableObject.CreateInstance<Tile>();
            tile.name=sprite.name; tile.sprite=sprite;
            tile.colliderType=Tile.ColliderType.None;
            tile.hideFlags=HideFlags.HideAndDontSave;
            return tiles[index]=tile;
        }

        internal void Flush()
        {
            if (!dirty) return;
            sheet.Apply(false,false);
            dirty=false;
        }

        private void Paint(string value,string color,bool number,int pointer,bool above,bool incoming)
        {
            Array.Clear(pixels,0,pixels.Length);
            Color32 baseColor=QudColorParser.Parse(color);
            Color32 edge=Color.Lerp(baseColor,Color.white,.24f);
            Color32 ink=Color.Lerp(baseColor,Color.white,number ? .69f : .56f);
            var dark=new Color32(16,16,26,245);
            // Damage taken by the player carries the hood's gold trim. The
            // two corner tabs also distinguish it without relying on hue.
            if (incoming)
            {
                dark=new Color32(130,25,36,255);
                ink=new Color32(255,251,222,255);
                edge=new Color32(255,202,72,255);
            }
            int width=InkWidth(value,number), height=number?11:7;
            int start=(Width-width)/2, bottom=(Height-height)/2;
            int left=start-2, right=start+width+1;
            // A dark keyline works over pale boardwalks and bright effects.
            for(int y=bottom-2;y<=bottom+height+1;y++)
            for(int x=left;x<=right;x++)
            {
                bool rim=y==bottom-2 || y==bottom+height+1;
                if (rim && (x==left || x==right)) continue;
                pixels[y*Width+x]=rim && (y<bottom)==above ? edge : dark;
            }
            if (incoming)
            {
                int rim=above ? bottom+height+1 : bottom-2;
                for(int i=0;i<3;i++)
                {
                    pixels[rim*Width+left+i]=edge;
                    pixels[rim*Width+right-i]=edge;
                    int y=rim+(above?-i:i);
                    pixels[y*Width+left]=edge;
                    pixels[y*Width+right]=edge;
                }
            }
            int tip=Math.Clamp(Width/2+pointer,left+2,right-2);
            int pointY=above?bottom-3:bottom+height+2;
            for(int dx=-1;dx<=1;dx++) pixels[pointY*Width+tip+dx]=edge;
            pixels[(pointY+(above?-1:1))*Width+tip]=edge;
            for(int i=0;i<value.Length;i++)
            {
                int advance=number ? 8 : Advance(value[i]);
                for (int y=0;y<height;y++)
                {
                    int mask=number ? Digits[value[i]-'0',y] : HudPixelFont.RowBits(value[i],y);
                    int offset=(bottom+height-1-y)*Width+start;
                    int bit=number ? 64 : advance==4 ? 8 : 16;
                    for (int x=0;x<advance-1;x++)
                        if ((mask & (bit>>x))!=0) pixels[offset+x]=ink;
                }
                start+=advance;
            }
        }

        public void Dispose()
        {
            foreach(var tile in tiles)
            {
                if (!tile) continue;
                Release(tile.sprite);
                Release(tile);
            }
            Release(sheet);
        }
        private static void Release(Object obj)
        {
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}
