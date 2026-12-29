from routes import *
keys('LeftShift+Comma')
r=current('forge-out-map',zone='WorldMap',x=36,y=9)
keys('UpArrow')
current('north-map',zone='WorldMap',x=36,y=8)
keys('LeftShift+Period')
current('grovelands-north',zone='Overworld.6.5.0')
r=call('census','grovelands-north-census')
print(r['relevant'],flush=True)
