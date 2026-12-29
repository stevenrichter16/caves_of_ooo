from catch import *
src='../SettlingTrayReader20261201/partial-continued'
def summary(src):
 a=read(r/src);f=a['field_ref'];pid=a['pid']
 inv=[(i,bp,f(b,'StackCount') or 1)for k,(i,bp,b) in a['entries'].items() if f(b,'InInventory')==pid]
 rows=[(i,bp,a['cells'].get(k),f(b,'Held'),f(b,'LastTick'),f(b,'Available'),f(b,'Progress'),f(b,'InInventory')==pid) for k,(i,bp,b) in a['entries'].items() if (k in a['cells'] or f(b,'InInventory')==pid) and (i in ['2105','2134','2734'] or bp=='VentScale')]
 out=(a['metadata']['Turn'],a['metadata']['HPSummary'],a['cells'][pid],rows,inv)
 print(src,out[:4],flush=True);return out
if __name__=='__main__':print(summary(src)[-1])
