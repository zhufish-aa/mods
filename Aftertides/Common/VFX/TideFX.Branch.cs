using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// Mechanical families, not colour presets. Effects pick their law with
// the same action that determines the attack's pose and live interval.
internal enum BranchLaw : byte
{
    Clasp, Pinion, Bell, Flint, Jaw, Fin, Silk, Lung, Petal, Spur, Ratchet, Cinder, Voice, Scythe
}

internal static partial class TideFX
{
    // Retreat the head by distance along recorded motion, never by the
    // instantaneous velocity. With a tight reversal the lower-speed part is
    // still visible, but it cannot stack a full-width glare over the torso.
    // May shrink the input in place; caller owns the temporary span.
    internal static int WakeShoulder(Span<Vector2> p,float clearance,ref float width,ref float gain)
    {
        if(p.Length<2)return 0;
        int count=1;
        float arc=0;
        for(int i=1;i<p.Length;i++)
        {
            float length=Vector2.Distance(p[count-1],p[i]);
            if(!float.IsFinite(length)||length>96)break;
            if(length<=.29f)continue;
            arc+=length;p[count++]=p[i];
        }
        if(count<2)return 0;
        float setback=Min(Max(0,arc-.4f),Min(clearance,arc*.57f));
        float remaining=arc-setback;
        int head=0;
        while(head+1<count)
        {
            float size=Vector2.Distance(p[head],p[head+1]);
            if(setback<size)
            {
                p[head]=Vector2.Lerp(p[head],p[head+1],setback/size);
                break;
            }
            setback-=size;head++;
        }
        if(head+1==count)return 0;
        int n=count-head;
        if(head>0)p.Slice(head,n).CopyTo(p);
        float chord=Vector2.Distance(p[0],p[n-1]);
        float turn=Unit(chord/remaining);
        float room=Unit(remaining/Max(1,width*1.17f));
        width*=Max(.18f,room*(.38f+.62f*turn));
        gain*=(.47f+.53f*room)*(.28f+.72f*turn);
        return n;
    }

