using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using NUnit.Framework;
using WorldZone = CavesOfOoo.Core.Zone;

namespace CavesOfOoo.Tests
{
    // An explicitly selected native experiment, not a guaranteed-green regression.
    // Geometry-assisted player placement is disclosed; generated owners are never
    // moved, replaced, pacified, given goals, or assigned different hearing/speed.
    public sealed partial class DesignLabGeneratedDiversionTests : FiftyWorldFixture
    {
        const int Budget = 16;
        static readonly (int x, int y)[] Directions =
            { (0,-1), (1,-1), (1,0), (1,1), (0,1), (-1,1), (-1,0), (-1,-1) };

        sealed class Candidate
        {
            public string kind, zone, hunter, stair;
            public int ax, ay, sx, sy, lx, ly;
            public List<(int x, int y)> direct, detour;
        }
        sealed class Arm
        {
            public string policy, stop, recoveryStop;
            public bool reached, threw, recovered, returnedWithDagger, savedExact, budgetExceeded;
            public int actions, issuedActions, automaticallySkippedTurns, ticks, hp, accessActions, accessTicks, accessHp, recoveryActions, diversionWaits;
            public string custody;
            public readonly List<object> steps = new List<object>();
        }
        // Observation only; attached after checkpoint load and removed before
        // saving. It also sees scheduler-paid BeginTakeAction vetoes.
        sealed class PaidTurnWitness : Part
        {
            public override string Name=>"DesignLabPaidTurnWitness";
            public int Count;
            public override bool WantEvent(int eventID)=>eventID==GameEvent.GetID("EndTurn");
            public override bool HandleEvent(GameEvent e){if(e.ID=="EndTurn")Count++;return true;}
        }
        // The content fixture loads blueprints/loot, but does not run the normal
        // LoadFactions startup phase. Use that shipped JSON and borrow fresh
        // registry containers so Reset/Initialize cannot clear the caller's data.
        sealed class OrdinaryFactionScope : IDisposable
        {
            readonly List<(FieldInfo field,object original)> borrowed=new List<(FieldInfo,object)>();
            public OrdinaryFactionScope()
            {
                try
                {
                    foreach(string name in new[]{"_factionFeelings","_registeredFactions","_factionData"}) Replace(typeof(FactionManager),name);
                    Replace(typeof(PlayerReputation),"_reputation");
                    FactionManager.Initialize(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,"Resources/Content/Data/Factions.json")));
                }
                catch { Dispose();throw; }
            }
            void Replace(Type type,string name)
            {
                var field=type.GetField(name,BindingFlags.Static|BindingFlags.NonPublic);
                Assert.NotNull(field,"Borrow ordinary faction bootstrap state: "+name);
                borrowed.Add((field,field.GetValue(null)));field.SetValue(null,Activator.CreateInstance(field.FieldType));
            }
            public void Dispose()
            {
                for(int i=borrowed.Count-1;i>=0;i--)borrowed[i].field.SetValue(null,borrowed[i].original);
                borrowed.Clear();
            }
        }
        sealed class Report
        {
            public int seed;
            public string method = "Native generated geometry-assisted stair-cell access experiment; not ascent or uncoached discovery. " +
                "At most three fixed-order ordinary Spread depth12 caves. One pressure encounter and one easy control, selected before replay. " +
                "Shipped Factions.json startup initialization and Classic fallback combat kit; no added hush, consumables, stats, terrain, or creatures. " +
                "Production movement, throw, pickup, scheduler, gas/crop drivers and session save. Narrative/storylet boot is omitted. " +
                "Each arm starts from identical saved bytes, but production load resets Brain.Rng: outcomes are NOT RNG-matched causal evidence. " +
                "Direct and wait use production hazard-weighted paths ignoring temporary creature occupancy; a blocked move stops without melee. " +
                "Detour uses a bounded search over 24 waypoints, not an exhaustive optimal alternative. " +
                "Throw pays one launch then follows the direct route, waiting only if the visible selected hunter physically occupies the next step, at most twice. " +
                "Each arm stops issuing commands at 16 observed paid actions, including optional recovery/return. " +
                "A scheduler call can itself spend a blocked player turn: those turns are counted, and any overshooting arm disqualifies its entire encounter comparison. " +
                "Each selected geometry compares untouched production Window, experimental fixed10, and experimental ceil(1000/listener Speed); " +
                "the only experimental actor configuration override is Window on every active-zone sound hunter. Geometry is selected before overrides. " +
                "Observed utility requires access plus at least two fewer actions or ten more HP than every successful nonthrow alternative, " +
                "without worsening the other metric; if all alternatives fail, reaching the stair qualifies. Losing the dagger remains a disclosed cost.";
            public readonly List<object> screens = new List<object>();
            public readonly List<object> encounters = new List<object>();
            public bool observedAdvantage, observedAlternative, observedExperimentalAdvantage;
        }

        [TestCase(64)]
        [TestCase(65)]
        [Explicit("DL-010 bounded native experiment: negative or absent opportunity is inconclusive, never useful-advantage PASS.")]
        public void GeneratedStairAccessRequiresAnObservedDiversionAdvantage(int seed)
        {
            var report = new Report { seed = seed };
            try
            {
                using var factions = new OrdinaryFactionScope();
                using var scope = new HaulingContentScope();
                scope.Seed(seed);
                Factory = scope.Factory;
                CropSystem.Factory = SeedPart.Factory = HarvestablePart.Factory = MaterialReactionResolver.Factory = Factory;
                Assert.True(Zone.RemoveEntity(Actor));
                Actor = Factory.CreateEntity("Player");
                var build = StartingBuildService.ApplyClassicFallback(Actor, Factory);
                Assert.True(build.Success, string.Join("; ", build.Errors));
                string daggerId = DensityLootTestScope.Gear(Actor).Single(e => e.BlueprintName == "Dagger").ID;
                var manager = OverworldZoneManager.CreateDetached(Factory, seed, true);
                var origin = WorldMap.FromZoneID(WorldMap.StartingZoneID);
                var addresses = (from y in Enumerable.Range(0, WorldMap.Height)
                    from x in Enumerable.Range(0, WorldMap.Width)
                    let id = WorldMap.ToZoneID(x, y, 12)
                    let plan = UndergroundLayoutPlan.Select(seed, id, manager.WorldMap.GetBiome(x,y), manager.WorldMap.GetPOI(x,y), Factory)
                    where plan.IsOrdinaryColumn && plan.SurfaceBiome == BiomeType.Spread && ZoneTierPolicy.TierFor(id) == 5
                    orderby Math.Abs(x-origin.x)+Math.Abs(y-origin.y), y, x
                    select id).Take(3).ToArray();

                var selected = new List<Candidate>();
                foreach (string id in addresses)
                {
                    var zone = manager.GetZone(id);
                    string untouched = GeneratedOwners(zone);
                    var reasons = new Dictionary<string,int>();
                    var examples = new List<object>();
                    var hunters = zone.GetReadOnlyEntities().Where(e => e.HasPart<HuntsBySoundPart>())
                        .OrderBy(e => zone.GetEntityCell(e).Y).ThenBy(e => zone.GetEntityCell(e).X)
                        .ThenBy(e => e.BlueprintName, StringComparer.Ordinal).ToArray();
                    var stairs = zone.GetReadOnlyEntities().Where(e => e.HasPart<StairsUpPart>())
                        .OrderBy(e => zone.GetEntityCell(e).Y).ThenBy(e => zone.GetEntityCell(e).X).ToArray();
                    foreach (string kind in new[] { "pressure", "easy-control" })
                    {
                        if (selected.Any(c => c.kind == kind)) continue;
                        var candidate = Select(zone, hunters, stairs, kind, daggerId, reasons, examples);
                        if (candidate != null) selected.Add(candidate);
                    }
                    Assert.AreEqual(untouched, GeneratedOwners(zone), "Scouting may relocate only the player and compute FOV.");
                    report.screens.Add(new { zone = id, residents = Roster(zone), stairs = stairs.Select(e => new { e.ID, at = At(zone,e) }).ToArray(),
                        rejectionCounts = reasons, rejectionExamples = examples, selected = selected.Where(c => c.zone == id).ToArray() });
                }

                // Preserve the unplayed generated graph. Each encounter setup starts
                // here, so the prior encounter's AI actions cannot alter its control.
                if (selected.Count == 0) Assert.Inconclusive("No qualifying geometry in the reserved three caves; rejected screens are retained.");
                Zone = manager.GetZone(selected[0].zone);
                Assert.True(Zone.AddEntity(Actor, selected[0].ax, selected[0].ay));
                manager.SetActiveZone(Zone);
                Clock = new TurnManager();
                var world = new Entity { BlueprintName = "World" };
                world.SetTag("WorldEntity"); world.AddPart(new GasSystemPart()); world.AddPart(new CropSystemPart());
                TurnManager.World = world;
                byte[] unplayed = Save(manager);

                foreach (var candidate in selected)
                {
                    manager = Restore(unplayed);
                    Assert.True(Zone.RemoveEntity(Actor));
                    Zone = manager.GetZone(candidate.zone);
                    Assert.True(Zone.AddEntity(Actor, candidate.ax, candidate.ay));
                    manager.SetActiveZone(Zone); SettlementRuntime.ActiveZone = Zone;
                    Clock = new TurnManager();
                    foreach (var creature in Zone.GetEntitiesWithTag("Creature"))
                    {
                        Clock.AddEntity(creature);
                        var brain = creature.GetPart<BrainPart>();
                        if (brain == null) continue;
                        brain.CurrentZone = Zone; brain.Rng = new Random();
                        var at = Zone.GetEntityPosition(creature);
                        brain.StartingCellX = at.x; brain.StartingCellY = at.y;
                    }
                    if (!Clock.IsRegistered(Actor)) Clock.AddEntity(Actor);
                    Clock.ProcessUntilPlayerTurn();
                    Observe();
                    var initial = Roster(Zone);
                    byte[] checkpoint = Save(manager);
                    foreach (string hearingPolicy in new[] { "production", "fixed10-experiment", "listener-interval-experiment" })
                    {
                        manager = Restore(checkpoint);
                        var overrides = new List<object>();
                        foreach (var listener in Zone.GetReadOnlyEntities().Where(e=>e.HasPart<HuntsBySoundPart>()))
                        {
                            var hearing=listener.GetPart<HuntsBySoundPart>();int original=hearing.Window;
                            if(hearingPolicy=="fixed10-experiment")hearing.Window=10;
                            if(hearingPolicy=="listener-interval-experiment")hearing.Window=(int)Math.Ceiling(1000d/Math.Max(1,Clock.GetSpeed(listener)));
                            overrides.Add(new{listener.ID,speed=Clock.GetSpeed(listener),original,experimental=hearing.Window});
                        }
                        byte[] policyCheckpoint=Save(manager);
                        string baseline=State(candidate,daggerId);
                        var arms = new List<Arm>();
                        foreach (string policy in new[] { "direct", "wait-two", "detour", "throw-up-to-two-waits" })
                        {
                            manager = Restore(policyCheckpoint);
                            Assert.AreEqual(baseline, State(candidate, daggerId), "Replay begins with the same selected observable state; RNG is not serialized and unobserved goal payloads/NPC energies are not compared.");
                            arms.Add(Replay(manager, candidate, daggerId, policy));
                        }
                        var diversion = arms.Single(a => a.policy == "throw-up-to-two-waits");
                        var alternatives = arms.Where(a => a.policy != diversion.policy).ToArray();
                        bool withinBudget=arms.All(a=>!a.budgetExceeded);
                        bool advantage = withinBudget && diversion.reached && diversion.threw && alternatives.All(a => !a.reached ||
                            diversion.accessActions <= a.accessActions && diversion.accessHp >= a.accessHp &&
                            (diversion.accessActions <= a.accessActions-2 || diversion.accessHp >= a.accessHp+10));
                        bool alternative = withinBudget && alternatives.Any(a => a.reached && (!diversion.reached ||
                            a.accessActions <= diversion.accessActions && a.accessHp >= diversion.accessHp));
                        if(hearingPolicy=="production") { report.observedAdvantage |= advantage; report.observedAlternative |= alternative; }
                        else report.observedExperimentalAdvantage |= advantage;
                        report.encounters.Add(new { candidate, hearingPolicy, overrides, baseline=JsonConvert.DeserializeObject(baseline), initialResidents=initial,
                            arms, observedAdvantage=advantage, observedAlternative=alternative,
                            inference="A bounded observation only; AI RNG resets on load, geometry was supplied, actual ascent/native replay remains required. Experimental Window outcomes do not pass the production usefulness assertion." });
                    }
                }
                if (!report.observedAdvantage)
                    Assert.Inconclusive("Reserved generated encounters show no qualifying diversion advantage. Comparison completed; R2 usefulness remains open.");
                Assert.True(report.observedAlternative, "An observed advantage alone does not establish a contrasting preferable ordinary alternative.");
            }
            finally
            {
                string directory = Path.Combine(Path.GetTempPath(), "coo-dl010-generated-diversion");
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff") + "-seed" + seed + ".json");
                File.WriteAllText(path, JsonConvert.SerializeObject(report, Formatting.Indented));
                TestContext.WriteLine("DL010_R2_REPORT " + path);
            }
        }

        Candidate Select(WorldZone zone, Entity[] hunters, Entity[] stairs, string kind, string daggerId,
            Dictionary<string,int> reasons, List<object> examples)
        {
            foreach (var hunter in hunters)
            foreach (var stair in stairs)
            {
                var h = zone.GetEntityCell(hunter); var s = zone.GetEntityCell(stair);
                if (CombatSystem.IsDeathHandled(hunter) || hunter.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true ||
                    !FactionManager.IsHostile(hunter, Actor) || hunter.GetPart<BrainPart>() is not { Wanders:true, WandersRandomly:true })
                { Reject("hunter-ineligible", h.X, h.Y); continue; }
                foreach (int radius in new[] { 4, 5, 6 })
                foreach (var direction in Directions)
                {
                    int x = h.X + radius*direction.x, y = h.Y + radius*direction.y;
                    if (!Safe(zone, zone.GetCell(x,y))) { Reject("approach-occupied-or-hazardous", x,y); continue; }
                    if (zone.GetReadOnlyEntities().Any(e => e != hunter && e.HasTag("Creature") && FactionManager.IsHostile(e,Actor)
                        && SpatialQuery.DistanceToCell(zone,e,x,y) <= 3)) { Reject("other-hostile-within-three",x,y); continue; }
                    var route = Route(zone,x,y,s.X,s.Y);
                    if (route == null || route.Count < 2 || route.Count > (kind == "pressure" ? 12 : 6))
                    { Reject("stair-route-outside-budget",x,y); continue; }
                    int proximity = route.Min(p => Distance(p.x,p.y,h.X,h.Y));
                    if (kind == "pressure" ? proximity > 1 : proximity < 3)
                    { Reject("wrong-route-pressure",x,y); continue; }
                    Assert.True(zone.AddEntity(Actor,x,y));
                    Zone = zone; Observe();
                    try
                    {
                        if (!h.IsVisible) { Reject("hunter-not-visible",x,y); continue; }
                        var dagger = DensityLootTestScope.Gear(Actor).Single(e => e.ID == daggerId);
                        var landing = Landing(zone,hunter,dagger,route);
                        if (landing == null) { Reject("no-visible-clear-away-landing",x,y); continue; }
                        return new Candidate { kind = kind, zone = zone.ZoneID, hunter = hunter.ID, stair = stair.ID,
                            ax=x, ay=y, sx=s.X, sy=s.Y, lx=landing.X, ly=landing.Y, direct=route,
                            detour=Detour(zone,x,y,s.X,s.Y,h.X,h.Y) };
                    }
                    finally { Assert.True(zone.RemoveEntity(Actor)); }
                }
                void Reject(string reason, int x, int y)
                {
                    reasons.TryGetValue(kind+":"+reason,out int count); reasons[kind+":"+reason] = count+1;
                    if (examples.Count < 40) examples.Add(new { kind, reason, hunter=hunter.ID, stair=stair.ID, x,y,eligibility=HunterEligibility(hunter) });
                }
            }
            return null;
        }

        Cell Landing(WorldZone zone, Entity hunter, Entity dagger, List<(int x,int y)> route)
        {
            var h = zone.GetEntityCell(hunter); var a = zone.GetEntityCell(Actor);
            foreach (int radius in new[] { 3,4,5 })
            foreach (var d in Directions)
            {
                var cell = zone.GetCell(h.X+d.x*radius,h.Y+d.y*radius);
                if (!Safe(zone,cell) || !cell.IsVisible || route.Min(p => Distance(p.x,p.y,cell.X,cell.Y)) < 3 ||
                    Distance(a.X,a.Y,cell.X,cell.Y) > HandlingService.GetThrowRange(Actor,dagger) ||
                    Distance(h.X,h.Y,cell.X,cell.Y) > hunter.GetPart<BrainPart>().SightRadius) continue;
                var trace = ThrowTrajectory.Trace(zone,Actor,dagger,ThrowIntent.Ground(cell.X,cell.Y),HandlingService.GetThrowRange(Actor,dagger),true);
                if (trace.RestCell == cell && trace.HitEntity == null && !trace.BlockedBySolid && !trace.AmbiguousContact && !trace.Uncertain) return cell;
            }
            return null;
        }

        Arm Replay(OverworldZoneManager manager, Candidate c, string daggerId, string policy,
            List<(int x,int y)> directRouteOverride = null)
        {
            var result = new Arm { policy=policy }; int startTick=Clock.TickCount;
            var witness=new PaidTurnWitness();Actor.AddPart(witness);
            result.steps.Add(Step("checkpoint",c,daggerId,0));
            if (policy == "throw-up-to-two-waits" && Ready())
            {
                var dagger=DensityLootTestScope.Gear(Actor).Single(e => e.ID==daggerId); var landing=Zone.GetCell(c.lx,c.ly);
                var trace=ThrowTrajectory.Trace(Zone,Actor,dagger,ThrowIntent.Ground(c.lx,c.ly),HandlingService.GetThrowRange(Actor,dagger),true);
                if (!Safe(Zone,landing) || !landing.IsVisible || trace.RestCell!=landing || trace.HitEntity!=null || trace.BlockedBySolid || trace.Uncertain || trace.AmbiguousContact)
                    result.stop="landing-no-longer-clear-after-natural-startup";
                else
                {
                    var action=InventorySystem.ExecuteCommand(new ThrowItemCommand(dagger,ThrowIntent.Ground(c.lx,c.ly)),Actor,Zone);
                    result.threw=action.ActionCommitted;
                    if (action.ActionCommitted) Pay("throw");
                    if (!action.Success) result.stop="throw-refused-or-partial: "+action.ErrorMessage;
                }
            }
            if (result.stop == null && policy == "wait-two")
                for (int n=0;n<2 && Ready();n++) Pay("wait");
            var route = policy == "detour" ? c.detour : directRouteOverride ?? Route(Zone,ActorCellX(),ActorCellY(),c.sx,c.sy);
            if (result.stop == null && route == null) result.stop="no-planned-route";
            if (result.stop == null) Walk(route,"access");
            result.reached=AtStair();
            result.accessActions=result.actions; result.accessTicks=Clock.TickCount-startTick; result.accessHp=Actor.GetStatValue("Hitpoints");
            if (result.reached) result.stop="stair-cell-reached-alive";
            else if (result.stop == null) result.stop=StopReason();

            int accessActions=result.actions;
            if (result.reached && result.threw && Ready())
            {
                var dagger=Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.ID==daggerId);
                var at=dagger==null ? null : Zone.GetEntityCell(dagger);
                var recovery=at==null ? null : Route(Zone,ActorCellX(),ActorCellY(),at.X,at.Y);
                if (recovery != null) Walk(recovery,"recover");
                if (Ready() && dagger != null && Zone.GetEntityCell(dagger)==Zone.GetEntityCell(Actor))
                {
                    var pickup=InventorySystem.ExecuteCommand(new PickupCommand(dagger),Actor,Zone);
                    if (pickup.Success || pickup.ActionCommitted) Pay("pickup");
                    else result.recoveryStop="pickup-refused: "+pickup.ErrorMessage;
                }
                result.recovered=Owned(daggerId);
                if (result.recovered && Ready()) Walk(Route(Zone,ActorCellX(),ActorCellY(),c.sx,c.sy),"return");
                result.returnedWithDagger=result.recovered && AtStair();
                if (result.recoveryStop==null) result.recoveryStop=result.returnedWithDagger ? "returned-with-original-dagger" : Alive() ? "incomplete-within-shared-budget" : "dead-during-recovery";
            }
            result.recoveryActions=result.actions-accessActions; result.ticks=Clock.TickCount-startTick;
            result.hp=Actor.GetStatValue("Hitpoints"); result.custody=Custody(daggerId);
            result.automaticallySkippedTurns=result.actions-result.issuedActions;
            result.budgetExceeded=result.actions>Budget;
            Assert.True(Actor.RemovePart(witness));
            Assert.AreEqual(1,PhysicalOwners(daggerId).Count(),"Exact original dagger persists once, including abandonment.");
            string before=State(c,daggerId); Restore(Save(manager));
            Assert.AreEqual(before,State(c,daggerId),"The selected observable state survives a real session roundtrip; this is not a complete comparison of goal payloads or NPC energies.");
            result.savedExact=true;
            return result;

            bool Ready() => result.actions<Budget && Alive() && Clock.WaitingForInput && Clock.CurrentActor==Actor
                && Actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true;
            string StopReason()=>!Alive()?"dead":result.actions>=Budget?"action-budget":
                Actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()==true?"status-blocked":"scheduler-not-ready";
            bool AtStair() => Alive() && ActorCellX()==c.sx && ActorCellY()==c.sy && Zone.GetReadOnlyEntities().Any(e=>e.ID==c.stair && e.HasPart<StairsUpPart>());
            void Pay(string action)
            {
                result.issuedActions++; Clock.EndTurn(Actor,Zone); Clock.ProcessUntilPlayerTurn(); Observe();
                result.actions=witness.Count;
                result.steps.Add(Step(action,c,daggerId,result.actions));
            }
            void Walk(List<(int x,int y)> cells,string phase)
            {
                if (cells==null) { if(phase!="access") result.recoveryStop="no-"+phase+"-route"; return; }
                foreach(var cell in cells)
                {
                    // A closed door may consume a turn without relocation. Retry
                    // that same adjacent cell within the shared action budget.
                    while(Ready() && (ActorCellX()!=cell.x || ActorCellY()!=cell.y))
                    {
                        int dx=cell.x-ActorCellX(),dy=cell.y-ActorCellY();
                        if(Math.Abs(dx)>1 || Math.Abs(dy)>1) { Blocked("displaced-from-route"); return; }
                        if(phase=="access" && result.threw && result.diversionWaits<2)
                        {
                            var next=Zone.GetCell(cell.x,cell.y);
                            var visibleBlocker=next.Occupants.FirstOrDefault(e=>e.ID==c.hunter && CombatIntentReadout.IsVisibleActor(e,Zone));
                            if(visibleBlocker!=null && next.BlocksMovement(Actor))
                            { result.diversionWaits++; Pay("wait-for-visible-hunter"); continue; }
                        }
                        var move=MovementSystem.TryMoveDetailed(Actor,Zone,dx,dy);
                        if(!move.Moved && !move.ActionPerformed) { Blocked("blocked-by:"+(move.BlockedBy?.BlueprintName??"terrain")); return; }
                        Pay(phase+"-move");
                    }
                    if(!Ready()) return;
                }
                void Blocked(string why) { if(phase=="access")result.stop=why;else result.recoveryStop=why; }
            }
        }

        List<(int x,int y)> Route(WorldZone zone,int x,int y,int gx,int gy)
        {
            var path=FindPath.Search(zone,x,y,gx,gy,ignoreCreatures:true,actor:Actor);
            if(!path.Usable)return null;
            var result=new List<(int,int)>(); foreach(var step in path.Steps){x+=step.dx;y+=step.dy;result.Add((x,y));} return result;
        }
        List<(int x,int y)> Detour(WorldZone zone,int x,int y,int gx,int gy,int hx,int hy)
        {
            List<(int x,int y)> best=null;
            foreach(int radius in new[]{4,5,6})foreach(var d in Directions)
            {
                int wx=hx+d.x*radius,wy=hy+d.y*radius;
                if(!Safe(zone,zone.GetCell(wx,wy)))continue;
                var first=Route(zone,x,y,wx,wy);var second=Route(zone,wx,wy,gx,gy);
                if(first==null||second==null)continue;
                var route=first.Concat(second).ToList();
                if(route.Count>Budget||route.Any(p=>Distance(p.x,p.y,hx,hy)<3))continue;
                if(best==null||route.Count<best.Count)best=route;
            }
            return best;
        }
        static bool Safe(WorldZone zone,Cell cell) => cell!=null && cell.X>1 && cell.Y>1 && cell.X<WorldZone.Width-2 && cell.Y<WorldZone.Height-2
            && !cell.BlocksMovement() && !cell.Occupants.Any(e=>e.HasTag("Creature")||e.HasPart<LiquidPoolPart>()||e.HasPart<GasPoolPart>()
                ||e.HasPart<TriggerOnStepPart>()||e.HasEffect<BurningEffect>()) && !zone.TileState.Has(cell.X,cell.Y);
        static int Distance(int x,int y,int xx,int yy)=>Math.Max(Math.Abs(x-xx),Math.Abs(y-yy));
        bool Alive()=>Actor.GetStatValue("Hitpoints")>0&&!CombatSystem.IsDeathHandled(Actor)&&Zone.GetEntityCell(Actor)!=null;
        int ActorCellX()=>Zone.GetEntityCell(Actor)?.X??-1;
        int ActorCellY()=>Zone.GetEntityCell(Actor)?.Y??-1;
        void Observe(){if(Alive())FieldOfView.Compute(Zone,ActorCellX(),ActorCellY(),999);}
        static object At(WorldZone zone,Entity e){var cell=e==null?null:zone.GetEntityCell(e);return cell==null?null:new{x=cell.X,y=cell.Y};}
        bool Owned(string id)=>DensityLootTestScope.Gear(Actor).Any(e=>e.ID==id);
        IEnumerable<Entity> PhysicalOwners(string id)=>DensityLootTestScope.Gear(Actor).Concat(Zone.GetReadOnlyEntities())
            .Concat(Zone.GetReadOnlyEntities().SelectMany(DensityLootTestScope.Gear)).Where(e=>e.ID==id).Distinct();
        string Custody(string id)=>Owned(id)?"player":JsonConvert.SerializeObject(PhysicalOwners(id).Select(e=>new{e.ID,at=At(Zone,e),
            heldBy=Zone.GetReadOnlyEntities().Where(owner=>DensityLootTestScope.Gear(owner).Contains(e)).Select(owner=>owner.ID).ToArray()}).ToArray());
        object Roster(WorldZone zone)=>zone.GetReadOnlyEntities().Where(e=>e.HasTag("Creature")&&e!=Actor).OrderBy(e=>e.ID,StringComparer.Ordinal)
            .Select(e=>new{e.ID,e.BlueprintName,at=At(zone,e),hp=e.GetStatValue("Hitpoints"),speed=e.GetStatValue("Speed"),
                target=e.GetPart<BrainPart>()?.Target?.ID,goal=e.GetPart<BrainPart>()?.PeekGoal()?.GetType().Name,goals=e.GetPart<BrainPart>()?.GoalCount,
                hearing=e.GetPart<HuntsBySoundPart>()?.Window,eligibility=HunterEligibility(e)}).ToArray();
        object HunterEligibility(Entity hunter)
        {
            var brain=hunter.GetPart<BrainPart>();string faction=FactionManager.GetFaction(hunter);
            return new{deathHandled=CombatSystem.IsDeathHandled(hunter),actionBlocked=hunter.GetPart<StatusEffectsPart>()?.IsActionBlocked()==true,
                hostile=FactionManager.IsHostile(hunter,Actor),feeling=FactionManager.GetFeeling(hunter,Actor),faction,
                playerReputation=PlayerReputation.Get(faction),factionLoaded=!string.IsNullOrEmpty(faction)&&FactionManager.GetFactionData(faction)!=null,
                brainPresent=brain!=null,wanders=brain?.Wanders,wandersRandomly=brain?.WandersRandomly};
        }
        string GeneratedOwners(WorldZone zone)=>JsonConvert.SerializeObject(zone.GetReadOnlyEntities().Where(e=>e!=Actor).OrderBy(e=>e.ID,StringComparer.Ordinal)
            .Select(e=>new{e.ID,e.BlueprintName,at=At(zone,e),hp=e.GetStatValue("Hitpoints"),speed=e.GetStatValue("Speed"),
                wanders=e.GetPart<BrainPart>()?.Wanders,random=e.GetPart<BrainPart>()?.WandersRandomly,window=e.GetPart<HuntsBySoundPart>()?.Window}));
        object Step(string action,Candidate c,string daggerId,int paid)
        {
            var hunter=Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.ID==c.hunter);var sound=hunter?.GetPart<HuntsBySoundPart>();
            return new{action,paid,tick=Clock.TickCount,energy=Clock.GetEnergy(Actor),hp=Actor.GetStatValue("Hitpoints"),player=At(Zone,Actor),
                hunter=At(Zone,hunter),target=hunter?.GetPart<BrainPart>()?.Target?.ID,goal=hunter?.GetPart<BrainPart>()?.PeekGoal()?.GetType().Name,
                sound=sound==null?null:new{sound.SoundZoneID,sound.SoundX,sound.SoundY,sound.SoundTick,sound.InvestigationRemaining},dagger=Custody(daggerId)};
        }
        string State(Candidate c,string id)=>JsonConvert.SerializeObject(new{state=Step("state",c,id,0),residents=Roster(Zone)});
        byte[] Save(OverworldZoneManager manager)
        {
            using var stream=new MemoryStream();GameSessionState.Capture("dl010-generated-access","lab",manager,Clock,Actor,world:TurnManager.World).Save(new SaveWriter(stream));return stream.ToArray();
        }
        OverworldZoneManager Restore(byte[] bytes)
        {
            using var stream=new MemoryStream(bytes);var state=GameSessionState.Load(new SaveReader(stream,Factory));
            Actor=state.Player;Clock=state.TurnManager;Zone=state.ZoneManager.ActiveZone;TurnManager.World=state.World;
            SettlementRuntime.ActiveZone=Zone;Observe();return state.ZoneManager;
        }
    }
}
