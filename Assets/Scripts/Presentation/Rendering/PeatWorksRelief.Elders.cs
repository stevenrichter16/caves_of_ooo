using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        // Only a visible, non-fruiting surface tree can own one. A stable
        // lottery keeps neighboring trunks unchanged after felling or travel.
        private const uint TreesPerElder = 6;
        private int groveX, groveY;
        private Tile[] trunks, roots, flares;
        internal Tile ElderFlare { get; private set; }
        private bool triedElders;
        internal Tile ElderHere { get; private set; }
        internal Color ElderLight => Color.Lerp(Color.white, new Color(.49f,.56f,.73f), Step / (float)DuskSteps);

        private int ElderIndex(int x, int y)
        {
            uint v = unchecked((uint)((groveX+x)*982451653 ^ (groveY+y)*961748927) ^ (uint)gladeSeed*0x9e3779b9u);
            v = unchecked((v ^ (v >> 16))*0x7feb352du);
            v = unchecked((v ^ (v >> 15))*0x846ca68bu);
            v ^= v >> 16;
            return v % TreesPerElder == TreesPerElder / 2 ? (int)(v >> 30) : -1;
        }

        private bool EnsureElders()
        {
            if (triedElders) return trunks != null;
            triedElders = true;
            const int width=96, height=768, count=4;
            var sheet = Resources.Load<Texture2D>("Sprites/Live16x24/grovelands-elders");
            if (!sheet || sheet.width != count*width || sheet.height != height) return false;
            Tile Cut(int left, int w, int h)
            {
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = Sprite.Create(sheet, new Rect(left,0,w,h), new Vector2(.5f,12f/h),
                    16,0,SpriteMeshType.FullRect);
                tile.colliderType = Tile.ColliderType.None;
                return tile;
            }
            trunks = new Tile[count];
            roots = new Tile[count];
            flares = new Tile[count];
            for (int i=0; i<count; ++i)
            {
                // The exact center foot also occupies the existing, selectable
                // foreground square. No tall pieces occupy cells farther north.
                trunks[i] = Cut(i*width,width,height);
                flares[i] = Cut(i*width,width,24);
                roots[i] = Cut(i*width+(width-16)/2,16,24);
            }
            return true;
        }

        private Tile ElderAt(int x, int y, out Tile root)
        {
            int index = ElderIndex(x,y);
            root = roots[index];
            ElderFlare = flares[index];
            return trunks[index];
        }

        private void ReleaseElders()
        {
            if (trunks == null) return;
            for (int i=0; i<trunks.Length; ++i)
            {
                PeatWorksPalette.Release(trunks[i].sprite);
                PeatWorksPalette.Release(roots[i].sprite);
                PeatWorksPalette.Release(trunks[i]);
                PeatWorksPalette.Release(roots[i]);
                PeatWorksPalette.Release(flares[i].sprite);
                PeatWorksPalette.Release(flares[i]);
            }
            trunks=roots=flares=null;
            ElderFlare=null;
        }
    }
}
