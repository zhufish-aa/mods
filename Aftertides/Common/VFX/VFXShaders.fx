// Aftertides / LITTORAL. XNA-compatible SM3 bytecode, linear wrapping for both samplers.
// Ribbon UV.x is arclength; sampled at very different periods from the optical flow.
// The coverage pass writes premultiplied dark matter, never black as a light source.
float4x4 ToClip;
float4 Waterline;           // scroll, burn-away, polar noise space, arclength ribbon
float4 Pigment;             // rgb + underpaint strength
float4 Nacre;               // rgb + emission gain
sampler2D Ivory : register(s0);
sampler2D Grain : register(s1);
sampler2D Bone : register(s2);

struct VS_IN { float4 p:POSITION0; float4 tint:COLOR0; float2 uv:TEXCOORD0; };
struct PS_IN { float4 clip:POSITION0; float4 tint:COLOR0; float2 uv:TEXCOORD0; };
PS_IN V(VS_IN input){
    PS_IN o;
    o.clip=mul(input.p,ToClip);
    o.uv=input.uv;
    o.tint=input.tint;
    return o;
}

float2 current(PS_IN i){
    float2 uv=i.uv;
    float2 xy=uv-0.5;
    // Two revolutions, so the polar seam is a whole number of noise periods.
    float2 compass=float2(atan2(xy.y,xy.x+0.00001)*0.3183098862,length(xy)*1.7);
    float2 p=lerp(uv,compass,Waterline.z);
    float t=Waterline.x;
    float g=tex2D(Grain,p*float2(1,1.92)+float2(-t,0.15*t)).r;
    float h=tex2D(Grain,p*float2(3,3.16)+float2(0.64*t,-t*0.43)+0.15*(g-0.5)).r;
    float2 flow=float2(h-0.5,g-0.5);
    float2 q=uv+flow*lerp(float2(0.013,0.018),float2(0.085,0.071),Waterline.w);
    q.x-=Waterline.w*t;
    float stamp=tex2D(Ivory,q).r;
    // Hatching only alters the interior. No leaking rectangular edge under additive.
    float density=stamp*(0.89+0.18*h);
    float life=saturate(0.22*density+0.43*g+0.35*h);
    float keep=1.0-smoothstep(life*0.80,life*0.80+0.18,Waterline.y);
    return float2(density,keep);
}

// Two copies of the engraved subject are advected half a cycle apart.
// Neither copy contributes at its own wrap point. Texture motion is
// Eulerian (liquid through the shape), not a translated second card.
// Waterline.x = age in ticks, z = local strain, w = -1 minus material ID.
float2 swept(PS_IN i){
    float2 uv=i.uv;
    float age=Waterline.x;
    float strength=Waterline.z;
    float kind=-Waterline.w-1;
    float2 r=uv-float2(.497,.496);
    float radius=length(r);
    float2 tangent=float2(-r.y,r.x)*rsqrt(dot(r,r)+.00065);
    float2 track=float2(uv.x,uv.y+.094*sin(uv.x*8.9+age*.072));
    float g=tex2D(Grain,track*float2(2.33,1.3)+float2(age*.019,-age*.041)).r;
    float h=tex2D(Grain,uv*float2(3.38,4.65)+float2(-age*.027,age*.023)+.17*(g-.5)).r;
    // The body of the wave climbs while the crest curls back down.
    float2 breaker=lerp(-tangent*float2(.091,.086),float2(-.029,-.082),smoothstep(.52,.736,uv.y));
    float2 fall=float2(.017*sin(uv.y*16+age*.074),.114);
    float2 spill=float2(.082,.028*cos(uv.x*11-age*.115));
    float2 vein=float2(.007,-.055)*(.55+.45*abs(sin(age*.107+uv.x*5)));
    float2 slide=lerp(lerp(breaker,fall,step(.5,kind)),lerp(spill,vein,step(2.5,kind)),step(1.5,kind));
    // Independent velocities for thin foam, water mass, inner veins.
    float speed=lerp(1.35-1.9*radius,1+.24*cos(uv.x*29),step(.5,kind));
    float phase=age*.037+speed*.47+.09*h;
    float p=frac(phase),q=frac(phase+.5);
    float2 drift=(.64+.36*speed)*slide;
    float2 jitter=(float2(g,h)-.5)*lerp(.019,.008,step(2.5,kind));
    float bound=1-smoothstep(.291,.337,max(abs(uv.x-.5),abs(uv.y-.5)));
    float2 disp=bound*strength*drift;
    float2 coord=uv+bound*strength*jitter;
    float a=tex2D(Ivory,coord-(p-.5)*disp).r;
    float b=tex2D(Ivory,coord-(q-.5)*disp).r;
    float advected=lerp(a,b,smoothstep(.0,.5,abs(p-.5)));
    float detail=tex2D(Ivory,coord-.019*(g-.5)*tangent).r;
    float density=lerp(advected,detail,lerp(.23,.66,step(2.5,kind)))*(.81+.36*g+.19*(h-.5));
    float d=.28*density+.38*g+.34*h;
    return float2(density,1-smoothstep(.79*d,.79*d+.19,Waterline.y));
}
float4 pigmentBed(PS_IN i,float2 f){
    float a=saturate(i.tint.a*f.y*Pigment.a*smoothstep(0.016,0.36,f.x));
    return float4(lerp(Pigment.rgb,i.tint.rgb*0.13,saturate(-Nacre.a*10.0))*a,a);
}

