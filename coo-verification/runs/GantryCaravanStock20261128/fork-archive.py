from pathlib import Path
import hashlib,json,sys,re
root=Path(__file__).resolve().parent
assert len(sys.argv)==2 and re.fullmatch('[A-Za-z][A-Za-z0-9_-]{0,63}',sys.argv[1])
name=sys.argv[1]
r=json.loads((root/'archives'/name/'receipt.json').read_text())
checkpoint=Path(r['archive']).resolve()
assert checkpoint.parent==root/'archives'/name
assert all(hashlib.sha256((checkpoint/n).read_bytes()).hexdigest()==sha for n,sha in r['files'].items())
old=json.loads((root/'source-pin.json').read_text())['checkpoint']
code=(root/'fork-local.cs').read_text()
assert old in code
(root/('fork-'+name+'.cs')).write_text(code.replace(old,str(checkpoint)))
