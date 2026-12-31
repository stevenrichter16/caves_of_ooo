"""Stage exact Git content over a private, warm Unity clone. No checkout of large binaries."""
import hashlib
import os
from pathlib import Path
import subprocess
import sys
import tarfile

here = Path(__file__).resolve().parent
repo = here.parents[2]
folders = ["Assets", "Packages", "ProjectSettings"]


def sync(project, revision):
    if (not (project/".grove-study").is_file() or (project/".git").exists()
            or project in repo.parents or repo in project.parents or project == repo
            or (project/"Temp/UnityLockfile").exists()):
        raise ValueError("Use an idle, disposable .grove-study clone outside the checkout")
    commit = subprocess.check_output(["git", "rev-parse", "--verify", revision+"^{commit}"],
                                     cwd=repo, text=True).strip()
    remaining = set()
    for folder in folders:
        root = project/folder
        if root.is_symlink():
            raise ValueError(str(root))
        for parent, dirs, files in os.walk(root):
            if any((Path(parent)/d).is_symlink() for d in dirs):
                raise ValueError(str(parent))
            remaining.update(Path(parent)/f for f in files)
    # Streaming keeps APFS clones of unchanged imported resources and their
    # timestamps. git archive supplies *all* production inputs even in sparse worktrees.
    with subprocess.Popen(["git", "archive", commit, *folders], cwd=repo,
                          stdout=subprocess.PIPE) as git:
        with tarfile.open(fileobj=git.stdout, mode="r|", bufsize=1048576) as archive:
            for member in archive:
                path = project/member.name
                if member.isdir():
                    path.mkdir(exist_ok=True)
                    continue
                if not member.isfile() or path.is_symlink() or not path.is_relative_to(project):
                    raise ValueError(member.name)
                remaining.discard(path)
                data = archive.extractfile(member).read()
                if not path.exists() or path.stat().st_size != len(data) or path.read_bytes() != data:
                    path.write_bytes(data)
                if (path.stat().st_mode & 0o111) != (member.mode & 0o111):
                    path.chmod(0o755 if member.mode & 0o111 else 0o644)
        if git.wait():
            raise RuntimeError("Incomplete archive")
    for path in remaining:
        path.unlink()
    # Also remove obsolete empty subdirectories so Unity cannot reimport their metas.
    for folder in folders:
        for parent, dirs, files in os.walk(project/folder, topdown=False):
            if not files and parent != str(project/folder) and not os.listdir(parent):
                os.rmdir(parent)
    (project/".grove-source").write_text(commit+"\n")
    return commit


if __name__ == "__main__":
    if len(sys.argv) != 4 or sys.argv[3] not in ("tests", "build"):
        sys.exit("stage.py <revision> <private clone> tests|build")
    project = Path(sys.argv[2]).resolve()
    commit = sync(project, sys.argv[1])
    if sys.argv[3] == "build":
        (project/".frame-study").touch()
        for program in [here.parent/"instrument.py", here.parent/"Beating"/"prepare.py", here/"prepare.py"]:
            subprocess.run([sys.executable, "-B", program, project], check=True)
        h = hashlib.sha256()
        if os.getenv("COO_STUDIES") == "1":
            h.update(b"motion studies enabled")
        # Input tables and offline reports do not run inside the player.
        # Record the C# and every injection script used by this build.
        programs = [here/"prepare.py", here/"stage.py"]
        if os.getenv("COO_STUDIES") == "1":
            programs.append(here/"motion.py")
        for path in sorted([*here.parent.glob("*.cs"), here.parent/"instrument.py",
                            *here.glob("*.cs"), *programs, *here.parent.glob("Beating/*.cs"),
                            here.parent/"Beating"/"prepare.py", here.parents[1]/"PlayHarness/BuildOnly/PlayHarnessBuild.cs"]):
            h.update(path.name.encode())
            h.update(path.read_bytes())
        (project/".grove-probe").write_text(h.hexdigest()+"\n")
    print(commit)
