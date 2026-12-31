"""Private per-catalog diagnosis. Apply only to the already instrumented disposable player.
The label on these builds must differ from the performance probe.
"""
import hashlib
from pathlib import Path
import sys
project=Path(sys.argv[1]).resolve()
if (project/'.git').exists() or not (project/'.grove-study').exists() or not (project/'.frame-study').exists():
    raise ValueError('Use only the disposable FrameStudy player')
probe=project/'.grove-probe'
sources=project/'Assets/Scripts'
art=sources/'Presentation/Rendering'
def add(file,key,sub):
    src=file.read_text()
    if src.count(key)!=1: raise ValueError((file,key))
    file.write_text(src.replace(key,sub))
walk=sources/'BeatingRun.cs'
trial='yield return Study(t.Name+"-walk",.6+.22*t.Keys.Length,t.Keys);'
add(walk,trial,'''ForestCounter.Enabled=true;
            '''+trial+'''
            ForestCounter.Enabled=false;
            ForestCounter.Summarize(Path.Combine(destination,t.Name+"-detail.tsv"));''')
with walk.open('a') as out:
    out.write("""
internal static class ForestCounter
{
    internal static bool Enabled;
    sealed class Group
    {
        internal int n, single;
        internal long catalog, extra;
    }
    static readonly Dictionary<(bool,string,int),Group> measured=new();
    internal static void Add(long start,long picked,long end,bool neighbor,Zone zone,int x,int y,in FlatPixelGreyboxCell flat)
    {
        var cell=zone.GetCell(x,y);
        var label=flat.Owner?.BlueprintName ?? "unclaimed";
        int state=!cell.IsVisible ? 0 : cell.Explored ? flat.GroundKind==FlatPixelGreyboxGround.Water?3:2 : 1;
        (bool,string,int) key=(neighbor,label,state);
        if(!measured.TryGetValue(key,out var g)) measured[key]=g=new Group();
        g.n++;
        if(cell.Objects.Count==1 && cell.SpatialOwners==null && cell.SpatialAnchors==null) g.single++;
        g.catalog+=picked-start; g.extra+=end-picked;
    }
    internal static void Summarize(string path)
    {
        double ms=1000.0/System.Diagnostics.Stopwatch.Frequency;
        using var file=new StreamWriter(path);
        file.WriteLine("phase\\towner\\tstate\\tcalls\\tsingle\\tpickMs\\trestMs");
        foreach(var p in measured)
        {
            var (neighbor,owner,state)=p.Key;
            string row=neighbor?"edge":"base";
            var g=p.Value;
            file.WriteLine(FormattableString.Invariant($"{row}\\t{owner}\\t{state}\\t{g.n}\\t{g.single}\\t{ms*g.catalog:F5}\\t{ms*g.extra:F5}"));
        }
        measured.Clear();
    }
}
""")
f=art/'EnvironmentSpriteRenderer.cs'
key='private bool ResolveMaterial(Zone zone,int x,int y,out FlatPixelGreyboxCell flat,out string pool)'
add(f,key,key+'''
        {
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            bool result=ForestResolve(zone,x,y,out flat,out pool,out long picked);
            if(ForestCounter.Enabled)
                ForestCounter.Add(start,picked,System.Diagnostics.Stopwatch.GetTimestamp(),_reuseSurfaceLayers,zone,x,y,flat);
            return result;
        }

        private bool ForestResolve(Zone zone,int x,int y,out FlatPixelGreyboxCell flat,out string pool,out long picked)''')
key='if (!_flatPixelGreybox.TryResolvePaint(zone, x, y, _paintArt, out flat)) return false;'
add(f,key,'''bool resolved=_flatPixelGreybox.TryResolvePaint(zone,x,y,_paintArt,out flat);
            picked=System.Diagnostics.Stopwatch.GetTimestamp();
            if (!resolved) return false;''')
probe.write_text(hashlib.sha256(probe.read_bytes()+Path(__file__).read_bytes()).hexdigest()+'\n')
