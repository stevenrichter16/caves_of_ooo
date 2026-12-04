using System;
using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        const string WheelBoughtHash = "d996c77d33daba52f75829a2afbe913d068967c58b883a79a87a9967219e7298";
        const string WheelBoughtMeta = "52b4c52fa1573ca7856c084408af5df2de5c52c16917bc98059aee04dac0f5d7";
        const string WheelRelease = "ReleaseCartWheel|";
        const string CartWheelIntent = "Reach a fresh fallen cart with the traveler's bought supplies. Try the cart wheel after cutting the leather and after losing it to fire. Follow the original strongbox contents through departure and return.";
        const string CartWheelLimits = "One archived seed-65 traveler. The guided frontier entry uses earlier knowledge of the field and replans through live actors. An F5 replay restores the same physical fork. Later combat and food rolls may differ.";
        readonly string[] CartWheelChecks = { "wheel_bought", "wheel_cold", "wheel_trim", "wheel_clean_release", "wheel_matched_replay", "wheel_doused", "wheel_unpaid_return", "wheel_doused_replay", "wheel_loss_release", "wheel_stock", "wheel_settled_return" };
        bool CartWheelEvidence => HasYardCapture("wheel-cold") && HasYardCapture("wheel-trim")
            && HasYardCapture("wheel-doused") && HasYardCapture("wheel-loss-choice") && HasYardCapture("wheel-final");
        bool _cartWheel, _wheelDidWork, _wheelRowOffered;
        string _wheelCartId, _wheelBoxId, _wheelSaved, _wheelStop;

        public void InitializeCartWheel(ScenarioContext context)
        {
            _cartWheel=true;
            InitializeCartSetback(context);
        }

        Zone WheelField => Manager.CachedZones.TryGetValue(CartZone,out var zone) ? zone : null;
        Entity WheelOwner(string id) => id==null ? null : WheelField?.GetReadOnlyEntities().SingleOrDefault(e=>e.ID==id);
        Entity WheelCart => WheelOwner(_wheelCartId);
        Entity WheelBox => WheelOwner(_wheelBoxId);
        bool WheelLocked => WheelBox?.GetPart<ContainerPart>()?.IsLocked==true;
        CartHarnessPart WheelHarness => WheelCart?.GetPart<CartHarnessPart>();
        bool? WheelSpent => WheelHarness?.WheelReleased;
        bool WheelLinked => WheelBox!=null && ReferenceEquals(WheelHarness?.Strongbox,WheelBox);
        string WheelCargo() => string.Join(";",WheelBox.GetPart<ContainerPart>().Contents.Select(i=>i.ID+"="+i.BlueprintName+"x"+Units(i)));
        string WheelState() => WheelCart==null ? null : string.Join("|",WheelCart.ID,WheelBox.ID,WheelLocked,WheelCargo(),
            WheelHarness.Cut,WheelHarness.Charred,WheelSpent,WheelLinked,WheelCart.GetPart<DestructiblePart>().HP,WheelCart.GetEffect<BurningEffect>()?.Duration);
        string WheelTraveler() => string.Join("|",Player.ID,Zone.ZoneID,At?.X,At?.Y,Tick,TradeSystem.GetDrams(Player),Stats(Player),Gear(Player));

        void WheelObserve(string stage)
        {
            _observations.Add(new { phase="cart-wheel-field",stage,tick=Tick,zone=Zone.ZoneID,actor=Player.ID,at=At==null?null:At.X+","+At.Y,
                hp=Player.GetStatValue("Hitpoints"),drams=TradeSystem.GetDrams(Player),poison=Player.GetEffect<PoisonedEffect>()?.Duration,
                alive=CartAlive,stop=_wheelStop,cart=_wheelCartId,box=_wheelBoxId,linked=WheelLinked,released=WheelSpent,graph=WheelState(),
                tonic=Packed("HealingTonic"),food=Packed("DriedMeat"),volume=CartFlask?.GetPart<LiquidVesselPart>()?.Volume,
                offcuts=Packed(CartOffcut),bindings=Packed(CartBinding),threats=CartAlive?Threats(Zone).Where(e=>Zone.GetEntityCell(e)?.IsVisible==true)
                    .OrderBy(e=>SpatialQuery.Distance(Zone,Player,e)).Take(5).Select(e=>new { e.ID,e.BlueprintName,at=Zone.GetEntityPosition(e).ToString() }).ToArray():null,
                recent=MessageLog.GetRecent(8).ToArray() });
            WriteReport();
        }
        IEnumerator WheelBank(string label)
        {
            string before=WheelState(),traveler=WheelTraveler();
            yield return CutbankSave();
            string copy=CopyEarnedCheckpoint(label),meta=HydroMetadataPath(copy);File.Copy(HydroMetadataPath(SaveFile()),meta,false);
            var sha=HashFile(copy);var msha=HashFile(meta);var old=Player;
            yield return Reload(old);
            Require(!ReferenceEquals(old,Player) && HashFile(SaveFile())==sha && HashFile(HydroMetadataPath(SaveFile()))==msha
                && WheelState()==before && WheelTraveler()==traveler,"wheel F5/F6 restores exact participant, stock, bag, clock and outcome");
            _wheelSaved=copy;
            _observations.Add(new {phase="wheel-save-pair",label,tick=Tick,hp=Player.GetStatValue("Hitpoints"),save=Path.GetFileName(copy),sha,metadata=Path.GetFileName(meta),metasha=msha});
            WheelObserve(label);yield return Capture(label);
        }

        IEnumerator WheelMedicine(string stage,Entity boxDose=null,string sourceDoseId=null)
        {
            if(!CartAlive)yield break;
            int before=Player.GetStatValue("Hitpoints"),max=Player.GetStat("Hitpoints").Max;
            if(before>=max || boxDose==null && before>29)yield break;
            var item=boxDose ?? CartStock().FirstOrDefault(i=>i.BlueprintName=="HealingTonic") ?? CartStock().FirstOrDefault(i=>i.BlueprintName=="DriedMeat");
            if(item==null)yield break;
            int stock=Packed(item.BlueprintName);string id=item.ID;string stamp=Mark("wheel-treatment-and-incoming-damage-"+stage);
            yield return Paid(ItemAction(item,item.BlueprintName=="HealingTonic"?"ApplyTonic":"Eat"),"local","wheel-medicine-"+stage);
            _observations.Add(new {phase="wheel-carried-treatment",stage,id,item.BlueprintName,before,hpAfter=Player.GetStatValue("Hitpoints"),
                stockBefore=stock,stockAfter=Packed(item.BlueprintName),originalSource=sourceDoseId,usedOriginalOwner=sourceDoseId==null?(bool?)null:id==sourceDoseId,
                incomingDamage=Window(stamp).Where(e=>e.Category=="damage" && e.Kind=="DamageDealt" && e.TargetId==Player.ID).ToArray(),tick=Tick,recent=MessageLog.GetRecent(8).ToArray()});
            if(CartAlive)Require(Packed(item.BlueprintName)==stock-1,"one ordinary earned dose or ration was spent");
        }

        IEnumerator WheelWalk(Func<Cell,bool> goal,string stage)
        {
            int blocked=0;_wheelStop=null;
            for(int n=0;n<105 && CartAlive && !goal(At);n++)
            {
                yield return WheelMedicine(stage);
                if(!CartAlive)break;
                var path=PathTo(goal,clearance:2,requireOpenShoulder:false) ?? PathTo(goal,clearance:0,requireOpenShoulder:false);
                if(path==null || path.Count==0){_wheelStop="No traversable route on "+stage;break;}
                var next=path[0];var closed=Zone.GetOccupiedCells(Player,next.x,next.y).SelectMany(c=>c.Occupants).FirstOrDefault(e=>e.GetPart<DoorPart>()?.IsClosed==true);
                if(closed!=null && closed.GetPart<DoorPart>().CanOperate(Player,Zone))
                {yield return Paid(WorldAction(closed,DoorPart.OpenCommand),"local","wheel-door-"+stage);continue;}
                if(_peatTimberMode!=null) yield return PeatTimberStep(next.x,next.y,stage);
                else yield return Paid(Tap(Direction(next.x-At.X,next.y-At.Y)),"local","wheel-walk-"+stage);
                if(CartAlive && (At.X!=next.x || At.Y!=next.y) && ++blocked>=4){_wheelStop="Four interrupted movement attempts on "+stage;break;}
            }
            if(!CartAlive || !goal(At)) {_wheelStop=_wheelStop??"Traveler fell or reached walking limit on "+stage;WheelObserve(stage);}
        }
        IEnumerator WheelApproach(Entity target,string stage)
        {
            if(target==null || Zone.GetEntityCell(target)==null){_wheelStop="original owner absent on "+stage;yield break;}
            // Working from the side puts both original owners within the traveler's sight.
            yield return WheelWalk(c=>SpatialQuery.DistanceToCell(Zone,target,c.X,c.Y)<=1
                && (target!=WheelCart || SpatialQuery.DistanceToCell(Zone,WheelBox,c.X,c.Y)<=1),stage);
        }

        IEnumerator WheelBorder(bool south,int desiredX,string stage)
        {
            int y=south?Zone.Height-1:0;
            yield return WheelWalk(c=>c.Y==y && Math.Abs(c.X-desiredX)<=1,stage);
            if(!CartAlive)yield break;
            if(_wheelStop!=null)yield return WheelWalk(c=>c.Y==y,stage+"-alternate");
            if(_wheelStop!=null || !CartAlive)yield break;
            yield return WheelMedicine(stage);
            if(!CartAlive)yield break;
            string from=Zone.ZoneID;string start=At.X+","+At.Y;
            yield return Paid(Tap(Direction(0,south?1:-1)),"local","wheel-physical-border-"+stage);
            if(CartAlive && Zone.ZoneID!=(south?CartZone:WorldMap.StartingZoneID))_wheelStop="physical border prevented on "+stage;
            _observations.Add(new {phase="wheel-border",stage,from,start,to=Zone.ZoneID,at=At==null?null:At.X+","+At.Y,tick=Tick,stop=_wheelStop});
        }

        IEnumerator WheelMenu(Entity target,string prefix,string group,string label,bool execute)
        {
            _wheelRowOffered=false;_wheelDidWork=false;
            if(!CartAlive || target==null || Zone.GetEntityCell(target)==null || SpatialQuery.Distance(Zone,Player,target)>1)yield break;
            yield return OpenWorldOwnerMenu(target);
            if(!SillMenu.Any(a=>a.Command.StartsWith(prefix,StringComparison.Ordinal)) && group!=null
                && SillMenu.Any(a=>a.Command==WorldInteractionSystem.ToolGroupPrefix+group))
                yield return MenuAction(WorldInteractionSystem.ToolGroupPrefix+group);
            var row=SillMenu.FirstOrDefault(a=>!a.IsDisabled && a.Command.StartsWith(prefix,StringComparison.Ordinal)
                && (prefix!="TouchTorch|" || a.Command.Contains("|"+_wheelCartId+"|"))
                && (prefix!=WheelRelease || a.Command.StartsWith(WheelRelease+_wheelCartId+"|"+_wheelBoxId+"|",StringComparison.Ordinal)));
            _wheelRowOffered=row!=null;
            _observations.Add(new {phase="wheel-menu",label,tick=Tick,target=target.ID,position=Zone.GetEntityPosition(target).ToString(),prefix,
                available=_wheelRowOffered,rows=SillMenu.Select(a=>new {a.Display,a.Command,a.DisabledReason,a.Hint}).ToArray()});
            yield return Capture(label);
            if(row!=null && execute){yield return Paid(MenuAction(row.Command),"local",label);_wheelDidWork=true;}
            else{yield return Tap(Key.Escape);yield return CloseNormal();}
        }

        IEnumerator WheelReturn(string label)
        {
            var cartAt=WheelField.GetEntityCell(WheelCart);
            yield return WheelBorder(false,cartAt.X,label+"-leave");
            if(!CartAlive || _wheelStop!=null)yield break;
            WheelObserve(label+" in Sill");
            yield return WheelBorder(true,cartAt.X,label+"-return");
            if(CartAlive && _wheelStop==null)yield return WheelApproach(WheelCart,label+"-at-cart");
        }
        IEnumerator WheelTrimBranch()
        {
            var cargo=WheelCargo();int before=Packed(CartOffcut);
            yield return WheelMenu(WheelCart,"CutCartHarness|",null,"wheel-cut-choice",true);
            bool secured=_wheelDidWork && WheelHarness.Cut && !WheelHarness.Charred && WheelCargo()==cargo && Packed(CartOffcut)==before+1;
            Check("wheel_trim",secured && CartAlive);
            if(!CartAlive || !secured)yield break;
            yield return WheelBank("wheel-trim");
            yield return WheelMedicine("clean-release");
            if(!CartAlive)yield break;
            yield return WheelMenu(WheelCart,WheelRelease,null,"wheel-clean-choice",true);
            bool open=CartAlive && _wheelDidWork && WheelLinked && WheelSpent==true && !WheelLocked && WheelCargo()==cargo && WheelHarness.Cut && !WheelHarness.Charred;
            Check("wheel_clean_release",open);
            if(!open)yield break;
            yield return WheelMenu(WheelCart,WheelRelease,null,"wheel-clean-spent",false);
            Require(!_wheelRowOffered,"clean wheel can be used once");
            var leather=CartStock().FirstOrDefault(i=>i.BlueprintName==CartOffcut);
            if(leather!=null)
            {
                int prior=Packed(CartBinding);
                yield return CartMakeBinding(leather);
                if(CartAlive)Require(Packed(CartBinding)==prior+1 && Packed(CartOffcut)==before,"the original clean offcut became one ordinary binding");
            }
            if(CartAlive)yield return WheelBank("wheel-clean-finished");
        }

        IEnumerator WheelBurnBranch()
        {
            if(!CartAlive)yield break;
            var cargo=WheelCargo();int water=CartFlask.GetPart<LiquidVesselPart>().Volume;
            var torch=CartStock().Single(i=>i.BlueprintName=="Torch");
            if(torch.GetPart<PhysicsPart>().Equipped!=Player)
            {
                yield return ItemAction(torch,"equip_auto");
                if(Field(_input.InventoryUI,"_displaceConfirm")!=null)yield return Tap(Key.Enter);
                yield return CloseNormal();
            }
            if(!CartAlive)yield break;
            yield return WheelMedicine("before-flame");if(!CartAlive)yield break;
            yield return WheelMenu(WheelCart,"TouchTorch|",ToolGroups.Ignite,"wheel-ignite",true);
            bool lit=_wheelDidWork && WheelCart.HasEffect<BurningEffect>() && WheelHarness.Charred && !WheelHarness.Cut;
            WheelObserve("original burning cart");
            if(CartAlive && lit)
            {
                yield return WheelMenu(WheelCart,WheelRelease,null,"wheel-burning-refusal",false);
                Require(!_wheelRowOffered,"the burning wheel cannot be handled");
                yield return WheelMenu(WheelCart,"DouseWorld|"+_wheelCartId,ToolGroups.Extinguish,"wheel-douse-choice",true);
            }
            bool doused=CartAlive && lit && _wheelDidWork && !WheelCart.HasEffect<BurningEffect>() && WheelHarness.Charred && !WheelHarness.Cut
                && WheelLinked && WheelSpent==false && WheelLocked && WheelCargo()==cargo && Packed(CartOffcut)==0 && CartFlask.GetPart<LiquidVesselPart>().Volume==water-1;
            Check("wheel_doused",doused);
            if(!doused)yield break;
            yield return WheelBank("wheel-doused");
            string dousedSave=_wheelSaved,dousedHash=HashFile(dousedSave),dousedMeta=HashFile(HydroMetadataPath(dousedSave));
            string dousedGraph=WheelState(),dousedTraveler=WheelTraveler();
            yield return WheelReturn("wheel-unopened");
            bool returned=CartAlive && _wheelStop==null && Zone==WheelField && WheelLocked && WheelCargo()==cargo && WheelHarness.Charred && !WheelHarness.Cut;
            Check("wheel_unpaid_return",returned);
            WheelObserve("left doused cart unreleased; field outcome");
            if(returned)yield return WheelBank("wheel-unopened-return");
            else yield return Capture("wheel-unopened-interruption");
            _wetHurlerLoadingDeath=!CartAlive;
            yield return RestoreAcidFork(dousedSave,dousedHash,dousedMeta);_wetHurlerLoadingDeath=false;_wheelStop=null;
            bool matched=WheelTraveler()==dousedTraveler && WheelState()==dousedGraph && Zone==WheelField;
            Check("wheel_doused_replay",matched);Require(matched,"salvage begins from the same doused traveler, gear, cash, tick and locked cargo");
            yield return WheelMedicine("before-wheel");if(!CartAlive)yield break;
            yield return WheelMenu(WheelCart,WheelRelease,null,"wheel-loss-choice",true);
            bool opened=CartAlive && _wheelDidWork && WheelLinked && WheelSpent==true && !WheelLocked && WheelBox.GetPart<LockPart>()?.IsLocked==false && WheelCargo()==cargo
                && WheelHarness.Charred && !WheelHarness.Cut && Packed(CartOffcut)==0;
            Check("wheel_loss_release",opened);
            if(!opened)yield break;
            yield return WheelApproach(WheelBox,"box");
            if(!CartAlive || _wheelStop!=null)yield break;
            yield return WorldAction(WheelBox,"Examine");yield return CutbankReadAndClose("wheel-open-box-reader");
            _observations.Add(new{phase="wheel-open-box-reader",text=_readerText,box=WheelBox.ID});
            var goods=WheelBox.GetPart<ContainerPart>().Contents.ToArray();
            int coins=goods.Where(e=>e.BlueprintName=="GoldCoin").Sum(Units);
            var quantities=goods.Where(e=>e.BlueprintName!="GoldCoin").GroupBy(e=>e.BlueprintName).ToDictionary(g=>g.Key,g=>g.Sum(Units));
            var supplies=quantities.Keys.ToDictionary(bp=>bp,Packed);
            var owners=goods.Select(i=>new{i.ID,i.BlueprintName,count=Units(i)}).ToArray();
            var tonicBefore=CartStock().Where(e=>e.BlueprintName=="HealingTonic").ToDictionary(e=>e.ID,Units);
            int wallet=TradeSystem.GetDrams(Player);
            if(goods.Length>0)yield return Paid(DistrictTakeCache(WheelBox,goods,"wheel-original-stock"),"local","wheel-take-contents");
            bool custody=CartAlive && goods.Length>0 && WheelCargo()=="" && TradeSystem.GetDrams(Player)==wallet+coins*5
                && quantities.All(q=>Packed(q.Key)==supplies[q.Key]+q.Value);
            _observations.Add(new{phase="wheel-original-withdrawal",owners,coins,dramsBefore=wallet,dramsAfter=TradeSystem.GetDrams(Player),
                itemsAfter=CartStock().Select(i=>new{i.ID,i.BlueprintName,units=Units(i)}).ToArray(),custody});
            Check("wheel_stock",custody);
            if(!custody)yield break;
            bool foundDose=quantities.ContainsKey("HealingTonic");
            WheelObserve(foundDose?"original chest dose received":"actual generated contents; no healing dose");
            if(foundDose)
            {
                var original=goods.First(e=>e.BlueprintName=="HealingTonic");
                var actual=CartStock().FirstOrDefault(e=>e==original) ?? CartStock().FirstOrDefault(e=>e.BlueprintName=="HealingTonic"
                    && (!tonicBefore.TryGetValue(e.ID,out int prior) || Units(e)>prior));
                Require(actual!=null,"original healing stock or its increased receiving stack is present");
                _observations.Add(new{phase="wheel-chest-dose-custody",original=original.ID,recipient=actual.ID,merged=actual!=original,
                    originalAmount=owners.First(e=>e.ID==original.ID).count,qty=Units(actual),fullHealth=Player.GetStatValue("Hitpoints")>=Player.GetStat("Hitpoints").Max});
                yield return WheelMedicine("chest-dose-after-receipt",actual,original.ID);
            }
            if(!CartAlive)yield break;
            yield return WheelBank("wheel-recovered");
            yield return WheelReturn("wheel-paid");
            if(!CartAlive || _wheelStop!=null)yield break;
            yield return WheelMenu(WheelCart,WheelRelease,null,"wheel-final-spent",false);
            bool spent=!_wheelRowOffered && WheelLinked && WheelSpent==true && !WheelLocked && WheelCargo()=="" && WheelHarness.Charred && !WheelHarness.Cut && Packed(CartOffcut)==0;
            yield return WorldAction(WheelCart,"Examine");yield return CutbankReadAndClose("wheel-final-reader");
            _observations.Add(new{phase="wheel-spent-reader",text=_readerText,spent});
            yield return WheelBank("wheel-final");
            Check("wheel_settled_return",spent && !WheelLocked && WheelCargo()=="" && WheelHarness.Charred && !WheelHarness.Cut);
        }

        IEnumerator CartWheelJourney(BootMenuController boot)
        {
            string quick=Path.Combine(_ownedRoot,CartGame,"Quick.sav.gz");
            Require(boot?.IsActive==true && SaveGameService.SaveRootOverride==_ownedRoot && SaveGameService.FlushPendingSaves()
                && File.Exists(Path.Combine(UnityEngine.Application.dataPath,"..",".design-lab-verification"))
                && HashFile(quick)==WheelBoughtHash && HashFile(HydroMetadataPath(quick))==WheelBoughtMeta,"private title Continue from the untouched verified Bought pair");
            yield return Tap(Key.C);
            if(State=="AwaitingTalkDirection")yield return Tap(Key.Escape);
            yield return CloseNormal();_started=true;_connectedOriginalDaggerId="2703";
            bool start=Manager.WorldSeed==65 && Zone.ZoneID==WorldMap.StartingZoneID && Player.ID=="2699" && Tick==2200
                && At.X==59 && At.Y==16 && Player.GetStatValue("Hitpoints")==40 && TradeSystem.GetDrams(Player)==17
                && !DevMode.Enabled && !Manager.CachedZones.ContainsKey(CartZone) && Packed("HealingTonic")==2 && Packed("DriedMeat")==2
                && CartFlask?.GetPart<LiquidVesselPart>()?.Volume==12;
            Check("wheel_bought",start);Require(start,"Bought traveler and previously ungenerated southern field");
            WheelObserve("original Bought in Sill");
            yield return WheelBorder(true,61,"first-generation");
            if(!CartAlive || _wheelStop!=null){WheelObserve("arrival ended");Check("wheel_cold",false);yield break;}
            var carts=Zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="OverturnedCart" && e.HasPart<CartHarnessPart>()).ToArray();
            Require(carts.Length==1,"one genuine freshly placed harness cart");
            var pos=Zone.GetEntityCell(carts[0]);_wheelCartId=carts[0].ID;
            var box=Zone.GetCell(pos.X,pos.Y+1)?.Objects.SingleOrDefault(e=>e.BlueprintName=="StrongBox" && e.HasPart<LockPart>() && e.HasPart<ContainerPart>());
            Require(box!=null,"actual original strongbox immediately south of the new cart");_wheelBoxId=box.ID;
            WheelObserve("identified fresh site");
            yield return WheelApproach(WheelCart,"first-cold-approach");
            if(!CartAlive || _wheelStop!=null){WheelObserve("cold approach ended");Check("wheel_cold",false);yield break;}
            yield return WheelMedicine("arrived");
            if(!CartAlive){Check("wheel_cold",false);yield break;}
            yield return WorldAction(WheelCart,"Examine");yield return CutbankReadAndClose("wheel-cold-reader");
            _observations.Add(new{phase="wheel-cold-reader",text=_readerText});
            yield return WheelMenu(WheelCart,WheelRelease,null,"wheel-fastened",false);
            bool cold=!_wheelRowOffered && WheelLinked && WheelSpent==false && WheelLocked && !WheelHarness.Cut && !WheelHarness.Charred && !WheelCart.HasEffect<BurningEffect>()
                && SpatialQuery.Distance(Zone,Player,WheelCart)<=1 && Packed(CartOffcut)==0 && WheelBox.GetPart<LockPart>().KeyId=="iron";
            Check("wheel_cold",cold);if(!cold)yield break;
            yield return WheelBank("wheel-cold");
            string saved=_wheelSaved,hash=HashFile(saved),mh=HashFile(HydroMetadataPath(saved)),state=WheelState(),traveler=WheelTraveler();
            yield return WheelTrimBranch();WheelObserve("clean fork ended");
            _wetHurlerLoadingDeath=!CartAlive;
            yield return RestoreAcidFork(saved,hash,mh);_wetHurlerLoadingDeath=false;_wheelStop=null;
            bool matched=WheelTraveler()==traveler && WheelState()==state && Zone==WheelField;
            Check("wheel_matched_replay",matched);Require(matched,"exact physical, inventory and clock replay for burning before cutting");
            yield return WheelBurnBranch();WheelObserve("burn-first fork ended");
            if(!CartAlive || _wheelStop!=null)yield return Capture("wheel-field-interruption");
        }
    }
}
