using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        // The portable catalog decides which living actors can appear at all.
        // Borrow the identified body only after that decision, and leave
        // alternate skins, named places and older floors on their own art.
        Texture2D shamblerSource, hulkSource;

        bool LivingWood => grove && FloorPrint?.Clearing.z > 0 && !PeatWorksPalette.PolishedGrove;

        internal Tile GroveCreature(Zone zone, Entity subject, Tile original)
        {
            if (zone!=glade || !LivingWood || !original || !original.sprite) return original;
            switch (subject?.BlueprintName)
            {
                case "Shambler":
                    if (!shamblerSource)
                        shamblerSource=Resources.Load<Texture2D>(FlatPixelGrovelandsActorsCatalog.ShamblerResourcePath);
                    if (shamblerSource && original.sprite.texture==shamblerSource)
                        return At(PeatWorksPalette.Lasher);
                    break;
                case "Mosshulk":
                    if (!hulkSource)
                        hulkSource=Resources.Load<Texture2D>(FlatPixelGrovelandsActorsCatalog.MosshulkResourcePath);
                    if (hulkSource && original.sprite.texture==hulkSource)
                        return At(PeatWorksPalette.MossHulk);
                    break;
            }
            return original;
        }

        int Speaker(bool wet) => (LivingWood ? PeatWorksPalette.Listener : PeatWorksPalette.Voice)
            + (wet ? PeatWorksPalette.VoiceFrames : 0);
    }
}
