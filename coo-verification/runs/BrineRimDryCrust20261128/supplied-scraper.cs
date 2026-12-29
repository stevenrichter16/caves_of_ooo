const string owner = "Codex.BrineRimDryCrust20261128.";
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (!EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride != SessionState.GetString(owner + "root", "") || input?.PlayerEntity == null || input.CurrentZone.ZoneID!="Overworld.10.10.0" || input.TurnManager.TickCount!=2220)
    throw new InvalidOperationException("No owned pre-route player");
var manager = CavesOfOoo.Core.WorldLocationContext.For(input.CurrentZone);
var pack = input.PlayerEntity.GetPart<CavesOfOoo.Core.InventoryPart>();
if (pack.Objects.Any(item=>item.GetPart<CavesOfOoo.Core.ScraperPart>()!=null)) throw new InvalidOperationException("Already holds a scraper");
var scraper = manager.Factory.CreateEntity("Scraper");
if (!pack.AddObject(scraper)) throw new InvalidOperationException("The native pack refused the isolated scraper fixture");
return new {scraper.ID,scraper.BlueprintName,tick=input.TurnManager.TickCount, didSupply=true};