float4 pigmentFire(PS_IN i,float2 f){
    float density=f.x;
    float outer=smoothstep(0.01,0.38,density);
    float core=smoothstep(0.70,0.975,density);
    float3 hues=lerp(Pigment.rgb*0.60,i.tint.rgb,outer);
    hues=lerp(hues,lerp(Nacre.rgb,lerp(i.tint.rgb,1.0,0.88),saturate(-Nacre.a*10.0)),core);
    float energy=(smoothstep(0.062,0.65,density)*0.72+core*0.28);
    return float4(hues,saturate(i.tint.a*f.y*abs(Nacre.a)*energy));
}
float4 Bed(PS_IN i):COLOR0{return pigmentBed(i,current(i));}
float4 Fire(PS_IN i):COLOR0{return pigmentFire(i,current(i));}
float4 DriftBed(PS_IN i):COLOR0{return pigmentBed(i,swept(i));}
float4 DriftFire(PS_IN i):COLOR0{return pigmentFire(i,swept(i));}
// Effekseer Rill material. The untextured model layers carry vertex
// colours only. Convert straight alpha once for the FNA coverage pass.
float4 Engraving(PS_IN i):COLOR0{
    float2 q=i.uv*float2(.86,.77)+float2(0,.115);
    float2 bias=tex2D(Grain,q+Waterline.x*float2(-.14364,.07)).rg;
    float2 sampleUV=i.uv+float2(-.084*Waterline.x,0)+(bias-.5)*float2(.019,.023);
    float4 brush=tex2D(Ivory,sampleUV);
    float4 c=i.tint*lerp(1,brush,step(-7.0,i.uv.x));
    float4 bone=tex2D(Bone,i.uv-float2(4,0))*i.tint;
    return lerp(float4(c.rgb*c.a,c.a),float4(bone.rgb*i.tint.a,bone.a),step(3.5,i.uv.x));
}
technique Littoral {
    pass Underpainting { VertexShader=compile vs_3_0 V(); PixelShader=compile ps_3_0 Bed(); }
    pass Luminescence { VertexShader=compile vs_3_0 V(); PixelShader=compile ps_3_0 Fire(); }
    pass CurrentBed { VertexShader=compile vs_3_0 V(); PixelShader=compile ps_3_0 DriftBed(); }
    pass CurrentFire { VertexShader=compile vs_3_0 V(); PixelShader=compile ps_3_0 DriftFire(); }
    pass EngravedGlass { VertexShader=compile vs_3_0 V(); PixelShader=compile ps_3_0 Engraving(); }
}
