from field import *
def collect(name):
 a=read(r/name)
 print(name,a['metadata']['Turn'],a['metadata']['HPSummary'],[(c,b,i) for i,c,b in entities(a,None) if b in ('Player','FallenBeam','SpikeTrap','StrongBox','Chest','BurlapSack','Barrel','MarlbackSoursprayer','MarlbackScrabbler') and c[0]>58])
 return a
def items(a,bp):
 return [(i,c) for i,c,b in entities(a,bp)]
def current(a):
 return sorted([(i,c,b) for i,c,b in entities(a,None) if c==(66,16) and not b.startswith('Marlback')])
if __name__=='__main__':
 old,new,light,tool,cut,after,haul,reload=[collect(n) for n in ('unchanged-old','checked-light-entry','checked-light-ready','checked-path-ready','checked-cut-save','checked-wood-open','checked-haul-save','checked-whole-kept')]
 assert not items(old,'FallenBeam') and len(items(new,'FallenBeam'))==1
 assert items(light,'FallenBeam')==items(new,'FallenBeam') and items(light,'FallenBeam')[0][1]==(63,16)
 assert not items(cut,'FallenBeam') and not items(after,'FallenBeam')
 assert items(haul,'FallenBeam')==items(reload,'FallenBeam')==[(items(tool,'FallenBeam')[0][0],(61,16))]
 assert all(items(a,'SpikeTrap')==items(tool,'SpikeTrap') for a in (cut,after,haul,reload))
 print('center',current(tool))
 assert any(k == 'Sack' for i,cell,k in current(tool)) and all(current(tool)==current(a) for a in (cut,after,haul,reload))
 print('checked both real openings and retained center')
