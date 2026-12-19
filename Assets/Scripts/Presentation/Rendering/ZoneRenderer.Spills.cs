using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class ZoneRenderer
    {
        // A thrown dose has no permanent basin. Paint only its real, visible
        // contact film. Leave room in the middle for feet and landed objects.
        readonly Tile[] _filmTiles=new Tile[6];

        internal static bool ActiveFilm(Entity owner,string id) =>
            owner?.BlueprintName=="PouredLiquidPool" && owner.HasTag("Terrain")
            && owner.GetPart<FiniteLiquidFilmPart>() is { IsActive:true } film && film.ParentEntity==owner
            && owner.GetPart<LiquidPoolPart>() is { Volume:>0 } pool && pool.ParentEntity==owner && pool.LiquidId==id
            && owner.GetPart<RenderPart>()?.Visible==true;

        bool TryFilm(Cell cell,Vector3Int pos,string id)
        {
            if(!FlatPixelModeActive || !cell.IsVisible || !cell.Explored) return false;
            foreach(var owner in cell.Occupants)
            {
                if(!ActiveFilm(owner,id) || CurrentZone.GetEntityCell(owner)!=cell) continue;
                int kind=id switch { "oil"=>0, "water" or "brine"=>1, "acid"=>2,
                    "blood"=>3, "mire" or "bog-mire"=>4, _=>5 };
                var tile=_filmTiles[kind];
                if(!tile)
                {
                    var colors=kind switch
                    {
                        0=>(0x261c39,0x564469,0x9982b7,0x82bab3),
                        1=>(0x265260,0x478793,0x93c9cb,0xe0e4bf),
                        2=>(0x364629,0x759033,0xdae354,0xe8f39e),
                        3=>(0x421c28,0x8c2d31,0xd55248,0xe18465),
                        4=>(0x2e3228,0x504d2e,0x788642,0xa3a868),
                        _=>(0x493537,0x89644c,0xc99763,0xe1ca8b)
                    };
                    tile=_filmTiles[kind]=SpillTile(colors);
                }
                _tileStateTilemap.SetTile(pos,tile);
                _tileStateTilemap.SetTileFlags(pos,TileFlags.None);
                _tileStateTilemap.SetColor(pos,Color.white);
                _tileStateTilemap.SetTransformMatrix(pos,Matrix4x4.identity);
                return true;
            }
            return false;
        }

        static Tile SpillTile((int shadow,int body,int rim,int light) c)
        {
            var data=new Color32[16*24];
            void Run(int x,int y,int len,int color,byte alpha=255)
            {
                for(int i=x;i<x+len;i++) data[i+16*y]=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,alpha);
            }
            Run(4,3,6,c.shadow,180); Run(2,4,10,c.shadow); Run(1,5,12,c.body,236);
            Run(2,6,12,c.body,225); Run(3,7,9,c.shadow,155); Run(4,6,5,c.rim);
            Run(2,7,2,c.light); Run(9,4,2,c.rim); Run(11,5,2,c.light);
            Run(1,8,2,c.body); Run(1,9,1,c.rim); Run(3,11,2,c.body); Run(3,12,1,c.light);
            Run(12,8,3,c.shadow); Run(13,9,2,c.rim); Run(14,10,1,c.light);
            Run(11,13,3,c.body); Run(11,14,2,c.rim); Run(12,15,1,c.light);
            Run(7,16,2,c.shadow); Run(6,17,2,c.rim);
            var texture=new Texture2D(16,24,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,
                wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            texture.SetPixels32(data); texture.Apply(false,true);
            var tile=ScriptableObject.CreateInstance<Tile>();
            tile.hideFlags=HideFlags.HideAndDontSave;
            tile.sprite=Sprite.Create(texture,new Rect(0,0,16,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            tile.sprite.hideFlags=HideFlags.HideAndDontSave;
            tile.flags=TileFlags.None;
            tile.colliderType=Tile.ColliderType.None;
            return tile;
        }

        void ReleaseFilms()
        {
            void Drop(Object obj)
            {
                if(!obj) return;
                if(Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
            }
            foreach(var tile in _filmTiles)
            {
                if(!tile) continue;
                Drop(tile.sprite.texture); Drop(tile.sprite); Drop(tile);
            }
        }
    }
}
