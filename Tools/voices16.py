import csv,math,pathlib,collections,sys
root=pathlib.Path(__file__).resolve().parents[1]/"Build"
def read(path):
    def ints(row):
        return {k:int(i) for k,i in row.items()}
    records=list(map(ints,csv.DictReader(path.open())))
    print(path.stem)
    fields="act hand t hp last solo join duet loss total".split()
    for phase in range(4):
        rows=[r for r in records if r["act"]==phase]
        if not rows:continue
        ts=sorted(set(r["t"] for r in rows))
        pair=set(r["t"] for r in rows if r["alive"]==2)
        print("  ACT",phase,ts[0],ts[-1],"pair",len(pair),"obscuredXY",len([1 for x in rows if x["hand"] and not x["seen"]]),"peak",max(r["danger"] for r in rows),"red",max(r["red"] for r in rows),"green",max(r["green"] for r in rows),"health",rows[0]["playerHP"],"→",rows[-1]["playerHP"])
        for hand in (-1,1):
            voice=[x for x in rows if x["hand"]==hand]
            if not voice:continue
            groups=sorted(set(x["cycle"] for x in voice))
            hp=[x for j,x in enumerate(voice) if not j or x["life"]!=voice[j-1]["life"]]
            print("    hand",hand,"tick",voice[0]["t"],"to",voice[-1]["t"],"hp",[(x["t"],x["life"]) for x in hp][:8],"cycles",[(c,max(x["single"] for x in voice if x["cycle"]==c),max(x["duet"] for x in voice if x["cycle"]==c)) for c in groups])
            assert all(x["life"]<=x["max"] for x in voice)
    return records
for iv in sys.argv[1:]:
    for path in root.glob(iv+"*.voices.csv"):read(path)
