import json,sys
from custody import inspect,r
rows={}
for n in sys.argv[1:]:
 v=inspect(n);print(n,v['tick'],v['cell'],[a for a in v['actorsAndItems'] if a['kind'] in ('LiquidFlask','SumpsieveCrop','SumpsievePad','SumpsieveSeed','Player') and (a.get('cell') in [(35,12)] or 'holder' in a or a['kind']=='Player')]);rows[n]=v
