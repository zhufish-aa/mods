from pathlib import Path
root=Path(__file__).resolve().parents[2]
game=root/'Aftertides/Items/Armory/SandGlass.cs'
shader_src=root/'Aftertides/Common/VFX'
art=Path(__file__).with_name('Art.py')
s=game.read_text(encoding='utf8')
p=art.read_text(encoding='utf8')
def one(script,a,b):
    assert script.count(a)==1, a[:130]
    return script.replace(a,b,1)

s=one(s,'int localAge;','int localAge, latchAge;')
s=one(s,'Vector2 memory, grip, direction=', 'Vector2 memory, grip, abortedOmen, direction=')
s=one(s,'float oldFrame, frame, travel, bladeAngle, lateralSign=1;', 'float oldFrame, frame, travel, bladeAngle, abortOpacity, lateralSign=1;')
s=one(s,'writer.Write((sbyte)(lateralSign<0?-1:1));','''writer.Write((sbyte)(lateralSign<0?-1:1));
        if(Phase==Tap){writer.Write(abortedOmen.X);writer.Write(abortedOmen.Y);writer.Write(abortOpacity);}''')
s=one(s,'lateralSign=reader.ReadSByte()<0?-1:1;','''lateralSign=reader.ReadSByte()<0?-1:1;
        if(Phase==Tap){
            Vector2 q=new(reader.ReadSingle(),reader.ReadSingle());float strength=reader.ReadSingle();
            if(PrimitiveTrail.Finite(q)&&Vector2.DistanceSquared(q,Projectile.Center)<300*300&&float.IsFinite(strength)){
                abortedOmen=q;abortOpacity=Math.Clamp(strength,0,1);
            }
        }''')
s=one(s,'float extent=(gold?15:20)','float extent=(gold?19:24)')
s=one(s,'bool charged=before>=SecondMotion.FullCharge;','''bool charged=before>=SecondMotion.FullCharge;
                abortedOmen=World(p.Center,new Vector2(travel,0));
                abortOpacity=SecondMotion.Smooth(before/28);''')
s=one(s,'if(!soundLatch&&p.ai[1]==SecondMotion.FullCharge){soundLatch=true;Hear(Tick,p.Center);}',
'''if(!soundLatch&&p.ai[1]==SecondMotion.FullCharge){soundLatch=true;latchAge=localAge;Hear(Tick,p.Center);}''')
s=one(s,'int shown=frame<48?f:47+(localAge-1)%12;', 'int sinceLatch=Math.Max(0,localAge-latchAge);\n            int shown=frame<48?f:sinceLatch<=2?47:48+(sinceLatch-3)%11;')
s=one(s,'Mesh("Abort",f,World(a,new Vector2(Math.Min(travel*1.45f,135),0)),direction,1,Bend,.65f);',
'''if(abortOpacity>0) Mesh("Abort",f,abortedOmen,direction,1,Bend,abortOpacity);''')
s=one(s,'Mesh("Future",f,World(a,new Vector2(travel,0)),direction,1,Bend,Math.Clamp(travel/75,.37f,1));',
'''if(travel>=32) Mesh("Future",f,World(a,new Vector2(travel,0)),direction,1,Bend,Math.Clamp(travel/75,.37f,1));''')
p=one(p,'h=(15 if gold else 20)', 'h=(19 if gold else 24)')
p=one(p,'    yield stroke(x,y,thickness+1,hue,residual*(.93-(.17 if gold else .09)*abs(s)),f,.4 if gold else .87,.43)\n    sign=-1 if gold else 1', '''    sign=-1 if gold else 1
    # Fractured nacre face bonded to the leading edge. The swept span tapers into
    # two differently sized tails, rather than drawing three independent neon wires.
    z=np.linspace(0,1,7)[None,:]
    belly=(1-s*s)**(.66 if gold else .40)
    taper=(.61+.24*sin(s*3.2-f*.38)+.13*cos(s*7.1+f*.21))
    length=(20 if gold else 32)*taper*belly*(.80+.20*u)
    if short:length*=.63
    wave=(3.1 if gold else 5.7)*sin(s[:,None]*pi)*z**1.52
    xx=x[:,None]-sign*length[:,None]*z
    yy=y[:,None]+wave+z**1.65*(6+4*sin(s[:,None]*5.3+f*.57))*(-1 if gold else 1)
    rgba=np.array([hue[4],hue[3],hue[2],hue[2],hue[1],hue[0],hue[0]])[None,:,:]
    brightness=.85+.15*cos(s[:,None]*11 + z*9.3-f*.70)
    opacity=residual*np.array([.67,.90,.96,.78,.63,.57,0])[None,:]*ramp((1-abs(s[:,None]))*6)*u
    erosion=1-unit(z*.79+cos(s[:,None]*24+f*.62)*.21-.56)*unit((s[:,None]+.91)*2.1)*1.4
    yield grid(xx,yy,rgba*brightness[...,None],opacity*erosion,
               (s[:,None]*.5+.5+(f*.021 if gold else -f*.027),z))
    yield stroke(x,y,thickness+1,hue,residual*(.93-(.17 if gold else .09)*abs(s)),f,.4 if gold else .87,.43)''')
p=one(p,'cloak_alpha=nr*ramp((reveal-.60)/.40)','cloak_alpha=nr*ramp((reveal-.60)/.40)*(1-ramp((f-12)/6) if release else 1)')
p=one(p,'body_alpha=nr*ramp((reveal-.28)/.35)','body_alpha=nr*ramp((reveal-.28)/.35)*(1-ramp((f-14)/6) if release else 1)')
p=one(p,'hand_alpha=nr*(1 if release else ramp(reveal/.31))','hand_alpha=nr*(1-ramp((f-18)/5) if release else ramp(reveal/.31))')
p=one(p,'    yield from needle(*hand,angle,(.7+.3*ramp(reveal/.30))*.83,hand_alpha,True)',
'''    yield from needle(*hand,angle,(.7+.3*ramp(reveal/.30))*.83,hand_alpha,True)
    if release and 11<=f<=23:
        for j in range(4):
            u=ramp((f-11-j*.52)/(9+j*.6))
            y=(j-2.1)*9+3*sin(7*u+j)
            a=(-7-j*3-17*u,y)
            yield line(a,(a[0]-4-12*u,y+5*u),max(.75,2-1.6*u),GOLD[4] if j%2 else GOLD[3],
                       .69*life*sin(pi*u)**.68)''')
game.write_text(s,encoding='utf8')
art.write_text(p,encoding='utf8')
print('Refined continuous blade faces and independently peeling future silhouette; fixed repeated latch and partial-echo anchor.')
