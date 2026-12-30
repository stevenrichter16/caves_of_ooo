"""Make repeatable full-visibility camera marks or join actual survey frames.
The contact sheet keeps the world grid. Blank space is outside The Beating.
The images use the 1:1 survey viewport of the 1920 x 1080 review player.
"""
from argparse import ArgumentParser
import csv
from pathlib import Path

def marks(inventory,tick):
    def place(row):
        x,y=int(row['x']),int(row['y'])
        return (4*(x-40)**2+9*(y-12)**2, y, x)
    def address(path):
        _,x,y,z,_=path.name.split('.')
        if z!='0': raise ValueError(path)
        return int(y),int(x)
    for path in sorted(inventory.glob('Overworld.*.0.tsv'),key=address):
        wy,wx=address(path)
        with path.open() as source:
            next(source)
            rows=csv.DictReader(source,delimiter='\t')
            dry=[r for r in rows if r['level']==r['blocked']==r['inside']=='0' and not r['stair']
                 and ',' not in r['actors'] and
                 r['actors'].split(':')[0] in ('Sand','SandstoneFloor','Floor','RoadStone','SaltCrust')]
        _,y,x=min(map(place,dry))
        print(f'w{wx:02d}s{wy:02d}',f'{wx}.{wy}.0',x,y,tick,'-',sep='\t')

def assemble(src,dest,scale):
    from PIL import Image
    if not (src/'design.txt').is_file(): raise ValueError('Expected a full-visibility design run')
    with (src/'marks.tsv').open() as table:
        rows=list(csv.DictReader(table,delimiter='\t'))
    sites={}
    for row in rows:
        name=row['name']
        if not name.endswith('-survey'): continue
        _,x,y,z=row['zone'].split('.')
        if (row['visible']!='2000' or row['screen']!='1920x1080' or z!='0' or
            abs(float(row['camera'])-28.6875)>.001 or abs(float(row['xWorld'])-40)>.04 or
            abs(float(row['yWorld'])-18.75)>.001):
            raise ValueError(row)
        key=int(x),int(y)
        if key in sites: raise ValueError(f'Duplicate {key}')
        sites[key]=src/(name+'.png')
    if not sites or len(rows)!=2*len(sites):
        raise ValueError(f'Incomplete run, {len(sites)} surveys in {len(rows)} images')
    x0=min(x for x,y in sites)
    y0=min(y for x,y in sites)
    w,h=1280//scale,600//scale
    view=Image.new('RGB',((max(x for x,y in sites)-x0+1)*w,
                          (max(y for x,y in sites)-y0+1)*h),(22,18,30))
    for (x,y),path in sites.items():
        with Image.open(path) as shot:
            cut=shot.crop((90,159,1370,759)).convert('RGB')
        if scale!=1: cut=cut.resize((w,h),Image.Resampling.LANCZOS)
        view.paste(cut,((x-x0)*w,(y-y0)*h))
    view.save(dest)
    print(len(sites),'sites',view.size,'origin',x0,y0)

if __name__=='__main__':
    args=ArgumentParser(description=__doc__)
    sub=args.add_subparsers(dest='command',required=True)
    cam=sub.add_parser('marks')
    cam.add_argument('inventory',type=Path)
    cam.add_argument('--tick',default=3010,type=int)
    board=sub.add_parser('board')
    board.add_argument('source',type=Path)
    board.add_argument('output',type=Path)
    board.add_argument('--scale',choices=(1,2,4,5,8,10),type=int,default=4)
    a=args.parse_args()
    if a.command=='marks': marks(a.inventory,a.tick)
    else: assemble(a.source,a.output,a.scale)
