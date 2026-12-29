using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;
namespace CavesOfOoo.Tests {
 public class RouteFieldScout {
 [Test] public void ScoutFirmPeatApproach() {
  var dir=Environment.GetEnvironmentVariable("COO_SCOUT");
  string saved=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal),"coo-verification/runs/RessaSoftRoute20261201/both-routes-ready");
  var factory=new EntityFactory(); factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
  LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(x=>x.text));
  var state=SaveGameService.LoadState(Directory.GetFiles(saved,"Quick.sav.gz",SearchOption.AllDirectories).Single(),factory);
  var zone=state.ZoneManager.ActiveZone;
  var plan=zone.GetReadOnlyEntities().Single(x=>x.ID=="17853").GetPart<FieldPickupPlanPart>();
  Assert.NotNull(plan);Assert.AreEqual("17854",plan.Storage.ID);
  var worker=zone.GetReadOnlyEntities().Single(x=>x.ID=="17837");var origin=zone.GetEntityCell(worker);
  var dest=zone.GetCell(plan.LoadingX,plan.LoadingY);
  Assert.NotNull(origin);Assert.NotNull(dest); var log=new List<string>();
  string pos(Cell c)=>c.X+","+c.Y;
  var clear=typeof(LocalPorterPart).GetMethod("ClearStep",BindingFlags.NonPublic|BindingFlags.Static);
  var weight=typeof(WalkingFootingPart).GetMethod("EntrySurcharge",BindingFlags.NonPublic|BindingFlags.Static);
  int Cost(Cell c)=>(int)weight.Invoke(null,new object[]{c,false});
  log.Add(zone.ZoneID+" tick="+state.TurnManager.TickCount+" worker "+worker.GetDisplayName()+" "+pos(origin)+" landing="+pos(dest));
  foreach(bool firmOnly in new[]{false,true}){
   var q=new Queue<Cell>();var prev=new Dictionary<Cell,Cell>();q.Enqueue(origin);prev[origin]=null;
   while(q.Count>0&&!prev.ContainsKey(dest)){
    var c=q.Dequeue(); foreach(var d in new[]{(0,-1),(1,0),(0,1),(-1,0)}){
     var n=zone.GetCell(c.X+d.Item1,c.Y+d.Item2);
     if(n==null||prev.ContainsKey(n)||!(bool)clear.Invoke(null,new object[]{worker,zone,n})||(firmOnly&&Cost(n)>0))continue;
     q.Enqueue(n);prev[n]=c;
    }
   }
   if(!prev.ContainsKey(dest)){log.Add("firmOnly="+firmOnly+" unreachable");continue;}
   var path=new List<Cell>();for(var s=dest;s!=origin;s=prev[s]) path.Add(s);path.Reverse();
   log.Add("firmOnly="+firmOnly+" steps="+path.Count+" soft entries="+path.Count(c=>Cost(c)>0)+" energy surcharge="+path.Sum(Cost)+" path="+string.Join(" ",path.Select(pos)));
  }
  File.WriteAllLines(Path.Combine(dir,"peat.txt"),log);
 }
 [TestCase("post-bridge-survey")]
 [TestCase("earned-perch-supper")]
 [TestCase("merchant-carrying-cutlass")]
 [TestCase("booked")]
 [TestCase("cutlass-at-stove")]
 public void InspectSavedApproaches(string snapshot) {
  string dir=Environment.GetEnvironmentVariable("COO_SCOUT");
  string source=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal),"coo-verification/runs/WorkshopShift20261213",snapshot);
  if(snapshot=="booked") source=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal),"coo-verification/runs/SecondBowlBridgeHandoff20261130/booked");
  var factory=new EntityFactory();factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
  LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(x=>x.text));
  var state=SaveGameService.LoadState(Directory.GetFiles(source,"Quick.sav.gz",SearchOption.AllDirectories).Single(),factory);
  var zone=state.ZoneManager.ActiveZone;var records=new List<string>();
  var owners=zone.GetReadOnlyEntities();var seller=state.Player;
  records.Add(snapshot+" "+zone.ZoneID+" turn "+state.TurnManager.TickCount);
  var counter=owners.Single(o=>o.GetPart<MerchantKitchenPart>()!=null && o.GetPart<MerchantPickupPart>()!=null);
  var order=counter.GetPart<MerchantPickupPart>();Assert.NotNull(order.LoadingPost);Assert.NotNull(order.Worker);
  string point(Cell cell)=>cell==null?"absent":cell.X+","+cell.Y;
  records.Add("buyer="+counter.GetDisplayName()+" "+point(zone.GetEntityCell(counter))+" worker="+order.Worker.GetDisplayName()+" "+point(zone.GetEntityCell(order.Worker))+" source="+point(zone.GetEntityCell(order.LoadingPost))+" order="+order.Phase);
  var cells=(from x in Enumerable.Range(0,Zone.Width) from y in Enumerable.Range(0,Zone.Height) select zone.GetCell(x,y)).ToList();
  var slippery=cells.Where(c=>LiquidSlipSystem.FindSlipperyLiquid(zone,c)!=null).ToList();
  var pools=cells.Where(c=>c.Occupants.Any(e=>e.HasPart<LiquidPoolPart>())).ToList();
  var bridge=typeof(MorrowfastSceneRuntime).GetMethod("BridgeDeckAt",BindingFlags.Static|BindingFlags.NonPublic);
  var decks=cells.Where(c=>bridge.Invoke(null,new object[]{c})!=null).ToList();
  Assert.True(MorrowfastSceneRuntime.IsActive(zone)); Assert.Greater(decks.Count,0);
  records.Add("liquid pools="+pools.Count+" deck cells="+decks.Count+" exposed slippery coating cells="+slippery.Count+" "+string.Join(" ",slippery.Select(point)));
  records.Add("saved cargo="+(order.Cargo?.GetDisplayName()??"none")+" cargo ID="+order.Cargo?.ID+" price="+order.Price+" fare="+order.Fare+" pack fish="+string.Join(" ",seller.GetPart<InventoryPart>().Objects.Where(x=>x.BlueprintName.Contains("Perch")).Select(x=>x.BlueprintName)));
  object[] args={order.LoadingPost,zone,false,null,null,null,null};
  var standard=typeof(MerchantPickupPart).GetMethod("PlanStandard",BindingFlags.Instance|BindingFlags.NonPublic);
  bool ok=(bool)standard.Invoke(order,args);
  records.Add("standard walks available="+ok+" wait="+args[6]);
  if(ok) for(int i=4;i<=5;i++){
   var path=(List<Cell>)args[i];
   records.Add((i==4?"approach":"loaded")+" steps="+path.Count+" deck steps="+path.Count(decks.Contains)+" path="+string.Join(" ",path.Select(point)));
  }
  File.WriteAllLines(Path.Combine(dir,snapshot+".txt"),records);
 }
 }}
