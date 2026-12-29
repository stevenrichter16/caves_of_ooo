from counter import *
n.step('ranged','quit');w='terms';start(w,'healthy-envoy')
a=read(n.cur);who=entities(a,'SaccharineEnvoy')[0][0];d=approach(w,who);rows=n.chat(w,d,'darret')
rows=n.choose(w,rows,'something wrong','terms');assert 'buy panacea or a warded cloak here' in ' '.join(rows),rows
capture(w,'terms-before-choice');rows=n.choose(w,rows,"I'll see to it",'accept');close(w)
n.archive(w,'accepted-before-east');n.step(w,'quit')
