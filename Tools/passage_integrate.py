"""Idempotent hook/link script for the standalone 0.4 staging branch only."""
from pathlib import Path
import json,re
cwd=Path(__file__).resolve().parent.parent
root=cwd/'Aftertides'
def read(f):return (root/f).read_text(encoding='utf-8')
def save(f,s):
 if s!=read(f):(root/f).write_text(s,encoding='utf-8',newline='\n')
def swap(f,a,b):
 s=read(f)
 if b in s:return
 if a not in s:raise RuntimeError(f'cannot find {a!r} in {f}')
 save(f,s.replace(a,b,1))
swap('build.txt','version = 0.3.0','version = 0.4.0')
ui='UI/TideHud.cs'
if 'ReadLetter();' not in read(ui):
 s=read(ui).replace('open=true;closing=false;habitat=false;','open=true;closing=false;habitat=false;ReadLetter();').replace('if(timer>0&&announced>=0','if(Crossing.Running)DrawVoyage(screenW,screenH);\n            else if(Crossing.AnchorNotice>0&&!Atlas.Busy())DrawInvitation(screenW,screenH);\n            else if(timer>0&&announced>=0')
 s=s.replace('habitat=!habitat;','habitat=!habitat;passage=false;tempest=false;').replace('habitat=false;selected=i*5','habitat=false;tempest=false;selected=i*5').replace('selected=idx;SoundEngine','selected=idx;tempest=false;SoundEngine')
 s=s.replace('Vector2 centre=V(211,363);','if(passage){DrawPassage(click);return true;}\n        Vector2 centre=V(211,363);')
 s=s[:s.index('bool listening=Songbook.Playing(selected);')]+'Audition(click,learned,tint);\n        '+s[s.index('string key=Aftertides.Bound;'):]
 s=s[:s.index('bool available=reason=="",hot=Over(')]+'CallButtons(click,reason);\n        '+s[s.index('return true;',s.index('if(hot&&click&&available)')):]
 save(ui,s)
swap('Core/Atlas.cs','int opcode=reader.ReadByte();','int opcode=reader.ReadByte();\n        if(Crossing.Receive(reader,opcode,whoAmI))return;\n        if(IsletPost.ReadPacket(reader,opcode,whoAmI))return;')
swap('Core/Atlas.cs','string reason=Gate(i);','string reason=Crossing.Running?L("请先收帆。","End the passage first."):Gate(i);')
swap('Core/Atlas.cs','player.ghost||Busy()||Gate(i)','player.ghost||Crossing.Running||Busy()||Gate(i)')
swap('World/Resounding.cs','        Voyage.Record(Index);','        if(!Voyage.Cleared(Index)&&Main.netMode!=NetmodeID.MultiplayerClient)Crossing.Arrival(Index,NPC.Center);\n        Voyage.Record(Index);')
swap('Bosses/TideLord.cs','    protected int Phase =>','    int lastMusicStage;\n    protected int Phase =>')
if 'MusicLoader.GetMusicSlot(Mod,Songbook.Key(Index,Phase))' not in read('Bosses/TideLord.cs'):
 swap('Bosses/TideLord.cs','        if(Tick<0) {\n            NPC.dontTakeDamage=Tick< -24;', '''        if(!Main.dedServ&&lastMusicStage!=Phase){
            int next=MusicLoader.GetMusicSlot(Mod,Songbook.Key(Index,Phase));
            if(next>0)Music=next;
            lastMusicStage=Phase;
        }
        if(Tick<0) {
            NPC.dontTakeDamage=Tick< -24;''')
