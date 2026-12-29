from pathlib import Path
import base64,json,re
d=Path(__file__).resolve().parent
f=d/'Sandstone.html'
html=f.read_text()
rows=json.loads(html.split('const scenes=')[1].split(';\nconst $=')[0])
assert len(rows)==6
assert all(r[-2]!=r[-1] for r in rows)
png=base64.b64encode((d/'Stages.png').read_bytes()).decode()
html=html.replace('<p id="note">','<section style="border-top:1px solid #34504a;margin:32px auto 8px;padding-top:20px"><h2 style="font-size:20px;margin:0 0 10px">Wall damage in play</h2><p>Each row follows a single wall through the first hit, 75%, 50%, 25%, 10% and collapse. A blow can carry the wall past a threshold. The numbers come from the actual game.</p><img style="max-width:1118px;margin:auto" src="data:image/png;base64,'+png+'" alt="Six wall conditions and the rubble left behind for masonry and sandstone"></section><p id="note">')
assert html.count('data:image/png;base64,')==13 and 'file:///' not in html
f.write_text(html)
print(f.stat().st_size,len(rows))
