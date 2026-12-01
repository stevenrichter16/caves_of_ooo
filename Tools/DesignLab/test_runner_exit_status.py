"""Exercise the tracked runner's shell contract; no game code or .NET is run.

Run from the repository root:
    python3 -m unittest discover -s Tools/DesignLab -p 'test_*.py' -v
"""
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


REPO = Path(__file__).resolve().parents[2]
RUNNER = REPO / "Tools/EditModeRunner/run.sh"


class RunnerExitStatusTests(unittest.TestCase):
    def invoke(self, worker_status=0, build_status=0, patch_status=0):
        with tempfile.TemporaryDirectory(prefix="coo lab runner ") as folder:
            root = Path(folder)
            shutil.copy2(RUNNER, root / "run.sh")
            mock_bin = root / "mock-bin"
            mock_bin.mkdir()
            # These controlled processes exercise shell behavior, not NUnit,
            # Unity or the production game's implementation.
            scripts = {
                "python3": '#!/bin/sh\nexit "$COO_PROBE_PATCH_STATUS"\n',
                "dotnet": '''#!/bin/sh
if [ "$1" = "build" ]; then
    if [ "$COO_PROBE_BUILD_STATUS" != "0" ]; then
        echo 'controlled.cs(1): error CS0001: controlled build failure'
    fi
    exit "$COO_PROBE_BUILD_STATUS"
fi
echo 'Test Count: 1'
if [ "$COO_PROBE_WORKER_STATUS" = "0" ]; then
    echo 'Overall result: Passed'
else
    echo 'Overall result: Failed'
fi
exit "$COO_PROBE_WORKER_STATUS"
''',
            }
            for name, content in scripts.items():
                path = mock_bin / name
                path.write_text(content, encoding="utf-8")
                path.chmod(0o755)
            env = dict(os.environ)
            env.update({
                "PATH": str(mock_bin) + os.pathsep + env.get("PATH", ""),
                "COO_PROBE_WORKER_STATUS": str(worker_status),
                "COO_PROBE_BUILD_STATUS": str(build_status),
                "COO_PROBE_PATCH_STATUS": str(patch_status),
            })
            return subprocess.run(
                ["/bin/sh", str(root / "run.sh"), "class =~ /Probe/", "receipt.xml"],
                cwd=root, env=env, text=True, capture_output=True, timeout=10,
            )

    def test_passing_worker_returns_success(self):
        result = self.invoke()
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertIn("Overall result: Passed", result.stdout)

    def test_failing_worker_preserves_failure(self):
        result = self.invoke(worker_status=1)
        self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
        self.assertIn("Overall result: Failed", result.stdout)

    def test_distinct_worker_failure_is_preserved(self):
        result = self.invoke(worker_status=70)
        self.assertEqual(result.returncode, 70, result.stdout + result.stderr)

    def test_build_failure_remains_two(self):
        result = self.invoke(build_status=9)
        self.assertEqual(result.returncode, 2, result.stdout + result.stderr)

    def test_patch_failure_remains_nonzero(self):
        result = self.invoke(patch_status=13)
        self.assertEqual(result.returncode, 13, result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()
