from two import *
w='return-to-wellmeet';start(w,'first-tent-receipt');travel(w,3,-1)
a=snap_save(w,'wellmeet-after-letter');receipt('wellmeet-after-letter')
hosts=entities(a,'TentRightHost');print('actual hosts',hosts,flush=True)
keeper=next(v[0] for v in hosts if 'KeepersSent' in v[0]);rows=known(w,keeper,'keeper')
print('keeper',rows,flush=True);capture(w,'keeper-now');close(w);n.archive(w,'at-unmarked-keeper');n.step(w,'quit')
