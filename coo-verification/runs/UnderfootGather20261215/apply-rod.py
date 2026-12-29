from pathlib import Path
import sys
p=Path(sys.argv[1]);s=p.read_text();assert 'bool ReadLog(Entity actor)' in s
s=s.replace('if (ReadLog(e.GetParameter<Entity>("Actor")))','if (ReadLog(e.GetParameter<Entity>("Actor"), e.GetParameter<InventoryTransaction>("InventoryTransaction")))')
i=s.index('        /// <summary>Prints the log to the message log');j=s.index('        bool Block(',i)
s=s[:i]+(Path(__file__).parent/'reader-snippet.txt').read_text()+s[j:]
p.write_text(s)
