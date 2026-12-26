"""Original little sprites and tiled basalt. Run with resvg-py; no image inputs."""
import random,math,resvg_py
from pathlib import Path
out=Path(__file__).resolve().parents[2]/'Aftertides/Assets/Othersea'
out.mkdir(exist_ok=True,parents=True)
def sprite(name,w,h,body,zoom=1):
    doc=f'<svg xmlns="http://www.w3.org/2000/svg" width="{w*zoom}" height="{h*zoom}" viewBox="0 0 {w} {h}" shape-rendering="crispEdges">{body}</svg>'
    (out/(name+'.png')).write_bytes(resvg_py.svg_to_bytes(svg_string=doc))
def path(d,c,stroke='none',width=1):
    return f'<path d="{d}" fill="#{c}" stroke="{stroke}" stroke-width="{width}"/>'
def line(d,c,w=1):return f'<path d="{d}" fill="none" stroke="#{c}" stroke-width="{w}"/>'
def rect(x,y,w,h,c):return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="#{c}"/>'
def star(x,y,s,c):
    return f'<g transform="translate({x} {y}) scale({s})">'+path('M0 -6L1 -1L4 0L1 1L0 6L-1 1L-4 0L-1 -1Z',c)+'</g>'
dark='19172c';pearl='fffdcf';gold='ffbf66';blue='64fff7'
sprite('Lamp',18,24,line('M6 6V3L8 1H10L12 3V6',dark,3)+line('M6 6V3L8 1H10L12 3V6',gold)+
       path('M7 4H11L13 7L16 8V10L14 12L13 17L15 19L11 21H10L9 24L7 21H5L3 19L5 17L4 11L2 9L5 7Z','964e45','#171634',2)+
       path('M4 9L9 5L14 9L12 8H6ZM4 19H14L10 20H6Z',gold)+path('M5 10H13L11 17H7Z','147688')+
       path('M6 10H12L10 17H8Z',blue)+line('M4 11L6 16M14 11L12 16',gold)+star(9,13,.83,pearl),2)
sprite('Glass',16,18,path('M2 13L4 7L10 2L13 1L12 10L8 16H4Z','275e9b','#151536',2)+path('M3 12L6 6L13 1L10 8L8 9L6 15H4Z','48e0e5')+
       path('M3 13L6 6L12 2L8 8Z',pearl)+line('M8 16L12 10L13 4',gold)+star(12,11,.54,pearl),2)
sprite('Medal',20,20,path('M2 10L5 6L6 3L10 4L13 2L15 6L18 9L16 14L11 16L9 19L7 15L2 14Z',gold,'#191631',2)+path('M4 9L8 5L14 6L16 11L12 15L6 13Z','284d78')+
       star(10,10,1.2,blue)+star(10,10,.65,pearl)+rect(5,6,2,2,pearl),2)
sprite('Bottle',16,20,path('M6 1H10V7L14 12L13 17L10 19H5L2 16V12L6 7Z','3783b4','#16182f',2)+
       path('M3 14L12 11L13 14L11 17H5Z','44eeef')+path('M5 10L9 8L12 14L8 16Z','ffda95')+
       rect(5,2,6,2,'ac6141')+rect(3,12,2,3,pearl)+rect(6,5,4,1,pearl),2)
sprite('Letter',24,18,path('M1 3L22 1L23 14L2 17Z','ebb76c','#28203a',2)+path('M2 4L21 2L12 12Z','fff7d0')+
       line('M1 4L12 12L22 2M2 16L8 10M22 14L15 9','ae6243')+rect(10,9,5,4,'b43850')+rect(11,9,2,1,'ff8270'),2)
sprite('Bell',24,26,path('M10 2H14V6L19 11L20 17L23 20L15 22L12 25L9 22L1 20L4 17L5 11L10 6Z','9e5340','#181433',2)+
       path('M5 18L7 10L11 7L17 10L19 17L13 15Z','f1aa50')+path('M6 16L8 10L11 8L9 15Z',pearl)+
       path('M2 20L8 18H16L22 20L13 21L10 23L10 20Z','ffda6b')+star(16,12,.65,pearl),2)
