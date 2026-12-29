var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
return new { hp = input?.PlayerEntity?.GetStatValue("Hitpoints"), tick = input?.TurnManager?.TickCount,
    log = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(16).Select(e => e.Text).ToArray() };
