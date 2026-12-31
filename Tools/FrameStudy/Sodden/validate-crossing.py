"""Verify a continuous.py full-sight film against the corresponding live trek.

Usage: python3 -B validate-crossing.py FILM_DIRECTORY REFERENCE_DIRECTORY [--offset 0]
The ordinary trek has four samples per key. The film has ten, including
the in-between motion, plus opening, closing and announcement holds.
"""
import argparse
import csv
from pathlib import Path
import seams

def rows(file):
    with file.open() as stream:
        return list(csv.DictReader(stream,delimiter='\t'))

def check(condition, detail):
    if not condition:
        raise SystemExit(str(detail))

def audit(samples):
    keys=('command','zone','x','y','level','tick','season','rain','hp','action')
    return [tuple(f[k] for k in keys) for f in samples if f['command'] not in ('-','[')]

def turns(frames):
    # Compare two capture rates only when explicitly requested. Keep
    # retries in the strict film check. Report every input skipped here.
    vital=('zone','x','y','level','tick','hp')
    paid=[]
    for before,after in zip(frames,frames[1:]):
        if all(before[k]==after[k] for k in vital):continue
        check(after['command'] not in ('-','['),('Delayed change',after))
        paid.append(after)
    return audit(paid)

def verify(film,trek,offset,paidOnly):
    for d in (film,trek):
        check((d/'done').read_text().strip()=='ok',d)
        seams.inspect(d,offset)
    for key in ('marks.tsv','design.txt','seed.txt'):
        check((film/key).read_bytes()==(trek/key).read_bytes(),key)
    movie=rows(film/'return-movie.tsv')
    ordinary=rows(trek/'return.tsv')
    origin=movie[0]
    check(origin['equipped'] and origin['action']=='-1','Missing opening kit')
    n=0
    for i,f in enumerate(movie):
        check(f['frame']==str(i) and f['screen']=='1920x1080' and f['camera']=='14.3438',f)
        check(f['level']=='0' and f['equipped']==origin['equipped'] and f['facing'],f)
        if i and f['zone']!=movie[i-1]['zone']:
            n+=1
            print(f"frame {i} {f['zone']} ({f['x']},{f['y']}) tick {f['tick']}")
    check(n==10 and sum(f['command']=='[' for f in movie)==2,'Crossings or F5')
    for a,b in [(origin,ordinary[0]),(movie[-1],ordinary[-1])]:
        for k in ('zone','x','y','tick','rain','xWorld','yWorld','hp'):
            check(a[k]==b[k],(a,b,k))
    def equal(recorded,baseline):
        check(len(recorded)==len(baseline),('Length mismatch',len(recorded),len(baseline)))
        for i,(a,b) in enumerate(zip(recorded,baseline)):
            check(a==b,(i,a,b))

    recorded=audit(movie)
    equal(recorded,audit(rows(film/'return.tsv')))
    if paidOnly:
        paid=turns(movie)
        equal(paid,turns(ordinary))
        print(f"{len(paid)} state changes. Commands without state changes "
              f"{len(recorded)-len(paid)} in film, {len(audit(ordinary))-len(paid)} in audit.")
        print("Cross-rate route comparison only. Do not pair these as films.")
        return
    equal(recorded,audit(ordinary))
    equal(movie,rows(trek/'return-movie.tsv'))
    print(f"{len(movie)} identical frame records, {len(recorded)} commands, {n} crossings")

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('film',type=Path)
    parser.add_argument('trek',type=Path)
    parser.add_argument('--offset',choices=(-1,0,1),type=int,default=0)
    parser.add_argument('--ordinary',action='store_true',
                        help='Compare state changes against a 24 Hz audit. Cannot certify a film pair.')
    args=parser.parse_args()
    verify(args.film,args.trek,args.offset,args.ordinary)
