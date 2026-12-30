"""Prepare an existing, isolated Mac FrameStudy clone from a Git commit."""
from pathlib import Path
from subprocess import check_call, check_output, Popen, PIPE
from tempfile import TemporaryDirectory
import sys

here = Path(__file__).resolve().parent
repo = here.parents[2]
if len(sys.argv) != 3:
    sys.exit("stage.py <revision> <disposable .frame-study clone>")
project = Path(sys.argv[2]).resolve()
if (not (project / ".frame-study").is_file() or (project / ".git").exists()
        or project in here.parents or repo in project.parents or (project / "Temp/UnityLockfile").exists()):
    sys.exit("Close the disposable .frame-study project outside the worktree first")
commit = check_output(["git", "rev-parse", "--verify", sys.argv[1] + "^{commit}"], cwd=repo, text=True).strip()
folders = ["Assets", "Packages", "ProjectSettings"]
with TemporaryDirectory(prefix="beating-study-") as d:
    with Popen(["git", "archive", commit, *folders], stdout=PIPE, cwd=repo) as export:
        check_call(["tar", "-xf", "-", "-C", d], stdin=export.stdout)
        if export.wait():
            sys.exit("Git archive failed")
    for name in folders:
        check_call(["rsync", "-ac", "--delete", f"{d}/{name}/", f"{project}/{name}/"])
for script in [here.parent / "instrument.py", here / "prepare.py"]:
    check_call([sys.executable, script, project])
(project / ".beating-revision").write_text(commit + "\n")
print(commit)