    // Displacement in material coordinates. Span is always positive; shear
    // redistributes matter within an unchanged pair of outer boundaries.
    readonly record struct BranchRib(float Arc,float Span,float Shear,float Light);
    static float Ridge(float value,float width)
    {
        float p=Unit(1-Abs(value)*width);
        return p*p*(3-2*p);
    }
    static BranchRib Force(BranchLaw law,float u,float angle,float load)
    {
        float lip=u*u;
        // Different tissue responses. In particular fractures and forged
        // points have no undulating perimeter, even on continuous efforts.
        switch(law)
        {
            case BranchLaw.Clasp:
            {
                float joint=Max(0,(u-.36f)/.64f);
                float clench=EaseInOutQuint(.56f+.43f*Sin(angle*1.5f-u*.9f));
                float pinch=.73f*load+.27f*clench;
                float nip=Ridge(u-.26f-.55f*clench,3.9f);
                return new(joint*(.71f-1.19f*pinch),1+.27f*nip-.38f*pinch*joint,
                    .28f*clench-.38f*nip,.11f+.82f*nip);
            }
            case BranchLaw.Pinion:
            {
                float shaft=Sin(angle*1.34f-.78f*u);
                float fringe=Sin(angle*1.34f-3.75f*u+.6f);
                float raise=.58f-.91f*load;
                return new(lip*(.47f*shaft+raise)+.21f*u*fringe,
                    1+.25f*fringe*u-.13f*load,.27f*(fringe-shaft*.47f),.46f+.41f*fringe);
            }
            case BranchLaw.Bell:
            {
                float knock=Max(0,Sin(angle*1.54f-u*.62f));
                float rim=Sin(1.54f*angle-5*u);
                float wave=Ridge(u-.62f+.29f*rim,3.4f);
                return new((u-.38f)*.45f*rim+.11f*wave,
                    1+(.29f*knock-.19f)*(1-lip)+(.43f*rim+.21f*load)*lip,
                    .31f*rim-.09f*wave,.18f+.81f*wave);
            }
            case BranchLaw.Flint:
            {
                // Three independent fracture planes, not liquid turbulence.
                float breakA=Ridge(u-.29f,4),breakB=Ridge(u-.65f,4.7f);
                float snap=Unit((Sin(angle*1.83f)-.04f)*2.4f);
                float recoil=Unit((Cos(angle*1.83f)-.2f)*2);
                return new(.45f*(breakA*(snap+.31f*load)-breakB*(recoil+.61f*load)),
                    1+.21f*breakA-.33f*breakB*snap,.42f*(breakB*recoil-breakA*snap),
                    .15f+.48f*breakA*snap+.54f*breakB*recoil+.18f*load);
            }
            case BranchLaw.Jaw:
            {
                float hinge=Max(0,(u-.23f)/.77f);
                float lag=Cos(angle*1.21f-u*.57f);
                float hit=Unit(.64f*load+.34f*EaseInCubic(.5f+.5f*lag));
                return new(hinge*(.36f-.88f*hit)+lip*.17f*lag,
                    1+hinge*(.31f-.65f*hit)+.22f*lag*lip,
                    .34f*lag*(1-1.37f*u),.37f+.42f*Ridge(u-.32f-.48f*hit,3.7f));
            }
            case BranchLaw.Fin:
            {
                float stroke=Sin(1.16f*angle-u*4.22f);
                float fold=Sin(2.32f*angle-8.17f*u);
                return new(.68f*lip*stroke+.15f*fold*u,1+(.29f*stroke+.16f*fold)*u-.17f*load*lip,
                    .27f*fold+.14f*stroke,.53f+.43f*stroke);
            }
            case BranchLaw.Silk:
            {
                float slack=1-.65f*load;
                float bow=Sin(PI*u);
                float flutter=Sin(angle-5.2f*u)+.38f*Sin(angle*1.83f-11*u);
                return new(bow*slack*(.39f*flutter-.13f),1+.22f*flutter*bow,
                    .31f*flutter*slack,.52f+.34f*flutter);
            }
            case BranchLaw.Lung:
            {
                float front=.53f-.32f*Cos(angle*.69f);
                float sac=Ridge(u-front,2.25f),throat=Ridge(u-front+.26f,3.73f);
                return new(.23f*sac-.12f*throat,(.96f+.39f*sac-.22f*throat)*(1-.13f*load),
                    .37f*(sac-throat),.19f+.79f*sac);
            }
            case BranchLaw.Petal:
            {
                float tip=Sin(.84f*angle-3.7f*u);
                float bud=Ridge(u-.5f,2.5f);
                return new(.39f*lip*tip+u*(.33f-.79f*load),
                    .89f+.24f*bud+.28f*tip*u-.29f*load*lip,.29f*tip+.12f*(1-load),
                    .25f+.43f*bud+.31f*tip*tip);
            }
            case BranchLaw.Spur:
            {
                // Straight spine, no elastic barrel. The bright ridge and
                // the temper on the two sloping shoulders move, not the tip.
                float notch=Ridge(u-.27f,5.4f);
                float edge=Ridge(u-.53f-.36f*Sin(angle*1.73f),4.1f);
                return new(.075f*notch*(1-load),1+.19f*edge-.34f*notch,
                    .31f*edge-.23f*notch,.07f+.91f*edge);
            }
            case BranchLaw.Ratchet:
            {
                float shear=Asin(Sin(angle*1.67f-u*11.4f))*.63f;
                float catchUp=Unit((shear-.06f)*2);
                return new(.17f*shear*(1-.5f*load),1+.27f*Abs(shear),
                    .34f*shear,.19f+.78f*catchUp);
            }
            case BranchLaw.Cinder:
            {
                float rising=Sin(angle*1.23f-7.54f*u);
                float curl=Sin(angle*1.78f-4.17f*u);
                return new((.52f*curl+.28f*rising)*lip,1+(.33f*rising-.21f*curl)*u,
                    .32f*rising-.11f*curl,.49f+.38f*rising+.13f*curl);
            }
            case BranchLaw.Scythe:
            {
                float elbow=Max(0,(u-.61f)/.39f);
                float spring=.24f*Sin(angle*1.76f);
                float fold=.39f+.63f*load;
                return new(.44f*lip-.91f*elbow*fold+.33f*spring*(1-lip),
                    1-elbow*(.29f+spring),.29f*Sin(6.28f*u-2*angle),
                    .26f+.67f*Ridge(u-.59f-spring,4));
            }
            default: // Voice: stationary rib nodes with a phase-advancing throat.
            {
                float node=Sin(2*PI*u);
                float bass=Sin(angle*1.06f),answer=Sin(2.12f*angle-5*u);
                return new(.29f*bass*node,1+.19f*answer*node+.26f*bass*Sin(3*PI*u),
                    node*(.28f*bass-.14f*answer),.53f+.41f*answer);
            }
        }
    }

