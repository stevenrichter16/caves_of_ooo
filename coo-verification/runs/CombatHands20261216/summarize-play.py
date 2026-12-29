from pathlib import Path
import re
d=Path(__file__).parent
for n in ['empty','right','place','auto','cancel','torch','shield','buckler','two']:
 p=d/n
 a=(p/'ready.txt').read_text()
 s=(p/'saved.txt').read_text()
 print(n, s.splitlines()[1].split('at=')[1].split(' drams')[0], '|', next((i.split(' HP ')[1] for i in s.splitlines() if i.startswith('actor: marlback scrabbler at')),'dead'), '|', 'reload' if (d/('re-'+n)/'match.txt').exists() else 'pending')
 print(' ',(p/'ready.order').read_text().strip().split('fist/True ')[-1], '->',' '.join([k[5:] for k in s.splitlines() if k.startswith('log: You [') and k not in a.splitlines()]))
