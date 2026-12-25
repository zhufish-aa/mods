from pathlib import Path
import re
root=Path(__file__).resolve().parents[2]
mod=root/'Aftertides'
def path(p):return mod/p
def read(p):return path(p).read_bytes()
def edit(p,changes):
    b=read(p); orig=b
    nl=b'\r\n' if b.count(b'\r\n')>b.count(b'\n')/2 else b'\n'
    for old,new in changes:
        old=old.replace('\n',nl.decode()).encode();new=new.replace('\n',nl.decode()).encode()
        if b.count(old)!=1: raise SystemExit(f'{p}: expected one match, got {b.count(old)}: {old[:140]!r}')
        b=b.replace(old,new,1)
    return p,orig,b
patch=[]
patch.append(edit('Core/Volume3.cs', [('public sealed class SandGlass: Gift','public sealed partial class SandGlass: Gift')]))
patch.append(edit('Items/Arsenal.cs',[
('case 12:case 16:for(int j=-1;j<=1;j++)Cast(at,velocity.RotatedBy((Index==12?.122f:.24f)*j),Index==12?.81f:.69f,0,j);break;',
 'case 16:for(int j=-1;j<=1;j++)Cast(at,velocity.RotatedBy(.24f*j),.69f,0,j);break;'),
('if((uint)Id>=20){Projectile.active=false;return;}','if((uint)Id>=20||Id==12){Projectile.active=false;return;}'),
('case 8:case 12:Projectile.penetrate=3;Projectile.tileCollide=false;break;',
 'case 8:Projectile.penetrate=3;Projectile.tileCollide=false;break;'),
('''            case 12:
                if(T==27)v=Vector2.Zero;
                if(T==35)v=-initial*1.33f;
                if(T>62)Projectile.Kill();
                Projectile.rotation=initial.ToRotation()+T*.034f;
                break;
''','')]))
patch.append(edit('Items/Conduct/GaleSmith.cs',[
('LavaFang=>0, SunArc=>1, SandGlass=>2, NorthStar=>3,','LavaFang=>0, SunArc=>1, NorthStar=>3,')]))
for p in ['Core/Ledger.cs','Localization/zh-Hans.hjson']:
    changes=[('斩出三道时痕，悬停后倒转','左键「迟拍」：向上挥剑，过去的你在原地补斩。长按右键「借来一秒」：松手与未来的你交叉切时。')]
    if p=='Core/Ledger.cs':changes.append(('Three time scars stand still, then turn back','Left: swing, then your past hand cuts again. Hold and release right: meet your future blade in a seam of time.'))
    patch.append(edit(p,changes))
patch.append(edit('Localization/en-US.hjson',[('Three time scars stand still, then turn back','Left: swing, then your past hand cuts again. Hold and release right: meet your future blade in a seam of time.')]))
p='Items/Armory/TideCut.cs'
b=read(p)
s=b.decode('utf-8')
n=re.sub(r'(?m)^            case 12:\r?\n                if\(rest\)\{.*?(?=^            case 13:)', '', s, count=1,flags=re.M|re.S)
if n==s:raise SystemExit('TideCut 12 not found')
# Slot numbering and its historical palette are not reassigned; remove only the old attack motif.
patch.append((p,b,n.encode('utf-8')))

for file,before,after in patch:
    assert read(file)==before,file
for file,before,after in patch:
    bak=root/'Output/SandGlass/Baseline'/file
    assert bak.read_bytes()==before, f'{file} changed after baseline; rebase the precise patch first'
    path(file).write_bytes(after)
print('SandGlass-only hooks, palette slot preserved; original neighboring skills untouched.')
