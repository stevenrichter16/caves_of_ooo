from replay import *
w='listener-final'
start(w,'listener-after-continue')
d=approach(w,entities(read(n.cur),'FoundingListener')[0][0]);rows=n.chat(w,d,'listener')
rows=n.choose(w,rows,'How may I be trusted','answer')
assert 'You stayed while she spoke the name.' in ' '.join(rows) and 'Thank you.' in rows and 'I will speak with the tender.' not in rows
capture(w,'the-listeners-answer');n.pick(w,rows,'Thank you.');rows=n.dialog(w,'back')
assert any('May I sleep on the plume?' in l for l in rows),rows
n.step(w,'tap Escape;wait 0.25;quit')
