"""Launch local-only tModLoader dedicated QA profile; never writes to the installation."""
from pathlib import Path
import os,sys,time,subprocess,re,secrets,queue,threading
w=Path(__file__).resolve().parent.parent
lab=w/'Lab';engine=w/'Engine'
user=w/'Temp'/'Profile'
tm=Path('D:/steam/steamapps/common/tModLoader')
env=dict(os.environ)
env.update(TMP=str(w/'Temp'),TEMP=str(w/'Temp'),USERPROFILE=str(user),LOCALAPPDATA=str(user/'AppData'/'Local'),APPDATA=str(user/'AppData'/'Roaming'),DOTNET_ROOT=str(tm/'dotnet'),DOTNET_CLI_HOME=str(w/'Temp'),DOTNET_NOLOGO='1',DOTNET_CLI_TELEMETRY_OPTOUT='1',NUGET_PACKAGES=str(w/'Temp'/'nuget'))
name='QuietHarbour'
if '--world' in sys.argv:name=sys.argv[sys.argv.index('--world')+1]
assert re.fullmatch(r'[a-zA-Z0-9]+',name)
world=lab/'Worlds'/(name+'.wld')
args=[str(tm/'dotnet'/'dotnet.exe'),'tModLoader.dll','-server','-nosteam','-tmlsavedirectory',str(lab),'-steamworkshopfolder',str(lab/'EmptyWorkshop'),'-modpath',str(lab/'Mods'),'-noupnp','-ip','127.0.0.1','-port','58279','-maxplayers','1','-password',secrets.token_hex(10),'-language','zh-Hans' if '--chinese' in sys.argv else 'en-US']
gameSize={'Driftglass26':'2','Driftglass27':'3','Driftglass29':'2','Driftglass30':'3','Driftglass20':'2','Driftglass21':'3','Driftglass23':'2','Driftglass24':'3','Driftglass08':'2','Driftglass09':'3','Driftglass11':'2','Driftglass12':'3','Driftglass14':'2','Driftglass15':'3','Driftglass17':'2','Driftglass18':'3'}.get(name,'1')
worldSeed='SeaGlass-'+name if name.endswith(('07','08','09','10','11','12','13','14','15','16','17','18','19','20','21','22','23','24')) else 'Aftertides-1803'
if name in ('Driftglass13','Driftglass16','DriftglassRedux','DriftglassTrail','DriftglassStairs'): worldSeed='2021436401'
if name in ('Driftglass25','Driftglass26','Driftglass27'): worldSeed='SeaGlass-Driftglass'+str(int(name[-2:])-6)
if name in ('Driftglass28','Driftglass29','Driftglass30','Driftglass34','Driftglass35','Driftglass36'): worldSeed=None
if name in ('Driftglass31','Driftglass32','Driftglass33'): worldSeed={'Driftglass31':'SeaGlass-Driftglass19','Driftglass32':'SeaGlass-Driftglass22','Driftglass33':'66300072'}[name]
if name in ('Driftglass46','Driftglass47','Driftglass48','Driftglass49','Driftglass50'): worldSeed=None
if name=='Driftglass49':gameSize='2'
if name=='Driftglass50':gameSize='3'
if name=='Driftglass34': worldSeed='66300072'
if name in ('Driftglass37','Driftglass41'): worldSeed='SeaGlass-Driftglass19'
if name in ('Driftglass38','Driftglass42','Driftglass45','Driftglass46'): worldSeed='1904179194'
if name in ('Driftglass39','Driftglass43'): worldSeed='SeaGlass-Driftglass23';gameSize='2'
if name in ('Driftglass40','Driftglass44'): worldSeed='SeaGlass-Driftglass24';gameSize='3'
if '--list' not in sys.argv:
 args+=['-world',str(world),'-autocreate',gameSize,'-worldname',name]
 if worldSeed:args+=['-seed',worldSeed]
 args+=['-difficulty',('1' if '--expert'in sys.argv else '0')]
if '--test' in sys.argv and (lab/'qa-image.flag').exists():
 env['PATH']=str(engine/'Libraries/Native/Windows')+os.pathsep+env['PATH']
 args=[args[0],'exec','--runtimeconfig',str(engine/'tModLoader.runtimeconfig.json'),'--depsfile',str(engine/'tModLoader.deps.json'),'--additionalprobingpath',str(engine/'Libraries'),str(w/'Viewer/StageHarness.dll')]+args[2:]
log=w/'Build'/(name+'-log.txt')
start=time.monotonic()
p=subprocess.Popen(args,cwd=engine,stdout=subprocess.PIPE,stdin=subprocess.PIPE,stderr=subprocess.STDOUT,env=env,creationflags=subprocess.CREATE_NO_WINDOW)
print('QA dedicated process',p.pid,flush=True)
q=queue.Queue()
def read():
 for line in p.stdout:q.put(line.decode('utf-8','replace').rstrip())
threading.Thread(target=read,daemon=True).start()
stopping=False;limit=530;last=-10;done=False
# A screenshot sweep can take longer than a single automaton trial. Timeout is a
# failed experiment, never success with an unchanged report from an earlier pass.
qaBudget=460 if env.get('AFTERTIDES_PREHEAT')=='1' else 270 if env.get('AFTERTIDES_FIELD')=='1' else 150 if env.get('AFTERTIDES_SURVEY') in ('encounter','passage','coves') else 90
report=w/'Build'/(name+'-qa.log')
prior=report.stat().st_mtime_ns if report.exists() else -1
with log.open('w',encoding='utf-8')as out:
 while time.monotonic()-start<limit:
  try: line=q.get(timeout=.18)
  except queue.Empty:
   if p.poll()!=None:break
   if '--list'in sys.argv and time.monotonic()-start>13: break
   continue
  if 'QA-DONE' in line and '--test' in sys.argv:done=True;break
  out.write(line+'\n');out.flush()
  if not re.search(r'\d+\.?\d*%|\d+\s*/\s*\d+',line) or time.monotonic()-last>8:
   print(line[:280],flush=True);last=time.monotonic()
  if re.search(r'Exception|load failed|An error|\[ERROR\]|Fatal',line,re.I) and not stopping:
   limit=min(limit,time.monotonic()-start+6);stopping=True
  if ('服务器已启动' in line or 'Server started' in line or 'Listening on' in line or 'Type \'help\''in line) and not stopping:
   cmd='help\nexit\n' if '--test'not in sys.argv else 'sounding\nexit\n'
   p.stdin.write(cmd.encode());p.stdin.flush();stopping=True;limit=min(limit,time.monotonic()-start+qaBudget)
 if p.poll()==None:
  print('Closing only the QA server instance',p.pid,flush=True)
  p.terminate();p.wait(timeout=7)
print('end',p.returncode,int(time.monotonic()-start),'s',world.exists(),flush=True)
if '--test' in sys.argv:
 report=w/'Build'/(name+'-qa.log')
 if not report.exists() or report.stat().st_mtime_ns<=prior:sys.exit(1)
 result=report.read_text(encoding='utf8').rstrip().splitlines()
 if not result or result[-1].strip()!='QA PASS' or any(s.startswith('QA FAIL') for s in result):sys.exit(1)
 print('SOUNDING PASS '+name)
