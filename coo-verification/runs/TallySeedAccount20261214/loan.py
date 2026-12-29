from outfit import *
def overview(w,src):
 a=read(r/src); pid=a['pid'];f=a['field_ref'];tools=[(i,bp,f(body,'InInventory'),b'FieldToolLoan' in body) for i,bp,body in a['entries'].values() if bp in ('HandSieve','KnotflaxCastNet','Scraper') and (f(body,'InInventory')==pid or b'FieldToolLoan' in body)]
 print(w,src,a['metadata']['ActiveZoneID'],a['metadata']['Turn'],a['metadata']['HPSummary'],f(a['player'],'Ink'),tools,flush=True)
 return a
def desk(w,src):
 a=overview(w,src); who=entities(a,'Quartermaster')[0][0];d=approach(w,who);return n.chat(w,d,'at-counter')
def tally():
 w='outbound';start(w,'../SillShopAccess20261214/continued');travel(w,0,4);n.archive(w,'tally-arrival')
 rows=desk(w,'tally-arrival');print('Tally start',rows,flush=True)
 rows=choose(w,'Which work tools','tools');print(rows,flush=True);capture(w,'tally-work-rack');rows=choose(w,'Hand sieve','borrowed');print(rows[-18:],flush=True);close(w);n.archive(w,'borrowed');overview(w,'borrowed')
 travel(w,3,-7);n.archive(w,'tine-arrival');rows=desk(w,'tine-arrival');print('Tine start',rows,flush=True)
 rows=choose(w,"return a loan",'refund');print('refund',rows,flush=True);capture(w,'refund-offer')
 row=next(s for s in rows if 'refund' in s.lower() and s!=rows[0] and rows.index(s)>0 and re.fullmatch('[a-z]',rows[rows.index(s)-1]))
 rows=choose(w,row,'returned');print('after return',rows,flush=True);capture(w,'after-return-choices');close(w);n.archive(w,'returned-at-lake');overview(w,'returned-at-lake');n.step(w,'quit')
if __name__=='__main__':tally()
