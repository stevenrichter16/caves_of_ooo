"""Read the named private measurements offline. Never opens a project or a player."""
from collections import Counter
from hashlib import sha256
from pathlib import Path
import csv, json, os, math, subprocess, sys, xml.etree.ElementTree as ET
from PIL import Image

HERE = Path(__file__).resolve().parent
LAB = Path(os.environ["LAB"]).resolve()
EXTRA = sys.argv[1:]
assert all(s.startswith("CR") and s[2:].isdigit() for s in EXTRA)
hashes, rows, tests = {}, [], []
colors = {"Viper": (141,170,149), "Scorpion": (169,167,166),
          "Magpie": (141,170,149), "Reedfrog": (140,145,136), "CaveBat": (165,145,122)}

def sign(path):
    p = Path(path)
    assert p.is_file() and p.is_relative_to(LAB)
    hashes[p.relative_to(LAB).as_posix()] = sha256(p.read_bytes()).hexdigest()
    return p

def read(path):
    return json.loads(sign(path).read_text())

def write(name, data):
    with (HERE/name).open("w", newline="") as out:
        w = csv.DictWriter(out, fieldnames=list(data[0]))
        w.writeheader()
        w.writerows(data)

def measure(im, species, x, y):
    # Match the observed grey under each recorded region's lighting.
    assert im.size == (1280,800)
    rgb = colors[species]
    def match(xx, yy):
        return all(abs(c-d)<=2 for c,d in zip(im.getpixel((xx,yy))[:3],rgb))
    def bar(dy):
        return sum(match(xx,y+dy) for xx in range(x-8,x+8))
    return dict(x=x,y=y,reference_rgb="/".join(map(str,rgb)),center_width=bar(0),
                lower_width=bar(11),center_pixels=sum(bar(d) for d in range(-2,2)),
                lower_pixels=bar(10)+bar(11))

def bat_image(f, sample):
    archive = sign(f.with_suffix(".rgb.zst"))
    digest = sign(f.with_suffix(".rgb.sha256")).read_text().split()[0]
    h = sha256()
    frame = None
    with subprocess.Popen(["zstd","-dcq",str(archive)], stdout=subprocess.PIPE) as proc:
        n = 0
        while raw := proc.stdout.read(1280*800*3):
            assert len(raw) == 1280*800*3
            h.update(raw)
            if n == sample: frame = raw
            n += 1
        assert proc.wait()==0 and h.hexdigest()==digest and frame is not None
    return Image.frombytes("RGB",(1280,800),frame,"raw","RGB",0,-1)

def direct(f, live=False):
    d = read(f)
    m = d["meta"]
    assert m["scale"]==1 and (m["width"],m["height"])==(1280,800)
    attack, = [e for e in d["events"] if e["kind"]=="attack"]
    frame, = [v for v in d["frames"] if v["frame"]==attack["frame"]]
    sample = frame["sample"]
    if live:
        assert frame["player"]["visible"] and frame["player"]["owner"]
        x, y = (round(frame["player"][k]) for k in ("sx","sy"))
        im = bat_image(f,sample)
    else:
        assert sample==18==m["trigger"] and frame["owner"] and frame["visible"] and frame["defender"]
        x, y = (round(m[k]) for k in ("targetX","targetY"))
        im = Image.open(sign(f.with_name(f.stem+"-18.png")))
    items = [(v,json.loads(v["PayloadJson"])) for v in d["records"]
             if v["Kind"] in ("StrikeStarted","HitRoll","Penetration","DamageDealt")]
    starts = [(v,q) for v,q in items if v["Kind"]=="StrikeStarted"]
    assert len(starts)==2 and len({q["StrikeId"] for _,q in starts})==2
    action, = {q["ActionId"] for _,q in starts}
    (actor,target,tick), = {(v["ActorId"],v["TargetId"],v["Turn"]) for v,_ in items}
    assert tick==attack["tick"]
    rolls = [q for v,q in items if v["Kind"]=="HitRoll"]
    assert len(rolls)==2
    damage = sum(q["amount"] for v,q in items if v["Kind"]=="DamageDealt")
    assert damage==sum(e["amount"] for e in d["events"] if e["kind"]=="damage")
    rows.append(dict(path=f.relative_to(LAB),origin="input" if live else "direct",
        species=m["id"],roll_seed=m.get("seed",""),sample=sample,frame=frame["frame"],tick=tick,
        actor=actor,target=target,action=action,weapon=rolls[0]["weapon"],
        rolls=" / ".join(str(q["hitRoll"])+(" landed" if q["landed"] else " missed") for q in rolls),
        penetrations="/".join(str(q["penetrations"]) for v,q in items if v["Kind"]=="Penetration"),
        damage=damage,**measure(im,m["id"],x,y)))

