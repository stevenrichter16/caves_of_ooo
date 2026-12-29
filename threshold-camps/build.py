from pathlib import Path
import subprocess,sys,json,time,shutil,urllib.request,os
root=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project')
out=Path('/Users/steven/caves-of-ooo/Docs/Verification/VoxelWorld')/sys.argv[1]
out.mkdir()
server=None
try: urllib.request.urlopen('http://localhost:8080/health',timeout=2).read()
except Exception:
    server=subprocess.Popen([shutil.which('uv'),'run','mcp-for-unity','--transport','http'],cwd='/Users/steven/unity-mcp/Server',stdout=open(out/'mcp.log','w'),stderr=subprocess.STDOUT)
    time.sleep(5)
    if server.poll() is not None: raise RuntimeError('MCP did not remain running')
method=sys.argv[2] if len(sys.argv)>2 else 'CavesOfOoo.Editor.ThresholdCampsCompositionPreviewBatch.BuildAndRun'
cmd=['/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity','-batchmode','-quit','-projectPath',str(root),'-executeMethod',method,'-logFile',str(out/'unity.log')]
env=os.environ.copy();env['THRESHOLD_CAMPS_PREVIEW_OUT']=str(out)
start=time.time()
try:r=subprocess.run(cmd,cwd=root,env=env,stdout=subprocess.DEVNULL,stderr=subprocess.STDOUT)
finally:
    if server is not None:server.terminate()
lines=(out/'unity.log').read_text(errors='replace').splitlines()
errors=[x for x in lines if 'error CS' in x]
print('C# error lines:',len(errors),flush=True)
receipt={'isolatedProject':str(root),'method':method,'unityExit':r.returncode,'compileErrors':errors,'seconds':time.time()-start}
if r.returncode!=0:receipt['logTail']=lines[-60:]
(out/'build-receipt.json').write_text(json.dumps(receipt,indent=2)+'\n')
print(json.dumps(receipt,indent=2),flush=True)
sys.exit(r.returncode)
