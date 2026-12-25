cbuffer CompositeSettings : register(b0) {
    float2 screen, work;
    float2 origin;
    int background, linearSpace;
    int hardwareSRGB, sdr, protectHighlights, matchEditor;
}
Texture2D<float4> world : register(t0);
Texture2D<float4> result : register(t1);
Texture2DMS<float4,4> resultMS : register(t2);

float4 FullScreenVS(uint i : SV_VertexID) : SV_Position {
    return float4(i == 2 ? 3 : -1, i == 1 ? 3 : -1, 0, 1);
}
float3 decode(float3 v) {
    return (v <= .04045) ? v / 12.92 : pow(max(0, (v + .055) / 1.055), 2.4);
}
float3 encode(float3 v) {
    return (v <= .0031308) ? v * 12.92 : 1.055 * pow(max(0, v), 1/2.4) - .055;
}
float4 scene(int2 p) {
    float4 s = world.Load(int3(p,0));
    if (background != 0) {
        s = background == 4 ? 0 : float4((background-1)*float3(.5,.5,.5),1);
        if (linearSpace) s.rgb = decode(s.rgb);
    } else if (linearSpace != hardwareSRGB) {
        s.rgb = linearSpace ? decode(s.rgb) : encode(s.rgb);
    }
    return s;
}
float4 base(int2 p) {
    return scene(int2((float2(p)+.5)*screen/work));
}
float4 initialize(float4 pos : SV_Position) : SV_Target {
    return base(int2(pos.xy));
}
float peak(float3 c) { return max(c.r, max(c.g,c.b)); }
// Only the final output has a display range. Keep signed HDR while the nodes
// blend. Limit each covered sample before averaging, so a single overbright
// sample cannot turn a partly covered edge into a fully lit pixel.
float4 contribution(float4 value, float4 stored) {
    // The host scene is already in value. Recover chroma only where positive
    // light overflowed the display. Limit the removed backdrop by that overflow:
    // the leading channel stays bright, and the white hot center stays white.
    float excess = peak(value.rgb) - 1;
    float3 light = value.rgb - stored.rgb;
    [branch] if (protectHighlights && excess > 0 && all(light >= 0)) {
        float neutral = -peak(-light);
        float chroma = peak(light) - neutral;
        float luma = dot(stored.rgb, float3(.2126,.7152,.0722));
        float mask = smoothstep(.09,.29,luma) * smoothstep(.12,.68,chroma);
        // Restore the original white core gradually. Cap the amount of
        // backdrop removal on snow and other near-white world surfaces.
        mask *= 1 - smoothstep(.24,.78,neutral);
        value.rgb -= mask * min(excess, .72 * clamp(stored.rgb-.075,0,.42));
    }
    if (sdr) value.rgb = saturate(value.rgb);
    return value - stored;
}
float4 composite(int2 p, float4 d) {
    if (background == 0 && !any(d)) discard;
    float4 s = scene(p)+d;
    if (linearSpace != hardwareSRGB) s.rgb = linearSpace ? encode(s.rgb) : decode(s.rgb);
    return s;
}
float4 resolveMS(float4 pos : SV_Position) : SV_Target {
    int2 p = int2(pos.xy-origin);
    float4 stored = f16tof32(f32tof16(scene(p)));
    float4 d = 0;
    [unroll] for (int i=0; i<4; ++i)
        d += contribution(resultMS.Load(p,i),stored);
    return composite(p,d*.25);
}
// Reconstruct the SAME nearest-neighbour scene used for initialization.
// Filtering the signed difference keeps even high-contrast pixel art untouched.
float4 delta(int2 q) {
    int2 p = clamp(q, 0, int2(work)-1);
    float4 raw = base(p);
    float4 stored = f16tof32(f32tof16(raw));
    return contribution(result.Load(int3(p,0)),stored);
}
float4 resolve(float4 pos : SV_Position) : SV_Target {
    int2 p = int2(pos.xy-origin);
    float2 r = work/screen;
    float4 d = 0;
    if (all(work == screen)) {
        if (matchEditor && linearSpace == hardwareSRGB)
            return result.Load(int3(p,0));
        d = delta(p);
    } else if (r.x < 1) {
        float2 uv = (p+.5)*r-.5, f = frac(uv);
        int2 a = int2(floor(uv));
        d = lerp(lerp(delta(a),delta(a+int2(1,0)),f.x),
                 lerp(delta(a+int2(0,1)),delta(a+1),f.x),f.y);
    } else if (all(work == screen*2)) {
        int2 a = p*2;
        d = .25*(delta(a)+delta(a+int2(1,0))+delta(a+int2(0,1))+delta(a+1));
    } else {
        // Exact fractional pixel coverage for 1.5x and odd viewport dimensions.
        float2 lo = p*r, hi = (p+1)*r;
        [loop] for(int y = int(lo.y); y < ceil(hi.y); ++y)
        [loop] for(int x = int(lo.x); x < ceil(hi.x); ++x) {
            float2 q = float2(x,y);
            float2 w = max(0,min(q+1,hi)-max(q,lo));
            d += delta(int2(x,y)) * (w.x*w.y);
        }
        d /= r.x*r.y;
    }
    return composite(p,d);
}



