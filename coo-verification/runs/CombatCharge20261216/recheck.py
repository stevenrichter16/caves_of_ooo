from pathlib import Path
import hashlib,json
original=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
d=json.loads((Path(__file__).parent/'production-before.json').read_text())
assert len(d)==4 and all(hashlib.sha256((original/k).read_bytes()).hexdigest()==v for k,v in d.items())
print('4 save hashes match')
