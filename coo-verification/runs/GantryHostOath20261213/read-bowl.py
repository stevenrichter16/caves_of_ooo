from pathlib import Path
exec(Path(__file__).with_name('brief.py').read_text().split('print(source.name,')[0])
types=('Starapple','Emberwheat','DriedMeat','HealingTonic')
goods={}
for k,(i,bp,b) in entries.items():
 if bp not in types:continue
 owner=field_ref(b,'InInventory')
 if owner!=pid and entries.get(owner,('',))[0]!='11604':continue
 goods[i]=[bp,field_ref(b,'StackCount') or 1,'pack' if owner==pid else 'exchange']
site=raw.index(string('GuestPole')*2)+len(string('GuestPole')*2)
world=next(b for _,bp,b in entries.values() if bp=='World')
facts={k:field_ref(world,'concern.gantry.cloth.'+k) or 0 for k in ('bowl.done','approach','reported')}
xp_at = player.index(string('Experience')*2)+len(string('Experience')*2)
assert player[xp_at:xp_at+2]==b'\x01\x00'
experience=struct.unpack_from('<i',player,xp_at+2)[0]
cursor=raw.index(mark('PlayerReputation'))+4
count=int_at(cursor);cursor+=4
assert 0<=count<1000
rep={}
for _ in range(count):
 name,cursor=get_string(cursor);rep[name]=int_at(cursor);cursor+=4
print(json.dumps({'tentRight':rep.get('TentRight',0),'tick':metadata['Turn'],'cell':cells[pid],'zone':metadata['ActiveZoneID'],'health':metadata['HPSummary'],'drams':field_ref(player,'Drams'),'poleStage':struct.unpack_from('<i',raw,site+8)[0],'experience':experience,'facts':facts,'bowlConditionRecord':string('Gantry.GuestBowlFilled') in raw,'items':goods},sort_keys=True))
