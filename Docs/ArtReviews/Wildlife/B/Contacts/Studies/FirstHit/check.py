"""Offline, pure cel selector comparison. Python 3 and .NET 10 SDK. No Unity process."""
import argparse, difflib, os, re, shutil, subprocess, tempfile
from pathlib import Path
here = Path(__file__).resolve().parent
ap=argparse.ArgumentParser()
ap.add_argument("source", type=Path, help="production tree, before trial")
ap.add_argument("managed", type=Path, help="standalone player's Managed directory")
ap.add_argument("--sdk-root", type=Path, help="dotnet root with SDK, runtime and reference packs")
args=ap.parse_args()
name="Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.WildlifeStrikes.cs"
base=(args.source/name).read_text()
art=(args.source/name).with_name("WildlifeStrikeArt.cs").read_text()
before="                return ContactCel(row, phase, hit, dx, dy, west, out offset);"
after="""                // A level hit already has its authored cel and zero offset.
                return hit && dy == 0 ? phase : ContactCel(row, phase, hit, dx, dy, west, out offset);"""
inside="            if (dy == 0) return phase;\n\n            // Each high and low cel"
assert base.count(before)==base.count(inside)==1 and base.count("ContactCel(")==2
trial=base.replace(before,after).replace(inside,"\n            // Each high and low cel")
diff="".join(difflib.unified_diff(base.splitlines(True),trial.splitlines(True),"a/"+name,"b/"+name))
patch=here/"horizontal.patch"
# A changed method outside this patch can shift the hunk line numbers.
def content(s): return re.sub(r'^@@.*@@$', '@@', s, flags=re.M)
assert content(patch.read_text())==content(diff)
def extract(s):
    start=s.index("        internal static int StrikeCel")
    return s[start:s.index("        Tile StrikeFrame",start)]
constants=re.search(r"internal const int Hound = [^;]*;", art).group()
code="""using System;
using UnityEngine;
static class WildlifeStrikeArt { """+constants+""" }
static class Before {
"""+extract(base)+"""
}
static class Trial {
"""+extract(trial)+"""
}
class Compare {
    static int Bits(float x) => BitConverter.SingleToInt32Bits(x);
    static void Main() {
        int count=0, horizontal=0;
        for(int row=0; row<=WildlifeStrikeArt.Grove; ++row)
        for(int phase=-1; phase<=5; ++phase)
        foreach(bool hit in new[]{true,false})
        foreach(bool west in new[]{true,false})
        for(int dx=-1;dx<=1;dx++)
        for(int dy=-1;dy<=1;dy++) {
            if(dx==0 && dy==0) continue;
            int prior=Before.StrikeCel(row,phase,hit,dx,dy,west,out var a);
            int next=Trial.StrikeCel(row,phase,hit,dx,dy,west,out var b);
            if(prior!=next || Bits(a.x)!=Bits(b.x) || Bits(a.y)!=Bits(b.y) || Bits(a.z)!=Bits(b.z))
                throw new Exception($"Mismatch {row},{phase},{hit},{dx},{dy},{west}");
            ++count;
            if(row>=WildlifeStrikeArt.Hound && hit && dy==0 && phase>=0 && phase<3) ++horizontal;
        }
        Console.WriteLine($"{count} identical cel indices and bitwise offsets, {horizontal} B horizontal cases bypass ContactCel.");
    }
}
"""
root=args.sdk_root or Path(shutil.which('dotnet')).resolve().parent
if not (root/'sdk').is_dir() and (root.parent/'libexec/sdk').is_dir():
    root=root.parent/'libexec'
runtime=sorted((root/'shared/Microsoft.NETCore.App').glob('10.*'))[-1]
sdk=sorted((root/'sdk').glob('10.*'))[-1]
refs=sorted((root/'packs/Microsoft.NETCore.App.Ref').glob('10.*'))[-1]/'ref/net10.0'
with tempfile.TemporaryDirectory(dir=here) as tmp:
    t=Path(tmp)
    (t/'Compare.cs').write_text(code)
    shutil.copyfile(args.managed/'UnityEngine.CoreModule.dll',t/'UnityEngine.CoreModule.dll')
    (t/'Compare.runtimeconfig.json').write_text('{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"'+runtime.name+'"}}}')
    env=dict(os.environ,HOME=tmp,TMPDIR=tmp,DOTNET_ROOT=str(root),DOTNET_CLI_HOME=tmp,DOTNET_NOLOGO='1',
        DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1',DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_EnableDiagnostics='0')
    cmd=[root/'dotnet',sdk/'Roslyn/bincore/csc.dll','-nologo','-noconfig','-nostdlib+','-optimize+',
         '-langversion:9','-target:exe','-out:Compare.dll',*['-r:'+str(f) for f in refs.glob('*.dll')],
         '-r:UnityEngine.CoreModule.dll','Compare.cs']
    subprocess.run(cmd,check=True,cwd=tmp,env=env)
    subprocess.run([root/'dotnet','Compare.dll'],check=True,cwd=tmp,env=env)
