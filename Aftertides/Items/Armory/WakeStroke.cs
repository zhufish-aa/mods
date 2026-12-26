using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

// Collision is authored in WakeDistance / Spells / Trace / Refrain / Friend.
// Only its immutable, world-space result is consumed here. A projectile has
// no GPU objects of its own and can never end the caller's sprite batch.
public abstract partial class WakeFigure
{
    readonly record struct Motif(Sigil Body,Sigil Splinter);
    static readonly Motif[] score={
        new(Sigil.SlashArc,Sigil.Foam), // 00 钟檐偏轴扇缘 · 碎沫拍钟口
        new(Sigil.Crest,Sigil.Foam), // 01 掷片月牙 · 每次落点短浪
        new(Sigil.RuneCircle,Sigil.Foam), // 02 空瓮凹环 · 反向水谷
        new(Sigil.Shard,Sigil.Shard), // 03 偏身蟹钳 · 弹跳破水
        new(Sigil.Petal,Sigil.Petal), // 04 湿重叶帘 · 第三鞭露珠
        new(Sigil.Petal,Sigil.Petal), // 05 剪角花笺 · 向左右开灯
        new(Sigil.Ghostlight,Sigil.SharpSpark), // 06 两瓣冷灯 · 并飞后向内
        new(Sigil.Ghostlight,Sigil.SharpSpark), // 07 沼气垂灯 · 萤囊燃后下坠
        new(Sigil.Feather,Sigil.Feather), // 08 两股帆索 · 收尾打扣弹回
        new(Sigil.Feather,Sigil.Feather), // 09 三枚鹰羽 · 尖端并锋
        new(Sigil.SlashArc,Sigil.Feather), // 10 双股岬风 · 交换出入口
        new(Sigil.Feather,Sigil.Feather), // 11 双折纸燕 · 降落弹开翼缘
        new(Sigil.SlashArc,Sigil.Shard), // 12 金缮扇骨 · 落闩时扫过扇面
        new(Sigil.Shard,Sigil.Shard), // 13 开釉瓷弹 · 第三颗外翻裂片
        new(Sigil.Fissure,Sigil.Shard), // 14 开片纹瓷印 · 内叶与绕身裂纹
        new(Sigil.Petal,Sigil.Shard), // 15 双纱夜蛾 · 釉粉分两次下垂
        new(Sigil.SlashArc,Sigil.Shard), // 16 熔牙火浪 · 下缘卷墨
        new(Sigil.Shard,Sigil.Shard), // 17 掩火晶壳 · 向上翻涌
        new(Sigil.Ghostlight,Sigil.SharpSpark), // 18 泉眼暗窟 · 沸孔两喷
        new(Sigil.Crest,Sigil.SharpSpark), // 19 活焰螺旋 · 螺尾留星
        new(Sigil.Hoarfrost,Sigil.Hoarfrost), // 20 枝杈划霜 · 两角追生
        new(Sigil.Hoarfrost,Sigil.Hoarfrost), // 21 霜齿结台 · 反卷冰风
        new(Sigil.Hoarfrost,Sigil.Hoarfrost), // 22 三弦弓臂 · 悬置齐发
        new(Sigil.Hoarfrost,Sigil.Hoarfrost), // 23 兔足碎冰 · 两岸奇数绽冰
        new(Sigil.TimeEye,Sigil.Shard), // 24 暗金轮簧 · 第三棘越界拉紧
        new(Sigil.Crest,Sigil.Shard), // 25 风箱轮辐 · 反弹侧擦火
        new(Sigil.RuneCircle,Sigil.Shard), // 26 错齿咬盘 · 轴心剪切
        new(Sigil.Shard,Sigil.Shard), // 27 金属鱼鳞 · 回声折束后飞散
        new(Sigil.Fissure,Sigil.Petal), // 28 攀附树根 · 从把手到根尖二次生长
        new(Sigil.Petal,Sigil.Petal), // 29 种荚弹舌 · 三道嫩芽
        new(Sigil.RuneCircle,Sigil.Petal), // 30 藤芯年轮 · 脉纹再响
        new(Sigil.Petal,Sigil.Petal), // 31 寄生兰瓣 · 弹囊开裂
        new(Sigil.SlashArc,Sigil.SharpSpark), // 32 日冠与新月 · 双弧交错
        new(Sigil.SharpSpark,Sigil.SharpSpark), // 33 向内熔合火线 · 三度反烧
        new(Sigil.TimeEye,Sigil.SharpSpark), // 34 明火绕乌轮 · 目眩后日冕
        new(Sigil.Ghostlight,Sigil.Shard), // 35 琥珀滚珠 · 两次浪起
        new(Sigil.SlashArc,Sigil.SharpSpark), // 36 行舟 · 上挑回斩
        new(Sigil.Feather,Sigil.Foam), // 37 雨信拉帘 · 银线织水
        new(Sigil.TideFish,Sigil.Foam), // 38 鲸喉弧浪 · 纵深回声
        new(Sigil.Foam,Sigil.Foam), // 39 鲸背飞檐 · 摇翅抖出雨幕
        new(Sigil.SlashArc,Sigil.Shard), // 40 绳月对折 · 井纹收束
        new(Sigil.Shard,Sigil.Shard), // 41 折射瞳棱 · 两路线虹
        new(Sigil.TimeEye,Sigil.Shard), // 42 井瞳瞬开 · 两束反光
        new(Sigil.Shard,Sigil.Shard), // 43 翼镜折光 · 侧翼重折
        new(Sigil.SlashArc,Sigil.SharpSpark), // 44 十字风带 · 脱手后反织
        new(Sigil.Ghostlight,Sigil.SharpSpark), // 45 祈灯上巡 · 第三排齐燃
        new(Sigil.Feather,Sigil.SharpSpark), // 46 折灯一挑 · 倾落余烬
        new(Sigil.Ghostlight,Sigil.SharpSpark), // 47 圣龛灯羽 · 三朵升焰
        new(Sigil.TimeEye,Sigil.SharpSpark), // 48 偏光时钟刃 · 停针后逆痕回切
        new(Sigil.Shard,Sigil.SharpSpark), // 49 沙舟沿星潮 · 返回逆砂瀑
        new(Sigil.TimeEye,Sigil.SharpSpark), // 50 旋瓣刻痕 · 三次逆开
        new(Sigil.Crest,Sigil.SharpSpark), // 51 狐足星刻 · 踏痕自放回
        new(Sigil.Fissure,Sigil.Foam), // 52 拍棒金裂 · 第三拍向外荡开
        new(Sigil.Crest,Sigil.Foam), // 53 声浪柔页 · 倒数二拍回落
        new(Sigil.Crest,Sigil.Foam), // 54 偏谐泛音 · 第三度交响
        new(Sigil.Ghostlight,Sigil.Foam), // 55 呼吸风箱 · 海雾回柱
        new(Sigil.SlashArc,Sigil.Petal), // 56 舞裙旋刃 · 末步绕身
        new(Sigil.Petal,Sigil.Petal), // 57 蔷薇螺旋 · 反转绯瓣
        new(Sigil.Petal,Sigil.Petal), // 58 镜萼尖心 · 萼片错开
        new(Sigil.Feather,Sigil.Feather), // 59 孔雀羽刃 · 逆羽合屏
        new(Sigil.Ghostlight,Sigil.Petal), // 60 流萤掠花 · 最后一圈旋蕊
        new(Sigil.Petal,Sigil.Petal), // 61 逆风筒芯 · 花冠上浮
        new(Sigil.Petal,Sigil.Petal), // 62 花瓣雨帘 · 层层逆落
        new(Sigil.Ghostlight,Sigil.Petal), // 63 莲火花粉 · 聚合光蕊
        new(Sigil.Feather,Sigil.SharpSpark), // 64 三叉磁针 · 急转微曜
        new(Sigil.Shard,Sigil.Shard), // 65 尺骨旋开 · 第三次折角
        new(Sigil.RuneCircle,Sigil.SharpSpark), // 66 星径分野 · 交切两次
        new(Sigil.Feather,Sigil.Feather), // 67 燕翼测绘 · 经纬反照
        new(Sigil.SlashArc,Sigil.Shard), // 68 匙齿卷光 · 两道摇摆弧
        new(Sigil.Crest,Sigil.SharpSpark), // 69 翻折海面 · 顶部返照两侧破浪
        new(Sigil.Hoarfrost,Sigil.Shard), // 70 夜明灯塔束 · 棱骨雨下
        new(Sigil.Feather,Sigil.Feather), // 71 夜鸮转头 · 双向返照
        new(Sigil.TideFish,Sigil.Shard), // 72 昼丝与暗纱 · 迎潮回卷
        new(Sigil.TideFish,Sigil.Foam), // 73 两尾光鳞 · 绕旋后交汇
        new(Sigil.Crest,Sigil.Foam), // 74 双潮对流 · 合口坠潮
        new(Sigil.TideFish,Sigil.Shard), // 75 双鳞异色 · 尾尖缠结
        new(Sigil.TideFish,Sigil.Foam), // 76 三河合朔 · 围绕玩家回流
        new(Sigil.Feather,Sigil.Feather), // 77 逆行纸船 · 折返卷页
        new(Sigil.Ghostlight,Sigil.Shard), // 78 水雾绽星 · 三拍归海
        new(Sigil.TideFish,Sigil.Foam), // 79 星潮掌纹 · 鱼群散啸
    };
    int released=-1,observedVerse=-1,paintTick;
    bool wasLive;
    void RecordPulse()
    {
        if(Frame==1||Verse!=observedVerse){observedVerse=Verse;released=-1;wasLive=false;}
        if(lit>0&&!wasLive&&(released<0||Frame-released>8))released=Frame;
        wasLive=lit>0;
        paintTick++;
    }
    Spectrum Dye(int dye,Spectrum tone,Spectrum foil)=>dye switch{
        1=>new(tone.Edge,Color.Lerp(tone.Body,tone.Core,.15f),tone.Core),
        2=>new(tone.Edge,Color.Lerp(tone.Body,tone.Edge,.27f),tone.Core),
        3=>new(tone.Edge,new Color(77,176,243),new Color(222,251,255)),
        4=>foil,>=5=>new(tone.Edge,Color.Lerp(tone.Body,foil.Body,.07f*(dye-5)),tone.Core),_=>tone
    };
    public override bool PreDraw(ref Color lightColor)
    {
        if(!ValidFigure||ribbons==null)return false;
        using var aperture=new TideFX.Courtesy(false);
        var batch=Main.spriteBatch;
        var camera=Main.screenPosition;
        // The whale rewards have no legacy motif. Use compatible fallback
        // palettes only when the native effects runtime is unavailable.
        int style=Slot switch {80=>32,82=>78,_=>Slot};
        var work=score[style];
        var tone=TideCut.Tone(style);
        var foil=TideCut.Foil(style);
        bool quiet=Glass.Quiet,companion=Projectile.minion;
        int school=Slot&3;
        int note=Frame-Verse*Math.Max(0,Spec.Repeat);
        int t=released>0?Frame-released:-1;
        int key=0x1350000+41*Projectile.whoAmI;
        float flow=paintTick*.051f+Slot*.33f;
        float ownerWeight=Projectile.owner==Main.myPlayer?1f:.74f;
        float strength=Unit(Opacity)*ownerWeight;
        float ink=strength*(companion?Max(.33f,1/(1+.23f*Projectile.minionPos)):1f);
        if(DrawCustomVFX(camera,ink,quiet))return false;
        float sep=companion?0f:EaseInOutQuint((Frame-(Spec.Duration-6))/7f);
        float taper=EaseInCubic((note+1)/6f);
        float unfurl=EaseOutExpo((t<0?note:t+1)*.142857f);
        float shock=EaseOutBack((t<0?note:t+1)/6f);
        bool physical=lit>0;
        bool focused=panels>0;
        var hub=(gems>0?knots[0].At:panels>0?relief[0].At:count>0?ribbons[0].B:Projectile.Center)-camera;
        Vector2 live=hub;
        if(physical&&gems==0)for(int i=0;i<count;i++)if(ribbons[i].Width>0){live=ribbons[i].B-camera;break;}
        if(physical||count+gems+panels>0){
            var arm=Origin-camera;
            if(t<0||t<3&&note<6){
                float stage=t<0?taper:EaseInCubic((note+1)/4f);
                // Pull in from opposite sides. Side-chords are never drawn across an
                // otherwise empty lane, including when the cursor is offscreen.
                float open=7f+18f*(1-stage);
                var origin=companion?Projectile.Center-camera:arm;
                for(int j=-1;j<=1;j+=2){
                    var focus=origin+N*(open*j)+D*(4+5*stage);
                    TideFX.Stamp(Sigil.Crest,focus,new Vector2(14+16*stage,9+10*stage),D.ToRotation()+j*(1.22f-.49f*stage),
                        j<0?foil:tone,ink*(.27f+.43f*stage),flow*j,.08f+sep,true);
                }
                if(t<0&&note==1&&!quiet)
                    TideFX.Spray(key,origin+D*12,-D,work.Splinter,tone,3,2.6f,9,6);
            }
            if(t is >=0 and <4){
                float extent=school==0?48:school==1?34:school==2?54:32;
                TideFX.Flash(live,extent,tone,t,ink*.87f);
                TideFX.Spray(key+2,live,D*1.23f,work.Splinter,tone,quiet?2:6,4.7f,15,8,.11f);
            }
            if(t is >=1 and <15&&!quiet){
                float a=t/15f;
                float opened=EaseOutExpo(a),steep=EaseInOutQuint(a);
                var pulse=live-D*(4+opened*5);
                TideFX.Stamp(Sigil.SmokePuff,pulse,new Vector2(52*shock,29*shock),D.ToRotation()-.3f,tone,.33f*ink,flow,steep);
                TideFX.Stamp(school==0?Sigil.SlashArc:Sigil.TornRing,pulse,
                     new Vector2(opened*(school==1?31:58),opened*(school==2?65:49)),D.ToRotation()+a*.8f,
                     tone,ink*(.71f-.53f*steep),flow,steep+.05f,true);
                TideFX.Stamp(Sigil.Crest,pulse-N*5,new Vector2(39,28)*opened,D.ToRotation()-a*.93f,foil,
                     ink*(.59f-.39f*steep),-.7f*flow,steep+.10f,true);
            }
        }
        Enamel(batch,camera,ink*(focused?.92f:1f),false,quiet);
        Span<Vector2> path=stackalloc Vector2[PrimitiveTrail.Samples];
        Span<Vector2> fiber=stackalloc Vector2[PrimitiveTrail.Samples];
        // Pollinator: keep the actual hit width, reserve clarity around the hilt.
        Vector2? rest=Slot==60?Origin-camera:null;
        float breath=rest.HasValue?97:0;
        if(tail>1&&Slot is not(10 or 12 or 50 or 56)){
            int countTail=0;
            for(int j=0;j<tail;j++)path[countTail++]=drift[j]-camera;
            float w=school switch{0=>21,1=>15,2=>17,_=>12};
            TideFX.Trail(path[..countTail],w*(.54f+.46f*unfurl),tone,.76f*ink,flow,.05f+sep,false,rest,breath);
        }
        // Join precisely contiguous pieces before generating the strip. Width
        // changes, hue changes, gaps and direction reversals start new paths.
        for(int j=0;j<count;){
            var r=ribbons[j++];
            bool decor=r.Width<0;
            int span=2;
            path[0]=r.A-camera;path[1]=r.B-camera;
            while(j<count&&span<path.Length){
                ref var q=ref ribbons[j];
                if(q.Dye!=r.Dye||q.Width!=r.Width||Vector2.DistanceSquared(q.A-camera,path[span-1])>.09f)break;
                var ahead=(q.B-q.A).SafeNormalize(D);
                var behind=(path[span-1]-path[span-2]).SafeNormalize(D);
                if(Vector2.Dot(ahead,behind)<-.87f)break;
                path[span++]=q.B-camera;j++;
            }
            if(decor&&quiet)continue;
            Vector2 left=path[0],right=path[span-1];
            float length=Vector2.Distance(left,right);
            if(span==2&&length<2.2f)continue;
            if(span==2&&Slot==69&&length>60&&Abs(left.Y-right.Y)<.03f){
                // Both wave fronts start where the projectile actually lands. Never
                // run a ruler from the leftmost visible bank to the right bank.
                Counterbreaker(left,right,ink,flow,sep,tone,foil,key,quiet);
                continue;
            }
            // A ringing closed contour needs a rough outer silhouette. Do not turn
            // the sampled circle into an even outline, not even in low detail mode.
            bool loop=span>=7&&length<6;
            float width=decor?Math.Clamp(-r.Width*2.4f,4.4f,9.5f):
                Math.Clamp(r.Width*(school==0?1.17f:.91f),7f,29f);
            bool ghostPetal=Slot==60&&r.Dye>=5;
            var local=Dye(r.Dye,tone,foil);
            float amount=ink*(ghostPetal?.41f:decor?.42f:focused?.74f:.92f);
            if(loop){
                // Two travelling ribbons on the authored lobes. Rebuilding from the
                // actual perimeter also preserves narrow crescents and wing beats
                // that are not circles or even axis-aligned ellipses.
                int steps=span-1, sweep=Math.Min(steps,(steps*3+3)/4);
                var pivot=(int)MathF.Floor((.5f+(r.Dye%2==1?1:-1)*flow*.29f)*steps);
                var originIndex=((pivot%steps)+steps)%steps;
                for(int h=0;h<2;h++){
                    int head=originIndex+h*(steps/2);
                    for(int u=0;u<=sweep;u++){
                        int ix=(head+steps-u)%steps;
                        var tangent=path[(ix+1)%steps]-path[(ix+steps-1)%steps];
                        var lift=Side(tangent.SafeNormalize(D))*Sin(Tau*ix/steps*3+flow*2.4f);
                        fiber[u]=path[ix]+lift*Math.Min(1.75f,.11f*width);
                    }
                    TideFX.Trail(fiber[..(sweep+1)],width*(h==0?1:.83f),h==0?local:foil,
                        amount*(h==0?1:.81f),h==0?flow:-1.24f*flow,.07f+sep,false,rest,breath);
                }
                continue;
            }
            if(span==2&&length>37){
                var normal=Side((right-left)/length);
                span=Math.Clamp((int)(length/18f),5,43);
                float ripple=Math.Min(width*.19f,3.05f);
                for(int i=1;i<span;i++){
                    float u=i/(float)(span-1);
                    path[i]=Vector2.Lerp(left,right,u)+normal*(ripple*Sin(u*PI)*Sin(Tau*u*1.51f+flow*2));
                }
            }
            path[..span].Reverse();
            bool held=!decor&&(length>150||span>12&&school==2);
            TideFX.Trail(path[..span],width,local,amount,flow,.07f+sep,held,rest,breath);
            if(ghostPetal){
                var crest=path[span/2];var along=(crest-left).SafeNormalize(D);
                float bloom=EaseOutBack((note+1-(r.Dye-5)*.75f)*.135f);
                if(bloom>0)TideFX.Stamp(Sigil.Petal,crest,new Vector2(30,16)*bloom,along.ToRotation()+.15f*Sin(flow),tone,
                    ink*.41f,flow+r.Dye*.29f,.07f+sep,true);
                continue;
            }
            if(!quiet&&!decor&&(span>=4||length>31)){
                for(int i=0;i<span;i++){
                    var tangent=path[Math.Min(i+1,span-1)]-path[Math.Max(0,i-1)];
                    fiber[i]=path[i]+Side(tangent.SafeNormalize(D))*(width*(.13f*Sin(flow*3+i*.73f)+.09f));
                }
                TideFX.Trail(fiber[..span],width*(school==1?.23f:.31f),r.Dye==4?tone:foil,
                    amount*.66f,-flow*1.42f,.11f+sep,false,rest,breath);
            }
            if(length>90&&!decor&&span>2){
                var tip=path[0];var direction=(tip-path[1]).SafeNormalize(D);
                TideFX.Stamp(school==0?Sigil.SlashArc:Sigil.SharpSpark,tip,new Vector2(32,width*1.43f),
                    direction.ToRotation()+.09f*Sin(flow),local,amount,flow,.069f+sep);
                if(!quiet&&((paintTick+j)%7)==0)TideFX.Spray(key+3+(j%11),tip,direction*1.8f,work.Splinter,local,2,3,13,7,.055f);
            }
        }
        Enamel(batch,camera,ink,true,quiet);
        int marks=0;
        for(int j=0;j<gems;j++){
            var g=knots[j];Vector2 z=g.At-camera;
            bool bunched=false;
            for(int i=0;i<j;i++)if((marks&(1<<i))!=0&&Vector2.DistanceSquared(knots[i].At,g.At)<17*17){bunched=true;break;}
            if(bunched)continue;
            marks|=1<<j;
            bool leading=j==0;
            var c=Dye(g.Dye,tone,foil);
            float a=g.Angle+TideCut.Adjust(work.Body);
            float scale=g.Scale*(focused?25:36)*(.39f+.61f*shock);
            float weight=ink*(focused?.77f:.95f);
            TideFX.Stamp(work.Body,z,new Vector2(scale,scale*(school==1?.68f:.89f)),a,c,weight,flow+.13f*j,.045f+sep);
            if(leading&&physical&&!quiet&&paintTick%5==0){
                Vector2 move=tail>1?(drift[0]-drift[1]).SafeNormalize(D):D;
                TideFX.Spray(key+18,z,-move*1.62f,work.Splinter,c,2,3.4f,13,7,.07f);
            }
        }
        DrawBody(batch,strength);
        return false;
    }
    void Counterbreaker(Vector2 left,Vector2 right,float alpha,float flow,float sep,Spectrum sea,Spectrum foam,int key,bool quiet)
    {
        var at=(left+right)*.5f;
        Span<Vector2> wave=stackalloc Vector2[22];
        for(int hand=-1;hand<=1;hand+=2){
            var edge=hand<0?left:right;
            for(int band=0;band<(quiet?1:2);band++){
                for(int q=0;q<wave.Length;q++){
                    float u=q/(float)(wave.Length-1);
                    float chop=Sin(3.5f*PI*u+flow*(band==0?1.4f:-1.7f)+hand);
                    wave[q]=Vector2.Lerp(edge,at,u)-Vector2.UnitY*(Sin(u*PI)*(4.2f*chop+band*3)-2*band);
                }
                TideFX.Trail(wave,band==0?22:7,band==0?sea:foam,(band==0?.92f:.61f)*alpha,band==0?flow:-flow,.052f+sep);
            }
            TideFX.Stamp(Sigil.Crest,edge+new Vector2(-6*hand,-6),new Vector2(48,43),-.16f*hand,sea,.87f*alpha,flow,.1f+sep,true,hand<0);
            if(!quiet){
                TideFX.Stamp(Sigil.Foam,edge+new Vector2(-3*hand,-11),new Vector2(36,25),-.47f*hand,foam,.91f*alpha,-flow,.03f+sep,false,hand<0);
                if((paintTick&3)==0)TideFX.Spray(key+24+hand,edge,new Vector2(1.6f*hand,-1.85f),Sigil.Foam,sea,3,3.5f,14,8,.17f);
            }
        }
    }
}