def bill():
    root = LAB/"CBaseS/bs-1-CBaseS/bill"
    f, = [v for v in read(root/"frames.json") if v["label"]=="paid"]
    actor,target=f["subject"]["topId"],f["player"]["topId"]
    events=[v for v in read(root/"events.json") if v["kind"] in ("attack","damage","sound") and (v["frame"],v["actor"],v["target"])==(f["frame"],actor,target)]
    (tick, action), = {(v["tick"],v["action"]) for v in events}
    assert (f["frame"],tick,f["tick"])==(673,3620,3630)
    assert [x["detail"] for x in events if x["kind"]=="sound"]==["SwingNatural","SwingNatural","HitNatural"]
    damage, = [x["amount"] for x in events if x["kind"]=="damage"]
    im=Image.open(sign(root/"paid.png"))
    x,y=(round(f["player"][k]) for k in ("sx","sy"))
    rows.append(dict(path=(root/"paid.png").relative_to(LAB),origin="input",species="Magpie",
        roll_seed="",sample="",frame=f["frame"],tick=tick,actor=actor,target=target,action=action,
        weapon="fist",rolls="left missed / right hit (visible log)",penetrations="",damage=damage,
        **measure(im,"Magpie",x,y)))

def bent():
    checks=[]
    files=[("CR2",s) for s in ("north","ne","east","se","south","sw","west","nw")]
    files.append(("CR3","south"))
    for build,side in files:
        code=side[0] if len(side)>2 else side
        p=LAB/build/("b"+side)/("11"+code.upper()+".json")
        a=read(p)
        m=a["meta"]
        f=a["frames"][m["trigger"]]
        assert m["seed"]==2 and m["id"]=="Viper" and f["hp"]==36 and f["traveler"]["state"]=="Hurt"
        assert any(e["detail"]=="You are poisoned!" for e in a["events"] if e["frame"]==f["frame"])
        assert f["visible"] and f["owner"] and f["defender"]
        dx,dy=m["dx"],m["dy"]
        base_y=-dy*(4 if dx else 3)
        step=f["step"]%16
        # Independent check of the unblocked near-side anchor using the recorded pose.
        poses={3:(.5,-.75,-4,1.04,.91),4:(.5,-1,-7,1.1,.78),6:(1.25,-1.5,-17,1.16,.58)}
        px,py,deg,sx,sy=poses[{3:3,4:4,5:4,6:6,7:4,8:6,9:4,10:6,11:3,12:3}[step]]
        angle=math.radians(deg)
        ax,ay=-4*dx,9*dy
        rx=round(sx*ax*math.cos(angle)-sy*ay*math.sin(angle)+px-ax)
        ry=round(sx*ax*math.sin(angle)+sy*ay*math.cos(angle)+py-ay)
        x=y=0
        if dy<0: y=min(4,max(1,ry+1))
        elif dy>0 and dx<0: y=min(-1,max(-5,ry+2))
        elif dy>0:
            x=min(2,max(0,rx))+dx
            y=min(-1,max(-7,ry+dx-1))
        tile=f["tile"]
        assert (tile["m03"]*16,tile["m13"]*16)==(x,y+base_y)
        first=[]
        for z in a["frames"][m["trigger"]:]:
            if z["tile"]["body"]["sprite"]!=tile["body"]["sprite"]: break
            first.append(z)
            assert (z["tile"]["m03"],z["tile"]["m13"])==(tile["m03"],tile["m13"])
        checks.append(dict(path=p.relative_to(LAB),trigger=f["sample"],frame=f["frame"],step=f["step"],
            phase=step,dx=dx,dy=dy,base_y=base_y,extra_x=x,extra_y=y,observed_x=tile["m03"]*16,
            observed_y=tile["m13"]*16,impact_samples=len(first),last_step=first[-1]["step"]))
    write("Bent.csv",checks)

