import sys
from pathlib import Path
p,t,ku=map(Path,sys.argv[1:])
s=p.read_text()
a=s.index('            guide.How.Add($"\\nStand inside')
b=s.index('\n        }',a)
s=s[:a]+'''            guide.How.Add($"\\nStand inside a {Dimensions} square. Press C.");
            guide.How.Add("\\nSet the back row first. Keep the doorway clear.");
            if (layout == Workroom)
                guide.How.Add("\\nAn extra box beside the door can hold finished tools.");'''+s[b:]
p.write_text(s)
s=t.read_text().replace('            Assert.That(Array.FindIndex(rows, line => line.Contains("back row")), Is.GreaterThan(begin + left.Length));','''            Assert.That(rows[begin + left.Length + 1].Trim(), Does.EndWith("Press C."));
            Assert.That(rows[begin + left.Length + 2].Trim(), Does.Contain("back row").And.EndWith("doorway clear."));''')
t.write_text(s)
s=ku.read_text().replace('Each box, door or awning occupies its own row. Show the','Each non-panel fitting occupies its own row. Show the')
ku.write_text(s)
