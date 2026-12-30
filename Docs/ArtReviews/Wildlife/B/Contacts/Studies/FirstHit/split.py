"""Recalculate staged west trigger and long intervals from a standard B timing export."""
import csv, io, json, sys, zipfile
from decimal import Decimal as D
from pathlib import Path

def read_csv(path):
    with path.open() as f:
        return list(csv.DictReader(f))

def measure(archive):
    windows={(w['build'],w['window']):w for w in read_csv(archive/'Windows.csv')}
    events={(e['build'],e['label']):e for e in read_csv(archive/'Triggers.csv')}
    sources=json.loads((archive/'Sources.json').read_text())
    first=next(iter(sources.values()))
    with zipfile.ZipFile(archive/'Frames.zip') as frames:
        assert frames.testzip() is None
        for tag,run in sources.items():
            obs=run['observer']
            assert obs['ok'] and not obs['other'] and obs['status']==0
            assert run['system']==first['system']
            for key in ['routeSha','probe']:
                assert obs[key]==first['observer'][key]
            for label,case in run['cases'].items():
                for key in ('setup','key','outcome','rosterSha256'):
                    assert case[key]==first['cases'][label][key]
                trigger=events[tag,label]
                t=case['trigger']
                assert int(trigger['event0'])==t
                table=io.StringIO(frames.read(tag+'/'+label+'.csv').decode())
                data=[{k:D(v) for k,v in row.items()} for row in csv.DictReader(table)]
                summary=windows[tag,'west-'+label]
                assert len(data)==int(summary['frames'])
                assert sum(r['frameMs']>D('16.67') for r in data)==int(summary['over16_67'])
                assert sum(r['frameMs']*60>1000 for r in data)==int(summary['overExact60'])
                assert [i for i,r in enumerate(data) if r['AttackMs'] or r['AttackCoreMs']]==[t]
                assert all(D(trigger[k])==data[t][k] for k in trigger.keys() & data[t].keys())
                for i,r in enumerate(data):
                    if i!=t and r['frameMs']*60<=1000: continue
                    out=dict(build=tag,label=label,frame0=i,relative=i-t)
                    for k in ('frameMs','InputMs','ActorsMs','AttackMs','ZoneMs'):
                        out[k]=r[k]
                    out['outsideMs']=r['frameMs']-r['InputMs']-r['ActorsMs']-r['AttackMs']-r['ZoneMs']
                    for k in ('AttackCoreMs','DamageMs','EnvironmentMs','CellMs','PaintMs','SidebarMs',
                              'partial','cells','envWrites','gc0'):
                        out[k]=r[k]
                    out['gcDelta']=r['gc0']-data[i-1]['gc0'] if i else ''
                    if 'ToZoneMs' in r:
                        a,b,z=r['ToZoneMs'],r['ToEndMs'],r['ZoneMs']
                        assert 0<a<=b<=r['frameMs'] and a+z<=b+D('.0002')
                        out.update(preZoneOtherMs=a-r['InputMs']-r['ActorsMs']-r['AttackMs'],
                                   afterZoneMs=b-a-z,afterEndMs=r['frameMs']-b)
                        for k in ('BodyLateMs','AffordanceMs','StrikeFrameMs','CelMs','RowBuildMs'):
                            out[k]=r[k]
                    yield out
if __name__=='__main__':
    rows=list(measure(Path(sys.argv[1])))
    writer=csv.DictWriter(sys.stdout,rows[0].keys(),lineterminator='\n')
    writer.writeheader()
    writer.writerows(rows)
