using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    public partial class InputHandler
    {
        // Read the face before the last blow can remove it. Only an actual
        // loss of structural HP warrants a pose. Do not send combat events,
        // make a second damage roll, or hold up the demolition or turn.
        private void StrikeStructureWithFeedback(Entity target)
        {
            var actors = ZoneRenderer ? ZoneRenderer.CombatActors : null;
            var face = actors ? MasonryFace(target, PlayerEntity, CurrentZone) : null;
            var stone = face != null ? target.GetPart<DestructiblePart>() : null;
            int before = stone?.HP ?? 0;
            DestructionSystem.StrikeStructure(target, PlayerEntity, CurrentZone, _combatRng);
            if (actors && stone != null && stone.HP < before)
                actors.StrikeMasonry(PlayerEntity, target, CurrentZone, face, stone.Gone);
        }

        internal static Cell MasonryFace(Entity target, Entity player, Zone zone)
        {
            if (target?.BlueprintName is not ("SandstoneWall" or "StoneWall" or "Pillar")
                || !FlatPixelBeatingMaterialsCatalog.IsSupportedZone(zone)
                || zone.GetEntityCell(player) is not { Level: WalkLevel.Ground } from
                || zone.GetEntityCell(target) is not { Level: WalkLevel.Ground, IsVisible: true, Explored: true } face
                || from == face || face.GetTopVisibleObject() != target || !face.ShowsOccupant(target)
                || System.Math.Abs(from.X - face.X) > 1 || System.Math.Abs(from.Y - face.Y) > 1)
                return null;

            if (target.BlueprintName != "Pillar")
                return FlatPixelBeatingMaterialsCatalog.ForegroundFrame(target, null, face.X, face.Y) >= 0 ? face : null;
            return target.GetPart<RenderPart>() is { Visible: true, RenderString: "I" } r
                && string.IsNullOrEmpty(r.VisualID) && string.IsNullOrEmpty(r.VisualVariant)
                && target.GetPart<DestructiblePart>() is { Gone: false, HP: > 0 }
                && target.GetPart<PhysicsPart>() is { Solid: true, InInventory: null, Equipped: null }
                ? face : null;
        }
    }
}
