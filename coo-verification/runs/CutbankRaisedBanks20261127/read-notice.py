from routes import *
current('notice-start',x=20,y=12,zone='Overworld.16.7.0',mode='Normal',tick=7230)
keys('L')
batch('LeftArrow',2)
keys('UpArrow')
look=call('look','look-notice')
assert (look['x'],look['y'],look['bp'])==(18,11,'SoddenRouteNotice'),look
keys('Enter')
keys('X')
reader=call('reader','notice-examine')
assert reader['open'] and reader['blueprint']=='SoddenRouteNotice',reader
print(reader,flush=True)
keys('Escape')
state=call('current')
if state['mode']=='LookMode': keys('Escape')
current('notice-end',x=20,y=12,mode='Normal',tick=7230)
