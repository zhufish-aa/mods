"""Restore the authored score sources to the isolated production workspace once."""
from pathlib import Path
from hashlib import sha256
import zipfile,stat
base=Path(__file__).resolve().parents[1]
source=base/'Stage/Concertmaster-Studio-r1.zip'
assert sha256(source.read_bytes()).hexdigest()=='1a83f2c192ced02694221e94c1618ff5650b83d7b359d38c7c2437922e1b1e11'
out=(base/'Contrib/Concertmaster').resolve()
assert out.is_relative_to(base)
pairs={}; paths=set()
with zipfile.ZipFile(source) as z:
    assert sum(x.file_size for x in z.infolist())<2000000
    for x in z.infolist():
        assert not stat.S_ISLNK(x.external_attr>>16) and ':' not in x.filename
        dest=(base/x.filename).resolve(strict=False)
        assert dest.is_relative_to(out) and not dest.is_reserved()
        if x.is_dir(): continue
        assert dest not in paths
        paths.add(dest)
        if dest.exists():assert dest.read_bytes()==z.read(x)
        else:pairs[dest]=z.read(x)
for path,b in pairs.items():
    path.parent.mkdir(parents=True,exist_ok=True)
    with path.open('xb') as file:file.write(b)
print(len(paths),'source records, introduced',len(pairs))