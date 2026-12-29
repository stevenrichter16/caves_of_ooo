from pathlib import Path
exec(Path(__file__).with_name('brief.py').read_text().split('print(source.name,')[0])
for k,(i,bp,b) in entries.items():
 if k in cells and (b'Sedgefold' in b or b'SootGremlin' in b or bp=='Player'):
  idx=b.find(string('Hitpoints'))
  print(i,bp,cells[k],[v[:65] for v in re.findall(rb'[A-Z][a-z]+ Sedgefold[^\x00-\x1f]*',b)][:2],idx, b[idx:idx+43].hex())
