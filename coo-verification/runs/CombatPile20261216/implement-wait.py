from pathlib import Path
import sys
ct,ic,cw=map(Path,sys.argv[1:])
def sub(a,b):
 global s
 assert s.count(a)==1,a
 s=s.replace(a,b)
s=ct.read_text()
sub('        private enum Goal { Point, Edge, Frontier, Reachability }','''        private enum Goal { Point, Edge, Frontier, Reachability }

        // Only a rendered hostile in view earns a specific explanation.
        public enum BlockReason { None, Unsafe, EnemyInSight }''')
sub('''        {
            if (!Ready(zone, actor, out var start)) return EmptyReachability;''','''            => BuildReachable(zone, actor, out _);

        public static ReachabilityMap BuildReachable(Zone zone, Entity actor, out BlockReason reason)
        {
            reason = CheckStart(zone, actor, out var start);
            if (reason != BlockReason.None) return EmptyReachability;''')
sub('''        public static bool HasDanger(Zone zone, Entity actor) => !Ready(zone, actor, out _);

        private static bool Ready(Zone zone, Entity actor, out Cell start)
''','''        public static bool HasDanger(Zone zone, Entity actor) => CheckStart(zone, actor) != BlockReason.None;

        public static BlockReason CheckStart(Zone zone, Entity actor) => CheckStart(zone, actor, out _);

        private static BlockReason CheckStart(Zone zone, Entity actor, out Cell start)
''')
assert s.count('!Ready(zone, actor, out var start)')==3
s=s.replace('!Ready(zone, actor, out var start)','CheckStart(zone, actor, out var start) != BlockReason.None')
a=s.index('        private static BlockReason CheckStart')
b=s.index('            // Scan visible cells',a)
s=s[:a]+s[a:b].replace('return false;', 'return BlockReason.Unsafe;')+s[b:]
sub('''            if (start == null || !SafePlacement(zone, actor, start.X, start.Y)) return BlockReason.Unsafe;''','''            if (start == null) return BlockReason.Unsafe;
            // An unseen hazard must not change the cue for an enemy already in view.
            bool unsafeHere = !SafePlacement(zone, actor, start.X, start.Y);''')
sub('''                        if (FactionManager.IsHostile(other, actor)) return false;
                    }
                }
            return true;''','''                        if (!FactionManager.IsHostile(other, actor)) continue;
                        if (other.HasPart<RenderPart>()) return BlockReason.EnemyInSight;
                        unsafeHere = true;
                    }
                }
            return unsafeHere ? BlockReason.Unsafe : BlockReason.None;''')
ct.write_text(s)
s=ic.read_text()
sub('''            OpenControllerMenu("Wait", new List<(string, Action)> {''','''            var reason = ControllerTravel.CheckStart(CurrentZone, PlayerEntity);
            string hint = reason == ControllerTravel.BlockReason.None ? "stops for danger"
                : reason == ControllerTravel.BlockReason.EnemyInSight ? "enemy in sight" : "unsafe here";
            OpenControllerMenu("Wait", new List<(string, Action)> {''')
for count in [10,100]:
 sub('"Wait '+str(count)+' turns (stops for danger)"','$"Wait '+str(count)+' turns ({hint})"')
sub('''            var reachable = ControllerTravel.BuildReachable(CurrentZone, PlayerEntity);''','''            var reachable = ControllerTravel.BuildReachable(CurrentZone, PlayerEntity, out var reason);
            if (reason != ControllerTravel.BlockReason.None)
            {
                MessageLog.Add(TravelWarning(reason, ControllerTravelMode.Point));
                return;
            }''')
