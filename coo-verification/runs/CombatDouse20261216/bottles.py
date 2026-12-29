from pathlib import Path
import sys
d,ts,tm,tp=map(Path,sys.argv[1:])
t=tm.read_text();a='        [TestCase("Starapple", 2, 8)]'
assert t.count(a)==1
t=t.replace(a,(d/'bottles.txt').read_text()+a).replace('"empty flask"','"empty tonic flask"')
a='            int helperHp = Actor.GetStatValue("Hitpoints"), before = target.GetStatValue("Hitpoints");'
assert t.count(a)==1
t=t.replace(a,'''            var preview = Actions(item).Single(CareAction);
            Assert.That(preview.Hint.Contains("empty clay flask"), Is.EqualTo(bottled));
            Assert.That(preview.Hint, Does.Contain("1 turn"));
            if (effect != null) Assert.That(preview.Display, Does.Not.Contain("HP now"));
'''+a)
tm.write_text(t)
t=ts.read_text().replace('"empty flask"','"empty tonic flask"').replace('quoted.Hint.Contains("empty tonic flask")','quoted.Hint.Contains("empty clay flask")')
a='            var target = treatPatient ? recipient : dose;'
assert t.count(a)==1
t=t.replace(a,a+'''
            if (treatPatient)
            {
                var preview = Actions(recipient).Single(row => row.Command == command);
                Assert.That(preview.Hint, Does.Contain("empty writing ink vial").And.Not.Contain("flask"));
                Assert.That(ink.Volume, Is.EqualTo(25));
            }''')
ts.write_text(t)
tp.write_text(tp.read_text().replace('"empty flask"','"empty tonic flask"'))
