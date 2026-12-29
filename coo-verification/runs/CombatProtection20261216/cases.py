from pathlib import Path
import sys
p=Path(sys.argv[1]);s=p.read_text()
def rep(a,b):
 global s
 assert a in s,a
 s=s.replace(a,b,1)
rep('                case "acid": return new AcidicEffect();','''                case "acid": return new AcidicEffect();
                case "electric shock": return new ElectrifiedEffect();
                case "poison gas": return new PoisonedByGasEffect { DamagePerTurn = 5, Duration = 5, DamageSource = source };
                case "fungal infection": return new FungalInfectionEffect { TurnsInfected = 30 };''')
rep('[Values("bleed", "poison", "acid", "fire")] string kind,','[Values("bleed", "poison", "acid", "fire", "electric shock", "poison gas", "fungal infection")] string kind,')
rep('''            int roll = kind == "fire" ? new Random(17).Next(5, 13) : 5;
            int expected = scenario''','''            int roll = kind == "fire" ? new Random(17).Next(5, 13)
                : kind == "electric shock" ? 2 : kind == "fungal infection" ? 3 : 5;
            int expected = scenario''')
rep('''            Assert.AreSame(kind == "acid" ? null : source, taken.Source);
            Assert.AreEqual(expected > 0 && kind != "acid" ? 1 : 0, dealt.Dealt);
            ExpectTick(kind, scenario == "hidden" || scenario == "invisible" ? (int?)null : expected);''','''            bool credited = kind != "acid" && kind != "electric shock" && kind != "fungal infection";
            Assert.AreSame(credited ? source : null, taken.Source);
            Assert.AreEqual(expected > 0 && credited ? 1 : 0, dealt.Dealt);
            bool quiet = expected == 0 && (kind == "electric shock" || kind == "poison gas" || kind == "fungal infection");
            ExpectTick(kind, scenario == "hidden" || scenario == "invisible" || quiet ? (int?)null : expected);''')
rep('[Values("bleed", "poison", "fire")] string kind, [Values(false, true)] bool heal)', '[Values("bleed", "poison", "fire", "poison gas")] string kind, [Values(false, true)] bool heal)')
i=s.index('        [TestCase(1, 0, true)]',s.index('public void PeriodicDamage_KeepsTheOriginalDebit'))
s=s[:i]+'''        [TestCase("Poison", 0)] [TestCase("Steam", 5)]
        public void PeriodicDamage_OnlyLingeringPoisonHasItsOwnReportOutsideTheMatchingCloud(string gas, int expected)
        {
            var zone = new Zone("gas-report"); var patient = MakeOrganicCreature();
            patient.SetTag("Player"); patient.AddPart(new PhysicsPart()); zone.AddEntity(patient, 4, 5);
            var cloud = new Entity { ID = "cloud" }; cloud.AddPart(new GasPoolPart { GasType = gas });
            Assert.True(zone.AddEntity(cloud, 4, 5));
            var wound = Tick("poison gas", null);
            RunTick(wound, patient, zone);
            Assert.AreEqual(100 - expected, patient.GetStatValue("Hitpoints"));
            ExpectTick("poison gas", expected > 0 ? (int?)expected : null);
        }

        [TestCase(0, 0)] [TestCase(9, 1)] [TestCase(19, 2)] [TestCase(29, 3)] [TestCase(39, 0)]
        public void PeriodicDamage_ReportsOnlyTheActiveFungalStage(int elapsed, int expected)
        {
            var patient = MakeOrganicCreature(); patient.SetTag("Player");
            var infection = new FungalInfectionEffect { TurnsInfected = elapsed };
            RunTick(infection, patient, null);
            Assert.AreEqual(100 - expected, patient.GetStatValue("Hitpoints"));
            ExpectTick("fungal infection", expected > 0 ? (int?)expected : null);
        }

        [TestCase(0f, 0)] [TestCase(0.5f, 1)] [TestCase(1f, 2)] [TestCase(2f, 4)]
        public void PeriodicDamage_ShockTracksChargeWithoutPromisingStunDamage(float charge, int expected)
        {
            var patient = MakeOrganicCreature(); patient.SetTag("Player");
            RunTick(new ElectrifiedEffect(charge), patient, null);
            Assert.AreEqual(100 - expected, patient.GetStatValue("Hitpoints"));
            ExpectTick("electric shock", expected > 0 ? (int?)expected : null);
        }

'''+s[i:];p.write_text(s)