sub('''        private void BeginControllerTravel(ControllerTravelMode mode, int x, int y)
        {
            if (ControllerTravel.HasDanger(CurrentZone, PlayerEntity)) { MessageLog.Add("Not safe to travel or wait automatically here."); return; }''','''        private static string TravelWarning(ControllerTravel.BlockReason reason, ControllerTravelMode mode)
        {
            string why = reason == ControllerTravel.BlockReason.EnemyInSight ? "Enemy in sight." : "Unsafe here.";
            return why + (mode == ControllerTravelMode.Wait ? " Wait one turn at a time." : " Move one step at a time.");
        }

        private void BeginControllerTravel(ControllerTravelMode mode, int x, int y)
        {
            var reason = ControllerTravel.CheckStart(CurrentZone, PlayerEntity);
            if (reason != ControllerTravel.BlockReason.None) { MessageLog.Add(TravelWarning(reason, mode)); return; }''')
sub('''            if (_controllerTravelZone != CurrentZone || _controllerTravelActor != PlayerEntity
                || PlayerEntity.GetStatValue("Hitpoints") < _controllerTravelHp
                || ControllerTravel.HasDanger(CurrentZone, PlayerEntity))
            { CancelControllerTravel("You stop — conditions changed."); return; }
            if (_controllerTravelBudget-- <= 0) { CancelControllerTravel("You stop."); return; }''','''            if (_controllerTravelZone != CurrentZone || _controllerTravelActor != PlayerEntity)
            { CancelControllerTravel("You stop — conditions changed."); return; }
            // Recovery on an earlier turn must not hide a later loss.
            int hp = PlayerEntity.GetStatValue("Hitpoints");
            if (hp < _controllerTravelHp) { CancelControllerTravel("You stop after losing health."); return; }
            _controllerTravelHp = hp;
            var reason = ControllerTravel.CheckStart(CurrentZone, PlayerEntity);
            if (reason != ControllerTravel.BlockReason.None)
            { CancelControllerTravel(TravelWarning(reason, _controllerTravel)); return; }
            if (_controllerTravelBudget-- <= 0)
            { CancelControllerTravel(_controllerTravel == ControllerTravelMode.Wait ? "You finish waiting." : "You stop."); return; }''')
ic.write_text(s)
s=cw.read_text()
sub('''        [Test]
        public void VisibleLivingThreatStopsAllThreePlanningModes()''','''        [Test] public void AVisibleThreatKeepsTheSameCueBesideAnUnseenHazard()
        {
            var zone = KnownZone(); var actor = Actor(zone);
            var enemy = Threat(zone, actor, 9, 5);
            Assert.AreEqual(ControllerTravel.BlockReason.EnemyInSight, ControllerTravel.CheckStart(zone, actor));
            var hidden = Place(zone, 5, 6, new ThermalPart { Temperature = 150, FlameTemperature = 400 });
            var effects = new StatusEffectsPart();
            hidden.AddPart(effects);
            effects.RestoreEffectsForLoad(new System.Collections.Generic.List<Effect> { new SteamEffect() });
            Assert.False(zone.GetCell(5, 6).IsVisible);
            var map = ControllerTravel.BuildReachable(zone, actor, out var reason);
            Assert.AreEqual(ControllerTravel.BlockReason.EnemyInSight, reason);
            Assert.False(map.CanReach(5, 5));
            zone.RemoveEntity(enemy);
            Assert.AreEqual(ControllerTravel.BlockReason.Unsafe, ControllerTravel.CheckStart(zone, actor));
        }

        [Test] public void UnrenderedBlockerDoesNotGetNamedAsAVisibleEnemy()
        {
            var zone = KnownZone(); var actor = Actor(zone);
            var enemy = Place(zone, 9, 5, new BrainPart(), "Creature");
            enemy.GetPart<BrainPart>().PersonalEnemies.Add(actor);
            Know(zone, 9, 5, true);
            Assert.AreEqual(ControllerTravel.BlockReason.Unsafe, ControllerTravel.CheckStart(zone, actor));
            Assert.True(ControllerTravel.HasDanger(zone, actor));
        }

        [Test]
        public void VisibleLivingThreatStopsAllThreePlanningModes()''')
cw.write_text(s)
