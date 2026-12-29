from walk import *
KEY_FOR={(x,y):key for x,y,key in DIRECTIONS}
def fight(target_id,label,want_bonus):
    for attempt in range(5):
        previous=call('census',f'{label}-before-{attempt}')
        target=next((s for s in previous['relevant'] if s['ID']==target_id and s['hp']>0),None)
        if not target: break
        x,y=previous['x'],previous['y']
        dx,dy=target['x']-x,target['y']-y
        if (dx,dy) not in KEY_FOR: raise RuntimeError(('not adjacent',target,(x,y)))
        keys(KEY_FOR[dx,dy]); a=current(f'{label}-turn-{attempt}')
        trace=call('combat-trace',f'{label}-trace-{attempt}')
        target_trace=[(e,json.loads(e['PayloadJson']) if e['PayloadJson'] else {}) for e in trace if e['TargetId']==target_id]
        roots={e['CauseTraceId'] for e,p in target_trace if e['Kind']=='StrikeStarted' and p.get('origin')=='Ordinary'}
        dagger={e['CauseTraceId'] for e,p in target_trace if 'choir-iron-edged dagger' in p.get('weapon','').lower()}
        for root in roots & dagger:
            events=[(e['Kind'],p) for e,p in target_trace if e['CauseTraceId']==root]
            primary=[p for kind,p in events if kind=='DamageDealt' and p['ActualDamage']>0 and 'Melee' in p['attributes']]
            if not primary: continue
            extra=[p for kind,p in events if kind=='DamageDealt' and p['ActualDamage']>0 and 'Melee' not in p['attributes']]
            tags=[p for kind,p in events if kind=='Triggered' and p.get('enhancement')=='EnhancementChoirIron']
            if want_bonus:
                if not (extra and tags): continue
                assert extra[0]['amount']==6,events
            else:
                assert not tags and not extra,events
            record={'root':root,'target':target,'events':events,'tick':a['tick'],'hp':a['hp']}
            (ROOT/f'{label}-result.json').write_text(json.dumps(record,indent=2)+'\n')
            print(label,record,flush=True)
            return record
        if a['hp']<14: break
    raise RuntimeError(('no qualifying landed hit',label,target_id))
if __name__=='__main__': fight(sys.argv[1],sys.argv[2],sys.argv[3]=='yes')
