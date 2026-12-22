"""Create fresh, individually identified macOS players from a pinned project export."""

import os
import plistlib
import re
import shutil
import subprocess
import tarfile
import time
from pathlib import Path

from .storage import (
    BASE,
    REPO,
    ROOT,
    atomic,
    canonical,
    digest,
    file_hash,
    git,
    new_dir,
    read,
    require,
    safe,
    separate,
    tree_hash,
    uid,
)

HELPERS = BASE / "BuildOnly"
HID = BASE.parent / "PlayHarness/nohid.c"
PREFIX = "com.cavesofooo.playersim."


def unity(cfg):
    return Path("/Applications/Unity/Hub/Editor") / cfg["unity"] / "Unity.app/Contents/MacOS/Unity"


def clean_env():
    return {
        k: os.environ[k]
        for k in ("USER", "HOME", "PATH", "TMPDIR", "LANG", "LOGNAME")
        if k in os.environ
    }


def fingerprint(cfg):
    files = [
        "build",
        "mac",
        "checkpoints",
        "controls",
        "pixels",
        "storage",
        "transport",
        "settlement",
        "diagnostic_controls",
    ]
    return digest(
        canonical(
            [
                cfg["game"],
                cfg["unity"],
                tree_hash(HELPERS),
                file_hash(HID),
                *[file_hash(BASE / f"player_sim/{name}.py") for name in files],
            ]
        )
    )


def cache_path(cfg):
    return ROOT / ("imports-" + cfg["game"] + "-" + cfg["unity"])


def save_imports(cfg, clone):
    """Only the immutable source/asset databases, never processes, settings or packages."""
    cache = safe(cache_path(cfg))
    if cache.exists():
        return
    require(clone.parent.parent == ROOT and clone.name == "clone", "unowned cache source")
    dest = new_dir(ROOT / ("cache-" + uid()))
    library = new_dir(dest / "Library")
    for name in ("Artifacts", "ArtifactDB", "SourceAssetDB", "ShaderCache", "ShaderCache.db"):
        part = safe(clone / "Library" / name)
        if part.exists():
            subprocess.run(["/bin/cp", "-cR", part, library], check=True)
    atomic(dest / "receipt.json", {"sha256": tree_hash(library)})
    dest.rename(cache)


def export(cfg, dest):
    separate(REPO, dest)
    game = cfg["game"]
    require(
        re.fullmatch("[0-9a-f]{40}", game) and git("rev-parse", game) == game,
        "unresolved game revision",
    )
    archive = dest / "project.tar"
    with archive.open("xb") as f:
        subprocess.run(
            ["git", "-C", REPO, "archive", game, "Assets", "Packages", "ProjectSettings"],
            stdout=f,
            check=True,
        )
    source = new_dir(dest / "source")
    with tarfile.open(archive) as tf:
        for m in tf:
            require(m.isfile() or m.isdir(), "link in game export")
            tf.extract(m, source, filter="data")
    version = (source / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0]
    require(version == "m_EditorVersion: " + cfg["unity"], "wrong unity")
    clone = dest / "clone"
    separate(source, clone)
    shutil.copytree(source, clone)
    # Game runtime uses Newtonsoft, normally pulled transitively by the editor bridge.
    package = "com.unity.nuget.newtonsoft-json"
    version = read(clone / "Packages/packages-lock.json")["dependencies"][package]["version"]
    for name in ("manifest.json", "packages-lock.json"):
        path = clone / "Packages" / name
        data = read(path)
        data["dependencies"].pop("com.coplaydev.unity-mcp", None)
        if name == "manifest.json":
            data["dependencies"][package] = version
        require(b"file:" not in canonical(data), "external package")
        atomic(path, data, replace=True)
    for file in (
        "CodexMcpKickstart",
        "Diagnostics/DiagAssertTool",
        "Diagnostics/DiagCountTool",
        "Diagnostics/DiagInspectRecordTool",
        "Diagnostics/DiagQueryTool",
    ):
        for suffix in (".cs", ".cs.meta"):
            (clone / "Assets/Editor" / (file + suffix)).unlink()
    audio = clone / "ProjectSettings/AudioManager.asset"
    text = audio.read_text()
    require(text.count("m_Volume: 1") == 1, "check audio settings")
    audio.write_text(text.replace("m_Volume: 1", "m_Volume: 0"))
    shutil.copyfile(HELPERS / "SimulatorBuild.cs", clone / "Assets/Editor/SimulatorBuild.cs")
    shutil.copyfile(HELPERS / "SimulatorDriver.cs", clone / "Assets/Scripts/SimulatorDriver.cs")
    for name, files in (("hid", [HID]), ("background", [HELPERS / "Background.m"])):
        subprocess.run(
            [
                "/usr/bin/cc",
                "-dynamiclib",
                *files,
                "-o",
                dest / (name + ".dylib"),
                "-framework",
                "IOKit",
                "-framework",
                "AppKit",
            ],
            check=True,
        )
    cache = safe(cache_path(cfg))
    if cache.exists():
        require(
            tree_hash(cache / "Library") == read(cache / "receipt.json")["sha256"],
            "private import cache changed",
        )
        subprocess.run(["/bin/cp", "-cR", cache / "Library", clone], check=True)
    return clone