sprite('Echo',20,29,path('M2 26L4 20L6 12L5 7L8 2L14 3L16 8L14 13L18 22L13 21L16 28L9 25L6 27L6 23Z','337394','#112344',2)+
       path('M4 24L7 12L14 12L17 21L12 20L13 24L7 21Z','6ca7b6')+path('M6 8L11 3L15 7L12 6L9 11Z','b0ffec')+
       rect(9,8,6,4,'143456')+rect(10,9,1,2,pearl)+rect(13,9,1,2,pearl)+path('M4 13L14 14L19 18L13 17L9 20L6 16Z',gold)+
       star(10,16,.5,pearl)+line('M2 26L5 22L4 26M16 22L17 26',blue),2)
sprite('Arch',192,108,
       path('M1 107V26H191V107H181Q145 8 96 64Q42 11 11 107Z','462638','#221c38',2)+
       path('M3 98V34H188V95Q148 6 96 61Q44 7 3 98Z','99574c')+
       line('M3 96Q41 5 96 59Q149 6 189 96M0 30H192','e7aa6b',4)+line('M6 103Q43 13 96 67Q145 14 185 103','fff091',2)+
       rect(0,23,192,6,'482238')+rect(0,22,192,4,'c98051')+rect(0,22,192,2,pearl)+
       ''.join(rect(x,6,4,16,'8d4749')+rect(x-1,7,6,2,gold)+rect(x,10,2,9,'fbcc85') for x in range(0,191,12))+
       rect(0,5,192,2,'ffc983')+rect(0,4,192,1,pearl)+star(96,43,1.8,gold))
