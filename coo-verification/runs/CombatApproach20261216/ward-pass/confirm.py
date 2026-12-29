import sys,hashlib,re,json,pathlib,xml.etree.ElementTree as E
p=pathlib.Path(__file__).resolve().parent;d=p.parent
for case in ['mixed','film','actor','many','pack','clean']:
 path=d/('ward-final-'+case)
 first,last=(path/'gleam.txt').read_text().splitlines()
 log=[l[5:] for l in (path/'result.txt').read_text().splitlines() if l.startswith('log: ')]
 assert sum('Rinse acid with 2 clean water' in line for line in log)==(case in ['actor','mixed','film']),(case,log)
 assert sum('Nothing to cleanse on equipped gear' in line for line in log)==(case not in ['mixed','many'])
 assert sum('cleared charring' in line for line in log)==(case in ['mixed','many']),(case,log)
 assert sum('is no longer corroding' in line for line in log)==(2 if case=='many' else 0),(case,log)
 if case in ['mixed','many']:
  assert last.startswith('3830 slot=3 cd=14 ') and 'char=True,fuel=0.12' in first and 'char=False,fuel=0.4' in last
  assert first.split(' pack=')[1]==last.split(' pack=')[1] and 'char=True,fuel=0.27' in last
 else:assert first==last
 if case=='film':assert 'liquid=acid/21' in last
 if case=='mixed': assert 'acid=True' in last and any('5 acid damage' in line for line in log)
 if 'continued' in sys.argv and case!='clean':
  c=d/('continued-ward-final-'+case)
  assert (c/'gleam.txt').read_text().strip()==last
  for f in ['zone=','effects=','subject ','pack:','actor: sari-snake']:
   read=lambda t:sorted(l for l in t.read_text().splitlines() if l.startswith(f))
   assert read(path/'result.txt')==read(c/'continued.txt'),(case,f,read(path/'result.txt'),read(c/'continued.txt'))
 print(case,'checked', last[:18])
for x in (p/'owned').read_text().splitlines():
 assert pathlib.Path(x).read_bytes()==(p/'last'/x).read_bytes()==(pathlib.Path.home()/'coo-verification/clone4'/x).read_bytes(),x
t=E.parse(d/'ward-confirmed.xml').getroot();assert t.get('passed')=='586' and t.get('failed')=='0'
a=json.loads((d/'production-before.json').read_text())
base=pathlib.Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
assert all(hashlib.sha256((base/k).read_bytes()).hexdigest()==v for k,v in a.items())
print('Original saves match. All five source and test files match the isolated project.')
