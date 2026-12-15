// Qa-only, SoundingLab/DriftglassPace. Not a component of Aftertides.
// Select in the ninth/tenth dot fields of AFTERTIDES_POST. A normal key never activates a hook.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

public sealed class RepertoireMouse : ModPlayer
{
    public override bool PreItemCheck()
    {
        Repertoire.Active?.NativeInput(Player);
        return true;
    }
    public override void OnHurt(Player.HurtInfo info) => Repertoire.Active?.Hurt(Player,info.Damage);
}
public sealed class RepertoireLaunch : GlobalProjectile
{
    public override void OnSpawn(Projectile p,IEntitySource src) => Repertoire.Active?.Spawn(p,src);
}
public sealed class RepertoireContact : GlobalNPC
{
    public override void OnHitByProjectile(NPC n,Projectile p,NPC.HitInfo hit,int damageDone) =>
        Repertoire.Active?.Contact(n,p,damageDone,hit.Crit);
    public override void OnHitByItem(NPC n,Player a,Item i,NPC.HitInfo hit,int damageDone) =>
        Repertoire.Active?.Melee(n,a,i,damageDone,hit.Crit);
}

// The hook attributes a hit only when both its source chain and slot match.
// Changes in life, projectile counts, or an attempted button press do not count as contacts.
internal sealed partial class Repertoire
{
    internal static Repertoire Active {get;private set;}
    internal int Gear {get;}
    internal bool Encore => boss==19 && Gear==19;
    internal bool CanReplay => mode==2 && finished;
    readonly int boss,slot,mode,limit;
    int Node => slot/4;
    int Job => slot%4;
    readonly string key;
    readonly string stamp=Guid.NewGuid().ToString("N");
    readonly string parentStamp;
    readonly List<Stroke> input=new();
    readonly List<Stroke> prior;
    readonly StringBuilder text=new(1024*90);
    bool started,finished;
    Player actor;
    NPC target;
    Item item;
    int frame=-1,step=-1,oldMX,oldMY;
    bool oldRight,oldRelease,previousRight;
    Action<Player> interpret;
    readonly record struct Stroke(int X,int Y,int Move,bool Lift,bool Left,bool Right,bool Down);
    readonly record struct Birth(int At,int Root,int BirthID,int CastID,int Kind,int Beat);
    // Key by projectile array index, instance identity and ModProjectile to reject reused slots.
    readonly Dictionary<int,(int identity,ModProjectile instance,Birth birth)> origin=new();
    int allCasts,lastCast=-1,triggerCount,lastPrimary=-1,primaryCount,altCount,contacts,altContacts,commandTries,confirmedLocks;
    int births,unattributed,otherHits,wrongOwner,subscription,badRequests,ctrlMiss,staleAim;
    bool markBefore,request,readyTick,repeated,alternate,summon;
    Vector2 start;
    static void Ensure(bool ok,string why){if(!ok)throw new InvalidOperationException("REPERTOIRE "+why);}
    internal static Repertoire Parse(string[] arg,string code,Repertoire first)
    {
        if(arg.Length<=8)return null;
        Ensure(arg.Length==10 && arg[8] is "R0" or "R1" or "R2" or "R3","expected .R0/1/2/3.gear with 10 fields: "+code);
        Ensure(Active==null&&T.dedServ&&LocalHands.Rig&&(T.worldName=="DriftglassPace"||Probe.InGrotto&&T.worldName=="Driftglass22"&&Probe.GrottoCode(code))&&
          T.netMode==NetmodeID.Server&&Path.GetFullPath(T.SavePath).TrimEnd('\\').Equals(
             @"D:\Aftertides-Passage-040\Lab",StringComparison.OrdinalIgnoreCase)&&File.Exists(Path.Combine(T.SavePath,"qa-local.flag")),
          "isolated server/rig only");
        return new Repertoire(arg,code,first);
    }
    Repertoire(string[] a,string code,Repertoire first)
    {
        key=code;
        int I(int i)=>int.Parse(a[i],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture);
        boss=I(0)-1;int school=I(1),kit=I(2);mode=a[8][1]-'0';Gear=I(9);slot=kit*4+school;
        Ensure(boss is >=1 and <20 && school is >=0 and <4 && kit is >=0 and <20 && Gear is >=0 and <20 &&
              (Gear<boss||Encore) && (kit<boss||Encore) && I(3)==2 && I(4) is 3 or 4 && I(5) is >=0 and <=2 &&
              I(7)==-1,"requires cleared gear/weapon, lane 2, outfit 3 or 4, no relay, and fixed vanilla gates");
        string len=Environment.GetEnvironmentVariable("AFTERTIDES_REPERTOIRE_TICKS")??"720";
        Ensure(int.TryParse(len,out int ticks)&&ticks>=180&&ticks<=3600,"duration 180..3600 game ticks");
        if(mode==3){
            Ensure(first!=null&&first.CanReplay&&code==first.key.Replace(".R2.",".R3."),"R3 must immediately follow matching R2");
            prior=first.input;parentStamp=first.stamp;
            Ensure(prior.Count>0&&prior.Count<=ticks,"inconsistent control trace");
        }
        limit=prior?.Count??ticks;
        if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AFTERTIDES_TAKE"))){
            Ensure(int.TryParse(Environment.GetEnvironmentVariable("AFTERTIDES_TAKE"),out int take)&&take>=120&&take<=1800,
                "invalid movie length");
            int off=int.Parse(Environment.GetEnvironmentVariable("AFTERTIDES_TAKE_OFFSET")??"0");
            Ensure(off>=0&&off+take<=limit,"movie outside this run");
        }
    }
    static string Id(Item i)=>i.ModItem?.FullName??("Terraria/"+i.type);
    static int Bit(bool x)=>x?1:0;
    static int D(float v)=>(int)MathF.Round(v*10f);
    internal void Start(Player a,NPC n,Item g,Vector2 home)
    {
        Ensure(!started&&Active==null&&T.netMode==NetmodeID.Server&&LocalHands.Rig&&a.whoAmI==0&&n.active&&n.ModNPC is TideLord,
               "launch outside selected arena");
        Ensure(a.HeldItem==g&&a.active&&!a.dead&&Voyage.Cleared(Node)&&Voyage.Cleared(Gear)&&Voyage.Cleared(boss)==Encore,
               "unearned loadout or progression");
        Ensure(g.ModItem is WakeArt wa ? wa.Slot==slot : g.ModItem is Gift gi&&gi.Index==Node,
               "wrong active weapon");
        for(int i=0;i<3;i++)Ensure(a.armor[i].type==global::Aftertides.Wardrobe.Piece(Gear,Job,i),"wrong comparison suit");
        Ensure(a.armor[5].type==JewelBook.For(Gear,Job),"wrong comparison jewel");
        actor=a;target=n;item=g;start=home;
        repeated=ItemID.Sets.ItemsThatAllowRepeatedRightClick[g.type];
        alternate=g.ModItem is WakeArt&&g.ModItem.AltFunctionUse(a);
        summon=g.shoot>0&&ProjectileID.Sets.MinionTargettingFeature[g.shoot];
        Ensure((Job==3)==summon&&!(summon&&alternate),"not a registered class");
        Ensure(mode<2||alternate||summon,"no secondary action exists for this weapon");
        Ensure(!alternate||repeated,"right-click repeat registration removed");
        // Player.Update (dedicated branch) bypasses this exact interpreter. Never set
        // altFunctionUse, itemTime, releaseUseItem, or a minion target ourselves.
        var method=typeof(Player).GetMethod("ItemCheck_ManageRightClickFeatures",
            BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public,null,Type.EmptyTypes,null);
        Ensure(method!=null,"native interpreter not available on this tML build");
        interpret=method.CreateDelegate<Action<Player>>();
        string progress=string.Concat(Enumerable.Range(0,20).Select(i=>Voyage.Cleared(i)?"1":"0"));
        var meta=new{
            format=1,run=stamp,replays=parentStamp,key,slot,weapon=Id(g),itemType=g.type,interval=g.useTime,mode,
            alternate,summon,ceiling=limit,view=new[]{T.screenWidth,T.screenHeight},
            build=typeof(TideLord).Module.ModuleVersionId,probe=typeof(Repertoire).Module.ModuleVersionId,
            engine=typeof(Player).Module.ModuleVersionId,world=T.worldName,worldID=T.worldID,progress,
            start=new[]{D(home.X),D(home.Y),D(a.Center.X),D(a.Center.Y),D(a.velocity.X),D(a.velocity.Y)},
            opponent=n.ModNPC.FullName,npcStart=new[]{n.life,n.lifeMax,D(n.Center.X),D(n.Center.Y),D(n.velocity.X),D(n.velocity.Y),(int)n.ai[1]},
            persona=new[]{a.statLife,a.statLifeMax2,a.statMana,a.statManaMax2,a.statDefense,a.maxMinions,a.ConsumedLifeCrystals,
               a.ConsumedLifeFruit,a.ConsumedManaCrystals,Bit(a.extraAccessory),a.direction},
            gear=a.armor.Take(10).Select(it=>$"{Id(it)}:{it.prefix}").ToArray(),
            buffs=a.buffType.Select((v,i)=>$"{v}:{a.buffTime[i]}").ToArray(),
            potions=new[]{a.inventory[12].type,a.inventory[12].stack,a.inventory[13].type,a.inventory[13].stack},
            vanilla=new[]{T.GameMode,Bit(T.hardMode),Bit(NPC.downedBoss1),Bit(NPC.downedBoss2),Bit(NPC.downedBoss3),
                         Bit(NPC.downedMechBossAny),Bit(NPC.downedPlantBoss),Bit(NPC.downedGolemBoss),Bit(NPC.downedMoonlord)}
        };
        text.Append("S\t").AppendLine(JsonSerializer.Serialize(meta));
        oldMX=T.mouseX;oldMY=T.mouseY;oldRight=T.mouseRight;oldRelease=T.mouseRightRelease;
        started=true;Active=this;
    }
    internal void NativeInput(Player a)
    {
        if(!ReferenceEquals(a,actor)||frame<0||step==frame)return;
        Ensure(T.netMode==NetmodeID.Server&&LocalHands.Rig&&a.whoAmI==0,"interpreter may only replay on isolated server");
        step=frame;subscription++;
        if(request&&!a.controlUseTile)ctrlMiss++;
        int before=T.myPlayer;
        try{
            T.myPlayer=a.whoAmI;
            // Same gating as the local branch of Player.Update, including drill mount exclusion.
            if(a.mount.Type!=8)interpret(a);
            if(request){
                if(a.altFunctionUse==1||a.altFunctionUse==2)triggerCount++;
                else if(readyTick)badRequests++;
            }
        }finally{T.myPlayer=before;}
    }
    internal void Stop()
    {
        if(!started||Active!=this)return;
        Active=null;
        T.mouseX=oldMX;T.mouseY=oldMY;T.mouseRight=oldRight;T.mouseRightRelease=oldRelease;
    }
    internal string WriteRun()
    {
        Ensure(started&&Active==null&&!finished&&frame+1==input.Count&&input.Count>0,"invalid close");
        string end=LocalHands.Sunk||actor.dead?"loss":!target.active&&target.life<=0?"target-ended":
               !target.active?"despawn":input.Count==limit?"sample":"short";
        var footer=new{
            run=stamp,ticks=input.Count,end,allCasts,primaryCount,altCount,contacts,altContacts,commandTries,confirmedLocks,
            births,unattributed,otherHits,wrongOwner,subscription,badRequests,ctrlMiss,staleAim,triggerCount,
            left=actor.statLife,right=target.life,scoreHits=ScoreHook.hits
        };
        text.Append("Z\t").AppendLine(JsonSerializer.Serialize(footer));
        const string dir=@"D:\Aftertides-Passage-040\Contrib\Repertoire\Evidence";
        Directory.CreateDirectory(dir);
        string filename=$"case-{slot:00}-R{mode}-{stamp}.tsv";
        using(var stream=new FileStream(Path.Combine(dir,filename),FileMode.CreateNew,FileAccess.Write,FileShare.None))
        using(var output=new StreamWriter(stream,new UTF8Encoding(false)))output.Write(text.ToString());
        ConductWrite(dir);
        finished=true;
        return $"REPERTOIRE {key} {filename} ticks={input.Count} end={end} left={primaryCount} alt={altCount} contact={contacts} altContact={altContacts} locks={confirmedLocks} unknown={unattributed} (diagnostic only)";
    }
}
