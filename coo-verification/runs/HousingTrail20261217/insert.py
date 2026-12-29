from pathlib import Path
from sys import argv
p=Path(argv[1]);t=p.read_text();key=argv[2]
assert t.count(key)==1
p.write_text(t.replace(key,Path(argv[3]).read_text()+key))
