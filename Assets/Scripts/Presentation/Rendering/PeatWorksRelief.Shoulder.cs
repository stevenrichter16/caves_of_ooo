using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        // A sliver of cold light on the leading shoulder of an actual
        // shambler. The native pose, silhouette, alpha, eye and feet remain
        // the same. Keep combat tint and afflictions downstream of this pass.
        Texture2D shamblerSource, shoulderLight;
        Sprite shoulder;
        Tile litShambler;

        internal Tile GroveShoulder(Zone zone, Entity subject, Tile original)
        {
            if (subject?.BlueprintName!="Shambler" || zone!=glade || !grove ||
                forestBed.Clearing.z==0 || !original || !original.sprite) return original;
            if (!shamblerSource) shamblerSource=Resources.Load<Texture2D>(FlatPixelGrovelandsActorsCatalog.ShamblerResourcePath);
            if (!shamblerSource || original.sprite.texture!=shamblerSource || !shamblerSource.isReadable
                || shamblerSource.width!=16 || shamblerSource.height!=24) return original;
            if (litShambler) return litShambler;

            // One 16 by 24 swatch is shared by all four formations and both
            // levels. This is the only time the source is read or uploaded.
            var pixels=shamblerSource.GetPixels32();
            ShoulderLight(pixels);
            shoulderLight=new Texture2D(16,24,TextureFormat.RGBA32,false)
            {
                name="Grove shoulder", hideFlags=HideFlags.HideAndDontSave,
                wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Point
            };
            shoulderLight.SetPixels32(pixels);
            shoulderLight.Apply(false,true);
            shoulder=Sprite.Create(shoulderLight, new Rect(0,0,16,24),new Vector2(.5f,.5f),
                16,0,SpriteMeshType.FullRect);
            shoulder.name="Grove shoulder";
            shoulder.hideFlags=HideFlags.HideAndDontSave;
            litShambler=ScriptableObject.CreateInstance<Tile>();
            litShambler.name="Grove shoulder";
            litShambler.hideFlags=HideFlags.HideAndDontSave;
            litShambler.sprite=shoulder;
            litShambler.flags=TileFlags.None;
            litShambler.colliderType=Tile.ColliderType.None;
            return litShambler;
        }

        internal static void ShoulderLight(Color32[] p)
        {
            bool Blank(int x,int y) => x<0 || x>=16 || y<0 || y>=24 || p[16*y+x].a==0;
            int high=0, foot=23;
            for(int i=0;i<p.Length;++i)
                if(p[i].a!=0) { foot=Mathf.Min(foot,i/16); high=i/16; }
            for(int y=foot;y<=high;++y)
            for(int x=0;x<16;++x)
            {
                int i=y*16+x;
                var ink=p[i];
                if(ink.a==0 || ink.r<60) continue;
                bool crown=Blank(x,y+1), side=Blank(x-1,y), away=Blank(x+1,y);
                bool upper=3*(y-foot)>high-foot;
                int c;
                if (upper && (crown || side && ink.g>ink.r))
                    c=ink.g>ink.r ? 0xe6e298 : 0xf7c8aa;
                else if (side && upper) c=0xcc91a2;
                else if (away || Blank(x,y-1)) c=0x31203c;
                else if (ink.g>ink.r) c=0x94a85f;
                else if (ink.r>160) c=0xeaa7b9;
                else if (ink.r>135) c=0xb26887;
                else if (ink.r>95) c=0x633a62;
                else c=0x352039;
                p[i]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,ink.a);
            }
        }

        void ReleaseShoulder()
        {
            PeatWorksPalette.Release(litShambler);
            PeatWorksPalette.Release(shoulder);
            PeatWorksPalette.Release(shoulderLight);
        }
    }
}
