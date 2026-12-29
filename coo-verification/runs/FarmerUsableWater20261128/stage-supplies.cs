const string owner = "Codex.FarmerUsableWater20261128.";
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input?.CurrentZone;
var traveler = input?.PlayerEntity;
if (!EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride != SessionState.GetString(owner+"root","")
    || zone?.ZoneID != "Overworld.10.10.0" || input.TurnManager.TickCount != 980 || traveler?.ID != "2699")
    throw new InvalidOperationException("Staging requires the unchanged isolated Sill arrival");
var farmer = zone.GetReadOnlyEntities().Single(e => e.ID == "10062" && e.HasPart<CavesOfOoo.Core.AIWellVisitorPart>());
var well = zone.GetReadOnlyEntities().Single(e => e.ID == "9981").GetPart<CavesOfOoo.Core.WellPart>();
if (well.Stock != -1 || zone.GetEntityCell(farmer).X != 56 || zone.GetEntityCell(farmer).Y != 13 || zone.GetEntityCell(traveler).X != 42 || zone.GetEntityCell(traveler).Y != 17
    || zone.GetReadOnlyEntities().Count(e => e.HasPart<CavesOfOoo.Core.WellPart>()) != 1)
    throw new InvalidOperationException("Sill did not match the pinned starting state");
var cistern = input.EntityFactory.CreateEntity("Cistern");
var cisternStock = cistern.GetPart<CavesOfOoo.Core.WellPart>();
if (!zone.CanPlaceFootprint(cistern, 43, 17) || !zone.AddEntity(cistern, 43, 17))
    throw new InvalidOperationException("The named test site east of the traveler is no longer open");
cisternStock.Stock = 1;
well.Stock = 0;
var brain = farmer.GetPart<CavesOfOoo.Core.BrainPart>();
brain.ClearGoals();
farmer.GetPart<CavesOfOoo.Core.AIWellVisitorPart>().Chance = 100;
return new { tick=input.TurnManager.TickCount, farmer=farmer.ID, empty=well.ParentEntity.ID, full=cistern.ID, previousStock=-1,
    emptyAt=new[]{40,12}, fullAt=new[]{43,17}, cisternStock=cisternStock.Stock, resetIdleGoal=true, chance=100 };
