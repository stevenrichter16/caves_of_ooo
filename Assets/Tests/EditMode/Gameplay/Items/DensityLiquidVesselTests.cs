using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;
namespace CavesOfOoo.Tests
{
 public sealed class DensityLiquidVesselTests
 {
  static readonly (string Blueprint, int Capacity)[] MeasuredVessels =
  {
   ("LiquidFlask", 12), ("TonicFlask", 4), ("ClayFlask", 12), ("GreybladderCup", 6), ("WritingInkVial", 25)
  };

  EntityFactory factory,oldFactory;Entity actor;Zone zone;Dictionary<string,LiquidDefinition> saved;bool initialized;
  static FieldInfo Registry=>typeof(LiquidRegistry).GetField("_byId",BindingFlags.Static|BindingFlags.NonPublic);
  static FieldInfo Init=>typeof(LiquidRegistry).GetField("_initialized",BindingFlags.Static|BindingFlags.NonPublic);
  [SetUp] public void Setup(){factory=new EntityFactory();factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath,"Resources/Content/Blueprints/Objects.json")));
   factory.LoadBlueprints("{\"Objects\":[{\"Name\":\"PouredLiquidPool\",\"Parts\":[{\"Name\":\"Render\",\"Params\":[{\"Key\":\"DisplayName\",\"Value\":\"poured liquid\"}]},{\"Name\":\"Physics\",\"Params\":[]},{\"Name\":\"LiquidPool\",\"Params\":[]}],\"Tags\":[{\"Key\":\"Terrain\",\"Value\":\"\"}]}]}");
   oldFactory=MaterialReactionResolver.Factory;MaterialReactionResolver.Factory=factory;
   saved=new Dictionary<string,LiquidDefinition>((Dictionary<string,LiquidDefinition>)Registry.GetValue(null));initialized=(bool)Init.GetValue(null);
   LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(Application.dataPath,"Resources/Content/Data/LiquidDefinitions"),"*.json").Select(File.ReadAllText));
   actor=factory.CreateEntity("Player");zone=new Zone("liquid-vessel-tests");Assert.True(zone.AddEntity(actor,10,10));}
  [TearDown]public void Cleanup(){MaterialReactionResolver.Factory=oldFactory;var d=(Dictionary<string,LiquidDefinition>)Registry.GetValue(null);d.Clear();foreach(var p in saved)d[p.Key]=p.Value;Init.SetValue(null,initialized);}
  Entity Flask(string id="",int volume=0,int capacity=12){var e=factory.CreateEntity("PhysicalObject");e.SetTag("Item");e.GetPart<PhysicsPart>().Takeable=true;
   var type=typeof(Part).Assembly.GetType("CavesOfOoo.Core.LiquidVesselPart");Assert.NotNull(type,"general liquid carry/pour Part is missing");var p=(Part)Activator.CreateInstance(type);Set(p,"LiquidId",id);Set(p,"Volume",volume);Set(p,"Capacity",capacity);e.AddPart(p);Assert.True(actor.GetPart<InventoryPart>().AddObject(e));return e;}
  Entity Pool(string id,int volume,int x=11,int y=10){var e=new Entity{ID=Guid.NewGuid().ToString("N"),BlueprintName="fixture-pool"};e.AddPart(new PhysicsPart());e.AddPart(new RenderPart());e.AddPart(new LiquidPoolPart{LiquidId=id,Volume=volume});Assert.True(zone.AddEntity(e,x,y));var cell=zone.GetCell(x,y);cell.Explored=true;cell.IsVisible=true;return e;}
  static void Set(Part p,string n,object v)=>p.GetType().GetField(n).SetValue(p,v);
  static T Get<T>(Entity e,string n)=>(T)e.GetPart("LiquidVessel").GetType().GetField(n).GetValue(e.GetPart("LiquidVessel"));
  string Fill(Entity flask,Entity pool)=>InventorySystem.GetActions(actor,flask).Single(a=>a.Name=="FillLiquid"&&a.Command.Split('|')[1]==Uri.EscapeDataString(pool.ID)).Command;
  string Pour(Entity flask,int x,int y)=>InventorySystem.GetActions(actor,flask).Single(a=>a.Name=="PourLiquid"&&a.Command.EndsWith("|"+x+"|"+y)).Command;
  bool Act(Entity e,string command)=>InventorySystem.PerformAction(actor,e,command,zone);

  List<string> PoolMenuStatus(Entity pool, bool visible = true)
  {
   var cell = zone.GetEntityCell(pool);
   cell.Explored = true;
   cell.IsVisible = visible;
   var lines = new List<string>();
   StateReader.CollectMenuStatus(pool, zone, cell, actor, lines);
   return lines;
  }

  [TestCase("bog-mire", 12, "Your flasks are full.")]
  [TestCase("water", 12, "Your flasks are full.")]
  [TestCase("water", 5, "Your flasks hold another liquid.")]
  public void PoolMenuExplainsFlaskBlockerWithoutChangingContents(string liquid, int amount, string reason)
  {
   var pool = Pool("bog-mire", 20);
   var flask = Flask(liquid, amount);

   Assert.That(InventorySystem.GetActions(actor, flask).Any(a => a.Name == "FillLiquid"), Is.False);
   Assert.That(PoolMenuStatus(pool), Is.EqualTo(new[] { reason + " Use an empty flask to collect bog mire." }));
   Assert.That(Get<int>(flask, "Volume"), Is.EqualTo(amount));
   Assert.That(pool.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(20));
  }

  [TestCase(false)]
  [TestCase(true)]
  public void PoolMenuUsesOneBlockerAndRemovesItWhenAnyFlaskCanFill(bool empty)
  {
   var pool = Pool("bog-mire", 20);
   Flask("bog-mire", 12);
   Flask("oil", 2);
   Assert.That(PoolMenuStatus(pool), Is.EqualTo(new[]
   {
    "Your flasks are full or hold another liquid. Use an empty flask to collect bog mire."
   }));

   var available = empty ? Flask() : Flask("bog-mire", 3);
   Assert.That(PoolMenuStatus(pool), Is.Empty);
   Assert.That(Fill(available, pool), Is.Not.Empty);
  }

  [Test]
  public void HiddenOrUnreachablePoolsDoNotExplainFillBlockers()
  {
   var nearby = Pool("bog-mire", 20);
   Flask("water", 12);
   Assert.That(PoolMenuStatus(nearby, visible: false), Is.Empty);
   Assert.That(PoolMenuStatus(Pool("bog-mire", 20, 14, 10)), Is.Empty);
  }

  [TestCase("empty", "This pool is empty.")]
  [TestCase("empty frozen", "This pool is empty.")]
  [TestCase("empty mixed", "This pool is empty.")]
  [TestCase("frozen", "The liquid is frozen. Thaw it before filling.")]
  [TestCase("mixed", "This pool is mixed. Fill from an unmixed source.")]
  public void VisiblePoolMenuExplainsWhyTheSourceCannotBeDrawn(string condition, string reason)
  {
   var pool = Pool("water", condition.StartsWith("empty", StringComparison.Ordinal) ? 0 : 7);
   var flask = Flask();
   if (condition.EndsWith("frozen", StringComparison.Ordinal)) zone.TileState.WriteCoating(11, 10, "ice", 5);
   if (condition.EndsWith("mixed", StringComparison.Ordinal)) Pool("acid", 5);

   Assert.That(InventorySystem.GetActions(actor, flask).Any(a => a.Name == "FillLiquid"), Is.False);
   Assert.That(PoolMenuStatus(pool), Is.EqualTo(new[] { reason }));
   Assert.That(Get<int>(flask, "Volume"), Is.Zero);
  }

  [TestCase("water", "Bring a container that can hold water.", false)]
  [TestCase("bog-mire", "Bring a flask or cup to collect bog mire.", false)]
  [TestCase("bog-mire", "Choose Separate one on a flask or cup in your pack before filling.", true)]
  public void VisiblePoolMenuExplainsWhenNoSingleUsableVesselIsCarried(string liquid, string reason, bool stacked)
  {
   var pool = Pool(liquid, 7);
   if (stacked)
   {
    var flask = Flask();
    flask.AddPart(new StackerPart { StackCount = 2 });
    Assert.That(InventorySystem.GetActions(actor, flask).Any(row => row.Name == "FillLiquid"), Is.False);
   }
   Assert.That(PoolMenuStatus(pool), Is.EqualTo(new[] { reason }));
  }

  [Test]
  public void FreshWaterChargeCarrierWithRoomSuppressesTheFlaskBlocker()
  {
   var pool = Pool("water", 7);
   Flask("oil", 5);
   var skin = factory.CreateEntity("Waterskin");
   Assert.True(actor.GetPart<InventoryPart>().AddObject(skin));

   Assert.That(PoolMenuStatus(pool), Is.Empty);
   var row = WorldInteractionSystem.GatherCellActions(pool, zone.GetEntityCell(pool), actor)
    .Single(action => action.Command.StartsWith(WaterVesselService.FillSourcePrefix, StringComparison.Ordinal));
   Assert.That(row.Via, Is.SameAs(skin));
   Assert.That(Act(row.Via, row.Command), Is.True);
   Assert.That(skin.GetPart<WaterskinPart>().Charges, Is.EqualTo(3));
   Assert.That(pool.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(4));
  }

  [TestCase("brine", "brine")]
  [TestCase("bog-mire", "bog mire")]
  public void WaterChargeCarrierDoesNotOfferFillFromAnotherWaterFamilyLiquid(string liquid, string displayName)
  {
   var pool = Pool(liquid, 7);
   var skin = factory.CreateEntity("Waterskin");
   Assert.True(actor.GetPart<InventoryPart>().AddObject(skin));

   Assert.That(PoolMenuStatus(pool), Is.EqualTo(new[] { $"Bring a flask or cup to collect {displayName}." }));
   var rows = WorldInteractionSystem.GatherCellActions(pool, zone.GetEntityCell(pool), actor);
   Assert.That(rows.Any(row => row.Group == ToolGroups.Fill), Is.False);
   Assert.That(Act(skin, WaterVesselService.FillSourcePrefix + Uri.EscapeDataString(pool.ID)), Is.False);
   Assert.That(skin.GetPart<WaterskinPart>().Charges, Is.Zero);
   Assert.That(pool.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(7));
  }

  [TestCase(false)]
  [TestCase(true)]
  public void PackFillDoesNotListAnUnseenPool(bool explored)
  {
   var flask = Flask();
   var pool = Pool("water", 7);
   var cell = zone.GetEntityCell(pool);
   cell.Explored = explored;
   cell.IsVisible = false;

   Assert.That(InventorySystem.GetActions(actor, flask).Any(a => a.Name == "FillLiquid"), Is.False);
  }

  [TestCase(false)]
  [TestCase(true)]
  public void PackFillRevalidatesVisibilityOfTheSelectedPool(bool movePool)
  {
   var flask = Flask();
   var pool = Pool("water", 7);
   string command = Fill(flask, pool);
   if (movePool) Assert.True(zone.MoveEntity(pool, 10, 11));
   var cell = zone.GetEntityCell(pool);
   cell.Explored = true;
   cell.IsVisible = false;

   Assert.That(Act(flask, command), Is.False);
   Assert.That(Get<int>(flask, "Volume"), Is.Zero);
   Assert.That(Get<string>(flask, "LiquidId"), Is.Empty);
   Assert.That(pool.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(7));

   cell.IsVisible = true;
   Assert.That(Act(flask, Fill(flask, pool)), Is.True);
   Assert.That(Get<int>(flask, "Volume"), Is.EqualTo(7));
   Assert.That(Get<string>(flask, "LiquidId"), Is.EqualTo("water"));
   Assert.That(pool.GetPart<LiquidPoolPart>().Volume, Is.Zero);
  }

  [Test]
  public void PackFillRollsBackIfTheSelectedPoolIsHiddenBeforeCommit()
  {
   var flask = Flask();
   var pool = Pool("water", 7);
   var transaction = new InventoryTransaction();
   try
   {
    Assert.That(LiquidVesselService.TryAct(actor, flask, zone, Fill(flask, pool), transaction), Is.True);
    Assert.That(pool.GetPart<LiquidPoolPart>().Volume, Is.Zero);
    zone.GetEntityCell(pool).IsVisible = false;

    Assert.Throws<InvalidOperationException>(() => transaction.Commit());
   }
   finally
   {
    transaction.Rollback();
   }
   Assert.That(Get<int>(flask, "Volume"), Is.Zero);
   Assert.That(Get<string>(flask, "LiquidId"), Is.Empty);
   Assert.That(pool.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(7));
  }

  [Test]
  public void FillFromAWidePoolRequiresAVisibleReachableEdge()
  {
   var flask = Flask();
   var pool = Pool("oil", 7, 12, 10);
   Assert.True(zone.RemoveEntity(pool));
   pool.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0" });
   Assert.True(zone.AddEntity(pool, 12, 10));
   var edge = zone.GetCell(11, 10);
   edge.Explored = true;
   Assert.False(InventorySystem.GetActions(actor, flask).Any(a => a.Name == "FillLiquid"));

   edge.IsVisible = true;
   zone.GetCell(12, 10).IsVisible = false;
   var packRow = InventorySystem.GetActions(actor, flask).Single(a => a.Name == "FillLiquid");
   StringAssert.Contains("(11,10)", packRow.Display);
   var worldRow = WorldInteractionSystem.GatherCellActions(pool, edge, actor).Single(a => a.Name == "FillLiquid");
   Assert.AreEqual(packRow.Command, worldRow.Command);
   Assert.True(Act(flask, worldRow.Command));
   Assert.That(Get<int>(flask, "Volume"), Is.EqualTo(7));
   Assert.That(pool.GetPart<LiquidPoolPart>().Volume, Is.Zero);
  }

  static IEnumerable<TestCaseData> MeasuredVesselCases() => MeasuredVessels
   .Select(vessel => new TestCaseData(vessel.Blueprint, vessel.Capacity));

  [Test]
  public void MeasuredVesselMatrixMatchesEveryResolvedBlueprint()
  {
   var authoredVessels = factory.Blueprints.Values.Where(blueprint => blueprint.Parts.ContainsKey("LiquidVessel"))
    .Select(blueprint => blueprint.Name);
   CollectionAssert.AreEquivalent(MeasuredVessels.Select(vessel => vessel.Blueprint), authoredVessels);
  }

  [TestCaseSource(nameof(MeasuredVesselCases))]
  public void AuthoredMeasuredVesselFillsAndPoursEachRegisteredLiquid(string blueprint, int capacity)
  {
   var vessel = factory.CreateEntity(blueprint);
   var contents = vessel.GetPart<LiquidVesselPart>();
   Assert.That(contents.Capacity, Is.EqualTo(capacity));
   bool soldFull = blueprint == "WritingInkVial";
   Assert.AreEqual(soldFull ? capacity : 0, contents.Volume);
   Assert.AreEqual(soldFull ? "iron-gall-ink" : "", contents.LiquidId);
   Assert.True(actor.GetPart<InventoryPart>().AddObject(vessel));
   var definitions = (Dictionary<string, LiquidDefinition>)Registry.GetValue(null);
   Assert.That(definitions.Keys, Is.Not.Empty);

   foreach (var liquid in definitions.Values.OrderBy(definition => definition.Id, StringComparer.Ordinal))
   {
    string caseName = $"{blueprint}, {liquid.Id}";
    Assert.True(zone.RemoveEntity(actor), caseName);
    zone = new Zone("liquid-vessel-matrix");
    Assert.True(zone.AddEntity(actor, 10, 10), caseName);
    contents.LiquidId = liquid.Id;
    contents.Volume = 2;

    var source = Pool(liquid.Id, capacity);
    var sourceContents = source.GetPart<LiquidPoolPart>();
    var sourceCell = zone.GetEntityCell(source);
    var fill = WorldInteractionSystem.GatherCellActions(source, sourceCell, actor)
     .SingleOrDefault(row => row.Name == "FillLiquid");
    Assert.That(fill, Is.Not.Null, caseName);
    Assert.That(fill.Via, Is.SameAs(vessel), caseName);
    Assert.That(fill.Command, Is.EqualTo(Fill(vessel, source)), caseName);
    Assert.True(Act(fill.Via, fill.Command), caseName);
    Assert.That(contents.Volume, Is.EqualTo(capacity), caseName);
    Assert.That(contents.LiquidId, Is.EqualTo(liquid.Id), caseName);
    Assert.That(sourceContents.Volume, Is.EqualTo(2), caseName);

    var ground = factory.CreateEntity("Grass");
    Assert.True(zone.AddEntity(ground, 10, 11), caseName);
    var destination = zone.GetEntityCell(ground);
    destination.Explored = destination.IsVisible = true;
    var beforePour = WorldPourChoice(ground, destination, vessel, caseName);
    var one = beforePour.WorldMenuOptions.Single(option => option.Action.Name == "PourOneLiquid").Action;
    Assert.That(one.Via, Is.SameAs(vessel), caseName);
    Assert.That(InventorySystem.GetActions(actor, vessel).Any(row => row.Command == one.Command), Is.True, caseName);
    Assert.True(Act(one.Via, one.Command), caseName);
    Assert.That(contents.Volume, Is.EqualTo(capacity - 1), caseName);
    Assert.That(contents.ToolMenuState(), Is.EqualTo($"{capacity - 1}/{capacity} {liquid.DisplayName}"), caseName);
    var puddle = destination.Objects.Single(owner => owner.BlueprintName == LiquidVesselService.PoolBlueprint);
    var poured = puddle.GetPart<LiquidPoolPart>();
    Assert.That(poured.LiquidId, Is.EqualTo(liquid.Id), caseName);
    Assert.That(poured.Volume, Is.EqualTo(1), caseName);

    var afterPour = WorldPourChoice(puddle, destination, vessel, caseName);
    Assert.That(afterPour.WorldMenuAside, Does.Contain($"{capacity - 1}/{capacity}"), caseName);
    Assert.That(afterPour.WorldMenuAside, Does.Contain(liquid.DisplayName), caseName);
    var all = afterPour.WorldMenuOptions.Single(option => option.Action.Name == "PourLiquid").Action;
    Assert.That(all.Via, Is.SameAs(vessel), caseName);
    Assert.That(all.Command, Is.EqualTo(Pour(vessel, destination.X, destination.Y)), caseName);
    Assert.True(Act(all.Via, all.Command), caseName);
    Assert.That(contents.Volume, Is.Zero, caseName);
    Assert.That(contents.LiquidId, Is.Empty, caseName);
    Assert.That(contents.ToolMenuState(), Is.EqualTo("empty"), caseName);
    Assert.That(destination.Objects.Single(owner => owner.HasPart<LiquidPoolPart>()), Is.SameAs(puddle), caseName);
    Assert.That(poured.Volume, Is.EqualTo(capacity), caseName);
    Assert.That(sourceContents.Volume + poured.Volume + contents.Volume, Is.EqualTo(capacity + 2), caseName);
   }
  }

  InventoryAction WorldPourChoice(Entity target, Cell destination, Entity vessel, string caseName)
  {
   var group = WorldMenuLayout.Target(target, destination, actor)
    .SingleOrDefault(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Pour);
   Assert.That(group, Is.Not.Null, caseName);
   var row = WorldMenuLayout.Children(destination, actor, ToolGroups.Pour, target, pile: false)
    .SingleOrDefault(choice => choice.Via == vessel && choice.Group == ToolGroups.Pour);
   Assert.That(row, Is.Not.Null, caseName);
   Assert.That(row.WorldMenuOptions, Is.Not.Null, caseName);
   Assert.AreEqual(2, row.WorldMenuOptions.Count, caseName);
   return row;
  }

  [TestCase("water")][TestCase("oil")][TestCase("acid")]
  public void ActualSelectedPoolFillsVesselWithoutChangingIdentityOrCreatingVolume(string id)
  {
   var flask = Flask();
   var pool = Pool(id, 20);
   Assert.True(Act(flask, Fill(flask, pool)));
   Assert.AreEqual(id, Get<string>(flask, "LiquidId"));
   Assert.AreEqual(12, Get<int>(flask, "Volume"));
   Assert.AreEqual(8, pool.GetPart<LiquidPoolPart>().Volume);
   var drinks = InventorySystem.GetActions(actor, flask).Where(action => action.Name == "DrinkWater").ToArray();
   Assert.AreEqual(id == "water" ? 1 : 0, drinks.Length);
   if (id == "water") Assert.AreEqual("DrinkFlaskWater", drinks[0].Command);
  }
  [Test]public void FillPartialVolumeAndPourGroundConserveBothSides(){var f=Flask();var p=Pool("oil",5);Assert.True(Act(f,Fill(f,p)));Assert.True(Act(f,Pour(f,10,11)));var poured=zone.GetCell(10,11).Objects.Single(e=>e.BlueprintName=="PouredLiquidPool");Assert.AreEqual("oil",poured.GetPart<LiquidPoolPart>().LiquidId);Assert.AreEqual(5,poured.GetPart<LiquidPoolPart>().Volume);Assert.AreEqual(0,p.GetPart<LiquidPoolPart>().Volume);Assert.AreEqual(0,Get<int>(f,"Volume"));Assert.AreEqual("",Get<string>(f,"LiquidId"));Assert.True(zone.TileState.HasCoating(10,11,"oil"));}
  [Test]public void LikeLiquidPourMergesWithoutDuplicateGroundPool(){var f=Flask("water",5);var p=Pool("water",7,10,11);Assert.True(Act(f,Pour(f,10,11)));Assert.AreEqual(12,p.GetPart<LiquidPoolPart>().Volume);Assert.AreEqual(1,zone.GetCell(10,11).Objects.Count(e=>e.HasPart<LiquidPoolPart>()));}
  [Test]public void UnlikeLiquidCannotReplaceOrCleanseVessel(){var f=Flask("acid",5);var p=Pool("water",20);Assert.False(InventorySystem.GetActions(actor,f).Any(a=>a.Name=="FillLiquid"));Assert.False(Act(f,"FillLiquidVessel|"+p.ID+"|water"));Assert.AreEqual("acid",Get<string>(f,"LiquidId"));Assert.AreEqual(5,Get<int>(f,"Volume"));Assert.AreEqual(20,p.GetPart<LiquidPoolPart>().Volume);}
  [Test]public void StaleSourceSelectionRefusesInsteadOfUsingDifferentNearbyPool(){var f=Flask();var p=Pool("oil",7);string command=Fill(f,p);zone.RemoveEntity(p);Pool("water",30);Assert.False(Act(f,command));Assert.AreEqual(0,Get<int>(f,"Volume"));Assert.AreEqual("",Get<string>(f,"LiquidId"));}
  [Test]public void SourceIdentityChangeCannotSilentlySubstituteAnotherLiquid(){var f=Flask();var p=Pool("oil",7);string command=Fill(f,p);p.GetPart<LiquidPoolPart>().LiquidId="acid";Assert.False(Act(f,command));Assert.AreEqual(0,Get<int>(f,"Volume"));Assert.AreEqual(7,p.GetPart<LiquidPoolPart>().Volume);}
  [Test]public void PureWaterPourCannotBecomePickableWaterInsideAnAcidPool(){var f=Flask("water",5);string command=Pour(f,10,11);var acid=Pool("acid",7,10,11);Assert.False(Act(f,command));Assert.AreEqual(5,Get<int>(f,"Volume"));Assert.AreEqual(7,acid.GetPart<LiquidPoolPart>().Volume);Assert.AreEqual(1,zone.GetCell(10,11).Objects.Count);}
  [Test]public void PourAtFeetUsesExistingContactLiquidAndDoesNotDrink(){var f=Flask("water",5);actor.ApplyEffect(new ParchedEffect());Assert.True(Act(f,Pour(f,10,10)));Assert.AreEqual("water",actor.GetEffect<LiquidCoveredEffect>()?.LiquidId);Assert.NotNull(actor.GetEffect<WetEffect>());Assert.AreEqual(0,Get<int>(f,"Volume"));}
  [TestCase(false)][TestCase(true)]public void FreshWaterSkinCannotDrawAnOverlappingUnsafePool(bool tileOnly){var skin=factory.CreateEntity("Waterskin");Assert.True(actor.GetPart<InventoryPart>().AddObject(skin));var water=Pool("water",5);if(tileOnly)zone.TileState.WriteCoating(11,10,"acid",5);else Pool("acid",5);Assert.False(Act(skin,"FillWaterskin"));Assert.AreEqual(0,skin.GetPart<WaterskinPart>().Charges);Assert.AreEqual(5,water.GetPart<LiquidPoolPart>().Volume);}
  [Test]public void ExistingPureWaterSkinLoopRemainsValid(){var skin=factory.CreateEntity("Waterskin");Assert.True(actor.GetPart<InventoryPart>().AddObject(skin));var water=Pool("water",5);Assert.True(Act(skin,"FillWaterskin"));Assert.AreEqual(3,skin.GetPart<WaterskinPart>().Charges);Assert.True(Act(skin,"DrinkWaterskin"));Assert.AreEqual(2,skin.GetPart<WaterskinPart>().Charges);Assert.AreEqual(2,water.GetPart<LiquidPoolPart>().Volume);}
 }
}
