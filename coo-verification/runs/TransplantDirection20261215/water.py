from choice import *
for src in ['prior-beds','wait-result','dry-south','rain-result','dry-standing','dry-underfoot','test-watered','test-southeast','returned-after']:
 a=read(r/src);f=a['field_ref']
 print(src,[(i,b,f(t,'Volume')) for i,b,t in a['entries'].values() if f(t,'InInventory')==a['pid'] and 'Flask' in b])
