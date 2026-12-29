from pathlib import Path
import re
d=Path(__file__).parent
for name in ('wade','wait','legacy','strong','again-wade','ally','fierce','paid','again-strong','again-paid','again-fierce','again-legacy'):
 f=d/name/'fire.txt'
 if f.exists():
  print(name)
  for line in f.read_text().splitlines():
   part=line.split()[2 if name in ('ally','fierce','again-fierce') else 1]
   print(' ',line.split()[0],re.sub('/temperature=.*?/steam=','/steam=',part).replace('/steam=False/char=False','').replace('/steam=True/char=False','/steam'),re.search(r'9873=[^, ]+',line).group(0))