    // One indexed material, one draw in each of the existing passes. Four
    // longitudinal webs, 13 stations each. A pair of coincident vertices
    // bridges webs so there are neither extra triangles nor blend seams.
    internal static void Branch(BranchLaw law,Sigil shape,Vector2 center,Vector2 size,float angle,
        Spectrum hue,float alpha,float scroll=0,float dissolve=0,bool polar=false,
        bool flipX=false,float load=.5f,bool vertical=false)
    {
        const int webs=4, ribs=13, stride=ribs*2, required=webs*stride+(webs-1)*2;
        if(!PrimitiveTrail.Finite(center)||!PrimitiveTrail.Finite(size)||!float.IsFinite(angle+load)||
            size.X<.25f||size.Y<.25f||!InRange(center,Max(size.X,size.Y)*1.83f)||
            !Ready(required,alpha,scroll,dissolve))return;
        Span<VertexPositionColorTexture> lattice=stackalloc VertexPositionColorTexture[(webs+1)*ribs];
        float x=Cos(angle),y=Sin(angle);
        var along=new Vector2(x,y)*(1.526f*size.X);
        var across=new Vector2(-y,x)*(.763f*size.Y);
        if(vertical)(along,across)=(across*2,along*.5f);
        float effort=Unit(load),opacity=Unit(alpha);
        // The mother anemone is a real protection radius, not a free shock
        // wave. Retain travelling pressure inside it, but do not allow the
        // shoulder to lie about the area of shelter. This saturation is
        // monotone, so adjacent webs never reverse winding.
        bool fixedBoundary=law==BranchLaw.Voice&&polar&&shape is Sigil.RuneCircle or Sigil.TornRing;
        float phase=(Main.GameUpdateCount%216000u)*.114f+.38f*(int)shape+.47f*scroll;
        // Pressure physically travels through this material. The two edge
        // rows are NOT just translated copies of the brightest strand.
        for(int i=0;i<ribs;i++)
        {
            float u=i/(float)(ribs-1);
            BranchRib body=Force(law,Unit((u-.175f)/.65f),phase,effort);
            Vector2 anchor=center+along*(u-.5f);
            float beam=Unit(body.Light);
            for(int j=0;j<=webs;j++)
            {
                float v=j*.25f;
                float z=2*v-1;
                // d/dz [z + .92 shear * (1-z²)] > 0, including low-res
                // edges. Cross sections are parallel, hence no foldovers.
                float rise=z+.92f*body.Shear*(1-z*z);
                float displaced=body.Arc*.61f+body.Span*rise;
                if(fixedBoundary)
                {
                    float delta=displaced-z;
                    displaced=z+delta/(4.6f+28f*Abs(delta));
                }
                Vector2 pos=anchor+across*displaced;
                float crest=Ridge(z-.87f*body.Shear,1.63f)*beam;
                var tint=Color.Lerp(Color.Lerp(hue.Body,hue.Edge,.19f*Abs(z)),
                    hue.Core,.37f*crest);
                tint.A=(byte)(255*opacity*Unit(.74f+.14f*beam+.12f*crest));
                var uv=vertical?new Vector2(v,u):new Vector2(u,v);
                if(flipX)uv.X=1-uv.X;
                lattice[i+j*ribs]=new(new Vector3(pos,0),tint,uv);
            }
        }
        int k=cursor;
        for(int j=0;j<webs;j++)
        {
            if(j!=0)
            {
                page[k]=page[k-1];k++;
                page[k++]=lattice[j*ribs];
            }
            for(int i=0;i<ribs;i++)
            {
                page[k++]=lattice[j*ribs+i];
                page[k++]=lattice[(j+1)*ribs+i];
            }
        }
        float ink=shape==Sigil.SmokePuff?1:shape==Sigil.SharpSpark?.7f:.93f;
        float energy=shape==Sigil.SmokePuff?0:1;
        entries[top++]=new(shape,cursor,required,hue,new Vector4(scroll,Max(0,dissolve),polar?1:0,0),ink,energy);
        cursor=k;
    }
}
