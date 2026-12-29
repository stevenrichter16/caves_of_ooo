from cutwalk import *
a=observe('visit-fresh-pack');assert all(o[3]==('equipped' if o[0]=='10337' else 'pack') for o in a[2]) and len(a[2])==5
assert observe('visit-paid')==observe('ground-cut')==observe('visit-fresh-restored')
assert observe('../LogCache20261215/trail-returned')==observe('visit-back')
for where in ('../WaterFromPack20261214/grove-walk-beside','visit-grove-timber','visit-grove-path'):
 a=read(r/where);f=a['field_ref'];print(where,a['metadata']['Turn'],a['cells'][a['pid']],[(i,bp,a['cells'].get(k),f(b,'StackCount') or 1) for k,(i,bp,b) in a['entries'].items() if i=='82656' or bp in ('Hatchet','SalvagedTimber') and f(b,'InInventory')==a['pid']])
