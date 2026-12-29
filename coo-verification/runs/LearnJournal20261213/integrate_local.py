from pathlib import Path
import subprocess,sys
root=Path('/Users/steven/caves-of-ooo')
r=Path(__file__).resolve().parent
def git(*args,check=True):
    return subprocess.run(['git','-C',str(root),*args],check=check,capture_output=True,text=True).stdout.strip()
expected='2bf24151fbd72418b665bf0f0ee0073dfc2d7bad'
head=sys.argv[1]
assert git('rev-parse','refs/remotes/origin/main')==head
assert git('rev-parse','HEAD')==expected and git('branch','--show-current')=='main'
assert not git('diff','--cached','--name-only')
owned=set(git('diff','--name-only',expected,head).splitlines())
wip={p:r/'work-in-progress-comparison'/Path(p).name for p in owned if (r/'work-in-progress-comparison'/Path(p).name).is_dir()}
assert len(wip)==3
changes=set(git('diff','--name-only','--',*owned).splitlines())|set(git('ls-files','--others','--exclude-standard','--',*owned).splitlines())
assert changes==set(wip),(set(wip),changes)
for p,d in wip.items():
    assert (root/p).read_bytes()==(d/'local').read_bytes() and (d/'merged').is_file()
    assert (d/'incoming').read_bytes()==subprocess.check_output(['git','-C',str(root),'show',head+':'+p])
assert '--apply' in sys.argv or '--check' in sys.argv
if '--check' in sys.argv:
    print('All existing local changes on the 3 overlapping files match their backups. No other changed paths overlap.')
    sys.exit()
def atomic(p,raw):
    target=root/p
    temp=target.with_name(target.name+'.journal-transfer.tmp')
    with temp.open('xb') as f:f.write(raw)
    temp.chmod(target.stat().st_mode)
    temp.replace(target)
# Preserve byte copies off-repository. Only the three guarded working files need to move through the fast-forward.
try:
    git('restore','--worktree','--source=HEAD','--',*wip)
    git('merge','--ff-only','--no-autostash',head)
finally:
    rev=git('rev-parse','HEAD')
    assert rev in {expected,head}
    for p,d in wip.items():
        candidate=(d/('merged' if rev==head else 'local')).read_bytes()
        assert (root/p).read_bytes() in {(d/name).read_bytes() for name in ('base','local','incoming','merged')}
        atomic(p,candidate)
assert rev==head
assert set(git('diff','--name-only','--',*owned).splitlines())==set(wip)
assert not git('diff','--cached','--name-only')
print('main fast-forwarded. All 3 previously edited working files retain their local changes.')
