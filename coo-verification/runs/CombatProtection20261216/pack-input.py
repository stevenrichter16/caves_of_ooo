import sys,json,hashlib
from pathlib import Path
work=Path.home()/'coo-verification/mac-82f5cc2df-20261127'
r=Path(__file__).parent
assert not (work/'Temp/UnityLockfile').exists()
def digest(q):
 with q.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
pin=r/'workspace-files.json'
def inventory():
 files={}
 for key in ('Assets','Packages','ProjectSettings'):
  assert (work/key).is_dir()
  for q in sorted((work/key).rglob('*')):
   name=str(q.relative_to(work))
   if q.is_symlink():files[name]={'symlink':str(q.readlink())}
   elif q.is_file():files[name]=digest(q)
 return files
def rollback():
 old=Path.home()/'coo-builds/fieldcraft-and-rest-20261215'
 manifest=old/'files-sha256.json'
 assert digest(manifest)==json.loads((old/'verification.json').read_text())['file_manifest_sha256']
 rows=json.loads(manifest.read_text());root=old/'Caves of Ooo.app'
 for k,v in rows.items():
  q=root/k
  if isinstance(v,dict):assert str(q.readlink())==v['symlink']
  else:assert digest(q)==v,k
 print('previous build manifest files',len(rows))
rollback()
data=inventory()
if sys.argv[1]=='before':
 assert not pin.exists()
 pin.write_text(json.dumps(data,sort_keys=True))
else:assert json.loads(pin.read_text())==data
print(sys.argv[1],len(data),'project files',digest(pin))
