using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // One compact page per renderer. The centre 16 by 24 pixels always sit
    // on the attacker's tile. Only disclose the space to the actual target.
    internal sealed class BeatingFightSheet : System.IDisposable
    {
        const int W=32, H=40, Columns=10, Rows=12;
        readonly Tile[] tiles=new Tile[Columns*Rows];
        readonly Texture2D page;

        internal BeatingFightSheet()
        {
            const int stride=W*Columns;
            var pixels=new Color32[stride*H*Rows];
            var drawing=new BeatingForms(W,H);
            for(int column=0;column<Columns;column++)
            {
                int dy=column<4?-1:column<6?0:1;
                int dx=column switch { 0 or 4 or 6 => -1, 3 or 5 or 9 => 1, _=>0 };
                bool mirror=column==1 || column==7;
                int xMin=dx<0?0:W/2-8,xMax=dx>0?W:W/2+8;
                int yMin=dy<0?0:H/2-12,yMax=dy>0?H:H/2+12;
                for(int row=0;row<Rows;row++)
                {
                    if(row<8)drawing.CutAt(dx,dy,row%4,row<4);
                    else drawing.CutAt(dx,dy,1+(row&1),row<10,false);
                    for(int y=yMin;y<yMax;y++)
                    for(int x=xMin;x<xMax;x++)
                    {
                        int ink=drawing.Pixels[y*W+(mirror?W-1-x:x)];
                        if(ink!=0) pixels[((row+1)*H-1-y)*stride+column*W+x]=
                            new Color32((byte)(ink>>16),(byte)(ink>>8),(byte)ink,255);
                    }
                }
            }
            page=new Texture2D(stride,H*Rows,TextureFormat.RGBA32,false)
            {
                name="The Beating • close combat", hideFlags=HideFlags.HideAndDontSave,
                wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Point
            };
            page.SetPixels32(pixels);
            page.Apply(false,true);
        }

        internal Tile Frame(int dx,int dy,bool west,int phase,bool helm,bool through)
        {
            int col=dy==0 ? (dx<0?4:5) : (dy<0?0:6)+(dx<0?0:dx>0?3:west?1:2);
            int row=!through && phase is 1 or 2 ? (helm?8:10)+phase-1 : (helm?0:4)+phase;
            int id=row*Columns+col;
            if(tiles[id])return tiles[id];
            var t=ScriptableObject.CreateInstance<Tile>();
            t.sprite=Sprite.Create(page,new Rect(col*W,row*H,W,H),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            t.hideFlags=t.sprite.hideFlags=HideFlags.HideAndDontSave;
            t.name=t.sprite.name="Beating cut "+id;
            t.flags=TileFlags.None;
            t.colliderType=Tile.ColliderType.None;
            return tiles[id]=t;
        }

        public void Dispose()
        {
            foreach(var tile in tiles)
            {
                if(!tile) continue;
                Release(tile.sprite);
                Release(tile);
            }
            Release(page);
        }

        static void Release(Object item)
        {
            if(Application.isPlaying)Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }
    }
}
