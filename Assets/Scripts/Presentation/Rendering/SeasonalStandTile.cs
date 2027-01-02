using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Unity animates only the tile in the foreground. The simulation selects
    // the stage, so wind can move a plant but can never ripen it.
    internal sealed class SeasonalStandTile : Tile
    {
        internal Sprite[] breeze;
        internal float speed;
        internal bool once;
        internal bool townLoop;

        // Unity drops an animation's local time when a tile is submitted
        // anew. Keep ambient loops on the presentation clock even on the
        // first draw before Unity advances the native animation. Leave crop
        // stages, one-shot effects and ordinary authored starts alone.
        float Offset()
        {
            if(!townLoop || once || breeze==null || breeze.Length==0 || !Application.isPlaying)return 0;
            return (float)((Time.timeAsDouble*speed)%breeze.Length);
        }

        public override void GetTileData(Vector3Int position,ITilemap map,ref TileData data)
        {
            base.GetTileData(position,map,ref data);
            if(townLoop && !once && breeze is { Length:>0 })
                data.sprite=breeze[Mathf.Min((int)Offset(),breeze.Length-1)];
        }

        public override bool GetTileAnimationData(Vector3Int position, ITilemap map, ref TileAnimationData data)
        {
            if (breeze == null) return false;
            data.animatedSprites = breeze;
            data.animationSpeed = speed;
            if (once) data.flags = TileAnimationFlags.LoopOnce;
            data.animationStartTime = Offset();
            return true;
        }
    }

    public sealed partial class FlatPixelFallbackCatalog
    {
        private SeasonalStandTile[] _flax;
        private Sprite[] _flaxFrames;
        private Texture2D _flaxSheet;

        private Tile KnotflaxTile(char glyph)
        {
            int stage = glyph switch { '|' => 0, '*' => 1, ';' => 2, _ => -1 };
            if (stage < 0) return null;
            if (_flax == null) DrawKnotflax();
            return _flax[stage];
        }

        // Three poses per stage. Keep the roots still, let the tips lead
        // the leaves and have the loaded seed heads lag in the breeze.
        private void DrawKnotflax()
        {
            const int width = Width * 3, height = Height * 3;
            var pixels = new Color32[width * height];
            const int ink=0x201921, root=0x55362c, fibre=0xdfa562, bark=0x985438;
            const int jade=0x258453, blade=0x7dcc56, sun=0xdbf77c;
            int origin = 0;
            void Dot(int x, int y, int rgb)
            {
                if ((uint)x >= Width || (uint)y >= Height) return;
                pixels[origin + (Height-1-y)*width + x] =
                    new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            }
            void Row(int x, int y, int length, int rgb)
            {
                for (int i=0;i<length;i++) Dot(x+i,y,rgb);
            }
            void Leaf(int x,int y,int sign,bool bright)
            {
                for (int i=0;i<4;i++)
                {
                    int u=x+i*sign,v=y-i;
                    Dot(u,v+1,ink);
                    Dot(u,v,bright ? jade : 0x326043);
                    Dot(u,v-1,bright ? (i==3 ? sun : blade) : 0x819448);
                }
            }
            void Head(int x,int y)
            {
                Dot(x,y-3,0xffed9d);
                Row(x-1,y-2,3,ink);
                for (int i=-1;i<3;i++) Row(x-2,y+i,5,ink);
                Row(x-1,y+3,3,ink);
                Row(x-1,y-1,3,0xffd05d); Row(x-1,y,3,0xff9b21);
                Row(x-1,y+1,3,0xd36423); Dot(x,y+2,0x994128);
                Dot(x-1,y,0xfff3a8); Dot(x,y-1,0xfff3a8); Dot(x+1,y+1,0x9a4321);
            }
            for (int stage=0;stage<3;stage++)
            for (int pose=0;pose<3;pose++)
            {
                origin=pose*Width+stage*Height*width;
                int lean=pose-1;
                Row(2,21,11,0x382029);Row(4,22,7,0x281c22);
                Row(4,20,8,root);Dot(6,21,fibre);Dot(10,20,bark);
                for (int stalk=-1;stalk<=1;stalk++)
                {
                    int top = stage==2 ? (stalk==0 ? 9 : 14+stalk) :
                        (stalk==0 ? 4 : 8+stalk);
                    int tip=8+stalk*5+lean;
                    for (int y=20;y>=top;y--)
                    {
                        int x=8+stalk*2+Mathf.RoundToInt((stalk*3+lean)*(20-y)/(float)(20-top));
                        Row(x-1,y,3,ink);
                        Dot(x,y,stage==0 ? blade : stage==1 ? fibre : bark);
                        if (y>15) Dot(x,y,stage==0 ? jade : root);
                        if (y==top) tip=x;
                    }
                    if (stage==0)
                    {
                        Dot(tip,top-1,sun);Dot(tip,top,sun);
                        Leaf(tip,top+5,stalk==1 ? -1 : 1,true);
                        if (stalk==0) Leaf(tip,top+8,-1,true);
                    }
                    else if (stage==1) Head(tip,top);
                    else
                    {
                        // Bent, spent-looking straw without any visible seed.
                        Row(tip-1,top,3,ink);Row(tip-1,top,2,fibre);
                        Dot(tip-2,top+1,bark);Dot(tip-2,top+2,ink);
                        Dot(tip-1,top+3,fibre);
                    }
                }
                if (stage!=2)
                {
                    Leaf(6,18,-1,stage==0);Leaf(9,19,1,stage==0);
                    Leaf(8,20,-1,false);
                }
                else
                {
                    Row(2,19,4,bark);Row(9,20,5,fibre);Dot(12,19,root);Dot(3,18,fibre);
                }
            }
            _flaxSheet = new Texture2D(width,height,TextureFormat.RGBA32,false)
            {
                name="Knotflax through the year", filterMode=FilterMode.Point,
                wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave
            };
            _flaxSheet.SetPixels32(pixels);
            _flaxSheet.Apply(false,true);
            _flaxFrames=new Sprite[9];
            _flax=new SeasonalStandTile[3];
            for (int stage=0;stage<3;stage++)
            {
                int first=stage*3;
                for (int pose=0;pose<3;pose++)
                {
                    var rect=new Rect(pose*Width,stage*Height,Width,Height);
                    var frame=Sprite.Create(_flaxSheet,rect,new Vector2(.5f,.5f),Width,0,SpriteMeshType.FullRect);
                    frame.hideFlags=HideFlags.HideAndDontSave;
                    _flaxFrames[first+pose]=frame;
                }
                var tile=ScriptableObject.CreateInstance<SeasonalStandTile>();
                tile.name=stage==0 ? "Flexible knotflax" : stage==1 ? "Ripe knotflax" : "Dormant knotflax";
                tile.hideFlags=HideFlags.HideAndDontSave;
                tile.flags=TileFlags.None;
                tile.colliderType=Tile.ColliderType.None;
                tile.sprite=_flaxFrames[first+1];
                tile.speed=stage==0 ? 4 : stage==1 ? 3 : 2;
                var left=_flaxFrames[first];var mid=tile.sprite;var right=_flaxFrames[first+2];
                tile.breeze=new[]{mid,mid,left,mid,right,right,mid,mid};
                _flax[stage]=tile;
            }
        }

        private void ReleaseKnotflax()
        {
            if (_flax==null) return;
            foreach (var tile in _flax) DestroyOwned(tile);
            foreach (var frame in _flaxFrames) DestroyOwned(frame);
            DestroyOwned(_flaxSheet);
            _flax=null;
            _flaxFrames=null;
            _flaxSheet=null;
        }
    }
}
