from pathlib import Path
from html import escape
import sys,subprocess,json,base64,tempfile,hashlib
d=Path(__file__).resolve().parent
m=d/'livestrata'
s=d/'seam'
def hp(path,x,kind):
 rows=[line.split('|') for line in path.read_text().splitlines() if line.startswith(x+'|')]
 found=[row for row in rows if row[2]==kind]
 if found:return int(found[0][5])
 assert any(row[2]=='Rubble' for row in rows)
 return 0
a=[('wall','rock'),('hit','hitstate'),('threequarters','threequarters'),('half','half'),('quarter','quarter'),('tenth','tenth'),('broken','openrock')]
wall=[(m/(name+'.png'),hp(m/(tag+'.txt'),'65,16','Wall')) for name,tag in a]
assert [j for i,j in wall]==[40,39,30,20,10,4,0]
seen={6:(s/'start.png',30)}
for path in sorted(s.glob('hit*.txt'),key=lambda f:int(f.stem[3:])):
 h=hp(path,'61,9','SandstoneWall')
 band=0 if h==0 else 1 if h<=3 else 2 if h<=7 else 3 if h<=15 else 4 if h<=22 else 5
 seen.setdefault(band,(path.with_suffix('.png'),h))
rock=[seen[j] for j in reversed(range(7))]
print('Masonry, sandstone', [j for i,j in wall],[j for i,j in rock],flush=True)
colors=['#efe3c8','#efd1a2','#edbe87','#f4b378','#ef9d68','#fc876b','#91c5ae']
def img(path):
 return 'data:image/png;base64,'+base64.b64encode(path.read_bytes()).decode()
markup="""<!doctype html><html lang=en><meta charset=utf-8><title>Wall damage · Shallow caves</title><style>
*{box-sizing:border-box}body{background:#101a19;color:#f3ecd9;font-family:-apple-system,BlinkMacSystemFont,sans-serif;margin:0;padding:20px 24px;width:1118px}
section{display:grid;grid-template-columns:112px repeat(7,1fr);gap:8px;align-items:center}
h2{font-size:17px;line-height:1.6;margin:0;color:#f3d79e}small{display:block;color:#9db3aa;font-size:13px;font-weight:500}
b{text-align:center;font-size:16px;font-weight:550}header{display:contents}
a{text-decoration:none;color:inherit;display:block}
figure{margin:0;text-align:center;background:#182625;border:1px solid #2d3936}
div{overflow:hidden;position:relative;width:100%;height:156px;background:#151d1c}
img{position:absolute;width:4320px;height:2700px;image-rendering:pixelated;left:50%;top:50%}
figcaption{padding:7px 0;font:600 14px ui-monospace,Menlo,monospace}
</style><section><header><b></b>"""
for title,color in zip(['Intact','First hit','Forked','Split','Crumbling','Nearly gone','Rubble'],colors):
 markup+='<b style="color:'+color+'">'+title+'</b>'
markup+='</header>'
for name,center,values in [('Masonry',594,wall),('Sandstone',497,rock)]:
 markup+='<h2>'+name+'<small>'+str(values[0][1])+' HP</small></h2>'
 for (path,health),color in zip(values,colors):
  markup+=f'<figure><div><img alt="{name}, {health} HP" style="transform:translate(-{3*center}px,-1146px)" src="{img(path)}"></div><figcaption style="color:{color}">{health} HP</figcaption></figure>'
markup+='</section></html>'
file=d/'Stages.html'
file.write_text(markup)
with tempfile.TemporaryDirectory(dir=d) as tmp, (d/'stages-capture.log').open('w') as log:
 subprocess.run(['/Applications/Google Chrome.app/Contents/MacOS/Google Chrome','--headless','--disable-gpu','--disable-extensions','--disable-background-networking','--no-first-run','--no-default-browser-check','--hide-scrollbars','--user-data-dir='+tmp,'--window-size=1118,456','--force-device-scale-factor=1','--screenshot='+str(d/'Stages.png'),file.as_uri()],stdout=log,stderr=log,check=True,timeout=25)

