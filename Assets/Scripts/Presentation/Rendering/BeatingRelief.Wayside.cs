using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // Reveal no contents through a wall, an unseen tile or a custom prop.
        // A real roll can survive the destruction of the wall beside it.
        bool PlainBedding(Zone zone,int x,int y,Entity e)
        {
            if (!openFlats || Polished || outlying || e?.BlueprintName!="Bedroll" ||
                e.SpatialZone!=zone || zone.GetCell(x,y) is not { IsVisible:true, Explored:true, IsInterior:false } c ||
                zone.GetEntityCell(e)!=c || !c.ShowsOccupant(e) || !e.HasTag("Furniture") ||
                e.GetPart<BedPart>()?.ParentEntity!=e ||
                e.GetPart<PhysicsPart>() is not { Solid:false, InInventory:null, Equipped:null } p || p.ParentEntity!=e ||
                e.GetPart<RenderPart>() is not { RenderString:"=", RenderLayer:5, ColorString:"&w" } r ||
                r.ParentEntity!=e || !string.IsNullOrEmpty(r.VisualID) || !string.IsNullOrEmpty(r.VisualVariant) ||
                !string.IsNullOrEmpty(r.GlyphVariants) || !string.IsNullOrEmpty(r.Tile) ||
                e.GetPart<DestructiblePart>() is { Gone:true } || zone.TileState.Get(x,y) is { IsEmpty:false })
                return false;
            return Floor(zone,x,y) is 1 or Track or Clay or Gravel or ChalkBed;
        }

        // Leave the body completely untouched. Paint its original bedding
        // on the existing decoration layer only while the body is on it.
        internal void BeddingAtFeet(Zone zone,Cell c,Entity actor,ref Tile detail,ref Color tint)
        {
            if (!openFlats || c.Level!=WalkLevel.Ground || !c.ShowsOccupant(actor) ||
                zone.GetEntityCell(actor)!=c || c.GetTopVisibleObject()!=actor) return;
            foreach (var e in c.Objects)
            {
                if (e.BlueprintName!="Bedroll" || !PlainBedding(zone,c.X,c.Y,e)) continue;
                detail=Get(SpreadRoll);
                tint=standingLight;
                return;
            }
        }
    }
}
