"""Independent, ballistic Effekseer particles emitted from the actual moving
front or confirmed impact. PVA and per-child fade remain editor controls."""
from xml.etree import ElementTree as ET
from math import pi
from Stage import V,rot
from score import choir,sweep
from portico import arc,swing

def scalar(n,spread=0):
    return f'<Center>{n:g}</Center><Min>{n-spread:g}</Min><Max>{n+spread:g}</Max>'

def pair(pos,spread=0):
    return f'<X>{scalar(.01*pos[0],spread*.01)}</X><Y>{scalar(-.01*pos[1],spread*.01)}</Y>'

def emitter(label,tick,origin,velocity,scatter,gravity,colour,life=10,count=3,ribbon=False):
    r,g,b=colour
    # Child samples are bound at birth, rather than following their parent.
    # Spots are placed in a short burst. Thin ribbons have a shorter memory.
    color=f'<ColorAll><Fixed><R>{r}</R><G>{g}</G><B>{b}</B><A>199</A></Fixed></ColorAll>'
    common='<ZTest>False</ZTest><ZWrite>False</ZWrite><AlphaBlend>2</AlphaBlend><FadeOutType>1</FadeOutType>'
    child=''
    if ribbon:
        child=f"""<Node><Name>Afterglow</Name><IsRendered>True</IsRendered>
          <CommonValues><LocationEffectType>1</LocationEffectType><RotationEffectType>1</RotationEffectType>
          <ScaleEffectType>1</ScaleEffectType><Life>{scalar(4)}</Life>
          <MaxGeneration><Value>{life-2}</Value></MaxGeneration><Generation/></CommonValues>
          <RendererCommonValues>{common}<FadeOut><Frame>4</Frame></FadeOut></RendererCommonValues>
          <DrawingValues><Type>3</Type>{color}<Ribbon><ViewpointDependent>True</ViewpointDependent>
          <Position>1</Position><Position_Fixed_L>-0.12</Position_Fixed_L><Position_Fixed_R>0.12</Position_Fixed_R>
          </Ribbon></DrawingValues><Children/></Node>"""
    return ET.fromstring(f"""<Node><Name>{label}</Name><IsRendered>True</IsRendered>
      <CommonValues><LocationEffectType>1</LocationEffectType><RotationEffectType>1</RotationEffectType>
      <Life>{scalar(life,1)}</Life><MaxGeneration><Value>{count}</Value></MaxGeneration>
      <Generation><GenerationTimeOffset>{scalar(tick)}</GenerationTimeOffset>
      <GenerationTime>{scalar(.29)}</GenerationTime></Generation></CommonValues>
      <LocationValues><Type>1</Type><PVA><Location>{pair(origin,.6)}</Location>
      <Velocity>{pair(velocity,scatter)}</Velocity><Acceleration>{pair(V(0,gravity))}</Acceleration></PVA></LocationValues>
      <ScalingValues><Fixed><Scale><X>0.103</X><Y>0.103</Y><Z>0.103</Z></Scale></Fixed></ScalingValues>
      <RendererCommonValues>{common}<ColorTexture>Texture/Mote.png</ColorTexture>
      <FadeOut><Frame>{life-1}</Frame></FadeOut></RendererCommonValues>
      <DrawingValues><Type>2</Type>{color}<Sprite/></DrawingValues><Children>{child}</Children></Node>""")

def particles(name):
    if name=='CloudGate':
        for t,second in [(3,False),(6,False),(11,True),(14,True)]:
            point=arc(swing(t,second)[0],second)
            last=arc(swing(t-1,second)[0],second)
            yield emitter('Edge'+str(t),t,point,(point-last)*.18,1.6,.37,(113,237,255),6,2,True)
    elif name=='Escapement':
        for t in (8,30):
            for side in [-1,1]:
                yield emitter('Vent'+str(t)+('A' if side<0 else 'B'),t,V(0,0),rot((t==8)*pi/2)*side*10,3,.39,
                              (255,138,44),9,4,True)
    elif name in ('Cadenza','Downbeat'):
        for t in (5,10,14):
            a=0 if name=='Downbeat' else .94
            def tip(tick):
                b,r=choir(tick)
                return rot(a+b)*r
            p=tip(t)
            yield emitter('Tip'+str(t),t,p,(p-tip(t-1))*.26,3,.47,(255,133,194),7,3,True)
    elif name=='MeridianWake':
        for t in (6,11,25,33):
            d,n,y,w=sweep(t)
            for j in [-1,1]:
                yield emitter('Peel'+str(t)+('L' if j<0 else 'R'),t,d*(128*j)+n*y,
                              n*(y-sweep(t-1)[2])*.2+d*j*6,2,.06,(138,198,255),7,3,True)
    elif name in ('Swarf','Aftertone','Tilebreak','Northfall'):
        c={'Swarf':(255,177,40),'Tilebreak':(50,225,202),'Aftertone':(252,130,202),'Northfall':(90,170,255)}
        yield emitter('ImpactSpray',1,V(0,0),V(2,-3),6,.29,c[name],10,6,True)
