from pathlib import Path
import os,subprocess,sys,json,time,shutil,urllib.request,xml.etree.ElementTree as E
root=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project');out=Path('/Users/steven/caves-of-ooo/Docs/Verification/VoxelAccessibility')/sys.argv[1];out.mkdir()
server=None
try: urllib.request.urlopen('http://localhost:8080/health',timeout=2).read()
except Exception:
 server=subprocess.Popen([shutil.which('uv'),'run','mcp-for-unity','--transport','http'],cwd='/Users/steven/unity-mcp/Server',stdout=open(out/'mcp.log','w'),stderr=subprocess.STDOUT)
 time.sleep(5)
 if server.poll() is not None:raise RuntimeError('MCP did not remain running')
cmd=['/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity','-batchmode','-projectPath',str(root),'-quit','-executeMethod','CavesOfOoo.Editor.VoxelWorldAccessibilityAuditBatch.Run','-logFile',str(out/'unity.log')]
os.environ['VOXEL_ACCESS_SAVE_COPY']=str(Path(__file__).parent/'player-copy.sav.gz')
os.environ['VOXEL_ACCESS_OUT']=str(out)
try:r=subprocess.run(cmd,cwd=root,stdout=subprocess.DEVNULL,stderr=subprocess.STDOUT)
finally:
 if server is not None:server.terminate()
errors=[x for x in (out/'unity.log').read_text(errors='replace').splitlines() if 'error CS' in x];print('C# error lines:',len(errors),flush=True)
receipt={'isolatedProject':str(root),'unityExit':r.returncode,'compileErrors':errors}
if not errors and (out/'results.xml').exists():
 x=E.parse(out/'results.xml').getroot();receipt['results']=dict(x.attrib);receipt['failures']=[{'name':t.get('fullname'),'message':t.findtext('failure/message')} for t in x.iter('test-case') if t.get('result')=='Failed']
(out/'receipt.json').write_text(json.dumps(receipt,indent=2)+'\n');print(json.dumps({**receipt,'compileErrors':errors[:8],'failures':receipt.get('failures',[])[:6]},indent=2),flush=True)
sys.exit(r.returncode)
