"""Offline build of the FNA/XNA SM3 Effect. No textures or user files are read.
Pass --update to put a compiled payload beside the .fx source after checking it."""
import hashlib,ctypes as c,sys
from pathlib import Path
home=Path(__file__).resolve().parents[1]
fx=home/'Aftertides'/'Common'/'VFX'/'VFXShaders.fx'
out=fx.with_suffix('.fxb')
P=c.c_void_p;C=c.c_char_p;U=c.c_uint;S=c.c_size_t
compile=c.WinDLL('D3DCompiler_47.dll').D3DCompile
compile.argtypes=C,S,C,P,P,C,C,U,U,c.POINTER(P),c.POINTER(P)
compile.restype=c.c_long
def get(blob):
    if not blob:return b''
    table=c.cast(blob,c.POINTER(c.POINTER(P))).contents
    try:
        address=c.WINFUNCTYPE(P,P)(table[3])(blob)
        size=c.WINFUNCTYPE(S,P)(table[4])(blob)
        return c.string_at(address,size)
    finally:c.WINFUNCTYPE(U,P)(table[2])(blob)
src=fx.read_bytes()
body,msg=P(),P()
code=compile(src,len(src),fx.name.encode(),None,None,None,b'fx_2_0',0,0,c.byref(body),c.byref(msg))
data,warning=get(body),get(msg)
if warning:print(warning.rstrip(b'\0').decode('utf8',errors='replace'))
if code<0 or data[:4]!=bytes.fromhex('0109fffe'):raise RuntimeError(f'Bad effect {code:08x} / {len(data)} bytes')
for entry in [b'Underpainting',b'Luminescence',b'Waterline',b'ToClip',b'CurrentBed',b'CurrentFire']:
    if entry not in data:raise RuntimeError(f'Missing {entry}')
print('Littoral',len(data),hashlib.sha256(data).hexdigest(),'matches installed' if data==out.read_bytes() else 'differs')
if '--update' in sys.argv:out.write_bytes(data)
