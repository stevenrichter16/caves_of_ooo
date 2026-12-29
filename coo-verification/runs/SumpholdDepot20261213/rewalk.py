import navigate as n
w=n.w='depot'
def pay_road():
 d=n.seek('23141')
 rows=n.cm(w,d,'work');n.pick(w,rows,'accept this request')
 n.step(w,'tap LeftShift Comma;wait 0.35;tap D;wait 0.4;tap LeftShift Period;wait 1')
 d=n.seek('regional:65:sumphold-oil:source')
 n.pick(w,n.cm(w,d,'freight'),'take')
 n.archive(w,'depot-load')
 n.step(w,'tap LeftShift Comma;wait 0.35;tap A;wait 0.4;tap LeftShift Period;wait 1')
 d=n.seek('23141')
 n.pick(w,n.cm(w,d,'return'),'deliver sealed')
 n.archive(w,'depot-paid')
 print('paid', (n.r/w/'state.txt').read_text().splitlines()[:6],flush=True)
def recover():
 d=n.seek('23282')
 n.pick(w,n.cm(w,d,'depot-return'),'open')
 rows=n.snap(w,'stored-contents');print(rows,flush=True)
 n.pick(w,rows,'peat-packing')
 print(n.snap(w,'retrieved'),flush=True)
 if (n.r/w/'state.txt').read_text().startswith('input=PickupOpen'):n.step(w,'tap Escape;wait 0.3')
 n.archive(w,'depot-returned')
 n.step(w,'quit')
if __name__=='__main__':
 n.step(w,'tap Escape;wait 0.3');n.archive(w,'lightened');pay_road();recover()
