from pathlib import Path
from html import escape
import json,base64,re,subprocess,sys,tempfile
d=Path(__file__).resolve().parent
f=d.parent/'FloodedWood20261217'
template=(f/'Woodland.html').read_text()
panel=(f/'woods-pair.html').read_text().split('<figure>')[0]
def pair(name,x,y,width,a,b):
 page=re.sub('transform:translate[^}]+','transform:translate('+str(-x/14.4)+'%,'+str(-y/9)+'%);width:'+str(144000/width)+'%;max-width:none',panel)
 page+=''.join('<figure><img src="'+file.resolve().as_uri()+'"><figcaption>'+label+'</figcaption></figure>' for file,label in [(a,'Before'),(b,'After')])
 file=d/(name+'.html')
 file.write_text(page)
 with tempfile.TemporaryDirectory(dir=d) as tmp, (d/(name+'.log')).open('w') as log:
  subprocess.run(['/Applications/Google Chrome.app/Contents/MacOS/Google Chrome','--headless','--disable-gpu','--disable-extensions','--disable-background-networking','--no-first-run','--no-default-browser-check','--hide-scrollbars','--user-data-dir='+tmp,'--window-size=1040,372','--force-device-scale-factor=1','--screenshot='+str(d/(name+'.png')),file.as_uri()],stdout=log,stderr=log,check=True,timeout=20)
def uri(path):
 return 'data:image/png;base64,' +base64.b64encode(path.read_bytes()).decode()
def gallery(rows):
 scenes=[]
 for name,title,description,x,y,w,a,b in rows:
  assert a.exists() and b.exists()
  scenes.append([title,description,x,y,w,uri(a),uri(b)])
  if name: pair(name,x,y,w,a,b)
 page=template.replace('Into the flooded wood','The abandoned ferry')
 note='World 2 &nbsp; · &nbsp; Unity Mac player &nbsp; · &nbsp; 1440 × 900 &nbsp; · &nbsp; Choose Full screenshots and drag the divider. The first views compare the same places in the earlier and updated builds. The last view follows a frog walking over a dropped basket.'
 page=re.sub('<p id="note">.*?</p>','<p id="note">'+note+'</p>',page)
 page=page[:page.index('const scenes=')]+'const scenes='+json.dumps(scenes)+';\n'+page[page.index('const $='):]
 (d/'Ferry.html').write_text(page)
if __name__=='__main__':
 if len(sys.argv)>1:
  name,x,y,w,a,b=sys.argv[1:]
  pair(name,int(x),int(y),int(w),Path(a),Path(b))
 else:
  from scenes import rows
  gallery(rows)
