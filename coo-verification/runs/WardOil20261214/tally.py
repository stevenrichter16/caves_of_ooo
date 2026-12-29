from finishmake import *
def branch():
 w='tally-oil';start(w,'made-again');travel(w,0,4);a=snap_save(w,'at-tally');e=a['entries'];f=a['field_ref'];merchantId=next(e[f(raw,'InInventory')][0] for i,bp,raw in e.values() if bp=='WardOil' and f(raw,'InInventory') in a['cells'] and e[f(raw,'InInventory')][1]=='Merchant');print('Tally merchant',merchantId,flush=True)
 rows=merchant(w,merchantId);print('shop',rows[:45],flush=True);buy(w,'ward oil','third');n.archive(w,'three-portions');print('three',carried('three-portions'),flush=True)
 travel(w,6,-13);n.archive(w,'back-at-quiet');rows=known(w,'69310','kelmra-back');print(rows[-25:],flush=True);rows=chooseLine(w,rows,'About before the dim','ward-offer');print('offer',rows,flush=True);capture(w,'three-for-kelmra')
if __name__=='__main__':branch()
