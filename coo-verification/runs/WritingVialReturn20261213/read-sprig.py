from pathlib import Path
exec(Path(__file__).with_name('brief.py').read_text().split('print(source.name,')[0])
goods={}
wallets={}
for k,(i,bp,b) in entries.items():
 owner=field_ref(b,'InInventory')
 other=entries.get(owner)
 isSeller=b'Sella Kettle' in b and k in cells
 if k==pid or isSeller:wallets['player' if k==pid else 'Sella']=(i,field_ref(b,'Drams') or 0)
 if bp not in ('SeamleafSprig','SeamleafSeed','BrewedTonic','TonicFlask','HealingTonic'):continue
 if owner==pid:dest='pack'
 elif other and b'Sella Kettle' in other[2] and owner in cells: dest='Sella'
 else:continue
 goods[i]={'blueprint':bp,'count':field_ref(b,'StackCount') or 1,'heldBy':dest}
 if bp=='BrewedTonic':
  goods[i]['recordsTonicFlask']=string('TonicFlask') in b
  goods[i]['records2d4']=string('2d4') in b
print(json.dumps({'tick':metadata['Turn'],'zone':metadata['ActiveZoneID'],'playerCell':cells[pid],'hp':metadata['HPSummary'],'purses':wallets,'items':goods},sort_keys=True))
