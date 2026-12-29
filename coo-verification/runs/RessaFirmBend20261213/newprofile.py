from pathlib import Path
import shutil,sys
r=Path(__file__).parent
s=Path.home()/'Library/Application Support/CavesOfOooPlaytests/Route Quote Check/Saves'
origin=r.parent / 'WorkshopShift20261213' / sys.argv[2]
source=next(origin.glob('*/Quick.json')).parent
s.rename(r/('reader-save-'+sys.argv[1]))
out=s/source.name
out.mkdir(parents=True)
for name in ['Quick.sav.gz','Quick.json']:
    shutil.copy2(source/(name+('.bak' if sys.argv[3]=='bak' else '')),out/name)
