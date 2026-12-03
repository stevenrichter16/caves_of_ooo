using System;using System.IO;using System.IO.Compression;using System.Linq;using System.Collections.Generic;using CavesOfOoo.Core;using CavesOfOoo.Data;
class CartAudit {
 static EntityFactory factory;static string root="/tmp/coo-dl018/";static int U(Entity e)=>e.GetPart<StackerPart>()?.StackCount??1;
 static string Goods(IEnumerable<Entity> es)=>string.Join(",",es.Select(e=>e.BlueprintName+"#"+e.ID+"x"+U(e)));
 static bool Potential(string bp)=>new[]{"CuredLeatherOffcut","LeatherBindingComponent","LeatherArmor","Rawhide","CuredHide","RawHide","KnotflaxCord","VineLash","PlantFiber","IronSpikeComponent","SalvagedTimber"}.Contains(bp)||bp.Contains("Hide")||bp.Contains("Leather");
 static GameSessionState Load(string file){using var f=File.OpenRead(file);using var z=new GZipStream(f,CompressionMode.Decompress);using var buf=new MemoryStream();z.CopyTo(buf);buf.Position=0;var s=GameSessionState.Load(new SaveReader(buf,factory));TurnManager.World=s.World;NarrativeStatePart.Current=s.World?.GetPart<NarrativeStatePart>();s.ZoneManager.SetActiveZone(s.ZoneManager.CachedZones[s.ActiveZoneID]);SettlementRuntime.ActiveZone=s.ZoneManager.ActiveZone;return s;}
 static void Main(string[] args){
 AppDomain.CurrentDomain.AssemblyResolve+=(_,a)=>a.Name.StartsWith("CavesOfOoo,")?typeof(Entity).Assembly:null;
 factory=new EntityFactory();factory.LoadBlueprints(File.ReadAllText(root+"Assets/Resources/Content/Blueprints/Objects.json"));LootTableRegistry.Initialize(File.ReadAllText(root+"Assets/Resources/Content/Data/Loot/LootTables.json"));
 SeedPart.Factory=CropSystem.Factory=HarvestablePart.Factory=LoadoutPart.Factory=ContainerPlacementService.Factory=LootDropSystem.Factory=TraderPart.Factory=factory;
 var s=Load(args[0]);var p=s.Player;var m=s.ZoneManager;var z=m.ActiveZone;var pos=z.GetEntityPosition(p);var inv=p.GetPart<InventoryPart>();Console.WriteLine($"START {s.GameID} seed={s.WorldSeed} tick={s.TurnManager.TickCount} zone={z.ZoneID} at={pos} hp={p.GetStatValue("Hitpoints")}/{p.GetStat("Hitpoints").Max} cash={TradeSystem.GetDrams(p)} pack={Goods(inv.Objects)} equipped={Goods(inv.GetAllEquipped())} cache={string.Join(",",m.CachedZones.Keys)}"); 
 foreach(var a in z.GetReadOnlyEntities().Where(a=>{var at=z.GetEntityPosition(a);return Math.Max(Math.Abs(at.x-pos.x),Math.Abs(at.y-pos.y))<=6 && !a.HasTag("Terrain");})){
  var c=a.GetPart<ContainerPart>();Console.WriteLine($"NEAR {a.BlueprintName}#{a.ID} {z.GetEntityPosition(a)} components={string.Join(",",a.Parts.Select(o=>o.Name))} contents={(c==null?"-":Goods(c.Contents))} Cut={a.GetPart<CartHarnessPart>()?.Cut} charred={a.GetPart<CartHarnessPart>()?.Charred}");}
 foreach(var pair in m.CachedZones){var zone=pair.Value;Console.WriteLine("ZONE "+zone.ZoneID);foreach(var owner in zone.GetReadOnlyEntities()){
 var at=zone.GetEntityPosition(owner);var parts=owner.GetPart<InventoryPart>();var container=owner.GetPart<ContainerPart>();var harvest=owner.GetPart<HarvestablePart>();
 if(harvest!=null && Potential(harvest.YieldBlueprint??"")) Console.WriteLine($"HARVEST {zone.ZoneID} {at} {owner.BlueprintName}#{owner.ID} yields={harvest.YieldBlueprint}");
 if(Potential(owner.BlueprintName) && !owner.HasTag("Creature")) Console.WriteLine($"GROUND {zone.ZoneID} {at} {owner.BlueprintName}#{owner.ID} qty={U(owner)}");
 if(container!=null)foreach(var i in container.Contents.Where(o=>Potential(o.BlueprintName)))Console.WriteLine($"CONTAINER {zone.ZoneID} {at} {owner.BlueprintName}#{owner.ID} {i.BlueprintName}#{i.ID}x{U(i)} locked={container.IsLocked}");
 if(owner.HasPart<TraderPart>()){
 var stock=TradeSystem.GetTraderStock(owner);Console.WriteLine($"TRADER {zone.ZoneID} {at} {owner.BlueprintName}#{owner.ID} avail={Goods(stock.Where(i=>Potential(i.BlueprintName)))}");
 foreach(var i in stock.Where(o=>Potential(o.BlueprintName))){var deal=new BarterDeal(p,owner);var marked=deal.SetTake(i,1);Console.WriteLine($"OFFER {zone.ZoneID} {at} {owner.BlueprintName}#{owner.ID} {i.BlueprintName}#{i.ID} quantity={U(i)} takes={marked} price={deal.TakeValue} refusal={deal.Refusal()}");}
 } }}
 }
}
