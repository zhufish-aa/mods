// Aftertides: draw the second world in place. Render in the same world-space
// sprite pass as the harbour; no screen copy, backbuffer discard or zoom drift.
float4x4 ToScreen;
float4 Lamps[8]; // xy position relative to viewport, z radius, w phase
float Tide;
float Outside;
sampler2D Scene : register(s0);
struct SpriteIn { float4 p:POSITION0;float4 c:COLOR0;float2 uv:TEXCOORD0; };
struct Varying { float4 p:POSITION0;float4 c:COLOR0;float2 uv:TEXCOORD0;float2 screen:TEXCOORD1; };
Varying VS(SpriteIn i){
    Varying o;
    o.p=mul(i.p,ToScreen);o.uv=i.uv;o.c=i.c;o.screen=i.p.xy;
    return o;
}
float4 PS(Varying i):COLOR0 {
    float d=10000;
    // Use the union. Intersecting light pools must not double expose the city.
    [unroll] for(int k=0;k<8;k++){
        d=min(d,length(i.screen-Lamps[k].xy)-Lamps[k].z);
    }
    float2 p=i.screen;
    float w=sin(dot(p,float2(.044,.062))+Tide*1.27)+.62*sin(dot(p,float2(.113,-.055))-Tide*1.6)
        +.34*sin(p.y*.179+.5*sin(p.x*.28)+Tide*2.23);
    d+=w*2.45;
    float fill=1-smoothstep(-3,3,d);
    float seam=1-smoothstep(.5,2.1,abs(d+1.5));
    float halo=max(0,1-abs(d+2)*.06);
    float4 body=tex2D(Scene,i.uv)*i.c;
    body.rgb=body.rgb*(1-.36*seam)+body.a*(float3(.92,.65,.22)*seam+float3(.43,.22,.043)*halo*halo);
    return body*lerp(fill,1-fill,Outside);
}
technique OldShore { pass Reveal { VertexShader=compile vs_3_0 VS(); PixelShader=compile ps_3_0 PS(); } }
