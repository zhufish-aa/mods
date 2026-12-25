"""Direction masks for unlit EFK meshes. All sixteen tiles are authored here."""
import numpy as np
from numpy import sin,cos,exp,pi
from PIL import Image
from Stage import root,unit
from Portrait import paint
paint(False);paint(True)
N=384
atlas=np.zeros((4*N,4*N,4),np.uint8)
y,x=np.mgrid[-1:1:complex(N),-1:1:complex(N)]
def tile(i,a,r=1,g=1,b=1):
    rgba=np.stack(np.broadcast_arrays(r,g,b,a),axis=-1)
    atlas[i//4*N:i//4*N+N,i%4*N:i%4*N+N]=np.rint(255*unit(rgba))
r=x*x+y*y
tile(0,exp(-6*r)*unit(1-r)**1.6)
cross=lambda a,b:exp(-abs(a)*65)*unit(1-abs(b))**2.8
tile(1,cross(x,y)+cross(y,x)+exp(-340*r)+.23*exp(-18*r))
tile(2,(exp(-abs(y)*35)+.31*exp(-y*y*15))*unit(1-x*x)**2.4)
tile(3,unit(1.1-abs(x)-abs(y)**1.5)**.63)
tile(4,.85*exp(-y*y*48)+.20*exp(-y*y*4))
tile(5,unit(1-abs(y))**.55)
# Fine capillary breaks under longer ribbons. The tangent UV advances independently per layer.
p=y+.088*sin(x*9+sin(13*y))+.055*cos(11*x-5*y)
eddy=sin(17*p+7*x+2*sin(4*x-12*p))+.52*sin(46*p-10*x)+.29*cos(113*p+7*x)
frost=unit(.52+.44*eddy)
tile(6,unit(1-y*y)**1.7*unit(.41+.53*frost),.35+.65*frost,.53+.47*frost,.76+.24*frost)
tile(7,unit(1-abs(y))**.86*unit(.1+.75*frost+.20*cos(17*x+5*p)))
tile(8,unit(1-abs(y))**2.8)
# A faceted sliver with a bright leading plane, dark centre and chipped heel.
m=unit(60*(1-abs(x)-abs(y+.14*x)*(.78+.3*x)))
plane=unit(.52+.32*np.sign(y-.12*x)+.22*x+.31*(x-2*y>.26))
tile(9,m*(.44+.56*plane),plane,.33+.67*plane,.47+.53*plane)
tile(10,unit(1-abs(np.sqrt(r)-.79)*7)**2)
tile(11,exp(-18*r)+.18*exp(-6*r))
tile(12,1)
tile(13,unit((1-abs(y))*5)*(.73+.27*frost),.35+.65*frost,.58+.42*frost,.81+.19*frost)
tile(14,unit(1-abs(y))*(.19+.74*frost+.33*cos(29*p-3*x)**8))
tile(15,unit(1-abs(y))**1.3)
Image.fromarray(atlas).save(root/'Texture/Brush.png')
