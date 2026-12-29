from replay import *
for source in sys.argv[1:]:
 a=read(r/source);f=a['field_ref'];p=a['pid'];x,y=a['cells'][p]
 print(source, a['metadata']['Turn'],(x,y))
 print('carried',[(i,bp,f(b,'StackCount') or 1) for k,(i,bp,b) in a['entries'].items() if f(b,'InInventory')==p])
 print('near',[(i,bp,a['cells'][k]) for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and max(abs(x-a['cells'][k][0]),abs(y-a['cells'][k][1]))<=3 and ('Box' in bp or 'Chest' in bp or 'Fire' in bp or 'fire' in bp or 'Hearth' in bp or 'Cupboard' in bp or 'Bench' in bp)])
