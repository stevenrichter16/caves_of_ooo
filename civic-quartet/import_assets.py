from pathlib import Path
import shutil,json,hashlib,re
r=Path('/Users/steven/caves-of-ooo');clone=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project');out=Path('/Users/steven/.cache/caves-of-ooo-validation/civic-quartet')
receipt={}
for name in ['Gantry','Tine','Quillhold','Tally']:
 folder=Path('Assets/Resources/'+name+'Voxel3D')
 for p in sorted((clone/folder).rglob('*')):
  if not p.is_file():continue
  rel=p.relative_to(clone);q=r/rel;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);receipt[str(rel)]=hashlib.sha256(p.read_bytes()).hexdigest()
 p=clone/(str(folder)+'.meta');shutil.copy2(p,r/(str(folder)+'.meta'));receipt[str(folder)+'.meta']=hashlib.sha256(p.read_bytes()).hexdigest()
# Generated matching Unity .meta importer settings must agree with existing templates except GUID.
for rel in receipt:
 if not rel.endswith('.meta'):continue
 p=r/rel;s=p.read_text();kind='folder' if 'folderAsset: yes' in s else 'library' if p.name=='Library.asset.meta' else 'prefab' if '.prefab.meta' in rel else 'mesh'
 template=r/({'folder':'Assets/Resources/LastCounterVoxel3D.meta','library':'Assets/Resources/LastCounterVoxel3D/Library.asset.meta','prefab':'Assets/Resources/LastCounterVoxel3D/lastcounter-wall-0.prefab.meta','mesh':'Assets/Resources/LastCounterVoxel3D/lastcounter-wall-0.asset.meta'}[kind])
 norm=lambda x:re.sub(r'guid: [0-9a-f]+','guid: GUID',x)
 assert norm(s)==norm(template.read_text()),rel
(out/'imported-assets.json').write_text(json.dumps(receipt,indent=2)+'\n');print('Installed',len(receipt),'generated asset/meta files; importer templates match except GUID.')
