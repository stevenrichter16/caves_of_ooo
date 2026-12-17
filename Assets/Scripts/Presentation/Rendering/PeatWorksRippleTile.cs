using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Native tile animation has no simulation ticks or gameplay side effects.
    internal sealed class PeatWorksRippleTile : Tile
    {
        internal Sprite[] Frames;

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData data)
        {
            if (Frames == null) return false;
            data.animatedSprites = Frames;
            data.animationSpeed = 1.2f + ((position.x * 7 + position.y * 3) & 7) * .12f;
            data.animationStartTime = (position.x + 2 * position.y) % 7;
            return true;
        }
    }
}
