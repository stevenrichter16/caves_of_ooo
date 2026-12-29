import hashlib,json,os,plistlib,signal,subprocess,time
from pathlib import Path
folder=Path("/Users/steven/coo-verification/builds/mac-fbc34ce26-20261126")
record=json.loads((folder/"startup-work.json").read_text())
text=(folder/"player-startup.log").read_text(errors="replace")
assert "[Bootstrap] DONE." in text
assert subprocess.check_output(["ps","-p",str(record["pid"]),"-o","comm="],text=True).strip()==record["exe"]
os.kill(record["pid"],signal.SIGTERM)
for _ in range(50):
 if not subprocess.run(["ps","-p",str(record["pid"]),"-o","pid="],stdout=subprocess.DEVNULL).returncode==0: break
 time.sleep(.1)
else: raise RuntimeError("Own player did not stop")
before=plistlib.loads((folder/"startup-prefs-before.plist").read_bytes())
after=plistlib.loads(subprocess.check_output(["defaults","export",record["domain"],"-"]))
changed=sorted(k for k in set(before)|set(after) if before.get(k)!=after.get(k))
subprocess.run(["defaults","import",record["domain"],str(folder/"startup-prefs-before.plist")],check=True,stdout=subprocess.DEVNULL)
restored=plistlib.loads(subprocess.check_output(["defaults","export",record["domain"],"-"]))
assert restored==before
normalRoots=[Path("/Users/steven/Library/Application Support/DefaultCompany/caves-of-ooo"),Path("/Users/steven/Library/Application Support/com.DefaultCompany.2D-URP")]
saveBefore=json.loads((folder/"startup-saves-before.json").read_text())
saveAfter={str(f):hashlib.sha256(f.read_bytes()).hexdigest() for normal in normalRoots for f in normal.rglob("Quick.*") if f.is_file()}
assert saveBefore==saveAfter
app=Path(record["exe"]).parents[2]
assert all(hashlib.sha256((app/f).read_bytes()).hexdigest()==sha for f,sha in record["playerPins"].items())
result={"build":record["build"],"sourceCommit":record["build"]["commit"],"committedInputs":record["committedSourcePins"],"inputManifestSHA256":hashlib.sha256((folder/"input-pins.json").read_bytes()).hexdigest(),"runtimeSourcesChangedAfterBuild":record["runtimeChangedAfterBuild"],"importChangedFiles":len(record["sourceChangedAfterBuild"]),"appFilesVerified":len(record["playerPins"]),"previousAppFilesVerified":record["previousFilesVerified"],"universalBinaries":record["architectures"],"startupCompleted":True,"bootLine":[line for line in text.splitlines() if "[Bootstrap] DONE." in line][-1],"playerStopped":True,"normalSaveFilesPreserved":len(saveBefore),"normalSaveRoots":[str(p) for p in normalRoots],"priorStartupScope":"Initial launch checked 860 editor-root Quick files only; four player-root files had no fresh pre-run hashes. This repeated launch freshly checks both roots.","preferencesLogicallyRestored":restored==before,"changedPreferenceKeys":changed,"logSHA256":hashlib.sha256((folder/"player-startup.log").read_bytes()).hexdigest(),"packagedGameplayVerified":False,"physicalIntelVerified":False,"hardware":"Apple M5"}
(folder/"startup-verification.json").write_text(json.dumps(result,indent=2))
print(json.dumps({k:v for k,v in result.items() if k not in ["build","universalBinaries"]}))

