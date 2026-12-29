using System.Collections.Generic;
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Build-only remote keyboard for an isolated play-evidence build. Never under
/// Assets in the owner's tree; Tools/PlayHarness/build.sh copies it in and deletes it
/// again. Active only when COO_KEY_DRIVER names a directory. It queues keyboard
/// state events into the Input System, so every key goes through the game's own input
/// handler and menus; test scene setup is controlled and recorded separately. It also saves screenshots and a small
/// position readout, used only to steer and to record receipts.</summary>
public sealed class PlayHarnessKeyDriver : MonoBehaviour
{
    private string _dir; private Keyboard _keyboard; private Gamepad _pad; private Mouse _mouse; private InputHandler _input; private int _batch;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        string dir = Environment.GetEnvironmentVariable("COO_KEY_DRIVER");
        if (string.IsNullOrEmpty(dir)) return;
        var go = new GameObject("PlayHarnessKeyDriver"); DontDestroyOnLoad(go);
        go.AddComponent<PlayHarnessKeyDriver>()._dir = dir;
    }

    private void ObserveContact(Entity a, Entity b, Zone zone)
    {
        if (zone == null || a == null || b == null || (a != _input?.PlayerEntity && b != _input?.PlayerEntity)) return;
        var first = zone.GetEntityCell(a);
        var second = zone.GetEntityCell(b);
        File.AppendAllText(Path.Combine(_dir, "contacts.txt"), $"{a.ID} {a.GetDisplayName()} {first?.X},{first?.Y} -> {b.ID} {b.GetDisplayName()} {second?.X},{second?.Y} hp={b.GetStatValue("Hitpoints")}\n");
    }

    private IEnumerator Start()
    {
        Directory.CreateDirectory(_dir);
        var settings = Instantiate(InputSystem.settings);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = settings; Application.runInBackground = true;
        _keyboard = InputSystem.AddDevice<Keyboard>();
        File.WriteAllText(Path.Combine(_dir, "ready"), Application.persistentDataPath + " " + Screen.width + "x" + Screen.height + " batch=" + Application.isBatchMode);
        while (true)
        {
            string file = Path.Combine(_dir, "cmd.txt");
            if (!File.Exists(file)) { yield return new WaitForSecondsRealtime(.05f); continue; }
            string[] lines = null; try { lines = File.ReadAllLines(file); File.Delete(file); } catch { lines = null; }
            if (lines == null) { yield return null; continue; }
            foreach (var raw in lines)
            {
                // One bad line must never kill the driver: it strands the session.

                var p = raw.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 0) continue;
                if (p[0] == "watch") {
                    EntityVisualHooks.AttackCallback -= ObserveContact;
                    EntityVisualHooks.AttackCallback += ObserveContact;
                }
                else if(p[0]=="quietwork") {
                    var z = _input.CurrentZone;
                    if (_input.TurnManager.TickCount != 4300 || z.GetEntityCell(_input.PlayerEntity)!=z.GetCell(40,12))
                        throw new Exception("only for the paired Sill fixture");
                    foreach (var id in new[]{"urqu:-1:s0","urqu:-1:s1"}) {
                        var snake = z.GetAllEntities().Single(o=>o.ID==id && o.BlueprintName=="SariSnake");
                        var remote = z.Cells.Cast<Cell>().First(c=>c.X>68 && c.Y>2 && !c.BlocksMovement() && c.Occupants.All(e=>e.BlueprintName=="Grass"));
                        if(!z.MoveEntity(snake,remote.X,remote.Y))throw new Exception("unusable test clearing");
                        File.AppendAllText(Path.Combine(_dir,"controls.txt"),$"{id} relocated to {remote.X},{remote.Y} for construction check\n");
                    }
                }
                else if (p[0]=="awning" || p[0]=="eagle" || p[0]=="torn") {
                    var h=_input.PlayerEntity; var z=_input.CurrentZone; var pack=h.GetPart<InventoryPart>();
                    if(z.ZoneID!="Overworld.12.9.0" || _input.TurnManager.TickCount<4390 || _input.TurnManager.TickCount>5500)
                        throw new Exception("Only on the Sill demonstration save");
                    if(p[0]=="awning") {
                        var awn=_input.EntityFactory.CreateEntity("CampAwning");
                        if(pack.Objects.Any(e=>e.BlueprintName=="CampAwning") || !pack.AddObject(awn))
                            throw new Exception("Invalid extra awning");
                        File.AppendAllText(Path.Combine(_dir,"controls.txt"),"Supplied one CampAwning "+awn.ID+"\n");
                    } else if(p[0]=="eagle") {
                        var bird=_input.EntityFactory.CreateEntity("SkySari");
                        var tile=z.GetCell(int.Parse(p[1]),int.Parse(p[2]));
                        if(tile==null || tile.BlocksMovement() || !z.AddEntity(bird,tile.X,tile.Y))throw new Exception("No landing");
                        if(!_input.TurnManager.IsRegistered(bird))_input.TurnManager.AddEntity(bird);
                        ZoneRenderHooks.MarkFullDirty("TestSkySari");
                        File.AppendAllText(Path.Combine(_dir,"controls.txt"),"Added ordinary SkySari "+bird.ID+" "+tile.X+","+tile.Y+"\n");
                    } else {
                        var cloth=z.GetAllEntities().Single(v=>v.BlueprintName=="CampAwning");
                        if(!cloth.ApplyEffect(new BrokenEffect())) throw new Exception("Cannot break");
                        File.AppendAllText(Path.Combine(_dir,"controls.txt"),"Controlled broken cloth "+cloth.ID+"\n");
                    }
                }
                else if(p[0]=="house") {
                    var h=_input.PlayerEntity;var z=_input.CurrentZone;var inv=h.GetPart<InventoryPart>();
                    if(_input.TurnManager.TickCount!=4320 || z.GetEntityCell(h)!=z.GetCell(40,12) || inv.Objects.Any(o=>o.BlueprintName=="HingedTimberDoor")
                        || inv.Objects.Count(o=>o.BlueprintName=="TimberWallPanel")!=1 || !(p[1]=="rock"||p[1]=="wood"))throw new Exception("Only the matched Sill clearing.");
                    for(int x=43;x<=47;x++)for(int y=10;y<=15;y++){
                        var cell=z.GetCell(x,y);
                        if(cell.Occupants.Any(e=>e.BlueprintName!="Grass"))throw new Exception("Site not clear at "+x+","+y);
                    }
                    if(p[1]=="rock")
                        for(int x=43;x<=47;x++)
                            if(!z.AddEntity(_input.EntityFactory.CreateEntity("StoneWall"),x,15))throw new Exception("wall");
                    for(int j=0;j<14;j++)if(!inv.AddObject(_input.EntityFactory.CreateEntity("TimberWallPanel")))throw new Exception("panel");
                    if(!inv.AddObject(_input.EntityFactory.CreateEntity("HingedTimberDoor")))throw new Exception("door");
                    z.MarkDoorOcclusionChanged();ZoneRenderHooks.MarkFullDirty("HouseFixture");
                    File.AppendAllText(Path.Combine(_dir,"controls.txt"),"Matched Sill workshop. Supplied 14 more panels and one door to the existing pack. Back row: "+p[1]+"\n");
                }
                else if(p[0]=="cord") {
                    var h=_input.PlayerEntity;var z=_input.CurrentZone;var inv=h.GetPart<InventoryPart>();
                    if (_input.TurnManager.TickCount!=4320 || z.GetEntityCell(h)!=z.GetCell(40,12) || inv.Objects.Any(o=>o.BlueprintName=="KnotflaxCord")) throw new Exception("Sill only");
                    foreach(int x in new[]{39,41}) {
                        var c=z.GetCell(x,11);
                        if (c.Occupants.Any(e=>e.BlueprintName!="Grass"))throw new Exception("occupied "+x+":"+string.Join(",",c.Occupants.Select(e=>e.BlueprintName)));
                    }
                    foreach(int x in new[]{39,41})z.AddEntity(_input.EntityFactory.CreateEntity("StoneWall"),x,11);
                    z.MarkDoorOcclusionChanged();ZoneRenderHooks.MarkFullDirty("HousingProof");
                    var cord=_input.EntityFactory.CreateEntity("KnotflaxCord");
                    cord.GetPart<StackerPart>().StackCount=2;
                    if (!inv.AddObject(cord)||!inv.AddObject(_input.EntityFactory.CreateEntity("FieldHaftComponent")))throw new Exception("supplies");
                    File.AppendAllText(Path.Combine(_dir,"controls.txt"), "Added two cord, one haft and two stone walls at 39,11 and 41,11.\n");
                }
                else if(p[0]=="leave-walls") {
                    var h=_input.PlayerEntity;var z=_input.CurrentZone;
                    var inv=h.GetPart<InventoryPart>();var cell=z.GetEntityCell(h);
                    var parts=inv.Objects.Where(i=>i.BlueprintName=="TimberWallPanel").ToArray();
                    if(parts.Length!=4||_input.TurnManager.TickCount!=5290)throw new Exception("Wrong start");
                    foreach(var i in parts){
                        if(!inv.RemoveObject(i)||!z.AddEntity(i,cell.X,cell.Y))throw new Exception("Failed to leave piece");
                        File.AppendAllText(Path.Combine(_dir,"controls.txt"),$"put {i.ID} on ground {cell.X},{cell.Y}\n");
                    }
                }
                else if(p[0]=="peatkit") {
                    var h=_input.PlayerEntity; var z=_input.CurrentZone;var inv=h.GetPart<InventoryPart>();
                    if(z.ZoneID!="Overworld.17.7.0"||_input.TurnManager.TickCount!=5150||z.GetEntityCell(h)!=z.GetCell(55,7)
                        || !z.GetCell(56,7).Occupants.Any(e=>e.ID=="17867") ||inv.Objects.Any(e=>e.BlueprintName=="TimberWallPanel"))throw new Exception("Wrong camp");
                    var site=HeldPlaceZones.Classify(_input.ZoneManager as OverworldZoneManager,z.ZoneID);
                    File.AppendAllText(Path.Combine(_dir,"controls.txt"),$"Peat Works {site}. Capacity {inv.MaxWeight} weight {inv.GetCarriedWeight()}\n");
                    if(inv.MaxWeight<inv.GetCarriedWeight()+75)inv.MaxWeight=inv.GetCarriedWeight()+75;
                    foreach(var bp in Enumerable.Repeat("TimberWallPanel",15).Concat(new[]{"HingedTimberDoor","WorkroomPlan","TrailHutPlan"})){
                        var item=_input.EntityFactory.CreateEntity(bp); if(!inv.AddObject(item))throw new Exception(bp);
                        File.AppendAllText(Path.Combine(_dir,"controls.txt"),$"At capacity {inv.MaxWeight} added {bp} {item.ID}\n");
                    }
                }
                else if(p[0]=="rollkit"||p[0]=="fixedroll"){
                    var z=_input.CurrentZone;var h=_input.PlayerEntity; var inv=h.GetPart<InventoryPart>();
                    if(_input.TurnManager.TickCount!=5860||z.GetEntityCell(h)!=z.GetCell(34,13))throw new Exception("sketch only");
                    if(p[0]=="rollkit"){
                        var cord=_input.EntityFactory.CreateEntity("KnotflaxCord");
                        cord.GetPart<StackerPart>().StackCount=4;
                        if (!inv.AddObject(cord)) throw new Exception("supplies");
                    }else if(!z.AddEntity(_input.EntityFactory.CreateEntity("Bedroll"),33,14)) throw new Exception("fixed");
                    File.AppendAllText(Path.Combine(_dir,"controls.txt"),p[0]+" supplied at 5860\n");
                }
                else if(p[0]=="bedlog"){
                    var z=_input.CurrentZone;var h=_input.PlayerEntity; var inv=h.GetPart<InventoryPart>();
                    var c=z.GetEntityCell(h);
                    string record=$"{_input.TurnManager.TickCount} player={h.ID} at={c.X},{c.Y} hp={h.GetStatValue("Hitpoints")}";
                    foreach(var o in inv.Objects.Concat(z.GetAllEntities()).Where(e=>e.BlueprintName=="KnotflaxCord"||e.BlueprintName=="CampBedroll"||e.BlueprintName=="Bedroll")){
                        var bb=o.GetPart<BedPart>();var spot=z.GetEntityCell(o);
                        record+=$" {o.BlueprintName}#{o.ID}x{o.GetPart<StackerPart>()?.StackCount??1} carried={inv.Objects.Contains(o)} at={spot?.X},{spot?.Y} bed={bb!=null} owner={bb?.Owner} occupied={bb?.Occupied} set={o.GetPart<PackableFixturePart>()?.SetTick} takeable={o.GetPart<PhysicsPart>()?.Takeable}";
                    }
                    File.AppendAllText(Path.Combine(_dir,"rolls.txt"),record+"\n");
                }
                else if(p[0]=="guestkit") {
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;var box=z.GetCell(58,13).Occupants.Single(e=>e.ID=="17867");
                    if(z.ZoneID!="Overworld.17.7.0"||_input.TurnManager.TickCount!=5570||z.GetEntityCell(h)!=z.GetCell(57,13)||box.GetPart<ContainerPart>().Contents.Count!=2)throw new Exception("stock");
                    var d=_input.EntityFactory.CreateEntity("SoddenFieldDressing");
                    if(d.GetPart<StackerPart>() is {} stack) stack.StackCount=2;
                    if(!box.GetPart<ContainerPart>().AddItem(d))throw new Exception("kit");
                    File.AppendAllText(Path.Combine(_dir,"controls.txt"),"Supplied field dressing at 5570 "+d.ID+" count "+(d.GetPart<StackerPart>()?.StackCount??1)+"\n");
                }
                else if(p[0]=="guestpoison"){
                    var z=_input.CurrentZone;var buyer=z.GetAllEntities().Single(e=>e.ID=="17836");var cell=z.GetEntityCell(buyer);
                    var early=_input.TurnManager.TickCount==5660&&cell==z.GetCell(55,5);
                    if(z.ZoneID!="Overworld.17.7.0"||(!early&&cell!=z.GetCell(57,12))||buyer.HasEffect<PoisonedEffect>()||buyer.GetStatValue("Hitpoints")!=20) throw new Exception("challenge");
                    buyer.ApplyEffect(new PoisonedEffect(),null,z);
                    File.AppendAllText(Path.Combine(_dir,"controls.txt"),"Added ordinary poison at "+_input.TurnManager.TickCount+" "+cell.X+","+cell.Y+"\n");
                }
                else if(p[0]=="guestwound") {
                    var z=_input.CurrentZone; var h=_input.PlayerEntity; var buyer=z.GetAllEntities().Single(e=>e.ID=="17836");
                    var hp=buyer.GetStat("Hitpoints");var source=z.GetCell(58,13).Occupants.Single(e=>e.ID=="17867");
                    if(z.ZoneID!="Overworld.17.7.0"||_input.TurnManager.TickCount!=5660||z.GetEntityCell(h)!=z.GetCell(55,6)
                        || z.GetEntityCell(buyer)!=z.GetCell(55,5)||hp.Value!=20||!source.GetPart<ContainerPart>().Contents.Any(e=>e.ID=="2707"))throw new Exception("Unexpected setup");
                    hp.BaseValue=11;
                    File.AppendAllText(Path.Combine(_dir,"controls.txt"),"Controlled comparison only. Ressa 20 to 11 HP at tick 5660. No inventory, order or time edits.\n");
                }
                else if(p[0]=="peatlog") {
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;var all=z.GetAllEntities().ToList();
                    var buyer=all.FirstOrDefault(e=>e.ID=="17836");var at=z.GetEntityCell(buyer);var order=all.Select(e=>e.GetPart<PeatWorksClayOrderPart>()).FirstOrDefault(d=>d!=null);
                    string clay=string.Join(",",buyer.GetPart<InventoryPart>().Objects.Where(e=>e.BlueprintName=="FireClay").Select(e=>e.ID));
                    var source=z.GetAllEntities().Single(e=>e.ID=="17867");
                    var food=source.GetPart<ContainerPart>().Contents.FirstOrDefault(e=>e.ID=="2707");
                    var meal=food==null?0:(food.GetPart<StackerPart>()?.StackCount??1);
                    var drug=source.GetPart<ContainerPart>().Contents.FirstOrDefault(e=>e.BlueprintName=="SoddenFieldDressing");
                    var doses=drug==null?0:(drug.GetPart<StackerPart>()?.StackCount??1);
                    var poison=buyer.GetEffect<PoisonedEffect>()?.Duration??0;
                    var offer=source.GetProperty("PorterMealPermit")!=null;
                    var slip=source.GetProperty("PorterMealSlip")??"-";var hp=buyer.GetStat("Hitpoints").Value;
                    File.AppendAllText(Path.Combine(_dir,"clay.txt"),$"{_input.TurnManager.TickCount} at={at?.X},{at?.Y} clay={clay} phase={order?.Phase} load={order?.LoadingX},{order?.LoadingY} box={order?.Box?.ID} lot={order?.Cargo?.ID} escrow={order?.Escrow} payout={order?.Payout} budget={order?.Budget} coin={TradeSystem.GetDrams(h)} hp={hp} meat={meal} offer={offer} slip={slip} doses={doses} poison={poison}\n");
                }
                else if(p[0]=="porchbuyer") {
                    var h=_input.PlayerEntity;var z=_input.CurrentZone;var tm=_input.TurnManager;
                    var inv=h.GetPart<InventoryPart>();
                    if(z.ZoneID!="Overworld.12.9.0"||tm.TickCount!=5860||z.GetEntityCell(h)!=z.GetCell(34,13)
                        || !z.GetCell(33,13).Occupants.Any(e=>e.ID=="17671")||z.GetAllEntities().Any(e=>e.HasPart<MerchantPickupPart>())) throw new Exception("Wrong camp");
                    var shop=_input.EntityFactory.CreateEntity("Weaponsmith");var worker=_input.EntityFactory.CreateEntity("CinderholdWorkshopPorter");
                    var moss=_input.EntityFactory.CreateEntity("FireMoss");moss.GetPart<StackerPart>().StackCount=3;
                    shop.AddPart(new MerchantPickupPart { Worker=worker, MaterialBlueprint="FireMoss",MaterialName="fire-moss",MaxUnits=3 });
                    worker.AddPart(new MerchantPickupCarrierPart { Buyer=shop });
                    TradeSystem.SetDrams(shop,100);
                    TradeSystem.SetDrams(worker,0);
                    if(z.GetCell(25,16).BlocksMovement()||z.GetCell(26,16).BlocksMovement()
                      ||!z.AddEntity(shop,25,16)||!z.AddEntity(worker,26,16)||!inv.AddObject(moss))throw new Exception("Placement");
                    foreach(var e in new[]{shop,worker}) {
                        if(e.GetPart<BrainPart>() is {} ai)ai.CurrentZone=z;
                        if(!tm.IsRegistered(e))tm.AddEntity(e);
                    }
                    File.AppendAllText(Path.Combine(_dir,"controls.txt"),$"Trial on sketched 5860. Weaponsmith {shop.ID} 100 drams at 25,16. Carrier {worker.ID} at 26,16. Three fire moss {moss.ID} in pack.\n");
                }
                else if(p[0]=="porchlog") {
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;
                    foreach (var shop in z.GetAllEntities().Where(e=>e.HasPart<MerchantPickupPart>())){
                        var sale=shop.GetPart<MerchantPickupPart>();var worker=sale.Worker;var at=z.GetEntityCell(worker);var shopAt=z.GetEntityCell(shop);
                        string Held(Entity e)=>string.Join(",",(e.GetPart<InventoryPart>()?.Objects?.AsEnumerable()??Enumerable.Empty<Entity>()).Where(x=>x.BlueprintName=="FireMoss").Select(x=>x.ID+"x"+x.GetPart<StackerPart>()?.StackCount));
                        File.AppendAllText(Path.Combine(_dir,"order.txt"),$"{_input.TurnManager.TickCount} phase={sale.Phase} box={sale.Box?.ID} lot={sale.Cargo?.ID} land={sale.LandingX},{sale.LandingY} price={sale.Price} fare={sale.Fare} escrow={sale.Escrow} payout={sale.Payout} me={TradeSystem.GetDrams(h)}:{Held(h)} carrier={at?.X},{at?.Y} {TradeSystem.GetDrams(worker)}:{Held(worker)} shop={shopAt?.X},{shopAt?.Y} {TradeSystem.GetDrams(shop)}:{Held(shop)}\n");
                    }
                }
                else if(p[0]=="supplysketch") {
                    var h=_input.PlayerEntity;var z=_input.CurrentZone;
                    var inv=h.GetPart<InventoryPart>();
                    if(z.ZoneID!="Overworld.12.9.0" || z.GetEntityCell(h)!=z.GetCell(34,13)
                        || !inv.Objects.Any(i=>i.ID=="17653" && i.GetPart<ShelterPlanPart>()?.Sketch?.StartsWith("1:")==true)
                        || inv.Objects.Any(i=>i.BlueprintName=="CampBox" || i.BlueprintName=="TimberWallPanel"))throw new Exception("Unexpected camp");
                    int old=inv.MaxWeight;
                    inv.MaxWeight=180;
                    File.AppendAllText(Path.Combine(_dir,"controls.txt"),$"capacity {old} to 180\n");
                    foreach(var bp in Enumerable.Repeat("TimberWallPanel",15).Concat(new[]{"HingedTimberDoor","CampBench","CampBox","CampBox","IronSpikeComponent","FireClay"})){
                        var item=_input.EntityFactory.CreateEntity(bp); if(!inv.AddObject(item))throw new Exception(bp);
                        File.AppendAllText(Path.Combine(_dir,"controls.txt"),$"Added {bp} {item.ID}\n");
                    }
                }
                else if(p[0]=="budget") {
                    var h=_input.PlayerEntity;var inv=h.GetPart<InventoryPart>();int before=TradeSystem.GetDrams(h),old=inv.MaxWeight;
                    TradeSystem.SetDrams(h,int.Parse(p[1]));inv.MaxWeight=inv.GetCarriedWeight()+int.Parse(p[2]);
                    File.AppendAllText(Path.Combine(_dir,"controls.txt"),$"money {before} -> {TradeSystem.GetDrams(h)}, weight {inv.GetCarriedWeight()}, limit {old} -> {inv.MaxWeight}\n");
                }
                else if(p[0]=="timber" || p[0]=="kit" || p[0]=="pantry" || p[0]=="receiver" || p[0]=="benchkit" || p[0]=="partialtest") {
                    var h=_input.PlayerEntity;var z=_input.CurrentZone;var tm=_input.TurnManager;
                    var inv=h.GetPart<InventoryPart>();
                    if(p[0]=="timber") {
                        if(inv.Objects.Any(o=>o.BlueprintName=="SalvagedTimber"))throw new Exception("extra timber");
                        var wood=_input.EntityFactory.CreateEntity("SalvagedTimber");
                        wood.GetPart<StackerPart>().StackCount=6;
                        if(!inv.AddObject(wood))throw new Exception("timber");
                    }
                    if(p[0]=="kit") {
                        if(tm.TickCount!=4280 || z.GetEntityCell(h)!=z.GetCell(40,12) || inv.Objects.Any(o=>o.BlueprintName=="CampBox"))
                            throw new Exception("Unexpected setup");
                        if(!inv.AddObject(_input.EntityFactory.CreateEntity("CampBox"))) throw new Exception("box");
                        var perch=_input.EntityFactory.CreateEntity("LakePerch");
                        perch.GetPart<StackerPart>().StackCount=2;
                        if(!inv.AddObject(perch))throw new Exception("perch");
                    }
                    if(p[0]=="receiver") {
                        if(tm.TickCount!=4290 || inv.Objects.Count(o=>o.HasPart<LiquidVesselPart>())!=1)
                            throw new Exception("Unexpected water setup");
                        var vessel=_input.EntityFactory.CreateEntity("LiquidFlask");
                        var empty=vessel.GetPart<LiquidVesselPart>();empty.Volume=0;empty.LiquidId="";
                        if(!inv.AddObject(vessel)) throw new Exception("no flask room");
                    }
                    if (p[0]=="benchkit") {
                        if(tm.TickCount!=4290 || z.GetEntityCell(h)!=z.GetCell(40,12) || inv.Objects.Any(o=>o.BlueprintName=="CampBench")) throw new Exception("bench setup");
                        foreach (var id in new[]{"CampBench","IronSpikeComponent","FireClay"})
                            if (!inv.AddObject(_input.EntityFactory.CreateEntity(id))) throw new Exception("cannot supply "+id);
                    }
                    if (p[0]=="partialtest") {
                        if(tm.TickCount!=4290) throw new Exception("unexpected state");
                        var carried=inv.Objects.Single(x=>x.ID=="17599").GetPart<LiquidVesselPart>();
                        if (carried.Volume!=0)throw new Exception("wrong vessel");
                        carried.Volume=10;carried.LiquidId="water";
                    }
                    if(p.Contains("tightroom")) {
                        if(z.GetEntityCell(h)!=z.GetCell(45,13) || z.GetAllEntities().Count(e=>e.BlueprintName=="CampBox")!=2) throw new Exception("wrong workroom");
                        var boxes=z.GetAllEntities().Where(e=>e.BlueprintName=="CampBox").OrderBy(e=>z.GetEntityCell(e).X).ToList();
                        var supply=boxes[0].GetPart<ContainerPart>();var receiver=boxes[1].GetPart<ContainerPart>();
                        if(receiver.Contents.Count!=0) throw new Exception("not empty");
                        var spike=supply.Contents.Single(e=>e.BlueprintName=="IronSpikeComponent");spike.GetPart<StackerPart>().StackCount=2;
                        foreach (var clay in supply.Contents.Where(e=>e.BlueprintName=="FireClay"))clay.GetPart<StackerPart>().StackCount=2;
                        supply.MaxItems=supply.Contents.Count;receiver.MaxItems=1;inv.MaxWeight=inv.GetCarriedWeight();
                        for(int j=0;j<boxes.Count;j++)boxes[j].AddPart(new StorageLabelPart{Mode=(int)StorageLabelMode.Text,Text=j==0?"Workshop":"Orders"});
                        File.AppendAllText(Path.Combine(_dir,"controls.txt"),$"Supplied two spikes per stack and two clay per stack. Limit {supply.MaxItems} items vs {receiver.MaxItems}. Marked Workshop and Orders. Pack limited to {inv.MaxWeight}.\n");
                    }
                    if(p.Contains("full"))inv.MaxWeight=inv.GetCarriedWeight();
                    string Stock(IEnumerable<Entity> list)=>string.Join(",",list.Select(x=>x.ID+"-"+x.BlueprintName+"x"+(x.GetPart<StackerPart>()?.StackCount??1)));
                    string line=$"{tm.TickCount} pos={z.GetEntityCell(h).X},{z.GetEntityCell(h).Y} weight={inv.GetCarriedWeight()}/{inv.MaxWeight} pack={Stock(inv.Objects)}";
                    foreach(var box in inv.Objects.Where(o=>o.GetPart<ContainerPart>()!=null)) line+=$" carried={box.ID} holds={Stock(box.GetPart<ContainerPart>().Contents)}";
                    foreach(var box in z.GetAllEntities().Where(x=>x.BlueprintName=="CampBox" && z.GetEntityCell(x)?.IsVisible==true)) line+=$" box={box.ID} at={z.GetEntityCell(box).X},{z.GetEntityCell(box).Y} holds={Stock(box.GetPart<ContainerPart>().Contents)}";
                    foreach(var entry in inv.Objects.Concat(z.GetAllEntities().Where(x=>x.BlueprintName=="CampBox" && z.GetEntityCell(x)?.IsVisible==true).SelectMany(x=>x.GetPart<ContainerPart>().Contents)))
                        if(entry.GetPart<LiquidVesselPart>() is LiquidVesselPart v) File.AppendAllText(Path.Combine(_dir,"liquids.txt"),$"{tm.TickCount} {entry.ID} {entry.GetPart<PhysicsPart>().InInventory?.ID} {v.Volume}/{v.Capacity} {v.LiquidId}\n");
                    foreach(var e in z.GetAllEntities().Where(x=>x.BlueprintName=="HingedTimberDoor")){
                        var c=z.GetEntityCell(e);var d=e.GetPart<DoorPart>();
                        line+=$" door={e.ID}@{c.X},{c.Y} closed={d?.IsClosed} axis={d?.QuarterTurns} solid={c.IsSolid()} movement={c.BlocksMovement()} state={e.GetPart<InstallablePart>()?.State} serial={e.GetPart<PackableFixturePart>()?.PlacementSerial} occupants={Stock(c.Occupants)}";
                    }
                    foreach(var e in z.GetAllEntities().Where(x=>x.BlueprintName=="TimberWallPanel")){
                        var c=z.GetEntityCell(e);
                        line+=$" panel={e.ID}@{c.X},{c.Y} standing={e.HasTag("Wall")} solid={c.IsSolid()} movement={c.BlocksMovement()} state={e.GetPart<InstallablePart>()?.State} serial={e.GetPart<PackableFixturePart>()?.PlacementSerial}";
                    }
                    foreach(var e in z.GetAllEntities().Where(x=>x.BlueprintName=="CampBench")){
                        var c=z.GetEntityCell(e);line+=$" bench={e.ID}@{c.X},{c.Y}";
                    }
                    line+=$" hp={h.GetStatValue("Hitpoints")} shaded={ShadePart.Covers(z,z.GetEntityCell(h))} overhead={ShadePart.CoversFromAbove(z,z.GetEntityCell(h))} roomcover=";
                    for(int j=12;j<=14;++j)for(int i=44;i<=46;++i)line+=ShadePart.CoversFromAbove(z,z.GetCell(i,j))?"Y":"-";
                    foreach(var e in z.GetAllEntities().Where(x=>x.BlueprintName=="CampAwning")){
                        var c=z.GetEntityCell(e);line+=$" awning={e.ID}@{c.X},{c.Y} standingCloth={e.GetPart<ShadePart>().Shading} serialCloth={e.GetPart<PackableFixturePart>().PlacementSerial} torn={e.HasEffect<BrokenEffect>()}";
                    }
                    foreach(var e in z.GetAllEntities().Where(x=>x.HasPart<StoopPart>())){
                        var c=z.GetEntityCell(e);var st=e.GetPart<StoopPart>();
                        line+=$" bird={e.ID}@{c.X},{c.Y} quarry={st.Quarry?.ID} mark={st.MarkX},{st.MarkY} remaining={st.Countdown} shadow={st.Shadows(z,st.MarkX,st.MarkY)} cooldown={st.Cooldown}";
                    }
                    line+=" rock="+Enumerable.Range(43,5).Count(x=>z.GetCell(x,15).Occupants.Any(e=>e.BlueprintName=="StoneWall"));
                    line+=" outside="+z.GetCell(45,10).IsVisible+" covered="+z.GetCell(45,13).IsInterior;
                    if(z.GetEntityCell(h)==z.GetCell(40,12)){
                        var shot=LineTargeting.TraceFirstImpact(z,h,40,12,0,-1,3);
                        line+=$" sightNorth={AIHelpers.HasLineOfSight(z,40,12,40,10)} shotBlocked={shot.BlockedBySolid} impact={shot.ImpactCell?.X},{shot.ImpactCell?.Y} visibleBeyond={z.GetCell(40,10).IsVisible}";
                    }
                    File.AppendAllText(Path.Combine(_dir,"pantry.txt"),line+"\n");
                }
                else if (p[0] == "tap") yield return Tap(p.Skip(1).Select(ParseKey).ToArray());
                else if (p[0] == "padstep" || p[0] == "padpoint") {
                    if (_pad == null) _pad = InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent(); yield return null; yield return null;
                    var direction = new UnityEngine.Vector2(int.Parse(p[1]),int.Parse(p[2])).normalized;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = direction, rightTrigger = p[0] == "padstep" ? 1 : 0 }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState()); yield return null;
                    yield return new WaitForSecondsRealtime(.20f);
                }
                else if (p[0] == "paddirected") {
                    if (_pad == null) _pad = InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent(); yield return null; yield return null;
                    var direction = new Vector2(int.Parse(p[1]), int.Parse(p[2])).normalized;
                    var button = (GamepadButton)Enum.Parse(typeof(GamepadButton), p[3], true);
                    var pointed = new GamepadState { leftStick = direction };
                    InputSystem.QueueStateEvent(_pad, pointed); yield return null;
                    yield return new WaitForSecondsRealtime(.15f);
                    if (p.Length>4) {
                        yield return new WaitForEndOfFrame();
                        var active = Field(_input, "_controllerDirectionCue") as WorldCursorState;
                        var here = active != null && active.Active ? $"{active.Mode} {active.X},{active.Y}" : "inactive";
                        var stick = NativeGamepadInput.TrySelectedDirection(out int dx, out int dy);
                        File.WriteAllText(Path.Combine(_dir,p[4]+".txt"), $"controller={stick} dx={dx} dy={dy} cue={here} tick={_input.TurnManager?.TickCount}\n");
                        CaptureScene(p[4]);
                    }
                    if (p.Length<6 || p[5]!="release") {
                        InputSystem.QueueStateEvent(_pad, pointed.WithButton(button)); yield return null;
                    }
                    InputSystem.QueueStateEvent(_pad, new GamepadState()); yield return null;
                    yield return new WaitForSecondsRealtime(.20f);
                }
                else if (p[0] == "padinfo") {
                    if (_pad == null) _pad = InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent(); yield return null; yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f, rightTrigger = 1f }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState()); yield return null;
                    yield return new WaitForSecondsRealtime(.20f);
                }
                else if (p[0] == "padmod") {
                    if (_pad == null) _pad = InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent(); yield return null; yield return null;
                    var button = (GamepadButton)Enum.Parse(typeof(GamepadButton), p[1], true);
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f }.WithButton(button)); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState()); yield return null;
                    yield return new WaitForSecondsRealtime(.20f);
                }
                else if(p[0]=="panelmouse"){
                    if (_mouse==null) _mouse=InputSystem.AddDevice<Mouse>();
                    _mouse.MakeCurrent();
                    int wantX=int.Parse(p[1]), wantY=int.Parse(p[2]);
                    var cam=Camera.main; var coord=Vector2.zero; int count=0;
                    for(int x=0;x<Screen.width;x+=6) for(int y=0;y<Screen.height;y+=6){
                      var point=new Vector2(x,y);
                      if(_input.ZoneRenderer.ScreenToZoneCell(point,cam,out int cx,out int cy)&&cx==wantX&&cy==wantY){coord+=point;count++;}
                    }
                    if(count>0){
                      var pos=new MouseState{position=coord/count};
                      File.AppendAllText(Path.Combine(_dir,"pointer.txt"),wantX+","+wantY+" at "+pos.position+"\n");
                      InputSystem.QueueStateEvent(_mouse,pos);yield return null;yield return null;
                      InputSystem.QueueStateEvent(_mouse,pos.WithButton(MouseButton.Left));yield return null;
                      InputSystem.QueueStateEvent(_mouse,pos);yield return null;
                    } else File.AppendAllText(Path.Combine(_dir,"pointer.txt"),"missing "+wantX+","+wantY+"\n");
                }
                else if(p[0]=="heldbutton"){
                    if(_pad==null)_pad=InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent();yield return null;yield return null;
                    InputSystem.QueueStateEvent(_pad,new GamepadState().WithButton(GamepadButton.South));
                    yield return new WaitForSecondsRealtime(.70f);
                    InputSystem.QueueStateEvent(_pad,new GamepadState());yield return null;
                    yield return new WaitForSecondsRealtime(.25f);
                }
                else if (p[0] == "pad") {
                    if (_pad == null) _pad = InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent(); yield return null; yield return null;
                    var button = (GamepadButton)Enum.Parse(typeof(GamepadButton), p[1], true);
                    InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(button)); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState()); yield return null;
                    yield return new WaitForSecondsRealtime(.20f);
                }
                else if (p[0] == "wear-click" || p[0] == "ledger-click") {
                    var label = FindObjectsByType<SkillScreenText>(FindObjectsSortMode.None)
                        .FirstOrDefault(t => t.isActiveAndEnabled && t.Content.StartsWith(p[0]=="ledger-click" ? string.Join(" ",p.Skip(1)) : "Use A - ", StringComparison.Ordinal));
                    if (label != null) {
                        if (_mouse == null) _mouse = InputSystem.AddDevice<Mouse>();
                        _mouse.MakeCurrent();
                        Canvas.ForceUpdateCanvases();
                        var rect = label.rectTransform;
                        var canvas = label.canvas.rootCanvas;
                        var pos = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
                        var at = new MouseState { position = pos };
                        File.WriteAllText(Path.Combine(_dir,"pointer.txt"), label.Content+" "+pos);
                        InputSystem.QueueStateEvent(_mouse, at); yield return null;
                        InputSystem.QueueStateEvent(_mouse, at.WithButton(MouseButton.Left)); yield return null;
                        InputSystem.QueueStateEvent(_mouse, at); yield return null;
                        yield return new WaitForSecondsRealtime(.18f);
                    }
                }
                else if (p[0] == "less-click" || p[0] == "cook-click" || p[0] == "click-one" || p[0] == "arc-click" || p[0] == "aid-click") {
                    var label = FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)
                        .FirstOrDefault(t => t.isActiveAndEnabled && (p[0]=="arc-click" ? t.text.Trim().Replace("\n"," ")=="Arc Bolt" : t.text.Trim().StartsWith(p[0]=="cook-click" || p[0]=="less-click" ? string.Join(" ",p.Skip(1)) : p[0]=="aid-click" ? "put out fire on Kesset" : "Take one [", StringComparison.OrdinalIgnoreCase)));
                    if (label != null) {
                        if (_mouse == null) _mouse = InputSystem.AddDevice<Mouse>();
                        _mouse.MakeCurrent();
                        Canvas.ForceUpdateCanvases();
                        var rect = label.rectTransform;
                        var canvas = label.canvas.rootCanvas;
                        var pos = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
                        if (p[0] == "less-click") {
                            foreach (var t in FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)) {
                                if (!t.isActiveAndEnabled || t.text.Trim()!="−") continue;
                                var pnt=RectTransformUtility.WorldToScreenPoint(null, t.rectTransform.TransformPoint(t.rectTransform.rect.center));
                                if (Mathf.Abs(pnt.y - pos.y)<1 && pnt.x < Screen.width*.5f) { pos = pnt; break; }
                            }
                        }
                        for(int step=1;step<=12;step++) {
                            var here = Vector2.Lerp(_mouse.position.ReadValue(),pos,step/12f);
                            InputSystem.QueueStateEvent(_mouse,new MouseState { position = here }); yield return null;
                        }
                        var at = new MouseState { position = pos };
                        File.WriteAllText(Path.Combine(_dir,"pointer.txt"), label.text+" "+pos);
                        InputSystem.QueueStateEvent(_mouse, at); yield return null;
                        InputSystem.QueueStateEvent(_mouse, at.WithButton(MouseButton.Left)); yield return null;
                        InputSystem.QueueStateEvent(_mouse, at); yield return null;
                        yield return new WaitForSecondsRealtime(.18f);
                    }
                }
                else if (p[0] == "rep") { int n = int.Parse(p[1]); var keys = p.Skip(2).Select(ParseKey).ToArray(); for (int i = 0; i < n; i++) yield return Tap(keys); }
                else if (p[0] == "wait") yield return new WaitForSecondsRealtime(float.Parse(p[1], CultureInfo.InvariantCulture));
                else if (p[0] == "quit") { WriteState(); File.WriteAllText(Path.Combine(_dir, "done." + (++_batch)), "");
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.Exit(0);
#else
                    Application.Quit();
#endif
                }
                else if (p[0] == "labels") { CaptureMenu(p[1]); }
                else if (p[0]=="scene") { yield return new WaitForEndOfFrame(); CaptureScene(p[1]); }
                else if (p[0] == "shot") { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(_dir, p[1] + ".png")); yield return null; yield return null; }
            }
            WriteState();
            File.WriteAllText(Path.Combine(_dir, "done." + (++_batch)), "");
        }
    }

    private static Key ParseKey(string name)
    {
        switch (name.ToLowerInvariant())
        {
            case "down": return Key.DownArrow;
            case "up": return Key.UpArrow;
            case "left": return Key.LeftArrow;
            case "right": return Key.RightArrow;
        }
        return Enum.TryParse(name, true, out Key key) ? key : Key.None;
    }

    private IEnumerator Tap(Key[] keys)
    {
        if (_input == null) _input = FindFirstObjectByType<InputHandler>();
        double began = Time.realtimeSinceStartupAsDouble;
        while (_input != null && Time.time - (float)Field(_input, "_lastMoveTime") < _input.MoveRepeatDelay
            && Time.realtimeSinceStartupAsDouble - began < 2) yield return null;
        _keyboard.MakeCurrent();
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys)); yield return null;
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState()); yield return null;
        yield return new WaitForSecondsRealtime(.13f);
        began = Time.realtimeSinceStartupAsDouble;
        while (_input != null && Field(_input, "_inputState").ToString() == "WaitingForFxResolution"
            && Time.realtimeSinceStartupAsDouble - began < 4) yield return null;
    }

    private static object Field(object owner, string name)
        => owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(owner);

    private void CaptureScene(string label)
    {
        var game = Camera.main;
        var screen = RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        Texture2D photo=null;
        try
        {
            var sp=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination=screen };
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(game,sp);
            RenderTexture.active=screen;
            photo=new Texture2D(screen.width,screen.height,TextureFormat.RGB24,false);
            photo.ReadPixels(new Rect(0,0,screen.width,screen.height),0,0);photo.Apply();
            // Read the native sidebar camera into its own viewport on the same frame.
            var side=_input.ZoneRenderer.SidebarCamera;
            if (side!=null && side.enabled)
            {
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(side,sp);
                RenderTexture.active=screen;
                var rect=side.pixelRect;
                photo.ReadPixels(rect,Mathf.RoundToInt(rect.x),Mathf.RoundToInt(rect.y));photo.Apply();
                File.WriteAllText(Path.Combine(_dir,label+".rect"),rect.ToString());
            }
            File.WriteAllBytes(Path.Combine(_dir,label+".png"),photo.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(screen);
            if(photo!=null)Destroy(photo);
        }
    }

    private void CaptureMenu(string label)
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .Where(c => c.isRootCanvas && c.gameObject.activeInHierarchy).OrderByDescending(c => c.sortingOrder);
        var canvas = canvases.FirstOrDefault(c => VisibleWords(c).Any());
        if (canvas == null) return;
        File.WriteAllLines(Path.Combine(_dir, label + ".labels.txt"), VisibleWords(canvas));
        if (!label.StartsWith("proof-") && label != "directions-read" && label != "first-local-lot" && label != "purchase" && label != "reopened-read" && label != "hearth-after-continue") return;
        var cameraObject = new GameObject("Private menu capture");
        var camera = cameraObject.AddComponent<Camera>();
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.025f,.04f,.04f);
        var target = RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var oldMode = canvas.renderMode;
        var oldCamera = canvas.worldCamera;
        float oldDistance = canvas.planeDistance;
        Texture2D photo = null;
        try
        {
            camera.targetTexture = target;
            camera.transform.position = new Vector3(25000,25000,-100);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            photo = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            photo.ReadPixels(new Rect(0,0,target.width,target.height),0,0); photo.Apply();
            File.WriteAllBytes(Path.Combine(_dir,label+".png"),photo.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = oldMode;
            canvas.worldCamera = oldCamera;
            canvas.planeDistance = oldDistance;
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Destroy(cameraObject);
            if (photo != null) Destroy(photo);
            Canvas.ForceUpdateCanvases();
        }
    }

    private static IEnumerable<string> VisibleWords(Canvas c) =>
        c.GetComponentsInChildren<SkillScreenText>().Where(t => t.isActiveAndEnabled).Select(t => t.Content)
            .Concat(c.GetComponentsInChildren<UnityEngine.UI.Text>().Where(t=>t.isActiveAndEnabled).Select(t=>t.text))
            .Where(s => !string.IsNullOrWhiteSpace(s));

    private readonly Dictionary<Entity, Effect[]> _visibleWhenLoaded = new Dictionary<Entity, Effect[]>();

    private void WriteState()
    {
        var text = new StringBuilder();
        try
        {
            if (_input == null) _input = FindFirstObjectByType<InputHandler>();
            var player = _input?.PlayerEntity; var zone = _input?.CurrentZone;
            text.AppendLine("input=" + (_input == null ? "none" : Field(_input, "_inputState"))
                + (_input != null && Field(_input, "_pauseMenuController") is PauseMenuController { IsOpen: true } ? " PAUSE-MENU-OPEN" : ""));
            if(_input?.ZoneRenderer!=null && Field(_input.ZoneRenderer,"_pendingHotbarAbility") is ActivatedAbility pending){
                var aiming = SidebarStateBuilder.BuildSpellFocus(player,zone,pending);
                if(aiming!=null)text.AppendLine("sights="+string.Join(" | ", SidebarTextFormatter.FormatFocus(aiming,28,11)));
            }
            if (_input?.ZoneRenderer!=null && Field(_input,"_worldCursorState") is WorldCursorState cursor && cursor.Active){
                var cell=zone?.GetCell(cursor.X,cursor.Y);
                text.AppendLine($"cursor={cursor.Mode} {cursor.X},{cursor.Y} visible={cell?.IsVisible} explored={cell?.Explored}");
                if (Field(_input.ZoneRenderer,"_currentLookSnapshot") is LookSnapshot snap)
                    text.AppendLine("focus="+string.Join(" | ",SidebarTextFormatter.FormatFocus(snap,38,11)));
                if(cursor.PlaceFocus!=null)text.AppendLine("placement="+cursor.PlaceFocus.Header+" "+cursor.PlaceFocus.Summary+" "+string.Join(" | ",cursor.PlaceFocus.DetailLines));
                if(cursor.ThrowPreview!=null)text.AppendLine("aim="+cursor.ThrowPreview.Description);
            }
            if (_input != null && Field(_input, "_inputState").ToString() == "InventoryOpen" && _input.InventoryUI is {} inv)
            {
                text.AppendLine($"inventory pane={Field(inv, "_panel")} equip={Field(inv, "_equipCursorIndex")} cursor={Field(inv, "_cursorIndex")}");
                if(Field(inv,"_equipSlots") is IList slots) text.AppendLine("slots: " + string.Join(" | ",slots.Cast<object>().Select(q=>Field(q,"SlotName") + " " + Field(q,"ItemName"))));
                if(Field(inv,"_rows") is IList rows) text.AppendLine("rows: " + string.Join(" | ",rows.Cast<object>().Select(q=>Field(q,"Text"))));
                if(Field(inv,"_itemActionPopup") is {} pop && Field(pop,"Actions") is IList acts)
                    text.AppendLine("actions: " + string.Join(" | ",acts.Cast<object>().Select(q=>string.Join(" ",q.GetType().GetFields().Where(f=>f.FieldType==typeof(string)||f.FieldType==typeof(char)).Select(f=>f.GetValue(q))))));
            }
            if (player != null && zone != null)
            {
                var cell = zone.GetEntityCell(player);
                text.AppendLine($"zone={zone.ZoneID} at={cell?.X},{cell?.Y} tick={_input.TurnManager?.TickCount} hp={player.GetStatValue("Hitpoints")} drams={TradeSystem.GetDrams(player)}");
            }
            if (_input?.WorldActionMenuUI is { IsOpen: true } w && Field(w,"_actions") is List<InventoryAction> choices)
                text.AppendLine($"forge menu cursor={Field(w,"_cursorIndex")} scroll={Field(w,"_scrollOffset")}: " + string.Join(" | ",choices.Select(c=>c.Command+"="+c.Display)));
            var skillsNow = player?.GetPart<CavesOfOoo.Skills.SkillsPart>();
            if (skillsNow != null) text.AppendLine("trinket skill rank=" + skillsNow.GetRank("LongBlades_Deflect") + " learned=" + skillsNow.GetLearnedRank("LongBlades_Deflect"));
            var effects = player?.GetPart<StatusEffectsPart>();
            if (effects != null) text.AppendLine("effects=" + string.Join("|", effects.GetAllEffects().Select(effect => effect.ClassName + " " + effect.Duration)));
            if (_input?.ZoneManager is OverworldZoneManager om && zone!=null) {
                if (zone.ZoneID=="Overworld.12.9.0" && zone.GetCell(41,12).IsVisible) {
                    var patch = zone.GetCell(41,12);
                    var frame = patch.Objects.FirstOrDefault(e=>e.BlueprintName=="SpringTrapLaid");
                    var film = zone.TileState.Get(41,12);
                    text.AppendLine("patch frame=" + (frame?.ID??"spent") + " ice=" + zone.TileState.HasCoating(41,12,"ice") + " water=" + zone.TileState.HasCoating(41,12,"water") + " layers=" + (film==null ? "-" : string.Join(",",film.Coatings.Select(c=>c.Id+" "+c.Turns))));
                    foreach(var body in zone.GetAllEntities().Where(e=>e.BlueprintName=="SariSnake" && zone.GetEntityCell(e).IsVisible)) {
                        var at=zone.GetEntityCell(body);
                        text.AppendLine($"subject {body.ID} at={at.X},{at.Y} hp={body.GetStatValue("Hitpoints")} frozen={body.HasEffect<FrozenEffect>()}");
                    }
                }
                text.AppendLine($"world={om.WorldSeed} disposition={om.Exploration.DispositionFor(zone.ZoneID)}");
                foreach (var item in zone.GetAllEntities().Where(e=>zone.GetEntityCell(e) is {IsVisible:true} && !string.IsNullOrEmpty(e.GetProperty("SpreadWorksite.Role")))) {
                    var c = zone.GetEntityCell(item); text.AppendLine($"seen-role={item.GetProperty("SpreadWorksite.Role")} {item.BlueprintName} at {c.X},{c.Y}");
                }
            }
            var packItems=player?.GetPart<InventoryPart>()?.Objects;
            if (packItems != null)
                foreach (var item in packItems.Where(i=>i.HasPart<MeleeWeaponPart>()||i.HasPart<BrewItemPart>()))
                    text.AppendLine($"carried {item.ID} {item.GetDisplayName()} picked={CraftingMarkPart.IsMarked(item)} count={item.GetPart<StackerPart>()?.StackCount??1} tempers={item.GetPart<WeaponTemperPart>()?.TemperCount??0} effects={item.GetPart<WeaponTemperPart>()?.AppliedSpecsRaw}");
            foreach (var line in MessageLog.GetRecent(20)) if (!line.StartsWith("\u00cd")) text.AppendLine("log: " + line);
            if (player != null && zone != null)
            {
                // A text rendering of what the screen already shows: named things on cells
                // the player can currently see, and the pack's own rows.
                var here = zone.GetEntityCell(player);
                var seen = zone.GetAllEntities().Where(e => e != player && zone.GetEntityCell(e) is { IsVisible: true } && !WorldInteractionSystem.IsTerrain(e))
                    .Select(e => (name: e.GetDisplayName(), cell: zone.GetEntityCell(e)))
                    .GroupBy(e => e.name).OrderBy(g => g.Key)
                    .Select(g => g.Key + " " + string.Join(" ", g.OrderBy(e => Math.Abs(e.cell.X - here.X) + Math.Abs(e.cell.Y - here.Y)).Take(4).Select(e => e.cell.X + "," + e.cell.Y)) + (g.Count() > 4 ? " (+" + (g.Count() - 4) + ")" : ""));
                text.AppendLine("see: " + string.Join("; ", seen));
                foreach (var actor in zone.GetAllEntities().Where(e => zone.GetEntityCell(e) is { IsVisible: true } && e.GetStat("Hitpoints") != null && e.HasTag("Creature") && e.GetPart<RenderPart>()?.Visible == true))
                {
                    var position = zone.GetEntityCell(actor);
                    if (!_visibleWhenLoaded.ContainsKey(actor))
                        _visibleWhenLoaded[actor] = actor.GetPart<StatusEffectsPart>()?.GetAllEffects().ToArray() ?? Array.Empty<Effect>();
                    var hp = actor.GetStat("Hitpoints");
                    text.AppendLine($"actor: {actor.GetDisplayName()} at {position.X},{position.Y} HP {hp.Value}/{hp.Max}");
                }
                foreach(var pair in _visibleWhenLoaded)
                {
                    var actor=pair.Key;
                    var active=actor.GetPart<StatusEffectsPart>()?.GetAllEffects().ToArray() ?? Array.Empty<Effect>();
                    var added=active.Where(e=>!pair.Value.Any(old=>ReferenceEquals(e,old))).Select(e=>e.ClassName);
                    text.AppendLine($"tracked {actor.ID} {actor.GetDisplayName()} dead={CombatSystem.IsDeathHandled(actor)} new={string.Join(",",added)} prior={string.Join(",",pair.Value.Select(e=>e.ClassName))}");
                }
                // What the screen shows around the player: # blocked, . open, ~ unseen.
                for (int y = here.Y - 5; y <= here.Y + 5; y++)
                {
                    var row = new StringBuilder("map: ");
                    for (int x = here.X - 12; x <= here.X + 12; x++)
                    {
                        var cell = zone.InBounds(x, y) ? zone.GetCell(x, y) : null;
                        row.Append(cell == null ? ' ' : x == here.X && y == here.Y ? '@' : !cell.Explored ? '~' : cell.IsPassable() ? '.' : '#');
                    }
                    text.AppendLine(row.ToString());
                }
                var pack = player.GetPart<InventoryPart>();
                if (pack != null)
                {
                    foreach (var i in pack.Objects.Concat(pack.EquippedItems.Values).Where(i=>i!=null).Distinct()
                        .Where(i=>i.BlueprintName=="GlowQuartz" || i.BlueprintName=="Torch" || i.BlueprintName=="Dagger"))
                    {
                        var l=i.GetPart<LightSourcePart>(); var g=i.GetPart<EnhancementGlowQuartz>();
                        text.AppendLine($"observed {i.BlueprintName} {i.ID} stack={i.GetPart<StackerPart>()?.StackCount??1} held={pack.EquippedItems.ContainsValue(i)} light={l?.Enabled} radius={l?.Radius} fuel={i.GetPart<FuelPart>()?.FuelMass} bonus={g?.RadiusBonus} applied={g?.AppliedBonus}");
                    }
                }
                if (pack != null) text.AppendLine("pack: " + string.Join("; ", pack.Objects.Select(i => i.GetDisplayName())));
            }
        }
        catch (Exception error) { text.AppendLine("state error: " + error.Message); }
        var inventory = FindFirstObjectByType<InventoryUI>();
        if (inventory != null && inventory.IsOpen && Field(inventory, "_itemActionPopup") is object popup && Field(popup,"Actions") is IList actions)
            text.AppendLine("item menu "+ Field(popup,"CursorIndex")+": " + string.Join(" | ",actions.Cast<object>().Select(action => Field(action,"Label"))));
        foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas).OrderByDescending(c=>c.sortingOrder))
        {
            var words=canvas.GetComponentsInChildren<UnityEngine.UI.Text>().Where(t=>t.enabled && !string.IsNullOrWhiteSpace(t.text)).Select(t=>t.text);
            if(words.Any()) text.AppendLine("UI "+canvas.name+": "+string.Join(" | ",words));
        }
        File.WriteAllText(Path.Combine(_dir, "state.txt"), text.ToString());
    }
}
