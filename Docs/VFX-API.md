# 潮墨 / Shared contract — namespace Aftertides
API 传入的是屏幕坐标（世界坐标减 Main.screenPosition）。真实 SpriteBatch 持有者无需 End 或 Begin，保留自己的常规美术实体。PostDrawTiles 末端先提交后景，DrawProjectiles 返回时统一按三个层组提交。只在原生的这两个幕间结算，私有 FNA 入口显式调用 Flush；非游戏的图鉴/界面仍绘自己的图集。实体前景传入时切勿裸贴黑底图！带表现型黑底的灰度图统一走高能材质。源图放 Assets/VFX，所有 HLSL、三角带、动态粒子由 Common/VFX 维护。
```
internal readonly record struct Spectrum(Color Edge,Color Body,Color Core)
internal enum Sigil { SoftGlow, SharpSpark, NoiseRibbon, TornRing, SlashArc, ImpactStar, SmokePuff, RuneCircle, Shard, Foam, Petal, Feather, Fissure, Crest }
internal static class TideFX
{
    internal static void Trail(ReadOnlySpan<Vector2> path,float width,Spectrum color,float alpha,float scroll=0,float dissolve=0,bool beam=false);
    internal static void Stamp(Sigil shape,Vector2 center,Vector2 size,float angle,Spectrum color,float alpha,float scroll=0,float dissolve=0,bool polar=false);
    internal static void Flash(Vector2 center,float diameter,Spectrum color,int age,float alpha=1);
    internal static void Spray(int key,Vector2 at,Vector2 drift,Sigil shape,Spectrum color,int count,float speed,int life,float size,float gravity=0);
}
internal static class VFXEasing
{
    internal static float EaseInCubic(float x);
    internal static float EaseOutExpo(float x);
    internal static float EaseOutBack(float x);
    internal static float EaseInOutQuint(float x);
}
```
- Size 主体宽高，不含透明边；旋转弧度。Trail 首点在头部，末点在尾，宽度为像素全宽；beam=true 两端密实、中央波动；轨迹按实际路径，传 2–80 点，断点需分属于不同的轨迹。scroll 是任意小数，1 为一周期；dissolve 为 0–1。
- 普通 Stamp 涵盖压底、主体、发光；SmokePuff 和实体碎片用 alpha 与暗底共绘。Flash 用于 L3，age=0..3 有效。默认强度下主色/核心混合由 HLSL 控制。
- Spray 动态碎屑真实惯性，Gravity 每帧向下加成，key 跨不同施法者和招式应唯一，同一帧去重；提交者仅在触发时机调用，不在每帧发大量粒子。小灰度图/透明图由材质挑选；建议主弹道拖尾用 Trail，不可用散射粒子代替。 
- CPU 碰撞和服务器不依赖 GPU。调用层仅限原生世界绘制；视觉测试环境有独立 GPU 设备与投影。此为接口承诺，落地及实测状态以测试日志为准。
