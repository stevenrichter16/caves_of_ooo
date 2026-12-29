from inventoryfuel import *
wb='box-stock'
def readfuel(src):
 import struct
 a=read(r/src);f=a['field_ref'];print(src,a['metadata']['Turn'],[(i,bp,f(b,'InInventory'),f(b,'StackCount'),struct.unpack('<f',struct.pack('<i',f(b,'FuelMass') or 0))[0]) for i,bp,b in a['entries'].values() if i in ('2147','2731','2267','2287')],flush=True)
if __name__=='__main__':
 start(wb,'between')
 pack(wb);select(wb,'salvaged timber');print('rows',itemopts(wb),flush=True);readfuel('between')
