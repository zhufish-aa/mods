"""Verify one local music delivery; no app or profile directory is in scope."""
from pathlib import Path, PurePosixPath
import csv,sys,zipfile,hashlib,re,json,subprocess,io,math,os,shutil
import numpy as np
home=Path(__file__).resolve().parents[1]
stage=home/'Stage'
bundle=sys.argv[1]
checksum=sys.argv[2]
assert re.fullmatch(r"Concertmaster-[-a-zA-Z0-9]+",bundle)
archive=stage/(bundle+'.zip')
root='Contrib/Concertmaster/'
licenseRoot='Aftertides/Licenses/Concertmaster/'
metadataRoot=root+'Metadata/'
musicRoot='Aftertides/Music/'
def sha(b): return hashlib.sha256(b).hexdigest()
def checkedName(n):
 assert re.fullmatch('[a-zA-Z0-9_./+-]+',n),n
 assert not n.startswith('/') and not '..' in n and '/' in n
 assert n.startswith((musicRoot,metadataRoot,licenseRoot,root+'Manifests/'))
 path=home/n
 assert home in path.resolve().parents and path.resolve()==path
 return path
def readAll():
 assert sha(archive.read_bytes())==checksum
 with zipfile.ZipFile(archive) as z:
  assert len(z.namelist())==len(set(k.lower() for k in z.namelist()))
  assert sum(x.file_size for x in z.infolist()) < 350*2**20
  manifest=root+'Manifests/'+bundle+'.tsv'
  md=z.read(manifest)
  assert z.comment==('SHA-256 '+sha(md)+'  '+manifest).encode()
  rows=list(csv.DictReader(io.StringIO(md.decode('utf-8-sig')),delimiter='\t'))
  assert len(rows)==len(z.namelist()) and len({r['archive_path'] for r in rows})==len(rows)
  actual={manifest:md}
  for row in rows:
   n=row['archive_path']
   checkedName(n)
   if n==manifest:
    assert row["sha256"]=="see-ZIP-comment" and len(md)==int(row["bytes"]); continue
   assert n not in actual and row['target_directory']==str(PurePosixPath(n).parent),n
   x=z.read(n)
   assert len(x)==int(row['bytes']) and sha(x)==row['sha256'],n
   actual[n]=x
  assert len(actual)==len(z.namelist())
 return actual
def decode(data,d):
 cmd=['ffmpeg','-nostdin','-hide_banner','-loglevel','error','-xerror','-i','pipe:0','-map','0:a:0','-c:a','pcm_f32le','-f','f32le','pipe:1']
 p=subprocess.run(cmd,input=data,capture_output=True,creationflags=subprocess.CREATE_NO_WINDOW,timeout=25)
 assert p.returncode==0,p.stderr[:200]
 arr=np.frombuffer(p.stdout,dtype='<f4').reshape((-1,2))
 assert np.isfinite(arr).all()
 assert len(arr)==d['frames'],(d['file'],len(arr),d['frames'])
 assert np.max(np.abs(arr))<.998 and np.std(arr)>.018
 jumps=np.abs(arr[-1]-arr[0])
 ref=np.percentile(np.abs(arr[2::32]-arr[1:-1:32]),99.5)
 assert max(jumps)<max(.004,ref*1.2),(d['file'],jumps,ref)
 assert np.max(np.abs(arr[:44100]))>.01
 return len(arr),float(np.max(jumps)),float(ref)
def inspect():
 actual=readAll()
 pieces=[]
 for n,raw in actual.items():
  if not n.startswith(metadataRoot):continue
  d=json.loads(raw)
  filename=d['file']
  assert filename.endswith('.ogg') and Path(filename).name==filename
  assert n==metadataRoot+filename[:-4]+'.json'
  content=actual[musicRoot+filename]
  assert sha(content)==d['sha256']
  assert d['sample_rate']==44100 and d['loop'] and d['loop_start_sample']==0
  assert d['loop_end_sample_exclusive']==d['frames']
  assert 0<=d['boss_index']<20 and 1<=d['phase']<=4
  assert 0<d['bpm_quarter']<330 and d['bars']>5
  assert len(d['bar_start_sec'])==d['bars']
  assert all(d[k] and sorted(d[k])==d[k] and d[k][0]>=0 and d[k][-1]<=d['seconds']+.01 for k in ('bar_start_sec','accent_sec','phrase_downbeats_sec'))
  count,seam,ref=decode(content,d)
  pieces.append((filename,d['boss_index'],d['phase'],d['chart_digest'],count,seam,ref,d['loudness_lufs'],d['true_peak_dbtp']))
  print(filename, count, 'seam',round(seam,6),'reference',round(ref,5),flush=True)
 assert len(set(a[3] for a in pieces))==len(pieces)==sum(k.endswith('.ogg') for k in actual)
 assert len(set((a[1],a[2]) for a in pieces))==len(pieces)
 print('verified',len(pieces),'movements',round(sum(a[4] for a in pieces)/44100,2),'seconds',flush=True)
 if '--merge' in sys.argv:
  # Keep both editions. Never overwrite any previously archived development audio.
  version=stage/('Before-'+bundle)
  for n,raw in actual.items():
   dst=checkedName(n)
   if dst.exists():
    if dst.read_bytes()==raw:continue
    old=version/n
    old.parent.mkdir(parents=True,exist_ok=True)
    if old.exists():assert old.read_bytes()==dst.read_bytes()
    else:shutil.copy2(dst,old)
  for n,raw in actual.items():
   dst=checkedName(n)
   if dst.exists() and dst.read_bytes()==raw:continue
   dst.parent.mkdir(parents=True,exist_ok=True)
   pre=stage/(bundle+'.swap')
   pre.write_bytes(raw)
   assert pre.read_bytes()==raw
   os.replace(pre,dst)
  assert all(checkedName(n).read_bytes()==v for n,v in actual.items())
  print('all files imported and read back')
  with open(home/'Build'/(bundle+'-windows.tsv'),'w',encoding='utf8',newline='') as out:
   writer=csv.writer(out,delimiter='\t')
   writer.writerow(('asset','index','phase','chart','frames','seam','ref','lufs','truepeak'));writer.writerows(sorted(pieces))
if __name__=='__main__':inspect()
