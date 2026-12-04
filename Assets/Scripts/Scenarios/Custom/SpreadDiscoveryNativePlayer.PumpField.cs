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
        const string PumpFieldIntent = "Catch the oil displaced from a buried workshop fitting. With both flasks full, bring the same hand pump back to the Causeway and use a chosen outlet for a clay firing.";
        const string PumpFieldLimits = "Guided native replay from one authenticated, unmodified seed-65 save. The driver knows the route and installation sites. Three alternatives fork the same subsequent F5. Wildlife, goods, heat, sight, menus and costs remain live. The resulting measurements apply to this camp.";
        const string FieldBank = "Overworld.19.7.0", FieldBrace = "15194", FieldSurface = "BakeSurfaceClay|";
        string _fieldBed="17259"; int _fieldX=15,_fieldY=19;
        string[] PumpFieldChecks => (_pumpFieldAtCamp ? new[]{"field_camp_continued"} : _pumpFieldResume ? new[]{"field_continued","field_oil_return"} : new[]{"field_source","field_oil_tray","field_oil_carried","field_oil_return"}).Concat(new[]{"field_common","field_dry_reader","field_flask_firing",
            "field_flask_restored","field_west_offer","field_west_outcome","field_cold","field_surface_firing","field_saved"}).ToArray();
        bool PumpFieldEvidence => (_pumpFieldAtCamp ? new[]{"field-camp-continued"} : _pumpFieldResume ? new[]{"field-continued","field-oil-causeway"} : new[]{"field-source","field-oil-tray","pump-oil-carried","field-oil-causeway"}).Concat(new[]{"pump-field-common","field-dry-still-reader-page-0","field-flask-fire",
            "pump-field-flask","field-west-offer","field-west-outcome","field-cold-intake","field-aimed-fire","pump-field-fired"}).All(HasYardCapture);
        bool _pumpField, _pumpFieldResume, _pumpFieldAtCamp;

        public void InitializePumpField(ScenarioContext context,bool resume=false,bool atCamp=false)
        {
            _pumpField = true; _pumpFieldResume=resume; _pumpFieldAtCamp=atCamp;
            InitializeCartSetback(context);
        }

        bool FieldCargo => PumpVessel(PumpMire) is {LiquidId:"oil",Volume:12} && PumpVessel(PumpBrine) is {LiquidId:"brine",Volume:12}
            && PumpBag(_fieldOilHead)?.BlueprintName == "CinderhookAxeHeadComponent" && PumpBag(PumpHandle) != null;
        Entity FieldPool(int x,int y,string type) => Zone.GetCell(x,y)?.Objects.SingleOrDefault(e=>e.BlueprintName==LiquidVesselService.PoolBlueprint
            && e.GetPart<LiquidPoolPart>()?.LiquidId==type);
        int FieldBedUnits => PumpGround(_fieldBed)?.GetPart<LiquidPoolPart>()?.Volume ?? 0;
        float FieldFuel => (PumpGround(PumpLamp) ?? PumpBag(PumpLamp))?.GetPart<FuelPart>()?.FuelMass ?? 0;
        void FieldCheck(string check,bool success,string message)
        {
            Check(check,success);WriteReport();Require(success,message);
        }
        void FieldBill(string arm,int start,int local)
        {
            _observations.Add(new{phase="pump-field-bill",arm,start,end=Tick,elapsed=Tick-start,paidLocal=_localInputs-local,
                position=At.X+","+At.Y,hp=Player.GetStatValue("Hitpoints"),cash=TradeSystem.GetDrams(Player),food=Packed("DriedMeat"),doses=Packed("HealingTonic"),
                torch=PumpLamp,fuel=FieldFuel,bed=_fieldBed,bedUnits=FieldBedUnits,intake=FieldBrace,still=PumpStill,stillCell=Zone.GetEntityPosition(PumpGround(PumpStill)).ToString(),
                clay=CartStock().Where(e=>e.BlueprintName=="FireClay").Select(e=>new{e.ID,units=Units(e)}).ToArray(),
                flasks=new[]{PumpMire,PumpBrine}.Select(id=>new{id,liquid=PumpVessel(id)?.LiquidId,units=PumpVessel(id)?.Volume}).ToArray(),
                pools=Zone.GetReadOnlyEntities().Where(e=>e.BlueprintName==LiquidVesselService.PoolBlueprint && Zone.GetEntityCell(e)?.IsVisible==true
                        && SpatialQuery.Distance(Zone,Player,e)<=4).Select(e=>new{e.ID,cell=Zone.GetEntityPosition(e).ToString(),e.GetPart<LiquidPoolPart>().LiquidId,e.GetPart<LiquidPoolPart>().Volume}).ToArray()});
            PumpLessonObserve(arm);
        }
        IEnumerator FieldSetDown(string id,int x,int y,string label)
        {
            var kit=PumpBag(id);Require(kit!=null,"carried original kit for "+label);
            var row=InventorySystem.GetActions(Player,kit).SingleOrDefault(a=>!a.IsDisabled && a.Name=="SetDownFixture" && a.ActsOnCell(x,y));
            Require(row!=null,"currently offered native set-down for "+label);
            yield return Paid(ItemAction(kit,row.Command),"local",label);
            Require(CartAlive && Zone.GetEntityCell(kit)==Zone.GetCell(x,y),"original kit stands at the selected site");
        }
        IEnumerator FieldTorch(string label)
        {
            var torch=PumpBag(PumpLamp);Require(torch!=null && FieldFuel>=10,"carried viable original torch at "+label);
            int before=Tick;yield return ItemAction(torch,"drop");yield return CloseNormal();
            Require(CartAlive && Zone.GetEntityCell(torch)==At,"original torch on the selected camp floor");
            _observations.Add(new{phase="pump-field-torch",label,before,after=Tick,torch=torch.ID,fuel=FieldFuel,at=At.X+","+At.Y});
        }
        IEnumerator FieldStroke(int x,string label,int expected=60)
        {
            string prefix="PumpLiquid|"+_fieldBed+"|"+x+"|"+(_fieldY-1)+"|";int before=FieldBedUnits;
            yield return PumpLessonOpen(PumpGround(FieldBrace),prefix,WorldMenuLayout.PumpLiquid,label);
            var row=SillMenu.SingleOrDefault(a=>!a.IsDisabled && a.Command?.StartsWith(prefix,StringComparison.Ordinal)==true);
            Require(row!=null && before==expected && FieldPool(x,_fieldY-1,"bog-mire")==null,"original bed and selectable bare outlet");
            yield return Paid(MenuAction(row.Command),"local",label+"-stroke");
            Require(CartAlive && FieldBedUnits==expected-20 && FieldPool(x,_fieldY-1,"bog-mire")?.GetPart<LiquidPoolPart>().Volume==20 && FieldCargo,"twenty mire moved from the source without touching either flask");
        }
        IEnumerator FieldPour(string type,int volume,int x,int y,string label)
        {
            var flask=PumpBag(PumpBrine);var part=flask?.GetPart<LiquidVesselPart>();
            var row=InventorySystem.GetActions(Player,flask).SingleOrDefault(a=>!a.IsDisabled && a.Command?.StartsWith("PourLiquidVessel|",StringComparison.Ordinal)==true && a.ActsOnCell(x,y));
            Require(part?.Volume==volume && part.LiquidId==type && FieldPool(x,y,type)==null && row!=null,"free dry bank and carried liquid for "+label);
            yield return Paid(ItemAction(flask,row.Command),"local",label);
            Require(CartAlive && part.Volume==0 && FieldPool(x,y,type)?.GetPart<LiquidPoolPart>().Volume==volume,"the selectable pour leaves all units on the bank");
        }
        IEnumerator FieldFill(Entity source,string liquid,string label)
        {
            string command="FillLiquidVessel|"+source.ID+"|"+liquid;
            var flask=PumpBag(PumpBrine);
            if(Zone.GetEntityCell(source).Objects.Any(e=>e!=source && (!e.HasTag("Terrain") || e.HasPart<PackableFixturePart>())))
            {
                var row=InventorySystem.GetActions(Player,flask).SingleOrDefault(a=>a.Command==command && !a.IsDisabled);
                Require(row!=null,"the actual carried flask quotes this specific pool under the other visible owner");
                _observations.Add(new{phase="pump-field-pack-fill",label,source=source.ID,flask=flask.ID,row.Display,row.Hint,command,at=Zone.GetEntityPosition(source).ToString()});
                WriteReport();yield return Capture(label+"-site");
                yield return Paid(ItemAction(flask,command),"local",label+"-fill");
            }
            else
            {
                yield return PumpLessonOpen(source,command,ToolGroups.Fill,label);
                var row=SillMenu.SingleOrDefault(a=>a.Command==command && !a.IsDisabled && a.Via?.ID==PumpBrine);
                Require(row!=null,"original empty utility flask can draw from the selected physical owner");
                yield return Paid(MenuAction(row.Command),"local",label+"-fill");
            }
            Require(CartAlive && PumpVessel(PumpBrine).LiquidId==liquid && PumpVessel(PumpBrine).Volume==12,"the original flask holds twelve units");
        }
        IEnumerator FieldFire(Entity pool,string label)
        {
            int clay=Packed("FireClay"),bedBefore=FieldBedUnits;float fuel=FieldFuel;
            yield return PumpLessonOpen(PumpGround(PumpStill),FieldSurface,WorldMenuLayout.Process,label);
            var row=SillMenu.SingleOrDefault(a=>!a.IsDisabled && a.Command?.StartsWith(FieldSurface,StringComparison.Ordinal)==true);
            Require(row!=null && pool?.GetPart<LiquidPoolPart>().Volume==20,"installed still offers its one real twenty-unit surface source");
            yield return Paid(MenuAction(row.Command),"local",label+"-bake");
            _observations.Add(new{phase="pump-field-firing",label,source=pool.ID,fuelBefore=fuel,fuelAfter=FieldFuel,clayBefore=clay,clayAfter=Packed("FireClay")});
            Require(CartAlive && FieldCargo && FieldBedUnits==bedBefore && PumpGround(pool.ID)?.GetPart<LiquidPoolPart>().Volume==12 && Packed("FireClay")==clay+1
                && fuel-FieldFuel>=9.99f && fuel-FieldFuel<12,"eight physical mire and ten fuel plus any ordinary burn supplied one carried clay");
        }

        IEnumerator FieldFlaskArm()
        {
            int start=Tick,local=_localInputs,clay=Packed("FireClay");
            yield return FieldPour("brine",12,_fieldX+1,_fieldY,"field-park-brine");
            string deposit=FieldPool(_fieldX+1,_fieldY,"brine").ID;
            yield return PumpLessonWalk(c=>c.X==_fieldX+1 && c.Y==_fieldY-1,"draw-unpumped-bed");
            yield return FieldFill(PumpGround(_fieldBed),"bog-mire","field-hand-draw");
            var still=PumpGround(PumpStill);
            if(SpatialQuery.Distance(Zone,Player,still)>1)
                yield return PumpLessonWalk(c=>SpatialQuery.DistanceToCell(Zone,still,c.X,c.Y)<=1,"within-still-reach");
            yield return FieldTorch("hand-carry");
            yield return PumpLessonOpen(PumpGround(PumpStill),"BakeClay|",WorldMenuLayout.Process,"field-flask-fire");
            var row=SillMenu.SingleOrDefault(a=>!a.IsDisabled && a.Command=="BakeClay|"+PumpBrine+"|12");
            Require(row!=null,"hand-carried mire can fire in the original still");
            float fuel=FieldFuel;yield return Paid(MenuAction(row.Command),"local","field-ordinary-flask-bake");
            FieldCheck("field_flask_firing",CartAlive && FieldBedUnits==48 && PumpVessel(PumpBrine) is {LiquidId:"bog-mire",Volume:4}
                && PumpVessel(PumpMire) is {LiquidId:"oil",Volume:12} && PumpGround(deposit)?.GetPart<LiquidPoolPart>().Volume==12 && Packed("FireClay")==clay+1
                && fuel-FieldFuel>=9.99f,"ordinary hand-flask firing keeps the oil and all parked brine");
            var positions=new[]{(At.X+1,At.Y),(At.X+1,At.Y+1),(At.X-1,At.Y+1),(At.X,At.Y+1),(At.X-1,At.Y),(At.X,At.Y-1),(At.X+1,At.Y-1),(At.X-1,At.Y-1)};
            var pours=InventorySystem.GetActions(Player,PumpBag(PumpBrine)).Where(a=>!a.IsDisabled && a.Command?.StartsWith("PourLiquidVessel|",StringComparison.Ordinal)==true).ToArray();
            var reserve=positions.Select(t=>Zone.GetCell(t.Item1,t.Item2)).FirstOrDefault(c=>c?.IsVisible==true && c.Objects.All(e=>e.HasTag("Terrain") && !e.HasPart<LiquidPoolPart>())
                && !PlacementCheck.Hazard(Zone,c) && pours.Any(a=>a.ActsOnCell(c.X,c.Y)));
            Require(reserve!=null,"an actual offered clear square to keep the last four mire");
            yield return FieldPour("bog-mire",4,reserve.X,reserve.Y,"field-park-leftover-mire");
            string remainder=FieldPool(reserve.X,reserve.Y,"bog-mire").ID;
            var brinePool=PumpGround(deposit);
            if(SpatialQuery.Distance(Zone,Player,brinePool)>1)
                yield return PumpLessonWalk(c=>SpatialQuery.DistanceToCell(Zone,brinePool,c.X,c.Y)<=1,"recover-parked-brine");
            yield return FieldFill(PumpGround(deposit),"brine","field-recover-brine");
            yield return PumpLessonBank("pump-field-flask");
            FieldCheck("field_flask_restored",FieldCargo && FieldBedUnits==48 && PumpGround(deposit)==null && PumpGround(remainder)?.GetPart<LiquidPoolPart>().Volume==4
                && Packed("FireClay")==clay+1,"oil and recovered brine in the original flasks after a genuine hand firing and reload");
            FieldBill("hand flask and recover both loads",start,local);
        }

        IEnumerator FieldMoveArm()
        {
            int start=Tick,local=_localInputs;
            var brace=PumpGround(FieldBrace);var westCell=Zone.GetCell(_fieldX-1,_fieldY-1);
            string sourcePrefix="PumpLiquid|"+_fieldBed+"|",westPrefix=sourcePrefix+westCell.X+"|"+westCell.Y+"|";
            bool WestOffered() => SillMenu.Any(a=>!a.IsDisabled && a.Command?.StartsWith(westPrefix,StringComparison.Ordinal)==true);
            string[] VisibleOccupants(Cell c) => c.IsVisible ? c.Occupants.Where(e=>!e.HasTag("Terrain"))
                .Select(e=>e.ID+" "+e.BlueprintName).ToArray() : Array.Empty<string>();
            yield return PumpLessonOpen(brace,westPrefix,WorldMenuLayout.PumpLiquid,"field-west-offer");
            bool initiallyWest=WestOffered();var initialRows=SillMenu.Where(a=>!a.IsDisabled && a.Command?.StartsWith(sourcePrefix,StringComparison.Ordinal)==true).Select(a=>a.Command).ToArray();
            var occupants=VisibleOccupants(westCell);
            _observations.Add(new{phase="pump-field-west-availability",stage="untouched matched fork",tick=Tick,westOffered=initiallyWest,cell=westCell.X+","+westCell.Y,occupants,initialRows});
            FieldCheck("field_west_offer",FieldCargo && FieldBedUnits==60 && Tick==start && initialRows.Length>0 && (initiallyWest || occupants.Length>0),
                "the native pump choices and the actual occupied or available west square at the unchanged camp");
            yield return CloseNormal();
            if(!initiallyWest)
            {
                yield return Paid(Tap(Key.Period),"local","field-watch-west-outlet-one-turn");
                if(!CartAlive){PumpLessonObserve("fell waiting for west outlet");yield return Capture("field-west-outcome");yield break;}
                yield return PumpLessonOpen(brace,westPrefix,WorldMenuLayout.PumpLiquid,"field-west-after-wait");
                bool open=WestOffered();
                _observations.Add(new{phase="pump-field-west-availability",stage="after one real wait",tick=Tick,westOffered=open,cell=westCell.X+","+westCell.Y,occupants=VisibleOccupants(westCell),
                    hp=Player.GetStatValue("Hitpoints"),rows=SillMenu.Select(a=>new{a.Display,a.Command,a.DisabledReason}).ToArray()});
                yield return CloseNormal();
                if(!open)
                {
                    FieldCheck("field_west_outcome",Tick>start && FieldBedUnits==60 && FieldPool(_fieldX-1,_fieldY-1,"bog-mire")==null && FieldCargo,
                        "the west stroke was still unavailable after a paid waiting turn; supplies were retained");
                    FieldBill("west outlet remained unavailable",start,local);yield return Capture("field-west-outcome");yield break;
                }
            }
            yield return FieldStroke(_fieldX-1,"field-aim-west");yield return FieldTorch("west outlet");
            var still=PumpGround(PumpStill);var source=FieldPool(_fieldX-1,_fieldY-1,"bog-mire");int seen=Tick;
            yield return PumpLessonOpen(still,FieldSurface,WorldMenuLayout.Process,"field-wrong-outlet");
            bool usable=SillMenu.Any(a=>!a.IsDisabled && a.Command?.StartsWith(FieldSurface,StringComparison.Ordinal)==true);
            yield return CloseNormal();
            Require(!usable && Tick==seen && FieldBedUnits==40 && source.GetPart<LiquidPoolPart>().Volume==20 && FieldFuel>=10
                && Zone.GetEntityPosition(still)==(_fieldX+1,_fieldY),"a hot still cannot draw from the physically distant west outlet");
            var targets=new[]{(X:_fieldX-1,Y:_fieldY),(X:_fieldX-2,Y:_fieldY-1),(X:_fieldX-1,Y:_fieldY-2),(X:_fieldX,Y:_fieldY-1)};
            var reasons=targets.Select(t=>new{t.X,t.Y,offered=HeldFixtureActions.CanMoveTo(Player,still,Zone,t.X,t.Y,out var reason),reason}).ToArray();
            yield return PumpLessonOpen(still,HeldFixtureActions.PickMovePrefix,WorldMenuLayout.ManageStill,"field-moving-options");
            _observations.Add(new{phase="pump-field-move-choices",outlet=source.ID,reasons,original=Zone.GetEntityPosition(still).ToString()});
            yield return CloseNormal();
            Require(reasons.All(r=>!r.offered),"a newly spilled pool leaves no legal cardinal site for moving this still against the spill");
            string eastPrefix=sourcePrefix+(_fieldX+1)+"|"+(_fieldY-1)+"|";
            yield return PumpLessonOpen(brace,eastPrefix,WorldMenuLayout.PumpLiquid,"field-correction-choices");
            bool canCorrect=SillMenu.Any(a=>!a.IsDisabled && a.Command?.StartsWith(eastPrefix,StringComparison.Ordinal)==true);
            yield return CloseNormal();
            if(!canCorrect)
            {
                FieldCheck("field_west_outcome",FieldBedUnits==40 && source.GetPart<LiquidPoolPart>().Volume==20 && FieldCargo,
                    "the wrong stroke succeeded and the physical counter-aim was unavailable");
                FieldBill("misplaced dose; correction unavailable",start,local);yield return Capture("field-west-outcome");yield break;
            }
            yield return FieldStroke(_fieldX+1,"field-corrected-stroke",40);
            var east=FieldPool(_fieldX+1,_fieldY-1,"bog-mire");
            yield return FieldFire(east,"field-reaimed-fire");
            FieldCheck("field_west_outcome",Zone.GetEntityPosition(still)==(_fieldX+1,_fieldY) && source.GetPart<LiquidPoolPart>().Volume==20
                && east.GetPart<LiquidPoolPart>().Volume==12 && FieldBedUnits==20 && FieldCargo,"a second stroke rescued the firing and left the first twenty on the far bank");
            FieldBill("wrong outlet then second stroke",start,local);yield return Capture("field-west-outcome");
        }

        IEnumerator FieldAimedArm()
        {
            int start=Tick,local=_localInputs,clay=Packed("FireClay");
            yield return FieldStroke(_fieldX+1,"field-aim-east");
            var still=PumpGround(PumpStill);var source=FieldPool(_fieldX+1,_fieldY-1,"bog-mire");string id=source.ID;
            yield return WorldAction(still,"Examine");yield return CutbankReadAndClose("field-cold-still-reader");
            _observations.Add(new{phase="pump-field-reader",stage="cold east outlet",tick=Tick,text=_readerText});
            int before=Tick;
            yield return PumpLessonOpen(still,FieldSurface,WorldMenuLayout.Process,"field-cold-intake");
            bool disabled=SillMenu.Any(a=>a.IsDisabled && a.Display?.IndexOf("surface mire",StringComparison.OrdinalIgnoreCase)>=0);
            bool enabled=SillMenu.Any(a=>!a.IsDisabled && a.Command?.StartsWith(FieldSurface,StringComparison.Ordinal)==true);
            yield return CloseNormal();
            FieldCheck("field_cold",disabled && !enabled && Tick==before && source.GetPart<LiquidPoolPart>().Volume==20 && PumpBag(PumpLamp)!=null,
                "the cold intake discloses why its real adjacent surface dose cannot yet fire");
            yield return FieldTorch("aimed outlet");yield return FieldFire(source,"field-aimed-fire");
            FieldCheck("field_surface_firing",FieldCargo && Packed("FireClay")==clay+1 && PumpGround(id)?.GetPart<LiquidPoolPart>().Volume==12,
                "learned positioning supplied a real firing while both loads stayed carried");
            yield return PumpLessonBank("pump-field-fired");
            FieldCheck("field_saved",FieldCargo && Zone.GetEntityPosition(PumpGround(PumpStill))==(_fieldX+1,_fieldY) && FieldBedUnits==40
                && PumpGround(id)?.GetPart<LiquidPoolPart>().Volume==12 && Packed("FireClay")==clay+1 && PumpGround(PumpLamp)!=null,"charged stock, clay, laid still and both carried flasks survive the final F5/F6");
            FieldBill("east outlet to original still",start,local);
        }

        IEnumerator FieldCamp()
        {
            var brace=PumpBag(FieldBrace);var still=PumpBag(PumpStill);
            var braceSpec=PackableFixtureRegistry.Get(brace.GetPart<PackableFixturePart>().Kind).Spec;
            var stillSpec=PackableFixtureRegistry.Get(still.GetPart<PackableFixturePart>().Kind).Spec;
            var batch=new PlacementCheck.PlacementBatch(Manager,Zone);
            var start=At;
            // A guided survey chooses several plausible south banks on this actual map. Menus and
            // visible cells decide placement again after the traveler arrives and the wildlife moves.
            var candidates=Zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="MirePool" && e.GetPart<LiquidPoolPart>() is {Volume:60,LiquidId:"bog-mire"})
                .Select(e=>(Pool:e,Pos:Zone.GetEntityPosition(e))).Where(q=>q.Pos.x>3 && q.Pos.x<Zone.Width-3 && q.Pos.y<Zone.Height-4)
                .Where(q=>batch.Evaluate(q.Pos.x,q.Pos.y+1,braceSpec,brace).Ok && batch.Evaluate(q.Pos.x+1,q.Pos.y+2,stillSpec,still).Ok
                    && new[]{(q.Pos.x,q.Pos.y+2),(q.Pos.x-1,q.Pos.y+1),(q.Pos.x+1,q.Pos.y+1),(q.Pos.x-1,q.Pos.y+3),(q.Pos.x-1,q.Pos.y+2)}.All(t=>
                        Zone.GetCell(t.Item1,t.Item2).IsPassable() && !PlacementCheck.Hazard(Zone,Zone.GetCell(t.Item1,t.Item2))))
                .OrderBy(q=>Math.Max(Math.Abs(q.Pos.x-start.X),Math.Abs(q.Pos.y+2-start.Y)))
                .ThenBy(q=>Math.Abs(q.Pos.x-start.X)+Math.Abs(q.Pos.y+2-start.Y)).Take(10).ToArray();
            _observations.Add(new{phase="pump-field-guided-bank-survey",start=start.X+","+start.Y,candidates=candidates.Select(q=>new{id=q.Pool.ID,x=q.Pos.x,y=q.Pos.y}).ToArray()});
            WriteReport();
            foreach(var q in candidates)
            {
                int x=q.Pos.x,y=q.Pos.y+2;
                yield return WheelWalk(c=>c.X==x && c.Y==y,"select-real-bank");
                if(!CartAlive)yield break;
                if(_wheelStop!=null)continue;
                var layStill=InventorySystem.GetActions(Player,still).Where(a=>a.Name=="SetDownFixture" && !a.IsDisabled).ToArray();
                var layBrace=InventorySystem.GetActions(Player,brace).Where(a=>a.Name=="SetDownFixture" && !a.IsDisabled).ToArray();
                _observations.Add(new{phase="pump-field-on-site-placement",x,y,original=q.Pool.ID,still=layStill.Select(a=>a.Command).ToArray(),brace=layBrace.Select(a=>a.Command).ToArray(),
                    standing=Zone.GetCell(x+1,y).Objects.Select(e=>e.BlueprintName+" "+e.ID).ToArray(),neighbors=new[]{Zone.GetCell(x,y),Zone.GetCell(x+2,y),Zone.GetCell(x+1,y-1),Zone.GetCell(x+1,y+1)}.Select(c=>c.X+","+c.Y+" hazard="+PlacementCheck.Hazard(Zone,c)).ToArray()});
                WriteReport();
                if(!layStill.Any(a=>a.ActsOnCell(x+1,y)) || !layBrace.Any(a=>a.ActsOnCell(x,y-1)))continue;
                _fieldX=x;_fieldY=y;_fieldBed=q.Pool.ID;
                // Place the still while its dry site is known to be open. Gathering the native intake menu
                // again pays attention to any animal which entered the bank during that action.
                yield return FieldSetDown(PumpStill,x+1,y,"field-lay-still");
                var next=InventorySystem.GetActions(Player,brace).SingleOrDefault(a=>a.Name=="SetDownFixture" && !a.IsDisabled && a.ActsOnCell(x,y-1));
                if(next!=null){yield return FieldSetDown(FieldBrace,x,y-1,"field-lay-intake");yield break;}
                string take="TakeUp|"+FieldBank+"|"+PumpStill;
                yield return PumpLessonOpen(still,take,WorldMenuLayout.ManageStill,"field-unusable-bank-"+x+"-"+y);
                yield return Paid(MenuAction(take),"local","recover-still-from-interrupted-installation");
            }
            PumpLessonObserve("no usable camp after field survey");
            Require(false,"a legal matched still and pump camp on the live Causeway");
        }

        IEnumerator FieldIndependentArm(IEnumerator arm,string label)
        {
            // Each arm has independent required checks. A real interruption or an unexpected
            // failure remains incomplete and visible without discarding the other branch's F5.
            var stack=new System.Collections.Generic.Stack<IEnumerator>();stack.Push(arm);
            try
            {
                while(stack.Count>0)
                {
                    var top=stack.Peek();object next=null;bool moved=false;Exception error=null;
                    try{moved=top.MoveNext();if(moved)next=top.Current;}catch(Exception ex){error=ex;}
                    if(error!=null)
                    {
                        _observations.Add(new{phase="pump-field-arm-ended",label,tick=Tick,at=At?.X+","+At?.Y,hp=Player.GetStatValue("Hitpoints"),error=error.ToString()});
                        _notes.Add(label+" ended: "+error.Message);Check("field_interrupted_"+label,false);WriteReport();yield return Capture("field-interrupted-"+label);break;
                    }
                    if(!moved){(stack.Pop() as IDisposable)?.Dispose();continue;}
                    if(next is IEnumerator child){stack.Push(child);continue;}
                    yield return next;
                }
            }
            finally{while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();}
            if(CartAlive)yield return CloseNormal();
            else _wetHurlerLoadingDeath=true;
        }

        IEnumerator PumpFieldJourney(BootMenuController boot)
        {
            string quick=Path.Combine(_ownedRoot,CartGame,"Quick.sav.gz");
            Require(boot?.IsActive==true && SaveGameService.SaveRootOverride==_ownedRoot && SaveGameService.FlushPendingSaves()
                && File.Exists(Path.Combine(UnityEngine.Application.dataPath,"..",".design-lab-verification"))
                && HashFile(quick)==(_pumpFieldAtCamp?"a9f717174ba6b4ad9943fa72b69a6735b3cb29e933f8e4cdaae8ac34a6da2bb8":_pumpFieldResume?"abd909f9d8ac0644ab505e03c68fe6f6a5bf1cb0b2186bdb1b0bca2c581a1bad":"bfb7996b76bdb1e062af6fd66d596a8277e8359686e29b43621d03b906c790b6")
                && HashFile(HydroMetadataPath(quick))==(_pumpFieldAtCamp?"450e474e9cd29c889335fc480fb7e265143bed0345552eb1dc4da50eb82d25a0":_pumpFieldResume?"d7d1d06216fc0fd28e7cf6a187cbfda2fb6be0c6b67c451a33201a1475c451c4":"5c9a3d7a6661f7905c28bdc22399c7d96ab5b1f2013c7c5a0ca6abdf801e944e"),"title Continue from the authenticated original arrival or genuine later workshop F5");
            yield return Tap(Key.C);if(State=="AwaitingTalkDirection")yield return Tap(Key.Escape);yield return CloseNormal();
            _started=true;_connectedOriginalDaggerId="2703";
            if(_pumpFieldAtCamp)
            {
                _fieldX=40;_fieldY=11;_fieldBed="16185";_fieldOilHead="20437";_fieldOilTray="20436";_fieldOilOutlet="20570";
                FieldCheck("field_camp_continued",!DevMode.Enabled && Zone.ZoneID==FieldBank && Manager.WorldSeed==65 && Player.ID==PumpActor
                    && Tick==6490 && At.X==_fieldX && At.Y==_fieldY && Player.GetStatValue("Hitpoints")==33 && TradeSystem.GetDrams(Player)==17
                    && FieldCargo && FieldBedUnits==60 && PumpBag(PumpLamp)!=null && Packed("DriedMeat")==1,"same native earned prepared camp F5, head, liquids, clock and supplies");
                PumpLessonObserve("title Continued from the intact pre-stroke camp");yield return Capture("field-camp-continued");
            }
            else if(_pumpFieldResume)
            {
                _fieldOilHead="20437";_fieldOilTray="20436";_fieldOilOutlet="20570";
                FieldCheck("field_continued",!DevMode.Enabled && Zone.ZoneID==PumpTown && Manager.WorldSeed==65 && Player.ID==PumpActor && At.X==58 && At.Y==6 && Tick==6180
                    && Player.GetStatValue("Hitpoints")==33 && TradeSystem.GetDrams(Player)==17 && FieldOilCargo() && PumpBag(FieldBrace)!=null
                    && PumpGround(_fieldOilTray)?.GetPart<ContainedLiquidSourcePart>()?.Volume==0 && PumpGround(_fieldOilOutlet)==null,"exact genuine Cinderhold field checkpoint and original salvaged head/oil");
                FieldOilRecord("title Continue from banked workshop firing predecessor");yield return Capture("field-continued");
                yield return WetHurlerUntilDeath(TravelSurface(FieldBank),Player);
                Check("field_oil_return",CartAlive && Zone.ZoneID==FieldBank && FieldOilCargo());yield return Capture("field-oil-causeway");
            }
            else
            {
            FieldCheck("field_source",!DevMode.Enabled && Tick==5270 && Manager.WorldSeed==65 && Zone.ZoneID==FieldBank && At.X==40 && At.Y==12 && Player.ID==PumpActor
                && Player.GetStatValue("Hitpoints")==17 && TradeSystem.GetDrams(Player)==17 && Packed("DriedMeat")==2
                && PumpBag(PumpHandle)!=null && PumpBag(FieldBrace)!=null && PumpBag(PumpStill)!=null && PumpBag(PumpLamp)!=null
                && PumpVessel(PumpMire)?.Volume==0 && PumpVessel(PumpBrine) is {Volume:12,LiquidId:"brine"} && !Manager.CachedZones.ContainsKey(PumpTown)
                && FieldBedUnits==60 && !Zone.GetReadOnlyEntities().Any(e=>e.BlueprintName=="AuditSightScreen"),"unchanged earned traveler and equipment before the first workshop visit");
            PumpLessonObserve("unaltered t5270 title Continue");yield return Capture("field-source");
            yield return PumpFieldOilJourney();
            }
            if(_pumpFieldAtCamp)
            {
                // Keep the actual inherited F5 bytes for each F6. A fresh F5 would timestamp the sidecar anew.
                string copy=CopyEarnedCheckpoint("pump-field-common"),sidecar=HydroMetadataPath(copy);
                File.Copy(HydroMetadataPath(quick),sidecar,false);
                _pumpLessonSave=copy;
                _observations.Add(new{phase="pump-field-inherited-save",label="pump-field-common",tick=Tick,hp=Player.GetStatValue("Hitpoints"),
                    save=Path.GetFileName(copy),sha=HashFile(copy),metadata=Path.GetFileName(sidecar),metasha=HashFile(sidecar)});
                PumpLessonObserve("matched camp inherited unchanged");yield return Capture("pump-field-common");
            }
            else
            {
            if(!CartAlive || Zone.ZoneID!=FieldBank || !FieldOilCargo()){PumpLessonObserve("workshop round trip interrupted");yield break;}
            yield return FieldCamp();
            if(!CartAlive){PumpLessonObserve("fell approaching the shore");yield break;}
            yield return PumpLessonBank("pump-field-common");
            }
            string common=_pumpLessonSave,sha=HashFile(common),meta=HashFile(HydroMetadataPath(common)),signature=PumpHistory();
            FieldCheck("field_common",FieldCargo && PumpBag(PumpLamp)!=null && FieldFuel>=10 && FieldBedUnits==60 && PumpPoolAt(_fieldX-1,_fieldY-1)==0 && PumpPoolAt(_fieldX+1,_fieldY-1)==0
                && CartStock().Count(e=>e.HasPart<LiquidVesselPart>())==2 && Zone.GetEntityPosition(PumpGround(FieldBrace))==(_fieldX,_fieldY-1)
                && Zone.GetEntityPosition(PumpGround(PumpStill))==(_fieldX+1,_fieldY),"same camp, two full liquid flasks, packed flame and unpumped sixty-unit bed");
            int readTick=Tick,readEnergy=Energy;
            yield return WorldAction(PumpGround(PumpStill),"Examine");
            yield return CutbankReadAndClose("field-dry-still-reader");
            string words=string.Join(" ",_readerText.Split((char[])null,StringSplitOptions.RemoveEmptyEntries));
            _observations.Add(new{phase="pump-field-reader",stage="dry camp before any stroke",tick=Tick,still=PumpStill,bed=_fieldBed,bedUnits=FieldBedUnits,
                nearOutlet=PumpPoolAt(_fieldX+1,_fieldY-1),farOutlet=PumpPoolAt(_fieldX-1,_fieldY-1),text=_readerText});
            FieldCheck("field_dry_reader",Tick==readTick && Energy==readEnergy && FieldBedUnits==60 && FieldCargo
                && words.IndexOf("four sides",StringComparison.OrdinalIgnoreCase)>=0 && words.IndexOf("pump",StringComparison.OrdinalIgnoreCase)<0,
                "before any stroke the actual dry still reader describes its four-sided intake without prescribing the pump");
            // Record the proposed learned use first so a dangerous longer fallback cannot erase its result.
            yield return FieldAimedArm();
            string fired=_pumpLessonSave,firedSha=HashFile(fired),firedMeta=HashFile(HydroMetadataPath(fired));
            yield return RestoreAcidFork(common,sha,meta);Require(PumpHistory()==signature,"identical common instant for the ordinary flask route");
            yield return FieldIndependentArm(FieldFlaskArm(),"hand-flask");
            yield return RestoreAcidFork(common,sha,meta);_wetHurlerLoadingDeath=false;
            Require(PumpHistory()==signature,"identical common instant for the poorly aimed route");
            yield return FieldIndependentArm(FieldMoveArm(),"west-outlet");
            yield return RestoreAcidFork(fired,firedSha,firedMeta);PumpLessonObserve("final aimed firing restored");
        }
    }
}
