import navigate as n
from navigate import r
import sys
def spawn(w,src):
 n.cmd(r/'play.py','start',w,src)
 n.step(w,'wait 0.55;tap C;wait 1.1')
def state(w): return (r/w/'state.txt').read_text()
def show_offer(w):
 d=n.seek('23141')
 rows=n.cm(w,d,'worker')
 # Highlight the offer through normal menu navigation; the first focus is chat.
 n.step(w,'tap Down;wait 0.22')
 rows=n.snap(w,'offer')
 print(w,rows,flush=True)
 assert any('6 lb' in t for t in rows),rows
 return rows
def get_job(w):
 show_offer(w);n.step(w,'tap Enter;wait 0.25')
 assert '[accepted]' in state(w)
 n.step(w,'tap LeftShift Comma;wait 0.35;tap D;wait 0.35;tap LeftShift Period;wait 1')
 d=n.seek('regional:65:sumphold-oil:source')
 rows=n.cm(w,d,'oil');n.pick(w,rows,'take')
 n.archive(w,w+'-pickup')
def home(w):
 n.step(w,'tap LeftShift Comma;wait 0.35;tap A;wait 0.35;tap LeftShift Period;wait 1')
 d=n.seek('23141');n.pick(w,n.cm(w,d,'payment'),'deliver sealed')
 assert 'drams=21' in state(w),state(w)[:230]
 n.archive(w,w+'-paid');n.step(w,'quit')
def run():
 w=n.w='light-offer';spawn(w,'by-client');rows=show_offer(w);assert '123 lb free' in str(rows)
 n.step(w,'tap Escape;wait 0.2;quit')
 w=n.w='short-offer';spawn(w,'burden-client');get_job(w)
 result=state(w);assert 'drams=6' in result
 print(result.split('see:')[0],flush=True)
 n.step(w,'quit')
 w=n.w='staged-heavy';spawn(w,'burden-origin')
 n.pick(w,n.cm(w,'Numpad3','crate'),'open')
 n.step(w,'tap Right;wait 0.2')
 n.pick(w,n.snap(w,'before-unload'),'peat-packing')
 n.step(w,'tap Escape;wait 0.2')
 n.archive(w,'heavy-after-unload')
 get_job(w);home(w)
 w=n.w='reload';spawn(w,'staged-heavy-paid');print(state(w).split('see:')[0],flush=True)
 assert 'drams=21' in state(w)
 n.archive(w,'heavy-continued');n.step(w,'quit')
if __name__=='__main__':run()
