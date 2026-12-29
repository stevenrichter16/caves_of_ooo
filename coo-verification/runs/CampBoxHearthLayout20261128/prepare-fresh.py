from pathlib import Path
import json
import sys
run=Path(__file__).resolve().parent
receipt=json.loads((run/'archives'/sys.argv[1]/'receipt.json').read_text())
archive=Path(receipt['archive'])
assert archive.is_dir() and all((archive/f).is_file() for f in ('Quick.json','Quick.sav.gz'))
template=(run/'fork-existing.cs').read_text()
lines=template.splitlines()
assert lines[1].startswith('const string checkpoint = ')
lines[1]='const string checkpoint = '+json.dumps(str(archive))+';'
(run/'fork-finished.cs').write_text('\n'.join(lines)+'\n')
