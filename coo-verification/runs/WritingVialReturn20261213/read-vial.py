from pathlib import Path
exec(Path(__file__).with_name('brief.py').read_text().split('print(source.name,')[0])
carried={}
for k,(i,bp,b) in entries.items():
 if field_ref(b,'InInventory')!=pid:continue
 row={'blueprint':bp,'count':field_ref(b,'StackCount') or 1}
 if bp in ('WritingInkVial','LiquidFlask'):
  row.update(capacity=field_ref(b,'Capacity'),volume=field_ref(b,'Volume'),ironGallPresent=string('iron-gall-ink') in b)
 if bp=='BrewedTonic':
  row.update(writingVial=string('WritingInkVial') in b,mending=string('2d4') in b)
 carried[i]=row
print(json.dumps({'turn':metadata['Turn'],'zone':metadata['ActiveZoneID'],'cell':cells[pid],'hp':metadata['HPSummary'],'drams':field_ref(player,'Drams'),'pack':carried},sort_keys=True))
