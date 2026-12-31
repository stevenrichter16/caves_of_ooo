"""Check camera, HUD state and commands before accepting recorder pairs.

--pixels is for two independent rendering paths of the *same* revision.
An opening and all requested poses are compared as decoded RGB values at 1:1.
The live map excludes only the fixed right-hand panel and bottom hotbar.
"""
import argparse, csv, filecmp, subprocess
from pathlib import Path

def rows(path):
    with path.open() as f:
        return list(csv.DictReader(f,delimiter='\t'))

def require(condition, problem):
    if not condition:raise SystemExit(problem)

def difference(a,b):
    """Count exact RGB changes. Some ImageMagick builds return a normalized
    %[distortion] for AE, so count a decoded binary difference mask instead.
    This also detects a change of one code value in just one color channel.
    """
    if filecmp.cmp(a,b,shallow=False):return 0,0
    mask=subprocess.check_output(['magick',str(a),str(b),'-alpha','off',
        '-compose','Difference','-composite','-channel','RGB','-separate',
        '-evaluate-sequence','Max','-threshold','0','-depth','8','gray:-'])
    require(len(mask)==1920*1080,f'Expected a single 1080p mask for {a}')
    total=mask.count(255)
    require(total+mask.count(0)==len(mask),f'Non-binary mask for {a}')
    world=sum(mask.count(255,y*1920,y*1920+1464) for y in range(920))
    return total,world

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument('a',type=Path)
    ap.add_argument('b',type=Path)
    ap.add_argument('--pixels',action='store_true')
    ap.add_argument('--steps',action='store_true')
    ap.add_argument('--settled',action='store_true',help='For historical builds with a corrected camera. Check all poses and only compare framing while settled.')
    args=ap.parse_args()
    a,b=args.a,args.b
    require(a.resolve()!=b.resolve(),'Two different runs required')
    for f in (a,b):
        require((f/'done').is_file(),f'Incomplete take in {f}')
    for name in ('seed.txt','marks.tsv','design.txt'):
        left=a/name;right=b/name
        if name=='design.txt' and not left.exists() and not right.exists():continue
        require(left.read_bytes()==right.read_bytes(),f'Different {name}: {a} vs {b}')
    marks=rows(a/'marks.tsv')
    pictures=set()
    count=keys=cameras=0
    for mark in marks:
        name=mark['name']
        require(mark['screen']=='1920x1080' and mark['camera']=='14.3438',f'{name} camera')
        require(not (a/'design.txt').exists() or mark['visible']=='2000',f'{name} ground')
        pictures.add(name+'.png')
        if not (a/(name+'.tsv')).exists():
            require(not (b/(name+'.tsv')).exists(),f'Unexpected second trace {name}')
            continue
        x,y=[rows(f/(name+'.tsv')) for f in (a,b)]
        require(len(x)==len(y)>0,f'{name} trace length')
        count+=len(x)
        for i,(p,q) in enumerate(zip(x,y)):
            require(p['frame']==q['frame']==str(i),f'{name} frame {i}')
            if p['command']!='-':
                keys+=1
                if args.steps:pictures.add(f'{name}-{i:04}.png')
            if p==q:continue
            changes={k:(p[k],q[k]) for k in p if p[k]!=q[k]}
            if (args.settled and not args.pixels and 0<i<len(x)-1 and
                set(changes)<={'xWorld','yWorld'}):
                cameras+=1
            else:raise SystemExit(f'{name} frame {i} mismatch {changes}')
        if args.steps:
            pictures.update(f'{name}-{i:04}.png' for i in (len(x)//2,len(x)-1))
    for f in (a,b):
        for name in pictures:require((f/name).is_file(),f'Missing {f/name}')
    print(f'{len(marks)} matching marks, {count} frames, {keys} commands, {len(pictures)} image pairs. Changed transitional camera frames {cameras}.')
    if not args.pixels:return
    images=pixels=panels=0
    for name in sorted(pictures):
        total,world=difference(a/name,b/name)
        if total==0:continue
        panels+=total-world
        if world:
            images+=1
            pixels+=world
        print(f'{name}\t{world}\t{total-world}')
    print(f'World differences in {images} of {len(pictures)} images. {pixels} game pixels and {panels} panel pixels differ.')
    if images or panels:raise SystemExit(1)

if __name__=='__main__':main()
