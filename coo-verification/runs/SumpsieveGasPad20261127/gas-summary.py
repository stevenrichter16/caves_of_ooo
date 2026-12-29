import json,sys
r=json.load(open(sys.argv[1]))["data"]["result"]
print({k:r[k] for k in ("zone","x","y","tick","hp","mode","gas","pad")},r["torch"])
print("Clouds:",[(i["x"],i["y"],i["density"],i["creator"]) for i in r["items"] if i["density"] is not None])
print("Mire:",next((i for i in r["items"] if i["id"]=="11384"),None))
print([line for line in r["log"] if not line.startswith("ÍÍ")][-6:])