def daze():
    result=[]
    for build in ("CR0","CR3",*EXTRA):
        for f in sorted((LAB/build).glob("paid-billfight*/encounter.json")):
            d=read(f)
            m=d["meta"]
            if m["id"]!="Magpie": continue
            procs=[q for q in d["records"] if q["Kind"]=="ClassEffectRolled" and
                   q["TargetId"]==m["actorId"] and json.loads(q["PayloadJson"]).get("effect")=="Stunned"]
            fired=sum(json.loads(q["PayloadJson"])["fired"] for q in procs)
            def marks(part):
                return "/".join(str(e["frame"]) for e in d["events"] if part in str(e["detail"]).lower())
            glyph=[v["frame"] for v in d["frames"] if
                   (((v.get("subject") or {}).get("tile") or {}).get("body") or {}).get("texture")
                   =="Live16x24 World Glyph Fallback"]
            result.append(dict(path=f.relative_to(LAB),rolled=len(procs),fired=fired,
                onset=marks("magpie is stunned!"),blocked=marks("magpie is stunned and cannot act!"),
                released=marks("magpie is no longer stunned"),counter=marks("magpie -> player"),
                glyph_frames=len(glyph),first_glyph=min(glyph,default=""),last_glyph=max(glyph,default="")))
    write("Daze.csv",result)

def frog():
    f=LAB/"CR4/paid-reedfight/encounter.json"
    d=read(f)
    end,=[e for e in d["events"] if e["detail"]=="reedfrog is no longer stunned."]
    assert end["frame"]==228 and end["tick"]==3630
    archive=sign(f.with_suffix(".rgb.zst"))
    digest=sign(f.with_suffix(".rgb.sha256")).read_text().split()[0]
    h=sha256()
    checks=[]
    with subprocess.Popen(["zstd","-dcq",str(archive)], stdout=subprocess.PIPE) as proc:
        for t in d["frames"]:
            buf=proc.stdout.read(1280*800*3)
            assert len(buf)==1280*800*3
            h.update(buf)
            if not (t["frame"]==170 or 221<=t["frame"]<=259): continue
            a=t["subject"]
            assert a["owner"] and a["visible"] and a["explored"] and a["top"]=="Reedfrog"
            x,y=round(a["sx"]),round(a["sy"])
            delta=[buf[k+2]-buf[k] for iy in range(y-10,y+11) for ix in range(x-8,x+8)
                   for k in [3*((799-iy)*1280+ix)]]
            checks.append(dict(frame=t["frame"],tick=t["tick"],unity_seconds=t["unity"],
                cell_x=x,cell_y=y,blue_minus_red_above_30=sum(v>30 for v in delta),
                red_minus_blue_above_50=sum(v< -50 for v in delta)))
        assert not proc.stdout.read() and proc.wait()==0 and h.hexdigest()==digest
    write("Reedfrog.csv",checks)

def suites():
    names={}
    for label in ("CR1-contact","CR1-clock","CR2-focus","CR3-focus","CR3-all",
                  *(p.stem for v in EXTRA for p in sorted((LAB/"notes/technical").glob(v+"-*.xml")))):
        f = LAB/("notes/technical/"+label+".xml")
        if not f.is_file() and label.split("-")[0] in EXTRA: continue
        root=ET.parse(sign(f)).getroot()
        cases=list(root.iter("test-case"))
        names[label]={c.get("fullname") for c in cases}
        counts=Counter(c.get("result") for c in cases)
        assert len(cases)==len(names[label])==int(root.get("total"))
        for status in ("Passed","Skipped","Failed"):
            assert counts[status]==int(root.get(status.lower()))
        def n(s):
            return sum(c.get("name").startswith("WildlifeContact"+s) for c in cases)
        tests.append(dict(suite=label,utc_end=root.get("end-time"),cases=len(cases),passed=counts["Passed"],
            failed=counts["Failed"],skipped=counts["Skipped"],contacts=n(""),bent=n("TracksABent"),
            paired=n("KeepsASecondWeapon"),dazed=n("StunKeeps"),
            other_results=" | ".join(c.get("name") for c in cases if c.get("result")!="Passed")))
    assert names["CR3-focus"] <= names["CR3-all"]
    absent=sorted(names["CR2-focus"]-names["CR3-all"])
    assert all("Reedfrog" in n for n in absent)
    write("Coverage.csv",[dict(cr2_only=n,also_present_in=" / ".join(k for k in names
         if k.split("-")[0] in EXTRA and n in names)) for n in absent])
    assert names["CR1-contact"]==names["CR1-clock"]

