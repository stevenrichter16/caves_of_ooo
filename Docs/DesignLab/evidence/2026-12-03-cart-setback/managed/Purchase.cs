using System;using System.IO;using System.IO.Compression;using System.Linq;using System.Collections.Generic;using CavesOfOoo.Core;using CavesOfOoo.Data;
class Purchase {
 static EntityFactory factory;static string root="/tmp/coo-dl018/";static int U(Entity e)=>e.GetPart<StackerPart>()?.StackCount??1;
 static string Goods(IEnumerable<Entity> es)=>string.Join(",",es.Select(e=>e.BlueprintName+"#"+e.ID+"x"+U(e)));
 static bool Potential(string bp)=>new[]{"CuredLeatherOffcut","LeatherBindingComponent","LeatherArmor","Rawhide","CuredHide","RawHide","KnotflaxCord","VineLash","PlantFiber","IronSpikeComponent","SalvagedTimber"}.Contains(bp)||bp.Contains("Hide")||bp.Contains("Leather");
 static GameSessionState Load(string file){using var f=File.OpenRead(file);using var z=new GZipStream(f,CompressionMode.Decompress);using var buf=new MemoryStream();z.CopyTo(buf);buf.Position=0;var s=GameSessionState.Load(new SaveReader(buf,factory));TurnManager.World=s.World;NarrativeStatePart.Current=s.World?.GetPart<NarrativeStatePart>();s.ZoneManager.SetActiveZone(s.ZoneManager.CachedZones[s.ActiveZoneID]);SettlementRuntime.ActiveZone=s.ZoneManager.ActiveZone;return s;}
 static void Main(string[] args){
 AppDomain.CurrentDomain.AssemblyResolve+=(_,a)=>a.Name.StartsWith("CavesOfOoo,")?typeof(Entity).Assembly:null;
 factory=new EntityFactory();factory.LoadBlueprints(File.ReadAllText(root+"Assets/Resources/Content/Blueprints/Objects.json"));LootTableRegistry.Initialize(File.ReadAllText(root+"Assets/Resources/Content/Data/Loot/LootTables.json"));
 SeedPart.Factory=CropSystem.Factory=HarvestablePart.Factory=LoadoutPart.Factory=ContainerPlacementService.Factory=LootDropSystem.Factory=TraderPart.Factory=factory;
 ForgePart.Factory=factory; MaterialProcessRegistry.InitializeFromJson(File.ReadAllText(root+"Assets/Resources/Content/Data/MaterialProcesses.json"));
 var s=Load(args[0]);p=s.Player;m=s.ZoneManager;z=m.ActiveZone;var inv=p.GetPart<InventoryPart>();Console.WriteLine($"start {s.GameID} t{s.TurnManager.TickCount} {z.ZoneID} {loc(p)} hp={p.GetStatValue("Hitpoints")} zoneActors={z.GetReadOnlyEntities().Count} cash={TradeSystem.GetDrams(p)}");
 var c=z.GetReadOnlyEntities().First(e=>e.BlueprintName=="CreatureCorpse" && z.GetEntityPosition(e)==(57,4));Console.WriteLine("local corpse actions "+string.Join(";",InventorySystem.GetActions(p,c).Select(r=>r.Name+" "+r.Display)));
 var cart=z.GetReadOnlyEntities().First(e=>e.BlueprintName=="OverturnedCart");Console.WriteLine("cart structural HP="+cart.GetPart<DestructiblePart>().HP+" actions="+string.Join(";",InventorySystem.GetActions(p,cart).Select(r=>r.Name+" "+r.Display)));
 Walk(61,0,0);Cross(TransitionDirection.North);var seller=z.GetReadOnlyEntities().Single(e=>e.ID=="9842");var sc=z.GetEntityCell(seller);Walk(sc.X,sc.Y,1);
 var stock=seller.GetPart<InventoryPart>().Objects;var sourceStock=stock.Single(e=>e.BlueprintName=="CuredLeatherOffcut");
 var deal=new BarterDeal(p,seller);var bought=deal.SetTake(sourceStock,1);var initialCash=TradeSystem.GetDrams(p);var initialMerchant=TradeSystem.GetDrams(seller);Console.WriteLine($"from {loc(p)} to {loc(seller)}, quote offerStockID={sourceStock.ID} stock={U(sourceStock)} qty=1 accepted={bought} price={deal.TakeValue} refused={deal.Refusal()}");bool traded=Barter.TryDeal(deal,out var reason);
 Console.WriteLine($"trade actual {traded}, {reason} player={initialCash}->{TradeSystem.GetDrams(p)} smith={initialMerchant}->{TradeSystem.GetDrams(seller)} stock={sourceStock.ID}x{U(sourceStock)}. pack: {Goods(inv.Objects)}");
 var off=inv.Objects.Single(e=>e.BlueprintName=="CuredLeatherOffcut");var rows=InventorySystem.GetActions(p,off);Console.WriteLine("offcut rows "+string.Join(";",rows.Select(r=>r.Name+" "+r.Command+" "+r.Display+" "+r.DisabledCode)));
 var cut=rows.First(r=>r.Display.IndexOf("binding",StringComparison.OrdinalIgnoreCase)>=0);var made=InventorySystem.PerformAction(p,off,cut.Command,z);Console.WriteLine($"cut {made}, end={Goods(inv.Objects)}. Route locomotion {moves} ordinary legal floor steps + one direct physical north border, current HP {p.GetStatValue("Hitpoints")}. Scheduler NPC turns and input clock excluded.");
 }
 static Entity p;static Zone z;static OverworldZoneManager m;static int moves; static string loc(Entity e)=>z.GetEntityPosition(e).ToString();
 static void Cross(TransitionDirection dir){var a=z.GetEntityCell(p);var r=ZoneTransitionSystem.TransitionPlayer(p,z,dir,a.X,a.Y,m,null);if(!r.Success)throw new Exception(r.ErrorReason);z=r.NewZone;m.SetActiveZone(z);SettlementRuntime.ActiveZone=z;Console.WriteLine("border "+dir+" -> "+z.ZoneID+" "+loc(p));}
 static void Walk(int x,int y,int reach){var from=z.GetEntityCell(p);var visits=new Queue<Cell>();var parent=new Dictionary<Cell,Cell>();visits.Enqueue(from);parent[from]=null;Cell goal=null;
 while(visits.Count>0){var a=visits.Dequeue();if(Math.Max(Math.Abs(x-a.X),Math.Abs(y-a.Y))<=reach){goal=a;break;}
 for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){var b=z.GetCell(a.X+dx,a.Y+dy);if(b==null||parent.ContainsKey(b)||b.IsWall()||b.BlocksMovement(p)||b.Objects.Any(e=>e.HasTag("Creature")&&e!=p))continue;parent[b]=a;visits.Enqueue(b);}}
 if(goal==null)throw new Exception("no route to "+x+","+y);var path=new Stack<Cell>();for(var b=goal;b!=from;b=parent[b])path.Push(b);int n=path.Count;foreach(var b in path){var a=z.GetEntityCell(p);var r=MovementSystem.TryMoveDetailed(p,z,b.X-a.X,b.Y-a.Y);if(!r.Moved)throw new Exception("blocked "+a.X+","+a.Y+" -> "+b.X+","+b.Y);moves++;}Console.WriteLine("walk "+z.ZoneID+" "+from.X+","+from.Y+" -> "+loc(p)+" steps="+n);}
}
