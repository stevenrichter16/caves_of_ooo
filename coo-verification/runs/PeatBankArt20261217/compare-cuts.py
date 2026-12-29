from pathlib import Path
import os,sys
base=Path(__file__).parent
def cells_at(p):
 sys.argv[1]=str(base/p)
 d={'__file__':str(base/'cuts.py')}
 import io,contextlib
 with contextlib.redirect_stdout(io.StringIO()):
  exec((base/'cuts.py').read_text(),d)
 return {(xy,bp,ident) for k,(ident,bp,_) in d["entries"].items() if (xy:=d["cells"].get(k)) and bp in ("PeatBank","MirePool","Duckboard","Reeds","DeadTree")}
a,b=map(cells_at,sys.argv[1:3])
print(len(a),len(b),"differing owners",len(a^b))
assert a and a==b
