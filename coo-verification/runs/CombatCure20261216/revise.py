from pathlib import Path
d=Path(__file__).parent
cu,tonic,test,parch,bleed,poison,grammar,field=map(Path,(d/'owned').read_text().splitlines())
def sub(p,old,new):
 s=p.read_text()
 assert s.count(old)==1,(p,old)
 p.write_text(s.replace(old,new))
sub(test,'''            Assert.AreEqual(3, lines.Count, string.Join(" | ", lines));
            StringAssert.Contains("no longer poisoned", lines[0]);''','''            Assert.AreEqual(4, lines.Count, string.Join(" | ", lines));
            StringAssert.Contains("no longer poisoned", lines[0]);
            Assert.AreEqual("Returned to pack: tonic flask.", lines[3]);''')
for p in [bleed,poison,parch]:
 sub(p,'ReportOnset(target,','ReportObservedOnset(target,')
 sub(p,'ReportRemoval(target.GetDisplayName()', 'ReportObservedRemoval(target, target.GetDisplayName()')
sub(parch,'ReportOnset(Owner,','ReportObservedOnset(Owner,')
sub(parch,'''            ReportObservedRemoval(target, target.GetDisplayName() + " is no longer parched.");''','''            ReportObservedRemoval(target, LastRemovalCause == "cured_by_water"
                ? target.HasTag("Player") ? "The water relieves your thirst." : $"The water relieves {target.GetDisplayName()}'s thirst."
                : target.GetDisplayName() + " is no longer parched.");''')
sub(parch,'''                MessageLog.Add("The water takes the parch out of "
                    + target.GetDisplayName() + ".");
''','')
sub(parch,'''                MessageLog.Add("The drink pushes the parch back.");''','''                MessageLog.AddObserved(target, target.HasTag("Player")
                    ? "The drink eases your thirst." : $"{target.GetDisplayName()} is less parched.");''')
sub(tonic,'''            if (empty != null && pack.AddCraftedUnit(empty, out _))
                MessageLog.Add("Returned to pack: " + InventoryPart.GetUnitDisplayName(empty) + ".");''','''            if (empty == null || !pack.AddCraftedUnit(empty, out _)) return;
            if (pack.ParentEntity?.HasTag("Player") == true)
                MessageLog.Add("Returned to pack: " + InventoryPart.GetUnitDisplayName(empty) + ".");''')
s=tonic.read_text()
i=s.index('                // Old saves can carry use text')
j=s.index('\n            }',i)
s=s[:i]+'''                // A saved cure message may promise success even after a fresh
                // exposure. The effect reports the result. Flavor text that
                // addresses "you" also cannot describe another actor's dose.
                bool player = target.HasTag("Player");
                bool neutral = !player || ParentEntity.HasPart<CureTonicPart>();
                string subject = player ? "You" : target.GetDisplayName();
                string displayMsg = !neutral && !string.IsNullOrEmpty(Message) ? Message
                    : $"{subject} {verb} {(!neutral && origin == ConsumptionOrigin.Pack ? ParentEntity.GetDisplayName() : InventoryPart.GetUnitDisplayName(ParentEntity))}.";
                MessageLog.AddObserved(target, displayMsg);'''+s[j:]
tonic.write_text(s)
sub(tonic,'MessageLog.Add($"{target.GetDisplayName()} heals {actual} HP.");','MessageLog.AddObserved(target, $"{target.GetDisplayName()} heals {actual} HP.");')
sub(grammar,'            target.SetTag("Creature", "");','''            target.SetTag("Creature", "");
            MakeObservable(target, playerSubject);''')
sub(grammar,'        [Test]public void RealParchedEffect_PlayerAndNpcAreDistinct()', '''        private static void MakeObservable(Entity actor, bool player)
        {
            if (player) { actor.SetTag("Player"); return; }
            var zone = new Zone();
            Assert.True(zone.AddEntity(actor, 4, 5));
            zone.GetCell(4, 5).IsVisible = true;
        }

        [Test]public void RealParchedEffect_PlayerAndNpcAreDistinct()''')
sub(grammar,'            player.ForceApplyEffect(new ParchedEffect());','            MakeObservable(player, true);\n            player.ForceApplyEffect(new ParchedEffect());')
sub(grammar,'            npc.ForceApplyEffect(new ParchedEffect());','            MakeObservable(npc, false);\n            npc.ForceApplyEffect(new ParchedEffect());')
