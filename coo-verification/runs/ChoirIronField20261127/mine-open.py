from routes import *
current('mine-before',x=4,y=3,hp=42)
keys('C')
keys('LeftArrow')
menu=call('world-actions','vein-menu')
print(menu,flush=True)