# Render a large, continuous fracture field per region. Rows 0..15 are
# contiguous rock. 16..23 contain the lip, exposed edges and broken underside.
rng=random.Random(3402)
s=''
def stone_face():
    W,H=384,256
    grid=[]
    for j in range(11):
        grid.append([(i*32+rng.randint(-9,9)+(j%2)*9,round(j*H/11)+rng.randint(-6,6)) for i in range(12)])
    def point(i,j):
        x,y=grid[j%11][i%12]
        return x+W*(i//12),y+H*(j//11)
    def polygon(ps,c):
        return path('M'+'L'.join(f'{round(x)} {round(y)}' for x,y in ps)+'Z',c)
    def between(a,b,u):return (a[0]*(1-u)+b[0]*u,a[1]*(1-u)+b[1]*u)
    result=rect(0,0,W,H,shade)
    for j in range(11):
        for i in range(12):
            a,b,c,d=[point(i+x,j+y) for x,y in [(0,0),(1,0),(1,1),(0,1)]]
            mid=between(a,c,.45)
            a,b,c,d=[between(p,mid,.07) for p in (a,b,c,d)]
            p,q,r,s=[between(x,y,rng.uniform(.11,.35)) for x,y in [(b,a),(b,c),(d,c),(d,a)]]
            gray=rng.choice([core,stone,dim,dim])
            face=polygon([a,p,q,c,r,s],gray)
            face+=polygon([a,between(a,p,.68),between(a,mid,.48),s],rng.choice([core,core,stone]))
            if rng.random()<.37:face+=polygon([a,p,between(p,mid,.17),between(a,mid,.2)],rim)
            face+=polygon([c,r,between(r,mid,.42),q],rng.choice([dim,shade]))
            for k in range(rng.randrange(1,5)):
                x,y=between(a,mid,rng.random())
                face+=rect(round(x),round(y),rng.randrange(2,6),2,rng.choice([stone,shade,dim,core]))
            if rng.random()<.044:
                x,y=mid
                face+=line(f'M{x-8} {y-4}l7 1 5 9 8 -3',rim,2)+rect(round(x)-3,round(y)-4,3,3,bead)
            for u in (0,-W,W):
                for v in (0,-H,H):
                    if -43<mid[0]+u<W+43 and -43<mid[1]+v<H+43:
                        result+=f'<g transform="translate({u} {v})">'+face+'</g>'
    return result
for z,(core,rim,bead,stone,shade,dim) in enumerate([
        ('2a415f','486f87','99e4dc','1d314e','0d152b','15233c'),
        ('154355','2d767c','7af5ce','143449','06182b','0c2437'),
        ('423b67','826b9f','ffc29e','302e59','15142e','24203f')]):
    s+=f'<svg x="0" y="{z*384}" width="384" height="256">'+stone_face()+'</svg>'
    for j in range(8):
        for k in range(24):
            chunk=rect(0,0,16,16,rng.choice([dim,core,stone,stone]))
            chunk+=path('M0 0H16V4L5 9L0 13Z',core)+path('M6 15L12 6L16 6V16Z',dim)
            for m in range(8):
                chunk+=rect(rng.randrange(0,13),rng.randrange(0,14),rng.randrange(1,5),2,rng.choice([core,stone,dim]))
            if j<4:
                chunk+=rect(0,0,16,2,rim)+rect(0,3,16,3,rim)
                for m in range(8):
                    x=2*m
                    chunk+=rect(x,2,2,rng.randrange(3,11),rng.choice([rim,core,core]))
                    chunk+=rect(x,0,2,rng.randrange(1,5),rng.choice([bead,rim,bead]))
                if k%4==1:chunk+=rect(2,0,7,1,pearl)
            if 4<=j<=5:
                for m in range(8):
                    size=rng.randint(1,4)
                    chunk+=rect(0 if j==4 else 16-size,2*m,size,2,rim)
            if j==6:chunk+=rect(0,14,16,2,shade)+rect(7,15,4,1,rim)
            s+=f'<g transform="translate({k*16} {z*384+256+j*16})">'+chunk+'</g>'
# Opposite coast. Inlaid sandstone facades, living sod and open stone steps.
for z,(core,rim,bead,stone,shade,dim,turf,leaf,tip) in enumerate([
        ('b5724d','dfa473','ffe491','965445','43273a','673d3c','34884b','81c438','ecfc83'),
        ('4b9489','9dd4ac','ffe798','317574','162946','215664','068666','39c576','bdff7b'),
        ('c27d7d','ffb784','fff498','ac596c','472e54','804266','56a048','b3d23d','ffff85')]):
    wall=rect(0,0,384,256,shade)
    for j in range(16):
        for k in range(13):
            x=k*32-(16 if j%2 else 0);y=j*16
            if x>=384:continue
            wall+=rect(x,y,31,15,rng.choice([dim,stone,stone,stone,core]))+rect(x+2,y,27,2,core)+rect(x,y+2,1,11,core)
            for a in range(6):wall+=rect(x+rng.randint(2,24),y+rng.randint(4,11),rng.randint(2,6),2,rng.choice([core,dim,stone]))
    for j in (0,128):
        for x in range(0,384,96):
            arch=path('M0 126V44Q0 6 48 5Q96 6 96 44V126H78V50Q48 -8 18 50V126Z',core,'#'+shade,3)
            arch+=line('M4 123V47Q4 13 47 12Q92 13 92 47V122M15 119V52Q47 -17 81 52V119',rim,4)
            arch+=path('M21 106V50Q48 -1 75 50V106Z',shade,'#'+dim,3)
            arch+=path('M25 96V50Q48 10 71 50V96Z',dim)+path('M32 91V53Q48 24 64 53V91Z','66333a')
            arch+=path('M35 88V55Q48 27 61 55V88Z','ec7242')+path('M38 85V58Q48 31 58 58V85Z','ffda65')
            arch+=line('M47 39V90M32 62H64M32 73H64',shade,3)+line('M26 95H70M31 101H65',rim,3)
            for y in (48,96,116):
                arch+=rect(0,y,19,5,shade)+rect(77,y,19,5,shade)+rect(0,y,18,3,rim)+rect(78,y,18,3,rim)
            arch+=rect(0,0,96,5,rim)+rect(0,5,96,2,bead)+star(48,20,2.4,bead)
            for t in range(9):
                r=rng.randrange(90);h=rng.randrange(8,47)
                arch+=line(f'M{r} 2l0 {h}',turf,2)
                for v in range(3,h,5):
                    arch+=rect(r+(v%4)-2,v,4,4,rng.choice([turf,turf,leaf]))
            wall+=f'<g transform="translate({x} {j})">'+arch+'</g>'
    s+=f'<svg x="0" y="{1152+z*384}" width="384" height="256">'+wall+'</svg>'
    for j in range(8):
        for k in range(24):
            chunk=rect(0,0,16,16,shade)+rect(0,0,15,14,stone)+rect(0,1,14,3,rim)
            for m in range(6):chunk+=rect(rng.randrange(0,13),rng.randrange(0,12),rng.randrange(1,5),2,rng.choice([core,stone,dim]))
            if j<4:
                chunk+=rect(0,0,16,9,turf)+rect(0,0,16,4,leaf)
                for m in range(8):
                    u=m*2
                    chunk+=rect(u,4,2,rng.randrange(1,11),rng.choice([turf,leaf,turf]))
                    chunk+=rect(u,0,2,rng.randrange(1,6),rng.choice([leaf,tip,leaf]))
                if rng.random()<.65:chunk+=rect(rng.randint(1,13),4,3,3,rng.choice([pearl,'f79164','ffa65b']))
            elif j==7:
                chunk=rect(0,0,16,7,shade)+rect(0,1,15,4,core)+rect(0,1,16,2,bead)
                chunk+=rect(2,0,9,2,leaf)+rect(8,2,5,2,turf)+rect(3,2,4,1,tip)
                if k%2:chunk+=line('M13 5L11 9L10 15M6 5L4 10',turf,2)+rect(7,9,3,3,leaf)
            elif j==6:chunk+=rect(0,11,16,4,core)+rect(0,12,16,2,rim)
            else:chunk+=rect(0 if j==4 else 13,0,3,16,rim)
            s+=f'<g transform="translate({k*16} {1152+z*384+256+j*16})">'+chunk+'</g>'
sprite('Cliff',384,2304,s)
s=''
for row,(sh,lt,glow) in enumerate([('187143','77c72b','ecff79'),('0d695b','36c979','c9ff6d'),('2f7734','9fd33f','fff7a3')]):
    for u in range(12):
        a=''
        for k in range(9):
            x=rng.randint(3,20);y=rng.randint(5,23)
            d=rng.randint(-5,4)
            a+=path(f'M{x} 29L{x+d} {y}L{x+3} 29Z',rng.choice([sh,lt,sh]))
            a+=line(f'M{x} 24L{x+d} {y}',rng.choice([lt,glow]),1)
            if y<12 and rng.random()<.6:
                f=rng.choice(['ffcc34','ff6a67','fffddd','ff97ac'])
                a+=rect(x+d-3,y,7,3,f)+rect(x+d-1,y-2,3,7,f)+rect(x+d-1,y,3,3,pearl)
        s+=f'<g transform="translate({u*28+2} {row*32})">'+a+'</g>'
sprite('Bloom',336,96,s)

s=''
for f in range(6):
 t=math.pi*f/3
 def wing(y):
  return path(f'M11 20Q20 {19+y*6} 32 {21+y*(13+int(math.sin(t)*6))}Q27 {19+y*7} 44 {22+y*(7+int(math.cos(t)*4))}L35 20Z','216179','#0b1c3b',1)+line(f'M12 20Q19 {19+y*8} 32 {21+y*(13+int(math.sin(t)*6))}',blue)
 tail=12+int(math.sin(t)*5)
 s+=f'<g transform="translate(0 {f*42})">'+wing(-1)+line(f'M16 20Q8 {tail} 0 24','296094',3)+line(f'M16 20Q8 {tail} 0 24',blue)+wing(1)+path('M8 20L25 16L42 16L52 19L48 23L32 24Z','345d97','#16163a')+path('M15 20L32 17L46 19L37 22Z','a2ebd5')+star(42,20,.88,gold)+rect(44,19,2,1,'111327')+'</g>'
sprite('Ray',54,252,s,2)
sprite('Cache',28,20,path('M2 6L6 2H22L26 6V16L24 18H4L2 16Z','774439','#121428',2)+
       path('M3 7L6 3H22L25 7ZM3 10H25V16H3Z','315479')+
       line('M3 8H25M5 4V17H23V4M3 16H25',gold,2)+line('M7 4H21M5 7H23',pearl)+
       path('M10 9L14 5L18 9L14 15Z',blue,'#592536',1)+star(14,9,.48,pearl),2)
sprite('Sextant',22,22,path('M2 11L6 4L14 2L20 8L19 15L12 20L5 17Z',gold,'#12172f',2)+
       path('M4 11L8 5L14 4L18 9L16 15L11 18L6 16Z','123669')+
       path('M4 19L9 9L20 1L13 13Z','67fafa','#121731',1)+path('M5 19L13 13L20 1Z','4894c3')+
       star(11,11,.75,pearl)+rect(4,8,2,3,pearl)+rect(14,17,3,1,pearl),2)
sprite('Pennon',24,24,path('M2 21L14 2L22 5L13 8L21 9L14 14L7 15L12 16L8 20Z','285399','#171334',2)+
       path('M3 20L14 2L21 5L15 5L10 12L17 10L12 14L8 14Z',blue)+line('M2 21L14 3L20 4M6 18L12 10',pearl)+
       line('M4 23L11 18L16 19L21 13',gold,2)+star(17,8,.64,pearl),2)
