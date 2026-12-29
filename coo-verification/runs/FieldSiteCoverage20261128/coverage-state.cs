const string owner = "Codex.FieldSiteCoverage20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Outside the private coverage test");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
var box = zone.GetReadOnlyEntities().Single(e => e.ID == "71584");
var site = box.GetPart<CavesOfOoo.Core.FieldSitePart>();
var reader = CavesOfOoo.Core.FieldSiteCoverage.Survey(site, zone);
var summary = new System.Collections.Generic.List<string>();
var full = new System.Collections.Generic.List<string>();
var at = zone.GetEntityCell(box);
CavesOfOoo.Core.StateReader.CollectMenuStatus(box, zone, at, player, summary);
CavesOfOoo.Core.StateReader.Collect(box, true, zone, at, player, full);
return new { tick = input.TurnManager.TickCount, player=zone.GetEntityPosition(player).ToString(), hp=player.GetStatValue("Hitpoints"), box = box.ID, boxHP = box.GetPart<CavesOfOoo.Core.DestructiblePart>().HP,
    stock = box.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e=>e.ID).ToArray(), response = site.Defense.ID,
    responseAt = zone.GetEntityPosition(site.Defense).ToString(), site.Attempted, site.Intercepted,
    weakest = reader?.WeakestStrength, incomplete=reader?.Incomplete, lanes = reader?.Contacts.Select(c=>new {c.X,c.Y,c.Strength,c.Direction}).ToArray(), summary, full };
