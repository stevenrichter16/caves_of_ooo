from first import *
def stock(src):
 a=read(r/src);p=a['pid'];f=a['field_ref']
 items=sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p and bp in ('PrismreedPith','LampOil','GlimmerBrine','SparkRoot','FrostLichen'))
 res=(a['metadata']['Turn'],a['cells'][p],a['metadata']['HPSummary'],items)
 print(src,res,flush=True);return res
if __name__=='__main__':
 for src in [sill,'film']:stock(src)
