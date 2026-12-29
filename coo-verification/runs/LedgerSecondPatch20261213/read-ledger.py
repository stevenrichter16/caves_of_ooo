from pathlib import Path
exec(Path(__file__).with_name('brief.py').read_text().split('print(source.name,')[0])
site=raw.index(string('SurveyLine')*2)+len(string('SurveyLine')*2)
typ,problem,stage,severity,method,at=struct.unpack_from('<6i',raw,site); exp=int_at(site+25) if raw[site+24] else None
_,_,buyer=locate('15232')
def boolean(b,k):
 off=b.find(string(k));return bool(b[off+len(string(k))]) if off>=0 else None
goods={id:[bp,field_ref(b,'StackCount') or 1] for _,(id,bp,b) in entries.items() if field_ref(b,'InInventory')==pid and bp in ('SalvagedTimber','WillowHaftComponent','HealingTonic')}
print(json.dumps(dict(tick=metadata['Turn'],hp=metadata['HPSummary'],drams=field_ref(player,'Drams'),cell=cells[pid],goods=goods,site={'stage':stage,'at':at,'until':exp,'method':method},buyer={'drams':field_ref(buyer,'Drams'),'staked':boolean(buyer,'Staked'),**{k:field_ref(buyer,k) for k in ('Units','Rounds','Lots','TotalUnits','CrewPatchResolvedAtTurn','CrewPatchRelapseAtTurn')}}),sort_keys=True))
