from two import *
w='word-for-the-keepers';start(w,'kept-other-letter')
travel(w,-5,7);a=snap_save(w,'first-tent-arrival');receipt('first-tent-arrival')
hosts=entities(a,'TentRightHost');print('hosts',hosts,flush=True)
assert hosts and a['metadata']['ActiveZoneID']=='Overworld.5.17.0'
rows=known(w,hosts[0][0],'host');print('choices',rows,flush=True)
offer=next(t for t in rows if 'guest under his cloth' in t.lower() or 'from a host' in t.lower())
rows=chooseLine(w,rows,offer,'given');print('ruling',rows,flush=True)
capture(w,'keeper-receives-letter');close(w);n.archive(w,'first-tent-receipt');receipt('first-tent-receipt')
assert not letters('first-tent-receipt')
n.step(w,'quit')