swap('Passages/Crossing.cs','w.Write((ushort)Elapsed);','w.Write((short)Elapsed);')
swap('Passages/Crossing.cs','passed=r.ReadUInt16()','passed=r.ReadInt16()')
swap('Passages/Score.cs','Next(gardener,6,true);break;', 'Next(gardener,6,true);if(Step%4==3)Value=0;break;')
swap('Passages/Chart.cs','看三盏苇灯依次亮起，再照顺序触碰。每盏灯都要先走开才能再触发。记两轮。','循灯前行，在亮着的苇灯旁稍作停留。雾来时船长要停步护灯，等暖光重现。')
swap('Passages/Chart.cs','Watch the lanterns. Touch them in the same order, leaving each light between notes. Play twice.','Linger by each warm light. The captain must stand still in fog, then lead on when the flame returns.')
swap('Passages/Chart.cs','每过一环会让你重新起跳','每过一环会为翅膀补充风力')
swap('Passages/Shade.cs','NPC.lifeMax=110;','NPC.lifeMax=19000;')
swap('Passages/Shade.cs','w.Write(NPC.lifeMax);w.Write((short)NPC.damage);','w.Write(NPC.lifeMax);w.Write(NPC.life);w.Write((short)NPC.damage);')
swap('Passages/Shade.cs','NPC.lifeMax=Math.Clamp(r.ReadInt32(),1,100000);NPC.defDamage=', 'NPC.lifeMax=Math.Clamp(r.ReadInt32(),1,100000);NPC.life=Math.Clamp(r.ReadInt32(),0,NPC.lifeMax);NPC.defDamage=')
def render(d,n):
 indent='\t'*n
 return ''.join(indent+k+': '+('{\n'+render(v,n+1)+indent+'}' if isinstance(v,dict) else json.dumps(v,ensure_ascii=False))+'\n' for k,v in d.items())
for language in ('en-US','zh-Hans'):
 cn=language=='zh-Hans'
 extra={}
 for name in ('Armory','Islets','Outfits'):
  entries=json.loads((cwd/f'Docs/{name}.{language}.json').read_text(encoding='utf-8'))
  for k,v in entries.items():extra.setdefault(k,{}).update(v)
 spools=('SoundingSilk','LanternGlass','OrbitAmber','SeabedInk')
 for n,key in enumerate(spools):
  extra['Items'][key]={'DisplayName':('探潮丝','苇灯琉璃','轨道琥珀','海床之墨')[n] if cn else ('Sounding Silk','Lantern Glass','Orbital Amber','Seabed Ink')[n],
                      'Tooltip':(f'完成第{n+1}卷任意远征，或领取对应邮驿的回信获得\n打开潮汐图志的远征页查看四条职业支线' if cn else f'Complete a volume {n+1} passage or collect the corresponding post\nSee the four schools on the Passage page in your Tide Atlas')}
 extra['NPCs']={'UndertowShade':{'DisplayName':'潜潮灵' if cn else 'Undertow Shade'}}
 extra['Bestiary']={'UndertowShade':('在驿路断裂之处，旧日的航迹会扑向后来者。击退它，小船才有靠岸的机会。' if cn else 'Where a route is broken, its old wake lashes out. Set it at rest so another boat can come to shore.')}
 for optional in ('Heritage','Wardrobe','Jewel','Soundings','Cloudbank','Strand'):
  addition=cwd/f'Docs/{optional}.{language}.json'
  if not addition.exists():continue
  for k,v in json.loads(addition.read_text(encoding='utf-8-sig')).items():
   if set(v)&set(extra.get(k,{})):raise RuntimeError('duplicate '+optional+' '+k)
   extra.setdefault(k,{}).update(v)
 path=f'Localization/{language}.hjson'
 s=read(path)
 s=re.sub(r'(?ms)^\t\t(?:\t)?// PASSAGE BEGIN\n.*?^\t\t(?:\t)?// PASSAGE END\n','',s)
 # tML accepts regular JSON-quoted string values inside a HJSON object.
 for k,v in extra.items():
  prefix=f'\t\t{k}: {{\n'
  if prefix in s:
   if any(('\t\t\t'+name+':') in s.split(prefix,1)[1].split('\n\t\t}',1)[0] for name in v):raise RuntimeError('duplicate localization in '+k)
   new='\t\t\t// PASSAGE BEGIN\n'+render(v,3)+'\t\t\t// PASSAGE END\n'
   s=s.replace(prefix,prefix+new,1)
  else:
   new='\t\t// PASSAGE BEGIN\n'+render({k:v},2)+'\t\t// PASSAGE END\n'
   s=s.replace('\tAftertides: {\n','\tAftertides: {\n'+new,1)
 save(path,s)
for folder in ('SoundingLab','Tools'):
 for file in (cwd/folder).glob('*.cs'):
  original=file.read_text(encoding='utf-8')
  if 'Aftertides-Workshop' in original:file.write_text(original.replace('Aftertides-Workshop','Aftertides-Passage-040'),encoding='utf-8')
print('Passage hooks + bilingual data assembled.')
