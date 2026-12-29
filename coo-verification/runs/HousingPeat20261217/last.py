from review import *
again('checked-hut','../HousingPlan20261217/final-purchase','trail','Missing from pack',4)
again('checked-full','bring-paid','workroom','All parts in your pack.',5)
again('checked-short','shortpack-paid','workroom','Missing from pack  47 lb',5)
for w in ['checked-hut','checked-full','checked-short']:
 s=(r/w/'proof-plan.labels.txt').read_text()
 assert 'Keep the doorway clear.' in s, s[-166:]
w='checked-counter'
counter(w,'buy-ready',False)
quick(w,'proof-choice','tap P','461 drams','+47 lb','90 lb after')
quick(w,'proof-partial','tap Right','4 more')
quick(w,'confirm','tap Left;tap Enter;tap O','Yes, confirm','461 drams','camp bench')
show(w,'tap Y;wait .29;tap Escape;wait .23')
saveclose(w,'checked-paid')
assert summary('checked-paid')==summary('buy-paid')
work('checked-tool','made-tool','17670')
