from kitplay import *
w='sale-frame'
act(w,'cook-click Edit offer;less-click camp box','box-off','229 drams','7 / 11')
act(w,'less-click shade awning','proof-frame','70 drams','74 lb')
act(w,'cook-click Offer','bill','7 × timber wall panel','1 × hinged timber door','Yes, confirm')
act(w,'cook-click Yes, confirm;wait .22','paid')
assert 'drams=430' in state(w)
show(w,'tap Escape;wait .25');n.archive(w,w+'-paid');finish(w)
confirm(w,'frame')
