var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
return input.PlayerEntity.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e=>e.BlueprintName=="CampAwning").Select(e=>e.ID).ToArray();
