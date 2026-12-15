from pathlib import Path
from hashlib import sha256
from zipfile import ZipFile,ZIP_DEFLATED
import sys,json
root=Path(__file__).resolve().parent.parent
out=root/'Build'
music='--music' in sys.argv
skip='--initial' in sys.argv
prefix='preflight' if skip else ('audio' if music else 'passage')
old={}
if (out/(prefix+'-hashes.json')).exists() and '--all' not in sys.argv:
 old=json.loads((out/(prefix+'-hashes.json')).read_text())
files={}
def add(path):
 if not path.is_file() or path.suffix.lower() in ('.pyc','.bak','.tmp') or path.name.startswith('.'):return
 key=path.relative_to(root).as_posix()
 if key.startswith('Aftertides/Music/')!=music:return
 if skip and key.startswith('Aftertides/VFX/Weather') and not (root/'Aftertides/VFX/WeatherCharts.cs').exists():return
 files[key]=sha256(path.read_bytes()).hexdigest()
for folder in ('Aftertides','SoundingLab'):
 for path in (root/folder).rglob('*'):add(path)
for path in ('Tools/heritage.py','Docs/Heritage.zh-Hans.json','Docs/Heritage.en-US.json','Docs/Cloudbank.zh-Hans.json','Docs/Cloudbank.en-US.json','Docs/Strand.zh-Hans.json','Docs/Strand.en-US.json','Docs/Soundings.en-US.json','Docs/Soundings.zh-Hans.json','Docs/Wardrobe.zh-Hans.json','Docs/Wardrobe.en-US.json','Docs/Jewel.zh-Hans.json','Docs/Jewel.en-US.json','Tools/server.py','BuildMod.ps1','Tools/passage_stage.py','Tools/passage_integrate.py'):
 add(root/path)
name=sys.argv[1]
assert name.isalnum()
zpath=out/(name+'.zip')
new={k:v for k,v in files.items() if k not in old or old[k]!=v}
with ZipFile(zpath,'w',ZIP_DEFLATED,compresslevel=5)as z:
 for k,v in sorted(new.items()):z.write(root/k,k)
 z.writestr('Manifest-'+name+'.json',json.dumps(new,sort_keys=True))
(out/(prefix+'-hashes.json')).write_text(json.dumps(files,sort_keys=True))
print(name,'projects',len(files),'updated',len(new),'bytes',zpath.stat().st_size,'sha256',sha256(zpath.read_bytes()).hexdigest())
