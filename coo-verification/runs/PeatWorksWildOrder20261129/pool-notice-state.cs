const string owner = "Codex.PeatWorksWildOrder20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Private run only");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
var flask = player.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Single(item => item.ID == "9873")
    .GetPart<CavesOfOoo.Core.LiquidVesselPart>();
var pool = zone.GetCell(52,3).Objects.SingleOrDefault(item => item.ID == "17832")
    ?.GetPart<CavesOfOoo.Core.LiquidPoolPart>();
var poured = zone.GetCell(54,4).Objects.Select(item => item.GetPart<CavesOfOoo.Core.LiquidPoolPart>())
    .FirstOrDefault(part => part?.LiquidId == "water");
return new { tick = input.TurnManager.TickCount, flask = flask.Volume, liquid = flask.LiquidId, pool = pool?.Volume ?? 0,
    hp = player.GetStatValue("Hitpoints"), pouredWater = poured?.Volume ?? 0 };