def domain_paths(bundle):
    require(re.fullmatch(re.escape(PREFIX) + "s[a-f0-9]{32}", bundle), "unsafe identifier")
    library = Path.home() / "Library"
    return (
        safe(library / "Application Support" / bundle),
        safe(library / "Preferences" / (bundle + ".plist")),
    )


def fresh(bundle, product):
    root, prefs = domain_paths(bundle)
    require(product == "PlayerSim" + bundle.split(".")[-1], "product mismatch")
    legacy = root.parent / "CavesPlayerSimulator" / product
    require(
        not root.exists() and not prefs.exists() and not safe(legacy).exists(),
        "identity already in use",
    )
    return root


def binary(app, bundle, product):
    info = plistlib.loads(safe(app / "Contents/Info.plist").read_bytes())
    require(
        info["CFBundleIdentifier"] == bundle
        and info["CFBundleName"] == product
        and info.get("LSBackgroundOnly") is True,
        "wrong compiled identity or focus policy",
    )
    exe = safe(app / "Contents/MacOS" / info["CFBundleExecutable"])
    require(
        exe.parent == app / "Contents/MacOS" and exe.is_file() and os.access(exe, os.X_OK),
        "missing executable",
    )
    return exe


def create(cfg, dest, count, *, deadline=None):
    clone = export(cfg, dest)
    # The editor creates its previous product folder on startup, even in batch mode.
    # Never let that be an identity intended for standalone play.
    editor_id = uid()
    settings = (dest / "source/ProjectSettings/ProjectSettings.asset").read_text()
    for original, replacement in (
        ("companyName: DefaultCompany", "companyName: SimulatorBuilds"),
        ("productName: caves-of-ooo", "productName: Editor" + editor_id),
        (
            "Standalone: com.DefaultCompany.2D-URP",
            "Standalone: com.cavesofooo.simeditor.s" + editor_id,
        ),
    ):
        require(settings.count(original) == 1, "review editor identity")
        settings = settings.replace(original, replacement)
    builds = []
    for _ in range(count):
        atomic(clone / "ProjectSettings/ProjectSettings.asset", settings.encode(), replace=True)
        token = "s" + uid()
        bundle, product = PREFIX + token, "PlayerSim" + token
        fresh(bundle, product)
        d = new_dir(dest / token)
        app, log = d / (product + ".app"), d / "build.log"
        env = dict(
            clean_env(),
            DYLD_INSERT_LIBRARIES=str(dest / "hid.dylib"),
            SIM_BUNDLE=bundle,
            COO_MAIN=str(dest / "source"),
            COO_CLONE=str(clone),
            COO_BUILD_OUT=str(app),
            COO_BUILD_LOG=str(log),
            COO_BUILD_PRODUCT=product,
        )
        print("Building", bundle, log, flush=True)
        remaining = deadline - time.monotonic() if deadline else 1500
        require(remaining > 1, "time_limit")
        with (d / "build.out").open("xb") as f:
            result = subprocess.run(
                [
                    unity(cfg),
                    "-batchmode",
                    "-nographics",
                    "-quit",
                    "-projectPath",
                    clone,
                    "-executeMethod",
                    "SimulatorBuild.Mac",
                    "-logFile",
                    log,
                ],
                env=env,
                stdout=f,
                stderr=f,
                timeout=min(remaining, 1500),
                cwd=dest,
                check=False,
            )
        text = log.read_text(errors="replace")
        require(
            result.returncode == 0
            and "error CS" not in text
            and f"SIM_RESULT {bundle} Succeeded errors=0 " in text,
            "build failed: " + str(log),
        )
        plist = safe(app / "Contents/Info.plist")
        info = plistlib.loads(plist.read_bytes())
        info["LSBackgroundOnly"] = True
        atomic(plist, plistlib.dumps(info), replace=True)
        subprocess.run(["/usr/bin/codesign", "--force", "--sign", "-", app], check=True)
        binary(app, bundle, product)
        build = dict(
            bundle=bundle,
            product=product,
            app=str(app),
            sha256=tree_hash(app),
            launcher=fingerprint(cfg),
            hid=file_hash(dest / "hid.dylib"),
            background=file_hash(dest / "background.dylib"),
            game=cfg["game"],
        )
        atomic(d / "build.json", build)
        builds.append(build)
    save_imports(cfg, clone)
    return builds
