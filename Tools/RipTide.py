"""Source art for Low Tide. Bake into the world sprite atlas from this directory.
Compressed windup -> lip -> hanging curl -> impact froth, viewed travelling left.
No modified or embedded third-party images.
"""
from pathlib import Path
from math import sin,cos,pi,exp
from random import Random
from PIL import Image, ImageDraw
base=Path(__file__).resolve().parent.parent/'Aftertides'/'Assets'/'Passages'
W,H=64,40
page=Image.new('RGBA',(W*8,H*5))
def nextcel(i,j):
 global D,Q,cell
 Q=(i*W,j*H)
 cell=Image.new('RGBA',(W,H));D=ImageDraw.Draw(cell)
def done(): page.alpha_composite(cell,Q)
def p(c,*l):D.polygon(l,'#'+c)
def s(c,*l,width=1):D.line(l,'#'+c,width=width)
def o(c,x,y,r=1,h=None):
 if h is None:h=r
 D.ellipse((x-r,y-h,x+r,y+h),'#'+c)
def dot(c,x,y):D.point((x,y),'#'+c)
ink='132336';mauve='44304d';shell='d76659';rose='ff9464';butter='ffda88';ivory='fff5c6';blue='18466c';marine='236983';green='259e9e';sea='39c9b5';lime='b6da8c';ice='b7f5e5';white='f0ffff'
for k in range(8):
 nextcel(k,0);r=Random(800+k//2)
 # Interlocking rocks and a foreshortened pool, rooted on the player's platform.
 for x,y,a,h in [(12,37,11,2),(46,36,14,2),(27,36,20,2)]:
  o(ink,x,y,a,h)
 o('235470',31,35,27,3)
 for i in range(8):
  x=r.randrange(7,54);y=r.randrange(34,38)
  s(green,x,y,x+r.randrange(2,6),y)
 o('5ee4ca',30,33,23,2);o('24778b',29,33,19,1)
 for j in range(2):
  for i in range(5):
   x=8+r.randrange(0,10)+j*36;y=r.randrange(33,37);a=r.randrange(3,6);h=r.randrange(2,5)
   p(ink,x-a,y-1,x-a+2,y-h,x+1,y-h-1,x+a,y-2,x+a,y+1,x,y+2,x-a,y+1)
   p(['334661','5a4a63','304f5c'][i%3],x-a+1,y-1,x-a+2,y-h,x+1,y-h,x+a-1,y-2,x+a-1,y,x,y+1,x-a+1,y)
   s('a28b82' if i%2 else '80a59a',x-a+2,y-h,x+1,y-h,x+2,y-h+1)
  # Fleshy seagrass.
  for i in range(6):
   x=8+j*41+r.randrange(0,7);y=31+r.randrange(0,5);dx=r.randrange(-6,6);dy=4+r.randrange(2,13)
   p(ink,x-1,y,x+dx-2,y-dy+4,x+dx,y-dy-1,x+dx+2,y-dy+4,x+1,y)
   p('318e74',x,y,x+dx-1,y-dy+3,x+dx,y-dy,x+dx+1,y-dy+4)
   s('8cd990',x+dx,y-dy,x+dx,y-dy+2)
  for i in range(3):
   x=12+j*40+r.randrange(-6,6);y=r.randrange(26,35)
   o(ink,x,y,2);o(shell,x,y);dot(butter,x,y-1)
 s(ice,21,33,27,33);s(white,33,34,38,34);done()
 # An imperfect, fan-shaped bivalve. Ventral fan flattens as it releases.
 nextcel(k,1);f=k/7;top=int(16-14*f)
 pts=[(18,30),(17,27),(18,top+6),(21,top+4),(23,top+1),(26,top+1),(29,top),(32,top+1),(35,top),(39,top+2),(41,top+2),(44,top+5),(46,top+7),(46,27),(43,30),(39,33),(24,33)]
 D.polygon(pts,'#'+ink);D.polygon([(32+(x-32)*.90,32+(y-32)*.928)for x,y in pts],'#'+shell)
 for j in range(7):
  xx=20+j*4;yy=int(top+2+abs(j-3)**1.65)
  s('873d57',xx-1,yy+1,31+j//2,31,width=2)
  s(rose,xx,yy,30+j//2,30,width=2)
  s(butter,xx,yy,xx+1,yy+1,xx+1 if j<4 else xx-1,yy+4)
  dot(ivory,xx,yy-1)
 if f>.17:
  h=int(8*f)
  o(mauve,32,29,13,h);o('845071',32,28,11,h-1);o('b17a83',33,31,8,2)
 p(ink,17,28,22,30,32,30,43,29,46,27,45,31,41,34,35,35,27,35,20,33)
 p('9a4352',19,29,25,30,40,30,45,28,44,31,38,34,25,34,20,32)
 s('ffd58b',19,29,26,31,35,31,44,29)
 s('ff9167',26,33,38,33);dot(white,27,31);done()
 nextcel(k,2)
 # Tiny, asymmetric shore crabs: soles skate outwards, alternate one oversized claw.
 nod=round(1.4*sin(k*pi/4));x=31;y=29+nod
 for side in (-1,1):
  for i in range(3):
   xf=x+side*(5+i*2);yf=34-(i+k)%2
   s(ink,x+side*(2+i),y,xf,y+1,xf+side,yf,width=2)
   s(shell,x+side*(3+i),y,xf,y+1,xf+side,yf-2)
  cy=y-3+(nod if side>0 else -nod);cx=x+side*10;R=4 if side<0 else 2
  s(mauve,x+side*5,y,cx,cy,width=3);s(rose,x+side*5,y,cx,cy)
  o(ink,cx,cy,R+1,R);o(shell,cx,cy,R,R-1)
  p(rose,cx-R,cy,cx-R+2,cy-R+1,cx+R-1,cy-R+1,cx+R,cy)
  p(ink,cx,cy-1,cx-1,cy-R,cx+2,cy-R)
  s(butter,cx-R+1,cy-1,cx-1,cy-R+1)
 o(ink,x,y,8,5);o('bb4151',x,y,7,4);o(rose,x,y-1,6,3);o(butter,x,y+2,4,1)
 for j in (-3,3):
  o(ink,x+j,y-4,2,3);o(butter,x+j,y-4,1,2);s(ink,x+j,y-5,x+j,y-4)
  dot(ivory,x+j-1,y-6)
 s(mauve,x-1,y,x,y+1,x+2,y-1);dot(white,x-5,y);dot(white,x+5,y)
 done()
for k in range(8):
 nextcel(k,3)
 t=k/7;r=Random(20+k)
 # Build sections of the lip, with a strip of dark sea under the thinning top,
 # scooped cavity, cyan transmitted light, white spill and detached foam.
 def band(col,points):
  def sh(x,y):return (int(x+(.5-t)*max(0,34-y)*.27),round(36-(36-y)*(.34+.70*t)))
  D.polygon([sh(x,y)for x,y in points],'#'+col)
 band(ink,[(0,37),(12,33),(21,30),(27,25),(28,20),(24,14),(16,13),(10,18),(8,12),(11,8),(18,5),(26,6),(31,9),(40,20),(47,28),(57,34),(63,35),(63,37),(53,38),(29,37),(23,38)])
 band(blue,[(5,36),(19,32),(25,29),(30,22),(29,17),(26,12),(16,12),(10,15),(10,11),(17,6),(27,7),(35,15),(42,24),(52,32),(63,36),(48,37),(28,36)])
 band(green,[(9,36),(24,32),(30,26),(33,19),(28,10),(19,9),(10,14),(15,8),(25,6),(31,9),(43,25),(53,33),(61,36),(49,35),(39,31),(35,29),(37,32),(42,35)])
 band(sea,[(11,36),(24,33),(32,26),(35,21),(33,15),(30,11),(26,7),(34,13),(42,23),(42,26),(38,23),(39,26),(36,23),(33,29),(26,34)])
 band('84ebd9',[(20,33),(27,28),(30,19),(28,15),(30,15),(33,21),(32,25),(29,28)])
 band('75d1db',[(13,9),(17,6),(26,7),(28,11),(25,13),(23,11),(20,13),(20,10),(17,11),(15,14),(15,11),(11,16)])
 band(white,[(6,16),(10,10),(16,5),(18,6),(21,5),(27,7),(31,8),(34,12),(32,11),(31,14),(29,10),(27,12),(23,9),(21,11),(20,9),(16,11),(13,14),(12,12),(11,17),(9,15)])
 for j in range(20):
  x=r.randrange(2,57);y=round(36-((1-abs(21-x)/44)*r.randrange(1,8)))
  if j%3: s([sea,ice,white][j%3],x,y,x+r.randrange(1,4),y)
  else:dot(ice,x,y)
 for j in range(14):
  x=r.randrange(4,35);y=round(36-(32-r.randrange(0,6)-abs(x-19)*.43)*(.34+.70*t))
  dot(ivory if j%8==0 else white,x,y)
 done()
 nextcel(k,4)
 # Pearl glints array.
 if k<=2:
  R=[3,4,6][k];o('19678b',32,20,R);o('2596af',32,20,R-1)
  s(ice,32-R+1,20,32-1,20-R+1,33,20-R+1);dot(white,31,20-R+1);s(sea,33,20+R-1,32+R-1,21)
 if k==3:
  p('63cde4',32,14,35,21,33,23,31,23,30,21);s(white,32,17,31,21)
 if k>=4:
  R=2*k-5
  p('e9c26d',32,20-R,33,19,32+R*2//3,20,33,21,32,20+R,31,21,32-R*2//3,20,31,19)
  s(white,32,21-R,32,19+R);s(ivory,33-R//2,20,31+R//2,20)
 done()
page=page.resize((page.width*2,page.height*2),Image.Resampling.NEAREST)
page.save(base/'Shoals.png',optimize=True)