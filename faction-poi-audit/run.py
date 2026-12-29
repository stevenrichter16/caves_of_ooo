from pathlib import Path
import os,subprocess,json,time,shutil,urllib.request
root=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project');out=Path('/Users/steven/caves-of-ooo/Docs/Verification/FactionPOI/FP01-native-census')
server=None
try:urllib.request.urlopen('http://localhost:8080/health',timeout=2).read()
except Exception:
 server=subprocess.Popen([shutil.which('uv'),'run','mcp-for-unity','--transport','http'],cwd='/Users/steven/unity-mcp/Server',stdout=open(out/'mcp.log','w'),stderr=subprocess.STDOUT)
 time.sleep(5)
 if server.poll() is not None:raise RuntimeError('MCP did not remain running')
env=dict(os.environ,FACTION_POI_OUT=str(out))
cmd=['/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity','-batchmode','-projectPath',str(root),'-quit','-executeMethod','CavesOfOoo.Editor.FactionPoiCensus.Run','-logFile',str(out/'unity.log')]
try:r=subprocess.run(cmd,cwd=root,env=env,stdout=subprocess.DEVNULL,stderr=subprocess.STDOUT)
finally:
 if server is not None:server.terminate()
errors=[l for l in (out/'unity.log').read_text(errors='replace').splitlines() if 'error CS' in l]
print('C# error lines:',len(errors),flush=True)
receipt={'isolatedProject':str(root),'unityExit':r.returncode,'compileErrors':errors}
if not errors and (out/'native-census.json').exists():
 d=json.loads((out/'native-census.json').read_text());receipt.update(complete=d['complete'],rows=len(d['rows']),generationErrors=[x['id'] for x in d['rows'] if x['error']],runtimeErrors=d['errors'],diagDrops=sum(x['diagDropped'] for x in d['rows']))
(out/'receipt.json').write_text(json.dumps(receipt,indent=2)+'\n');print(json.dumps(receipt,indent=2),flush=True)
