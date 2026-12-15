using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

// Isolated QA only. Observes a completed tick. Does not command the actor,
// change a rule or call projectile AI. Inflated near boxes are diagnostic
// distance bands, not a replacement for a damage event.
internal sealed class Meter : IDisposable
{
    const BindingFlags Member=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    static readonly FieldInfo hull=typeof(TideLord).GetField("contact",Member);
    static readonly FieldInfo rush=typeof(TideLord).GetField("dash",Member);
    static readonly PropertyInfo keel=typeof(TideLord).GetProperty("Keel",Member);
    static readonly PropertyInfo born=typeof(LowCall).GetProperty("Born",Member);
    static readonly PropertyInfo age=typeof(LowCall).GetProperty("Age",Member);
    static readonly PropertyInfo answer=typeof(LowCall).GetProperty("Answer",Member);
    static readonly PropertyInfo since=typeof(LowCall).GetProperty("Since",Member);
    static readonly PropertyInfo spot=typeof(LowCall).GetProperty("Spot",Member);
    static Meter active;
    readonly Player hero;
    readonly NPC boss;
    readonly StreamWriter grid,strikes,casts;
    readonly StreamWriter footprint;
    readonly Dictionary<Projectile,(int id,string kind,int start,int first,int last,int seen,int near,Vector2 origin,ModProjectile driver)> all=new();
    readonly List<Projectile> gone=new();
    public static Meter Start(string log,string key,Player actor,NPC n){
        string label=Environment.GetEnvironmentVariable("AFTERTIDES_GRID");
        if(string.IsNullOrEmpty(label)||label.Length>45||!label.All(char.IsLetterOrDigit))return null;
        return active=new Meter(Path.Combine(log,label+"-"+key),actor,n);
    }
    Meter(string path,Player actor,NPC n){
        hero=actor;boss=n;
        grid=new StreamWriter(path+".grid.csv",false);
        strikes=new StreamWriter(path+".hurt.csv",false);
        casts=new StreamWriter(path+".casts.csv",false);
        // 16 by 9 zones, 80px square. The union below is per tick. A
        // filament can cover multiple cells, and two in the same cell do
        // not count twice. This is deliberately a separate file from the
        // count of unique damaging objects in the standard log.
        if(Environment.GetEnvironmentVariable("AFTERTIDES_FIELD")=="1"){
            footprint=new StreamWriter(path+".field.csv",false);
            footprint.WriteLine("t,hot,on,marked,open,row0,row1,row2,row3,row4,row5,row6,row7,row8");
        }
        strikes.WriteLine("t,source,loss");
        casts.WriteLine("type,id,began,firstActive,lastActive,last,visible,near,x,y");
        grid.WriteLine("t,act,beat,hp,bhp,x,y,vx,vy,left,right,jump,ax,ay,avx,avy,contact,rush,keel,direct,active,screen,visibleEcho,guard,warning,within256,within128,within48,inside,invite,age,answer,since,sx,sy,immune,ageInPart,climax,hold,rest,len,phrase,blue,amber,revoked,guardThreat");
    }
    public static void Note(string from,int hp)=>active?.strikes.WriteLine($"{ScoreHook.tick},{from},{hp}");
    static bool Near(Projectile p,Rectangle slot)=>p.ModProjectile?.Colliding(p.Hitbox,slot)??p.Hitbox.Intersects(slot);
    void Finish(Projectile p,int end){
        var a=all[p];
        casts.WriteLine(FormattableString.Invariant($"{a.kind},{a.id},{a.start},{a.first},{a.last},{end},{a.seen},{a.near},{a.origin.X:F1},{a.origin.Y:F1}"));
        all.Remove(p);
    }
    int time=-1;
    public void Add(int k){
        time=k;
        foreach(var pair in all) if(!pair.Key.active||pair.Key.identity!=pair.Value.id||!ReferenceEquals(pair.Key.ModProjectile,pair.Value.driver)) gone.Add(pair.Key);
        foreach(var p in gone) Finish(p,k-1);
        gone.Clear();
        var here=hero.Hitbox;
        var close=here;close.Inflate(48,48);
        var middle=here;middle.Inflate(128,128);
        var far=here;far.Inflate(256,256);
        var field=new Rectangle((int)hero.Center.X-640,(int)hero.Center.Y-360,1280,720);
        Span<int> heat=stackalloc int[9];heat.Clear();
        int count=0, on=0, own=0, warn=0, guard=0, farCount=0, midCount=0, closeCount=0, touch=0;
        int bornAt=-1,talkAge=-1,voice=0,elapsed=-1;
        Vector2 door=Vector2.Zero;
        foreach(var p in T.ActiveProjectiles){
            if(p.ModProjectile is LowCall l){
                bornAt=(int)born.GetValue(l);talkAge=(int)age.GetValue(l);voice=(int)answer.GetValue(l);elapsed=(int)since.GetValue(l);door=(Vector2)spot.GetValue(l);
            }
            if(!p.hostile&&p.ModProjectile is not Echo and not CantataNote)continue;
            if(!all.TryGetValue(p,out var a)){
                string s=p.ModProjectile switch {Echo => ((EchoMode)(int)p.ai[1]).ToString(),CantataNote ch=>ch.Voice, _=>p.ModProjectile?.Name??"vanilla"+p.type};
                a=(p.identity,s,k,-1,-1,0,0,p.Center,p.ModProjectile);
            }
            if(!p.hostile||p.damage<=0||p.ModProjectile?.CanDamage()==false){
                if(field.Contains(p.Center.ToPoint())&&(p.ModProjectile is not CantataNote rest||rest.Warning))warn++;
                all[p]=a;continue;
            }
            count++;
            if(a.first<0)a.first=k;
            a.last=k;
            if(Near(p,field)){
                on++;a.seen++;
                if(footprint!=null){
                    for(int y=0;y<9;y++){
                        int mask=heat[y];
                        if(mask==65535||!Near(p,new Rectangle(field.X,field.Y+80*y,1280,80)))continue;
                        for(int x=0;x<16;x++){
                            int flag=1<<x;
                            if((mask&flag)==0&&Near(p,new Rectangle(field.X+80*x,field.Y+80*y,80,80)))mask|=flag;
                        }
                        heat[y]=mask;
                    }
                }
                if(p.ModProjectile is CantataNote melody&&melody.Clearable&&field.Contains(p.Center.ToPoint()))own++;
                if(p.ModProjectile is Echo && field.Contains(p.Center.ToPoint())){
                    if((EchoMode)(int)p.ai[1] is not EchoMode.Beam and not EchoMode.Compass)own++;
                }
                if(Near(p,far)){
                    farCount++;
                    if(Near(p,middle)){
                        midCount++;a.near++;
                        if(Near(p,close)){closeCount++;if(Near(p,here))touch++;}
                    }
                }
            }
            all[p]=a;
        }
        if(footprint!=null){
            int occupied=0;for(int i=0;i<9;i++)occupied+=System.Numerics.BitOperations.PopCount((uint)heat[i]);
            footprint.WriteLine($"{k},{count},{on},{occupied},{144-occupied},{heat[0]},{heat[1]},{heat[2]},{heat[3]},{heat[4]},{heat[5]},{heat[6]},{heat[7]},{heat[8]}");
        }
        var lord=(TideLord)boss.ModNPC;
        int slot=0;int hereNow=lord.CanHitPlayer(hero,ref slot)?1:0;
        int contact=(bool)hull.GetValue(lord)?1:0;
        int dash=(bool)rush.GetValue(lord)?1:0;
        var cue=lord.ReadStage();
        if(lord.Index is >=10 and <=12){
            var ask=lord.CanticleReply();
            (bornAt,talkAge,voice,elapsed,door.X,door.Y)=ask;
        }
        int blue=-1,amber=-1,guardThreat=0;
        grid.WriteLine(FormattableString.Invariant($"{k},{(int)boss.ai[1]},{(int)boss.ai[0]},{hero.statLife},{boss.life},{hero.Center.X:F1},{hero.Center.Y:F1},{hero.velocity.X:F2},{hero.velocity.Y:F2},{(hero.controlLeft?1:0)},{(hero.controlRight?1:0)},{(hero.controlJump?1:0)},{boss.Center.X:F1},{boss.Center.Y:F1},{boss.velocity.X:F2},{boss.velocity.Y:F2},{contact},{dash},{(float)keel.GetValue(lord):F1},{hereNow},{count},{on},{own},{guard},{warn},{farCount},{midCount},{closeCount},{touch},{bornAt},{talkAge},{voice},{elapsed},{door.X:F1},{door.Y:F1},{(hero.immune?1:0)},{cue.age},{cue.point},{cue.hold},{cue.rest},{cue.length},{cue.phrase},{blue},{amber},0,{guardThreat}"));
    }
    public void Dispose(){
        if(active==this)active=null;
        foreach(var p in all.Keys.ToArray()) Finish(p,time);
        grid.Dispose();strikes.Dispose();casts.Dispose();footprint?.Dispose();
    }
}
