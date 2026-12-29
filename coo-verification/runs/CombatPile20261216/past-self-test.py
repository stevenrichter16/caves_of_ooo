from pathlib import Path
r=Path(__file__).parent
f=Path((r/'owned').read_text().splitlines()[0])
s=f.read_text()
a='''            public override string Name => "ClearOnWake";'''
s=s.replace(a,a+'''
            public bool ClearTick;''')
s=s.replace('''                    ParentEntity.GetPart<StatusEffectsPart>().RemoveEffect<Marker>();''','''                {
                    var effects = ParentEntity.GetPart<StatusEffectsPart>();
                    if (ClearTick) effects.RemoveEffect<TickDamage>();
                    else effects.RemoveEffect<Marker>();
                }''')
i=s.index('        private sealed class Blocker')
s=s[:i]+'''        private sealed class LaterObserver : Effect
        {
            public override string DisplayName => "observer";
            public int Count;
            public override void OnTurnStart(Entity target, GameEvent e) => Count++;
            public override void OnTurnEnd(Entity target, GameEvent e) => Count++;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RemovingTheTickItself_DoesNotRepeatAnEarlierVisit(bool atEnd)
        {
            var zone = new Zone("WakeAndRemove");
            var actor = MakeCreature(zone, 5, 5);
            actor.AddPart(new ClearOnWake { ClearTick = true });
            var observer = new LaterObserver { Duration = 6 };
            Assert.True(actor.ApplyEffect(new AsleepByGasEffect(4)));
            Assert.True(actor.ApplyEffect(new TickDamage { Duration = 6, AtEnd = atEnd, TestZone = zone }));
            Assert.True(actor.ApplyEffect(observer));
            actor.FireEvent(atEnd ? "EndTurn" : "BeginTakeAction");
            Assert.False(actor.HasEffect<TickDamage>());
            Assert.AreEqual(1, observer.Count);
            Assert.AreEqual(199, actor.GetStatValue("Hitpoints"));
        }

'''+s[i:]
f.write_text(s)
