from revisit import *
def home():
 w='return-home';start(w,'rented-through-continue');travel(w,-3,7);n.archive(w,'arrived-back-at-tally')
 rows=dialogue(w,'arrived-back-at-tally');rows=select(w,rows,'work tools','outbound-sieve-missing');print('origin',rows,flush=True);assert any('Hand sieve | out of stock' in t for t in rows)
 rows=select(w,rows,'Back.','choose-return');rows=select(w,rows,'return a loan','origin-refund');print('refund',rows,flush=True);row=next(t for t in rows if t.startswith('Return 1 loan'));rows=select(w,rows,row,'after-home-refund')
 rows=select(w,rows,'work tools','recovered-offer');print('recovered',rows,flush=True);assert any('Hand sieve | 8 Ink, 4 back' in t for t in rows)
 capture(w,'sieve-home-again');close(w);n.archive(w,'sieve-returned-home');out=snapshot(w,'sieve-returned-home')
 assert out['tools']['95219']['owner']=='95125' and not out['tools']['95219']['onLoan']
 n.step(w,'quit');(r/'home-proof.json').write_text(json.dumps(out,indent=2))
if __name__=='__main__':home()
