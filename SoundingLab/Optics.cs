using System;
using System.Linq;
using System.Reflection;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;
using T=Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe
{
    delegate void Brush<C>(ReadOnlySpan<Vector2> p,float width,C s,float alpha,float scroll,float dissolve,bool beam,Vector2? refuge=null,float radius=0);
    void Optical(){
        Check(device!=null,"requires GPU");
        typeof(Probe).GetMethod("Optics",BindingFlags.Instance|BindingFlags.NonPublic).MakeGenericMethod(ProgramType("Spectrum")).Invoke(this,null);
    }
    void Optics<C>(){
        T.screenPosition=new Vector2(100,80);
        var fx=ProgramType("TideFX");var kind=ProgramType("Sigil");var dust=ProgramType("CustomParticleSystem");
        var trail=fx.GetMethod("Trail",LocalStatic).CreateDelegate<Brush<C>>();
        C azure=(C)Activator.CreateInstance(typeof(C),new Color(8,31,77),new Color(4,185,221),new Color(219,254,255));
        C orange=(C)Activator.CreateInstance(typeof(C),new Color(55,12,38),new Color(241,84,19),new Color(255,251,203));
        int Get(Type t,string p)=>(int)t.GetProperty(p,LocalStatic).GetValue(null);
        void Mark(string type,Vector2 pt,float w,float h,float a,C col,float strength,float clock,float fade,bool polar=false)=>
          Call(fx,"Stamp",Enum.Parse(kind,type),pt,new Vector2(w,h),a,col,strength,clock,fade,polar,false);
        void Burst(int key,Vector2 at,string type,C tint,int count,float size)=>
          Call(fx,"Spray",key,at,new Vector2(4,-1.4f),Enum.Parse(kind,type),tint,count,9f,30,size,.14f);
        Color[] pixels=new Color[W*H];
        // Use the shipped mask and shader. At fixed UV the emitted radiance must
        // be linear in source-alpha strength; a squared pass also darkens midtones.
        C white=(C)Activator.CreateInstance(typeof(C),Color.Black,Color.White,Color.White);
        foreach(var sample in new[]{"Petal","SlashArc"}){
        long[] sum=new long[3];int[] intensity={64,128,255};
        var ink=ProgramType("VFXShaders");
        var swatch=(Texture2D)Call(ink,"Mask",Enum.Parse(kind,sample));
        Color[] stampPixels=new Color[swatch.Width*swatch.Height];
        swatch.GetData(stampPixels);
        Check(stampPixels.All(c=>c.R==c.B&&c.R==c.G&&(sample=="Petal"?c.R<=c.A:c.A==255&&(c.R==0||c.R>=12))),"grayscale transfer "+sample);
        Check(stampPixels.Any(c=>c.R>210)&&stampPixels.Any(c=>c.R==0)&&
            (sample!="Petal"||stampPixels.Any(c=>c.A>0&&c.A<255)),"mask did not transfer range");
        for(int i=0;i<3;i++){
            AdvanceClock(i+(sample=="Petal"?711:715));
            device.SetRenderTarget(target);device.Clear(Color.Black);
            Mark(sample,new Vector2(500,350),286,286,0,white,intensity[i]/255f,.285f,0);
            Call(fx,"Flush",device,Matrix.Identity);
            // Draw a regular UI sprite immediately after the custom render pass.
            using(var batch=new SpriteBatch(device)){
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                batch.Draw(swatch,new Vector2(900,50),Color.White);
                batch.End();
            }
            device.SetRenderTarget(null);target.GetData(pixels);
            for(int yy=90;yy<620;yy++)for(int xx=220;xx<780;xx++)sum[i]+=pixels[yy*W+xx].R;
            int ui=0;
            for(int yy=0;yy<swatch.Height;yy++)for(int xx=0;xx<swatch.Width;xx++){
                if(xx+900>=W || yy+50>=H)continue;
                var pt=pixels[(yy+50)*W+xx+900];
                var src=stampPixels[yy*swatch.Width+xx];
                if(src.R>5)ui++;
                Check(Math.Abs(pt.R-src.R)<=1 && pt.R==pt.G&&pt.G==pt.B,"subsequent sprite altered");
            }
            Check(ui>170,"missing ordinary sprite");
        }
        Write($"OPTICAL sample mask={sample} alpha=64,128,255 total={sum[0]},{sum[1]},{sum[2]}");
        Check(sum[2]>50000&&Math.Abs((double)sum[0]/sum[2]-64d/255)<.014&&Math.Abs((double)sum[1]/sum[2]-128d/255)<.014,"additive alpha² regression");
        }
        for(int k=0;k<=41;k++){
            AdvanceClock(k+720);
            Check(T.GameUpdateCount==k+720,"game tick");
            Color bg=k<22?new Color(240,225,194):new Color(19,33,51);
            device.SetRenderTarget(target);device.Clear(bg);
            Vector2 p=new(372,368);
            float flow=k*.032f;
            if(k<39){
                Vector2[] line=Enumerable.Range(0,51).Select(i=>p-new Vector2(i*6.1f,88*Sin(i*.096f)+i*1.65f)).ToArray();
                trail(line,36,azure,1,flow,0,false);
                trail(new Vector2[]{new(520,370),new(610,75),new(660,339),new(660,339),new(720,350),new(790,198),new(740,310),new(798,321)},22,orange,1,flow,.04f,true);
                int before=Get(fx,"Count");
                trail(new[]{p,p,p},22,azure,1,flow,0,false);
                trail(new[]{p,new(float.NaN,121)},22,azure,1,flow,0,false);
                Check(before==Get(fx,"Count")&&before==2,"degenerate trail culling");
                Mark("RuneCircle",new(1030,238),360,300,.3f*flow,azure,1,flow,0,true);
                Mark("TornRing",new(1030,238),253,187,-.5f*flow,orange,.98f,flow,0,true);
                Mark("SlashArc",p,179,216,-.48f,azure,1,flow,k/40f,true);
                Mark("Crest",new Vector2(664,526),285,102,-.15f,orange,.92f,flow,.06f);
                Mark("SmokePuff",new Vector2(657,554),174,100,.16f,orange,.7f,flow,.21f);
                Mark("Fissure",new Vector2(177,577),160,279,1.34f,orange,.85f,flow,.14f);
                Call(fx,"Flash",p,145f,orange,k-2,1f);
                string[] models={"SoftGlow","SharpSpark","ImpactStar","Shard","Foam","Petal","Feather"};
                for(int i=0;i<models.Length;i++)Mark(models[i],new(453+i*109,654),95,99,0,azure,1,flow,0);
                if(k==0){
                    Burst(71,p,"SharpSpark",azure,24,9);Burst(71,p,"SharpSpark",azure,24,9);
                    Burst(73,p,"Shard",orange,28,18);
                    Check(Get(dust,"Alive")==52,"burst multiplicity and repeat suppression");
                }
            }
            if(k==39){
                for(int j=0;j<320;j++)Mark("Crest",new(50+(j%20)*60,47+(j/20)*41),27,24,j*.77f,azure,.8f,flow,0);
                Check(Get(fx,"Count")==320,"density");
            }
            var oldDepth=device.DepthStencilState;var oldRaster=device.RasterizerState;var oldBlend=device.BlendState;
            var a=device.Textures[0];var b=device.Textures[1];var c=device.SamplerStates[0];var d=device.SamplerStates[1];
            var oldV=device.GetVertexBuffers();var oldI=device.Indices;
            Call(fx,"Flush",device,Matrix.Identity);
            Check(Get(fx,"Count")==0&&Get(fx,"Overflow")==0,"queue consumed, no overflow");
            Check(device.BlendState==oldBlend&&device.DepthStencilState==oldDepth&&device.RasterizerState==oldRaster&&
                a==device.Textures[0]&&b==device.Textures[1]&&c==device.SamplerStates[0]&&d==device.SamplerStates[1]&&
                oldV.SequenceEqual(device.GetVertexBuffers())&&oldI==device.Indices,"GPU state ownership");
            device.SetRenderTarget(null);
            if(k is 0 or 2 or 9 or 16 or 22 or 33 or 39 or 41){
                target.GetData(pixels);
                int changed=pixels.Count(c=>c.R!=bg.R||c.G!=bg.G||c.B!=bg.B);
                int cool=pixels.Count(c=>c.B>c.R+52&&c.B>148),hot=pixels.Count(c=>c.R>c.B+92&&c.R>159);
                Write($"OPTICS {k} changed={changed} cool={cool} hot={hot} motes={Get(dust,"Alive")}");
                using(var plate=File.Create(Log+"FNA\\OpticalB-"+k+".png"))target.SaveAsPng(plate,W,H);
                if(k<39)Check(changed>3800&&cool>530&&hot>250,"three-band rendering");
                if(k==41)Check(changed==0&&Get(dust,"Alive")==0,"reclaimed particles");
            }
        }
        Write("OPTICAL 42 tick shader, both blend passes, degenerate paths, 320 strokes, particle and state guards passed");
    }
}
