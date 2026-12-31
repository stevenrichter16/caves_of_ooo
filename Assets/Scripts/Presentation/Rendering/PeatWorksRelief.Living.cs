using System.Collections.Generic;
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

        // Dialogue changes the shelf without moving either participant or
        // advancing a turn. Remember just the poses actually shown on this
        // floor. A portrait can borrow one without opening an inventory.
        readonly List<(Entity singer, Cell cell, int frame)> listeners = new();

        static bool InView(Zone zone, Cell cell, Entity singer)
        {
            if (cell is not { IsVisible:true, Explored:true } || cell.ParentZone!=zone
                || zone.GetEntityCell(singer)!=cell || singer.BlueprintName!="ChoirTendril"
                || !FlatPixelFallbackCatalog.CurrentOwner(zone,cell,singer,out var render)
                || render.RenderString!="F" || !string.IsNullOrEmpty(render.VisualID)
                || !string.IsNullOrEmpty(render.VisualVariant) || !string.IsNullOrEmpty(render.GlyphVariants))
                return false;
            if (cell.Level==WalkLevel.Upper)
                return zone.GetCell(cell.X,cell.Y) is { IsVisible:true, Explored:true }
                    && cell.GetTopVisibleObject()==singer;
            return FlatPixelGreyboxCatalog.VisibleOwner(zone,cell)==singer;
        }

        int Speaker(Entity singer, bool wet)
        {
            int water=wet ? PeatWorksPalette.VoiceFrames : 0;
            if (!LivingWood || glade.GetEntityCell(singer) is not { } cell || !InView(glade,cell,singer))
                return PeatWorksPalette.Voice+water;
            int frame=(ChoirOffering.CanOffer(singer) ? PeatWorksPalette.Offering : PeatWorksPalette.Listener)+water;
            for (int i=0;i<listeners.Count;i++)
            {
                if (listeners[i].singer!=singer) continue;
                listeners[i]=(singer,cell,frame);
                return frame;
            }
            listeners.Add((singer,cell,frame));
            return frame;
        }

        internal Sprite SpeakerPortrait(Zone zone, Entity owner, int x, int y, bool afterOffering=false)
        {
            if (zone==glade && LivingWood)
                foreach (var shown in listeners)
                    if (shown.singer==owner && shown.cell.X==x && shown.cell.Y==y && InView(zone,shown.cell,owner))
                    {
                        // The reply can precede the next paint. Borrow the
                        // other pose without acknowledging a world repaint.
                        int frame=shown.frame;
                        if (afterOffering && frame>=PeatWorksPalette.Offering && !ChoirOffering.CanOffer(owner))
                            frame-=PeatWorksPalette.Offering-PeatWorksPalette.Listener;
                        return At(frame).sprite;
                    }
            return null;
        }

        void CheckListeners(Zone zone, ZoneRenderer renderer)
        {
            for (int i=listeners.Count-1;i>=0;i--)
            {
                var (singer,cell,frame)=listeners[i];
                if (InView(zone,cell,singer))
                {
                    if (ChoirOffering.CanOffer(singer)==(frame>=PeatWorksPalette.Offering)) continue;
                    renderer.MarkCellDirty(cell,"Choir offering");
                }
                // Only a new, disclosed draw may subscribe again.
                listeners.RemoveAt(i);
            }
        }
    }
}
