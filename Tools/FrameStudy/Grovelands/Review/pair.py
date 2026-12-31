"""Put two unscaled game shots under an external caption. Require all camera rows.
Usage: python3 pair.py PATH/old/take PATH/new/take label frame destination.png
          'Formation' 'Hour' --header EXECUTABLE [--crop 810x510+320+210]
"""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import re
from subprocess import check_output as output, run
from tempfile import TemporaryDirectory


def need(test, *message):
    if not test:
        raise ValueError(" ".join(str(s) for s in message))


def pixels(path, geometry):
    return output(['magick',path,'-alpha','off','-crop',geometry,'+repage','-depth','8','rgb:-'])


def read(folder, shot, frame):
    folder = folder.absolute()
    need((folder/'done').read_text().strip() == "ok" and not (folder/'design.txt').exists(),
         "Unfinished or revealed", folder)
    rev = (folder.parent/'commit.txt').read_text().strip()
    probe = (folder.parent/'probe.txt').read_text().strip()
    seed = int((folder/'seed.txt').read_text())
    with (folder/'marks.tsv').open() as doc:
        history = list(csv.DictReader(doc, delimiter='\t'))
        mark, = [p for p in history if p["name"] == shot]
    trace = folder / (shot+".tsv")
    if frame == 'start':
        row = mark
        path = folder / (shot+'.png')
    else:
        with trace.open() as doc:
            series = list(csv.DictReader(doc, delimiter='\t'))
        row = series[int(frame)]
        need(int(row["frame"]) == int(frame), "Trace missing", shot, frame)
        path = folder / f"{shot}-{int(frame):04}.png"
    need(row['screen'] == '1920x1080' and row['camera'] == '14.3438',row)
    need(output(['magick','identify','-format','%wx%h',path]).strip() == b'1920x1080', path)
    # A previous visit can have moved a creature even on a matching
    # camera path. Ground inventories only cover the *first* visit.
    paths = {folder / (r["zone"]+".tsv") for r in history}
    paths.add(folder/'marks.tsv')
    for visit in history:
        take = folder / (visit["name"]+".tsv")
        if take.exists():
            paths.add(take)
    items = {f.name: hashlib.sha256(f.read_bytes()).hexdigest() for f in sorted(paths)}
    log = (folder.parent / (folder.name+"-player.log")).read_text(errors="replace")
    facts = [line for line in log.splitlines() if line.startswith(("[Walk] ", "[Near] "))]
    need(facts or not trace.exists(),"No input and inventory log",path)
    items["player"] = hashlib.sha256("\n".join(facts).encode()).hexdigest()
    return path, rev, dict(probe=probe, seed=seed, mark=mark, frame=row, files=items)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('before', type=Path)
    parser.add_argument('after', type=Path)
    parser.add_argument('shot')
    parser.add_argument('frame')
    parser.add_argument('destination', type=Path)
    parser.add_argument('title')
    parser.add_argument('hour')
    parser.add_argument('--header',type=Path,required=True)
    parser.add_argument('--crop')
    args = parser.parse_args()
    p, a, first = read(args.before, args.shot, args.frame)
    q, b, last = read(args.after, args.shot, args.frame)
    if first!=last:
        files = first['files'].keys() | last['files'].keys()
        raise ValueError(f"Reject {args.shot} after different visits or actions: "
                         f"{[k for k in sorted(files) if first['files'].get(k) != last['files'].get(k)]}")
    need(a!=b, "Use distinct product builds")
    dest = args.destination
    need(not dest.exists(), "Existing image", dest)
    dest.parent.mkdir(parents=True,exist_ok=True)
    crop = args.crop or "1920x1080+0+0"
    w,h,left,top = map(int,re.fullmatch(r"(\d+)x(\d+)\+(\d+)\+(\d+)",crop).groups())
    need(800<=w<=1920 and h>0 and w+left<=1920 and h+top<=1080, crop)
    need((args.crop is not None and w<1100) or not args.crop,"Use a small pane for crops")
    shot = last['frame']
    spot = shot['x']+','+shot['y']+'   L'+shot['level']
    values = (args.title, args.hour, shot['zone'].removeprefix("Overworld."),
              spot, shot['tick'], args.frame, a[:9], b[:9])
    with TemporaryDirectory() as tmp:
        banner = Path(tmp)/"header.png"
        mosaic = Path(tmp)/"verified.png"
        run([args.header,str(w),*values,banner],check=True)
        run(['magick',banner,'(', '(',p,'-crop',crop,'+repage',')',
             '-size',f'6x{h}','xc:#0d1a18','(',q,'-crop',crop,'+repage',')','+append',')',
             '-append','-depth','8','png24:'+str(mosaic)],check=True)
        offset = 86 if args.crop else 112
        checks = []
        for i, page in enumerate((p,q)):
            original = pixels(page,crop)
            need(sum(original)/len(original) > 4, "Dark transition",page)
            need(pixels(mosaic,f'{w}x{h}+{(w+6)*i}+{offset}') == original,
                 'The strip altered pixels',page)
            checks.append(hashlib.sha256(original).hexdigest())
        with dest.open("xb") as target:
            target.write(mosaic.read_bytes())
    print(json.dumps(dict(name=dest.name, source=p.name, before=a, after=b, region=crop,
                          checks=checks, **first)))


if __name__ == '__main__':
    main()
