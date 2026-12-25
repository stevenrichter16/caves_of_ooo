using System;
using CavesOfOoo.Core;
using CavesOfOoo.Storylets;
using UnityEngine;
namespace CavesOfOoo.Rendering
{
    /// <summary>Receiving graph authority for movable floor items. Existing
    /// native quest/scenario refusals remain authoritative before refinement.</summary>
    public static class SpreadPortableWorldRecipes
    {
        public static SpawnRing3DRecipe Refine(Zone zone, Entity owner, SpawnRing3DRecipe native)
        {
            if (owner?.BlueprintName == "FieldSatchel" && ReferenceEquals(native.Owner, owner)
                && native.Failure == "unmodeled-native-blueprint" && SatchelOnFloor(zone, owner) is Cell floor)
                return new SpawnRing3DRecipe(owner, "ring-sack", null,
                    Village3DProjection.CellCentre(floor.X, floor.Y), true, false);

            if ((!SpreadPresentationScope.IsActive(zone) && !SoddenPresentationScope.IsActive(zone)) || owner == null
                || (owner.BlueprintName == "BeetleJar" && owner.GetPart<PhysicsPart>()?.Takeable != true)
                || !SpreadPortableRecipes.HandlesBlueprint(owner.BlueprintName)) return native;
            if (native.Failure != null && native.Failure != "unmodeled-native-blueprint") return native;
            var cell = zone.GetEntityCell(owner); var physics = owner.GetPart<PhysicsPart>();
            if (!ReferenceEquals(native.Owner, owner) || cell == null || !cell.Objects.Contains(owner)
                || physics == null || !ReferenceEquals(physics.ParentEntity, owner)
                || physics.InInventory != null || physics.Equipped != null
                || owner.HasPart<MultiCellPilotPropPart>() || owner.HasPart<FellingScenePropPart>()
                || owner.HasPart<SpatialFootprintPart>() || !ValidConstructedQuest(owner)
                || !SpreadPortableRecipes.TryRecipe(owner, out string modelId))
                return new SpawnRing3DRecipe(owner, null, null, Vector3.zero, false, false, "unsupported-current-spread-portable");
            return new SpawnRing3DRecipe(owner, modelId, null, Village3DProjection.CellCentre(cell.X, cell.Y), true, false);
        }
        // The field satchel is a takeable sack. It can borrow the cloth
        // body, never the stationary object's fog or ground batching rules.
        internal static Cell SatchelOnFloor(Zone zone, Entity owner)
        {
            if (owner?.BlueprintName != "FieldSatchel" || !SpreadPresentationScope.IsActive(zone)
                || !WorldResourceActions.Ground(owner, zone) || !owner.HasTag("Item")
                || owner.HasTag("Creature") || owner.HasTag("Player") || owner.HasPart<BrainPart>()
                || owner.HasPart<SpatialFootprintPart>() || owner.HasPart<MultiCellPilotPropPart>()
                || owner.HasPart<FellingScenePropPart>() || owner.GetPart<PhysicsPart>()?.Takeable != true
                || owner.GetPart<ContainerPart>()?.ParentEntity != owner
                || owner.GetPart<ContainerLoadPart>()?.ParentEntity != owner) return null;
            var render = owner.GetPart<RenderPart>();
            return render?.ParentEntity == owner && render.Visible && render.RenderString == "u"
                && render.ColorString == "&y" && render.RenderLayer == 5
                && string.IsNullOrEmpty(render.VisualID) && string.IsNullOrEmpty(render.GlyphVariants)
                ? zone.GetEntityCell(owner) : null;
        }

        internal static bool ValidConstructedQuest(Entity owner)
        {
            bool notebook = owner.BlueprintName == "DetectiveNotebook";
            if (!notebook && owner.BlueprintName != "CrunchyLocket") return true;
            var objective = owner.GetPart<CompleteObjectiveOnTaken>(); var render = owner.GetPart<RenderPart>();
            return objective != null && ReferenceEquals(objective.ParentEntity, owner)
                && objective.Quest == (notebook ? "RootBeerGuyCase" : "CrunchyLocket")
                && objective.Objective == (notebook ? "find_notebook" : "find_locket")
                && render?.RenderString == (notebook ? "=" : "*");
        }
    }
}
