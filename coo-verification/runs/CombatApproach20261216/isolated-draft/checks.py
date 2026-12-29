from pathlib import Path
import difflib,os,hashlib
D=Path(__file__).resolve().parent
f=Path('Assets/Tests/EditMode/Presentation/Input/VaultCursorInputTests.cs')
c=Path.home()/'coo-verification/clone4'
src=f.read_text()
assert src==(c/f).read_text()
first=(D.parent/'approach-tests.txt').read_text().split('\n',1)[1]
first=first.replace('bool equipped = true)','bool equipped = true, int dx = 1, int dy = 0, string mask = null)')
first=first.replace('10+step,10','10+step*dx,10+step*dy').replace('if (distance != 1) Assert.True(zone.MoveEntity(other,10+distance,10));','''if (mask == "dark gap") East.IsVisible = false;
            if (mask == "unexplored") zone.GetCell(12,10).Explored = false;
            if (mask == "far anchor") zone.GetCell(13,10).IsVisible = false;
            var destination = (10+distance*dx,10+distance*dy);
            if (zone.GetEntityPosition(other) != destination)
                Assert.True(zone.MoveEntity(other,destination.Item1,destination.Item2));''').replace('zone.GetEntityCell(actor),1,0,null','zone.GetEntityCell(actor),dx,dy,null').replace('MessageLog.GetLast() ?? ""','string.Join(" ",MessageLog.GetMessages())')
add=first+'\n'+(D/'extra.txt').read_text()
add='''        readonly System.Collections.Generic.List<Entity> approachSwings = new System.Collections.Generic.List<Entity>();

        void RecordApproachSwing(Entity owner, Entity victim, Zone where)
        {
            if (owner == actor && where == zone) approachSwings.Add(victim);
        }

        [TearDown] public void RemoveApproachObserver()
        {
            EntityVisualHooks.AttackCallback -= RecordApproachSwing;
            approachSwings.Clear();
        }

'''+add.replace('            for (int step = 1;', '''            EntityVisualHooks.AttackCallback += RecordApproachSwing;
            for (int step = 1;''')
add=add.replace('            Unspent("AwaitingAttackConfirm");','            Unspent("AwaitingAttackConfirm");').replace('            Assert.AreEqual(100,other.GetStatValue("Hitpoints"));', '''            CollectionAssert.IsEmpty(approachSwings);
            Assert.AreEqual(100,other.GetStatValue("Hitpoints"));''')
needle='        void Reach(int dx, int dy, int distance, bool enemy = false, bool equipped = true)'
assert src.count(needle)==1
new=src.replace(needle,add+'\n'+needle)
(D/f.name).write_text(new)
(D/'tests.patch').write_text(''.join(difflib.unified_diff(src.splitlines(keepends=True),new.splitlines(keepends=True),fromfile='a/'+str(f),tofile='b/'+str(f))))
print('Cases',add.count('[TestCase(')+add.count('[Test]'),'source pin',hashlib.sha256(src.encode()).hexdigest())
r=(c/'Library/Bee/artifacts/200b0aE.dag/EditModeTests.rsp').read_text().splitlines()
refs=[line for line in r if line.startswith(('-r:','-define:','-langversion:','-nostdlib','-unsafe','-nullable:'))]
(D/'tests.rsp').write_text('\n'.join(refs+['-target:library','-nologo','-out:"'+str(D/'ApproachTests.dll')+'"','"'+str(D/f.name)+'"','"Assets/Tests/EditMode/Presentation/Rendering/AbilityDetailsTests.cs"'])+'\n')
