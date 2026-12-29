from fan_flow import *

resume('Thick')
try:
    b=boot(7120)
    exact=select(GAS,b)
    assert (exact['Density'],exact['creator'],exact['visible'])==(60,'11384',True)
    fan=call('supply-fan','supplied-fan')
    equip_new_fan()
    equipped=note('fan-ready',hp=33)
    assert any(s['ID']==fan['ID'] for s in equipped['equipped']),equipped
    assert select(GAS,equipped)['Density']>5,equipped
    save('FanReady','Thick')
finally:
    leave('equip')
