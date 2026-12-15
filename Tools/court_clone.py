"""Build an isolated, never distributed ablation. No existing files are removed or edited."""
from pathlib import Path
import shutil,hashlib,zipfile
w=Path(__file__).resolve().parents[1]
assert (w/'Stage/isolated.txt').read_text()=='Aftertides-Passage-040'
base=w/'Stage/court15I'
if base.exists(): raise FileExistsError(base)
base.mkdir()
live=w/'Aftertides'
stamp=[]
for rev in ('T13','J14','I15'):
    case=base/rev/'Aftertides'
    shutil.copytree(live,case)
    c=case/'Bosses/CrownLaw.cs'
    b=case/'Bosses/BlackWater.cs'
    if rev=='T13':
        with zipfile.ZipFile(w/'Stage/AT040Trial7.zip') as fp:
            raw=fp.read('Aftertides/Bosses/BlackWater.cs').decode('utf-8-sig')
        sig='    protected void LastTideDance()'
        newer=b.read_text(encoding='utf-8-sig')
        changed=newer[:newer.index('    void Crown(int side')]+raw[raw.index(sig):]
        assert 'ReefMarshal' not in changed
        b.write_text(changed,encoding='utf8')
    if rev=='J14':
        old=(w/'Stage/Preserve14J/CrownLaw.cs').read_text(encoding='utf-8-sig')
        now=c.read_text(encoding='utf-8-sig')
        # Keep the compatible observer API, revert only the actual motion/collision law.
        sub=now[:now.index('    void Shape(){')]+old[old.index('    void Shape(){'):]
        sub=sub.replace('Side*(Rite==0?116:119+24*Sin(Open*PI))','0')
        c.write_text(sub,encoding='utf8')
        shutil.copyfile(w/'Stage/Preserve14J/BlackWater.cs',b)
    for rel in ['Bosses/CrownLaw.cs','Bosses/BlackWater.cs','Bosses/TideLord.cs','Bosses/ReefMarshal.cs']:
        stamp.append(hashlib.sha256((case/rel).read_bytes()).hexdigest()+' '+rev+' '+rel)
(base/'audit.sha256').write_text('\n'.join(stamp))
print('\n'.join(stamp))
