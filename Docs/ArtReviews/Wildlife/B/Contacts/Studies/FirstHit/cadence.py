"""Separate counters in unfilmed intervals from the corresponding filmed cel observations."""
from decimal import Decimal as D
from pathlib import Path
import csv, io, json, sys, zipfile
def rows(export, players):
    sources=json.loads((export/'Sources.json').read_text())
    with zipfile.ZipFile(export/'Frames.zip') as frames:
        for root in players:
            player = root.name
            tag=player+'.1'
            run=sources[tag]
            assert run['observer']['revision']==(root/'revision.txt').read_text().strip()
            for label,case in run['cases'].items():
                meta=case['setup']
                t=case['trigger']
                samples=list(csv.DictReader(io.StringIO(frames.read(tag+'/'+label+'.csv').decode())))
                t2=next(i for i in range(t+1,len(samples)) if int(samples[i]['envWrites']))
                endToEnd=sum(D(r['frameMs']) for r in samples[t+1:t2+1])
                film=json.loads((root/'bwest'/(label+'.json')).read_text(),parse_float=D)
                m=film['meta']
                assert all(meta[k]==m[k] for k in ['label','id','map','worldSeed','seed','tick','ax','ay','light','Raining','wet','startHP','scale'])
                assert m['hz']==0 and m['dx']==-1 and m['dy']==0 and (m['tx'],m['ty'])==(meta['x'],meta['y'])
                assert film['result']['endHP']==case['outcome']['endHP']
                ev={e['kind']:e for e in film['events']}
                assert ev['begin']['sample']==ev['resolved']['sample']==m['trigger']
                sequence=[]
                for r in film['frames'][m['trigger']:]:
                    assert r['visible'] and r['owner'] and r['defender']
                    if not sequence or r['tile']['name']!=sequence[-1]['tile']['name']:
                        sequence.append(r)
                        if not r['tile']['name'].startswith('Wild strike'):break
                first=sequence[0]
                assert first['frame']==ev['begin']['frame']==ev['resolved']['frame']
                cels=[int(r['tile']['name'].split()[-1]) for r in sequence[:-1]]
                assert cels in [[0,1,2,3,4],[0,1,2,3,12]]
                def ms(v): return (v*1000).quantize(D('.0001'))
                yield dict(build=tag,label=label,unfilmedAttackFrameMs=samples[t]['frameMs'],
                           unfilmedFramesToNextWrite=t2-t,unfilmedWriteFrameEndsGapMs=endToEnd,
                           filmBeginToResolvedMs=ms(ev['resolved']['wall']-ev['begin']['wall']),
                           filmBeginToCel0Ms=ms(first['wall']-ev['begin']['wall']),
                           filmCel0Samples=sequence[1]['sample']-first['sample'],
                           filmCel0To1Ms=ms(sequence[1]['wall']-first['wall']),
                           filmCel0ToRestMs=ms(sequence[-1]['wall']-first['wall']),
                           filmCels=' '.join(map(str,cels)))
if __name__=='__main__':
    data=list(rows(Path(sys.argv[1]),[Path(p) for p in sys.argv[2:]]))
    w=csv.DictWriter(sys.stdout,data[0].keys(),lineterminator='\n')
    w.writeheader()
    w.writerows(data)
