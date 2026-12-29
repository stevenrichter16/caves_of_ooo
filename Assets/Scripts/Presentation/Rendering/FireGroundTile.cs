using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Keep hot ground visible under the body. A low red seam indicates heat,
    // two beds of white coals indicate the longer-lived ember residue.
    internal sealed class FireGroundTile : Tile
    {
        Sprite[] frames;

        internal static bool DryFire(ZoneTileState.TileState state) =>
            state != null && state.Coatings.Count == 0 && state.Cold == 0 && state.Charge == 0 &&
            string.IsNullOrEmpty(state.Cloud) && (state.Residues.Count == 0 ? state.Heat > 0 :
                state.Residues.Count == 1 && state.Residues[0].Id == "embers" && state.Residues[0].Turns > 0);

        internal static FireGroundTile Create(bool coals)
        {
            var tile = CreateInstance<FireGroundTile>();
            tile.name = coals ? "Live coals" : "Hot ground";
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.flags = TileFlags.None;
            tile.colliderType = ColliderType.None;
            tile.frames = new Sprite[8];
            const int width = 16 * 8;
            var data = new Color32[width*24];
            var sheet = new Texture2D(width,24,TextureFormat.RGBA32,false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = tile.hideFlags
            };
            for (int i=0; i<tile.frames.Length; i++)
            {
                void Dot(int x,int y,int c) => data[i*16+x+y*width] =
                    new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                for (int j=0; j<3; j++)
                {
                    int x = 2+j*5, y = j==1 ? 3 : j==0 ? 6 : 8;
                    int phase = (i+3*j)%8;
                    if (coals && j==1) continue;
                    int span = coals || j==0 ? 2 : 1;
                    for (int dx=-span; dx<=span; ++dx)
                    {
                        int offset = dx==span ? 1 : 0;
                        Dot(x+dx,y-1+offset,0x461f23);
                        Dot(x+dx,y+offset,Mathf.Abs(dx)==span ? 0x832921 : 0xe8421e);
                    }
                    Dot(x,y,phase<5 ? 0xffc13e : 0xff6b22);
                    if (coals)
                    {
                        Dot(x-1,y+1,0xe75019);
                        Dot(x+1,y+1,0xfa8b1e);
                        Dot(x,y+1,0xffe395);
                    }
                    if (phase<5) Dot(x+phase/3,y+1+phase,phase<3 ? 0xffbb41 : 0xf45c22);
                }
            }
            sheet.SetPixels32(data);
            sheet.Apply(false,true);
            for (int i=0; i<tile.frames.Length; i++)
            {
                var frame = Sprite.Create(sheet,new Rect(16*i,0,16,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
                frame.hideFlags = tile.hideFlags;
                tile.frames[i] = frame;
            }
            tile.sprite = tile.frames[0];
            return tile;
        }

        public override bool GetTileAnimationData(Vector3Int pos, ITilemap map, ref TileAnimationData data)
        {
            if (SpellFxSettings.Mode != SpellFxMode.Full || frames == null) return false;
            data.animatedSprites = frames;
            data.animationSpeed = 7 + ((pos.x+pos.y*5)&3);
            data.animationStartTime = (pos.x*3+pos.y)&7;
            return true;
        }

        internal void Release()
        {
            static void Drop(Object obj)
            {
                if (Application.isPlaying) Destroy(obj);
                else DestroyImmediate(obj);
            }
            var sheet = sprite.texture;
            foreach (var frame in frames) Drop(frame);
            Drop(sheet);
            Drop(this);
        }
    }
}