builds=[]
probe=sign(LAB/"notes/Creturn/technical/probe/DSave.cs").read_bytes()
for build in ("CBaseS","CR0","CR1","CR2","CR3","CR3Sight","BR9",*EXTRA):
    rev=sign(LAB/build/"revision.txt").read_text().strip()
    assert len(rev)==40
    for k in ("timing-fingerprint.json","saves-fingerprint.json","bsave-fingerprint.json","BSave.cs","DPaid.cs"):
        if (LAB/build/k).exists(): sign(LAB/build/k)
    b=read(LAB/build/"bsave-fingerprint.json")
    t=read(LAB/build/"timing-fingerprint.json")
    if build in ("CBaseS","CR2","CR3",*EXTRA):
        assert b["revision"]==rev
        assert sha256(probe.replace(b"@REVISION@",rev.encode())).hexdigest()==b["files"]["DSave.cs"]
        for c in ("DPaid.cs","BSave.cs"):
            assert hashes[build+"/"+c]==b["files"][c]==hashes["CBaseS/"+c]
        assert hashes[build+"/timing-fingerprint.json"]==hashes["CBaseS/timing-fingerprint.json"]
    builds.append(dict(build=build,revision=rev,**b["files"],
        **{Path(k).name:v for k,v in t.items() if k.endswith(".cs")}))
write("Builds.csv",builds)
for fn in ("Windows.csv","Sources.json"):
    sign(LAB/"notes/Creturn/technical/TimeCR2"/fn)
for trace in ("CR3Sight","CBaseSight"):
    sign(LAB/trace/"revision.txt")
    sign(LAB/trace/"sight.patch")
    receipt={"Assets/Scripts/"+line.split()[0]:line.split()[1:] for line in
             sign(LAB/trace/"sight-hashes.txt").read_text().splitlines()}
    traced=[r for r in csv.DictReader((HERE/"Source.csv").open()) if r["comparison"]==trace and r["pre_trace_sha256"]]
    assert len(traced)==3
    for r in traced:
        assert receipt[r["file"]]==[r["pre_trace_sha256"],r["private_sha256"]]
        if trace=="CR3Sight": assert r["pilot_sha256"]==r["pre_trace_sha256"]
bill()
direct(LAB/"BR9/paid-bat/encounter.json",True)
for route in ("CR2/bpaired","CR3/bpaired","CR3/bhands","CR3/bothers",
              *(build+"/"+d for build in EXTRA for d in ("bpaired","bothers"))):
    fs=sorted((LAB/route).glob("[0-9][0-9]*.json"))
    if not fs and route.split("/")[0] in EXTRA: continue
    assert len(fs)==4,route
    for f in fs: direct(f)
def compare(a,b):
    for r in rows:
        if not str(r["path"]).startswith(a+"/"): continue
        other=[q for q in rows if str(q["path"])==str(r["path"]).replace(a+"/",b+"/",1)]
        if not other: continue
        q,=other
        assert all(q[k]==r[k] for k in ("species","roll_seed","tick","rolls","penetrations","damage","x","y"))
compare("CR2/bpaired","CR3/bpaired")
for b in EXTRA:
    compare("CR3/bpaired",b+"/bpaired")
    compare("CR3/bothers",b+"/bothers")
bent()
daze()
if 'CR4' in EXTRA: frog()
suites()
write("Tests.csv",tests)
write("Contacts.csv",rows)
write("Inputs.csv",[dict(path=k,sha256=v) for k,v in sorted(hashes.items())])
print(len(tests),"suites,",len(rows),"shots,",len(hashes),"hashed inputs.")

files=sorted(p for p in HERE.iterdir() if p.suffix in (".csv",".py",".md"))
(HERE/"SHA256.txt").write_text("".join(sha256(p.read_bytes()).hexdigest()+"  "+p.name+"\n" for p in files))
