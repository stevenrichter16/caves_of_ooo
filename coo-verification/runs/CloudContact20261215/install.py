from pathlib import Path
d=Path(__file__).parent
pool,factory,tests=map(Path,(d/'owned').read_text().splitlines())
def change(p,a,b):
 s=p.read_text();assert s.count(a)==1,(a,p);p.write_text(s.replace(a,b))
change(pool,'using CavesOfOoo.Diagnostics;', 'using System.Collections.Generic;\nusing CavesOfOoo.Diagnostics;')
change(pool,'    public class GasPoolPart : Part\n','    public class GasPoolPart : Part, IDescribeQuickWorldState, IMenuStatus\n')
change(pool,'        public override void Initialize()', (d/'contact.cs').read_text()+'        public override void Initialize()')
change(factory,'            entity.AddPart(pool);','            entity.AddPart(pool);\n            entity.AddPart(new ExaminablePart());')
