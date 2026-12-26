using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
namespace Aftertides;

// Ai[0] = node/school key; ai[1] = launch range | cadence index << 10 | refrain bit 12 | reverse bit 13; ai[2] = frame.
// Projectiles have an immobile launch anchor; moving melee scores may also refer to the live player.
public sealed partial class WakeTrace : WakeFigure
{
    int beat;
    float reach,angle,turn;
    Vector2 anchor;
    Vector2 votiveTarget;
    float votiveSpan;
    int votiveNpc=-1;
    bool votiveLocked,votiveAftermathSent;
    public override void SetStaticDefaults()=>ProjectileID.Sets.DrawScreenCheckFluff[Type]=1300;
    public override void SetDefaults()
    {
        Projectile.width=14;Projectile.height=14;Projectile.penetrate=-1;
        Projectile.friendly=true;Projectile.tileCollide=false;Projectile.ignoreWater=true;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
        Projectile.timeLeft=90;
    }
    public override void AI()
    {
        if(!WakeBook.Valid(Slot)||Slot%4==3||(uint)Projectile.owner>=Main.maxPlayers) { Projectile.Kill();return; }
        var owner=Main.player[Projectile.owner];
        int frame=(int)++Projectile.ai[2];
        if(!owner.active||owner.dead||frame<=0||frame>Spec.Duration){ Projectile.Kill();return; }
        Projectile.DamageType=WakeBook.Class(Slot%4);
        reprise=(((int)Projectile.ai[1]&4096)!=0)&&WakeBook.HasRefrain(Slot);
        beat=Math.Clamp(((int)Projectile.ai[1]>>10)&3,0,2);
        reach=Math.Clamp((int)Projectile.ai[1]&1023,24,Slot==20?1000:840);
        turn=((beat==1)^(((int)Projectile.ai[1]&8192)!=0))?-1:1;
        // A moving shooter releases the second round from their new position.
        // Freeze that point for the remainder of the flight and sync it once.
        if (Slot is 49 or 74 && frame == Spec.Repeat + 1) {
            Projectile.Center = owner.MountedCenter;
            if (Projectile.owner == Main.myPlayer) Projectile.netUpdate = true;
        }
        anchor=Projectile.Center;
        bool fixedEcho=(Slot is 28 or 44)&&frame>Spec.Repeat;
        Vector2 from=(Slot%4==0&&!fixedEcho)||(reprise&&Slot is 34 or 62)?owner.MountedCenter:anchor;
        Prepare(frame,from,Projectile.velocity);
        angle=D.ToRotation();
        Focus=At(reach);
        Opacity=.08f+.92f*VFXEasing.EaseInOutQuint((Spec.Duration+1-frame)/6f);
        // Older sustained casts fade behind a fresh release; do not cut their remaining contacts.
        if(Spec.Duration>Spec.Interval+6)Opacity*=1-.20f*Ease((Frame-Spec.Interval+2)/9f);
        if(Recast(Slot))UndertowAttack();
        else if(IsFluxSlot(Slot))FluxScore(owner);
        else if(reprise)Refrain();
        else switch(Slot%4) {
            case 0:ClosePhrase();break;
            case 1:LongPhrase();break;
            case 2:Spells(owner);break;
        }
        if(!IsFluxSlot(Slot))PoseWeapon(owner);
        if(IsOverture(Slot))PlayOverture();
        Finish();
    }
    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers)
    {
        // The third beat is telegraphed by a different figure, never an invisible random multiplier.
        if(reprise)modifiers.SourceDamage*=RefrainPower();
        else if(beat==2&&WakeBook.ThirdBeat(Slot))
            modifiers.SourceDamage*=1.24f;
    }
    protected override void OnColdVotiveHit(NPC target,Vector2 at)
    {
        if(IsFluxSlot(Slot)){OnFluxHit(target,at);return;}
        votiveLocked=true;
        votiveNpc=target.whoAmI;
        votiveTarget=target.Center;
    }
    protected override bool DrawCustomVFX(Vector2 camera,float ink,bool quiet)
    {
        if(overture?.IsAlive()==true||undertow?.IsAlive()==true)return true;
        if(IsFluxSlot(Slot)&&fluxReady)return true;
        if(Slot==44){
            int seed=211+Projectile.identity*89+((int)Projectile.ai[1]&4095)*17;
            float ownerWeight=Projectile.owner==Main.myPlayer?1f:.74f;
            TideFX.DrawVesperLoomSlash(camera,Frame,Verse,Origin,anchor,D,seed,ownerWeight,quiet);
            return true;
        }
        if(Slot!=46)return false;
        int cvSeed=101+Projectile.identity*97+((int)Projectile.ai[1]&4095)*13;
        Vector2 tgt=votiveTarget;
        bool hasEnemy=votiveLocked;
        if(hasEnemy&&(uint)votiveNpc<Main.maxNPCs&&Main.npc[votiveNpc].active)
            tgt=Main.npc[votiveNpc].Center;
        float cvOwnerWeight=Projectile.owner==Main.myPlayer?1f:.74f;
        TideFX.DrawColdVotiveCast(camera,Frame-1f,Focus,tgt,hasEnemy,reprise,votiveSpan,cvSeed,cvOwnerWeight,quiet);
        return true;
    }
    public override void OnKill(int timeLeft)
    {
        overture?.Stop();
        undertow?.Stop();
        spent?.Stop();
        if(IsFluxSlot(Slot)){StopFluxEffects();return;}
        if(Slot==44&&!votiveAftermathSent&&Frame>=20){
            votiveAftermathSent=true;
            int seed=211+Projectile.identity*89+((int)Projectile.ai[1]&4095)*17;
            float ownerWeight=Projectile.owner==Main.myPlayer?1f:.74f;
            TideFX.SpawnVesperLoomAftermath(anchor,D,seed,MathF.Max(27f,Frame),ownerWeight);
            return;
        }
        if(Slot==46&&!votiveAftermathSent&&Frame>=30){
            votiveAftermathSent=true;
            int seed=101+Projectile.identity*97+((int)Projectile.ai[1]&4095)*13;
            Vector2 tgt=votiveTarget;
            if(votiveLocked&&(uint)votiveNpc<Main.maxNPCs&&Main.npc[votiveNpc].active)
                tgt=Main.npc[votiveNpc].Center;
            float ownerWeight=Projectile.owner==Main.myPlayer?1f:.74f;
            TideFX.SpawnColdVotiveAftermath(Focus,tgt,votiveLocked,votiveNpc,seed,MathF.Max(35f,Frame),ownerWeight);
        }
    }
    void ClosePhrase()
    {
        float t=Ease(U);
        switch(Slot) {
            case 4: { // The reeds bow on the upswing; the final frond sheds a heavy bead of dew.
                for(int j=0;j<5;j++) {
                    float f=Ease((U-j*.046f)*1.28f);
                    float a=angle+turn*(2.56f*f-1.28f);
                    float swing=Sin(PI*f);
                    float r=123-6*j+(beat==2?153:99)*swing;
                    var tip=Origin+Ray(a)*r;
                    var handle=Origin+Ray(a)*13;
                    var crook=Origin+Ray(a-turn*(.27f+.20f*swing))*(r*.65f);
                    Bend(handle,crook,tip,j==0?18:8,j%2,6);
                    if(j%2==0)Sheath(1,L(L(handle,crook,.33f),L(crook,tip,.33f),.33f),
                        tip,j==2?61:43,j==2?.91f:.69f);
                    if(j==0||j==4)Pin(tip,.67f,a);
                    if(j==0&&beat==2&&swing>.24f) {
                        var dew=tip+Ray(a-turn*.89f)*(36*swing);
                        Thread(tip,dew,11,1);
                        Seal(47,dew,32,32,a-U,.79f,true);
                    }
                }
                break;
            }
            case 8: { // The line pays out quickly. The second loop gathers the slack on the way home.
                float pull=Ease(U/.39f)-Ease(Window(U,.55f,1));
                float r=61+151*pull;
                var end=At(r,turn*(42-84*t));
                var clew=At(r*.48f,turn*(95-162*t));
                Bend(At(12),clew,end,17);
                var mid=L(At(12),end,.56f);
                float tilt=(end-At(12)).ToRotation();
                if(U>0)Arc(mid,r*.46f,19+30*pull,tilt,turn*PI,turn*Tau*Sat(2*U),13,1);
                if(beat==2&&U>.18f){
                    float second=Ease(Window(U,.18f,.64f));
                    var loop=At(r*.86f,-turn*24*Sin(t*PI));
                    Arc(loop,28+64*second,19+40*second,tilt+turn*.54f,0,-Tau*second,15,3);
                    if(second>.32f)Seal(2,loop+Ray(tilt+turn*.54f)*(28+64*second),49,36,tilt+turn*.54f,.83f,true);
                }
                Band(15,L(L(At(12),clew,.4f),L(clew,end,.4f),.4f),end,36,.76f,false);
                Seal(2,end,78,62,(end-clew).ToRotation(),.94f,true);
                Pin(end,.71f,tilt+turn*t*Tau);break;
            }
            case 12: { // The enamel plate was drawn on a 128-unit square: hub (64,116),
                // rim radius 105, lateral scale .605. Transform those same ribs for contact.
                float open=Ease(U/.37f)-Ease(Window(U,.57f,1));
                float length=122+86*open;
                float spread=10+144*open;
                float pivot=12+35*open;
                var hub=At(pivot);
                Vector2 Fold(float a)=>D*(length*Cos(a))+N*(spread*Sin(a));
                Cameo(0,hub+D*(length*52/105),spread*128/(105*.605f),length*128/105,
                    angle+PI/2,.87f,false);
                Thread(At(6),hub,12,4);
                // A single hot seam follows the ridges. It cannot extend past the folded edge.
                float stitch=12*Ease(Window(U,.31f,.85f));
                var last=hub+Fold(-turn*1.158f);
                var seam=L(hub,last,.69f);
                for(int j=0;j<=12;j++) {
                    float a=turn*(j-6)*.193f;
                    var edge=hub+Fold(a);
                    int ridge=turn<0?12-j:j;
                    var crack=L(hub,edge,(77+8*Sin(ridge*3.46f)+6*Cos(ridge*2.34f))/105);
                    if(j%2==0&&(open>.18f||j%6==0))
                        Thread(hub,edge,j%6==0?15:8,j%6==0?1:0);
                    if(j>0){
                        Thread(last,edge,13,1);
                        if(open>.16f)Thread(seam,crack,j<=stitch?9:-1.6f,4);
                        if(j-1<=stitch&&stitch<j&&open>.16f){
                            var needle=L(seam,crack,stitch-j+1);
                            Thread(seam,needle,10,4);
                            Seal(23,needle,30,30,angle+turn*t,.98f,true);
                        }
                    }
                    if(j==6||open>.42f&&j%12==0)Pin(edge,j==6?.72f:.50f,angle+a);
                    seam=crack;last=edge;
                }
                break;
            }
            case 20: { // First the trunk hardens, then opposing tines unfold, one a fraction later.
                float thrust=Ease(U/.4f)-Ease(Window(U,.59f,1));
                float r=32+203*thrust+48*Sin(PI*Window(U,.49f,.94f));
                Thread(At(10),At(r),21);
                Band(1,At(10),At(r),37+22*thrust,.9f);
                for(int s=-1;s<=1;s+=2) {
                    float bud=Ease(Window(U,s==turn?.10f:.20f,s==turn?.39f:.49f));
                    var joint=At(r*.68f,s*r*.19f*bud);
                    var point=At(r*(.75f+.2f*bud),s*r*.35f*bud);
                    Thread(At(r*.38f),joint,13,3);Thread(joint,point,11,1);
                    Thread(joint,At(r*.64f,s*r*.39f*bud),9);
                    Sheath(6,At(r*.4f),point,43,.78f);
                    Pin(point,.58f,angle+s*.65f);
                }
                Pin(At(r),1.06f,angle);break;
            }
            case 24: { // The three detents are marked in brass before the wheel passes them.
                float rack=35+beat*20+54*Ease(U*5)+55*Ease((U-.30f)*6)+
                           (beat==2?111:51)*Ease((U-.58f)*8)-75*Ease((U-.84f)*7);
                Thread(At(12),At(rack),16);
                for(int j=0;j<6;j++) {
                    float a=angle+Tau*j/6+t*2.4f;
                    Thread(At(rack)+Ray(a)*11,At(rack)+Ray(a)*35,9,j%2);
                }
                Band(2,At(11),At(rack-11),35,.83f);
                for(int j=0;j<3;j++){
                    float stop=35+beat*20+(j==0?54:j==1?109:beat==2?220:160);
                    if(stop>rack+32)Thread(At(stop,-9),At(stop,9),-2,4);
                    else if(stop<rack-24)Thread(At(stop,-13),At(stop,13),8,4);
                }
                Cameo(1,At(rack),86,86,angle+3*t,.98f);
                Seal(7,At(rack),47,47,angle-3*t,.83f,true);
                Ring(At(rack),22,14);Pin(At(rack),.91f,angle+3*t,1,24);
                break;
            }
            case 28: { // Plant an inert seed at the first foothold. It only sprouts after the release.
                float f=Verse==0?Ease(Frame/10f):Ease((Frame-13)/12f);
                float bend=Verse==0?1:-1;
                var foot=At(6,bend*21);
                if(Verse==0)Seal(8,anchor+D*6-N*21,42,35,angle+.27f,.67f);
                else Arc(foot,24+15*f,12,angle,0,Tau,-2,1);
                for(int j=-1;j<=1;j++) {
                    float r=Verse==0?166:215;
                    var bud=At(47+f*(r-j*j*26),j*(27+48*f)-bend*16);
                    var curl=At(88,bend*(42-66*f)+31*j);
                    Bend(foot,curl,bud,14,j==0?1:0);
                    var joint=L(L(foot,curl,.48f),L(curl,bud,.48f),.48f);
                    Sheath(8,joint,bud,44+17*f,.82f);
                    if(Verse!=0&&j!=0){
                        var fork=L(joint,bud,.47f);
                        var leaf=fork+D*41*f+N*(j*53*f);
                        Thread(fork,leaf,11,1);
                        Sheath(8,fork,leaf,28,.76f);
                    }
                    Pin(bud,.69f,angle+j*.46f);
                }
                break;
            }
            case 36: { // Preserve the rising and forward contact sweeps, including the second hit on tick 13.
                float lean=Ease((U-.38f)*1.95f);
                Vector2 o=At(89+54*t),upright=Ray(angle-PI/2+lean*1.72f),across=Side(upright);
                float h=31+98*Ease(U*2.5f);
                for(int j=-1;j<=1;j++){
                    var start=o+across*46*j;
                    var end=start+upright*h;
                    Thread(start,end,j==0?18:13);
                    Thread(end,o+upright*(h+25),12,1);
                    Pin(end,.65f,angle+lean);
                }
                Thread(o-across*65,o+across*65,19,1);break;
            }
            case 40: { // A crescent caught by two separate winch lines; the spool runs backwards on return.
                float r=37+286*Sin(PI*t);
                var moon=At(r,48*Sin(Tau*t));
                for(int s=-1;s<=1;s+=2){
                    var cleat=At(r*.5f,s*(54-32*t));
                    Bend(At(12),cleat,moon+N*(26*s),14,s<0?3:1);
                }
                Arc(moon,39,32,angle,-1.96f,3.92f,22);
                Cameo(7,moon,104,88,angle+U*Tau,.89f);
                Seal(7,At(25),40,40,angle+turn*Sin(PI*t)*Tau,.77f,true);
                Pin(moon,1.1f,angle+U*Tau,1,32);break;
            }
            case 44: { // Cross once in the hand. The loose hem catches on the old position after release.
                float f=Verse==0?Frame/13f:(Frame-13)/14f;
                float throwOut=Ease(f/.38f)-Ease(Window(f,.72f,1));
                float length=106+(Verse==0?196:252)*throwOut;
                if(Verse==0)Seal(13,anchor+D*19,46,32,angle,.63f);
                for(int s=-1;s<=1;s+=2){
                    Vector2 a=At(10,s*(17+21*f)),z=At(length,-s*(21+63*f));
                    var braid=At(length*.47f,s*(Verse==0?1:-1)*(87-163*f));
                    Bend(a,braid,z,19,s<0?4:1);
                    var joint=L(L(a,braid,.52f),L(braid,z,.52f),.52f);
                    Band(3,a,joint,34,s<0?.72f:.61f);
                    Band(3,joint,z,45,s<0?.86f:.74f);
                    var hem=(z-joint).SafeNormalize(D);
                    Seal(13,z-hem*13,40,27,hem.ToRotation(),.84f,true);
                    Pin(z,.74f,hem.ToRotation());
                }
                break;
            }
            case 52: { // Only the third downbeat makes the whole stave live.
                int spread=beat==2?2:0;
                for(int j=-spread;j<=spread;j++){
                    float a=angle+turn*(-1.25f+2.5f*t)+j*.48f;
                    var z=Origin+Ray(a)*(176+42*Sin(PI*t));
                    Thread(At(7),z,j==0?19:13,j==0?1:0);
                    if(j==0)Band(6,At(7),z,34,.88f);
                    Seal(33,z-Ray(a)*15,43,48,a+.47f,.88f,true);
                    Pin(z+Ray(a)*10,j==0?.88f:.56f,a);
                }
                Arc(Origin,127,127,angle,-1.38f,2.76f,beat==2?14:-2,0,15);
                for(int j=-2;j<=2;j++){
                    var spoke=Ray(angle+j*.52f);
                    Thread(Origin+spoke*118,Origin+spoke*136,-1.7f,4);
                }
                break;
            }
            case 56: Waltz();break;
            case 60: { // A moth samples the tips of one flower. The third pass reveals its whole path.
                float a=angle+(t-.5f)*turn*3.4f;
                float stem=71+37*Ease(Window(reach,112,272));
                var heart=At(stem);
                float r=116+52*Cos(5*(a-angle));
                var moth=heart+Ray(a)*r;
                Bend(At(5),heart+N*(turn*47*Sin(Tau*t)),moth,20);
                for(int s=-1;s<=1;s+=2)Arc(moth+Ray(a+s*1.2f)*19,26,15,a+s*U,0,Tau,12,s<0?0:1,8);
                if(beat==2){
                    // The art has five lobes aligned to the casting direction; keep the
                    // silhouette in place instead of spinning the flower under its visitor.
                    // Preserve the five true contact lobes as five paths. A single
                    // closed strip was being inferred to be a circular shock wave.
                    for(int j=0;j<5;j++){
                        float axis=angle+j*Tau/5;
                        var radial=Ray(axis);var margin=Side(radial)*(168*2.36f/5);
                        var edge=heart+radial*168;
                        var before=heart+Ray(axis-PI/5)*(168*.38f);
                        var after=heart+Ray(axis+PI/5)*(168*.38f);
                        Bend(before,edge-margin,edge,9,5+j,7);
                        Bend(edge,edge+margin,after,9,5+j,7);
                        float uncurl=.5f-.5f*Cos(Frame*.47f-1.23f*j);
                        Seal(17,heart+radial*(135+7*uncurl),32+13*uncurl,19+7*uncurl,
                            axis+.16f*Sin(Frame*.34f+j*1.6f),.29f,false);
                    }
                }
                float wingBeat=.5f-.5f*Cos(Frame*.91f+.7f*beat);
                Seal(36,moth,81+9*wingBeat,65+11*wingBeat,a+PI/2+.155f*Sin(Frame*.64f),.84f,true);
                Pin(moth-Ray(a)*43,.77f,a);break;
            }
            case 68: { // Teeth of a key become a beam when the light turns back.
                float f=Verse==0?Frame/13f:(Frame-13)/15f;
                float a=angle+(Verse==0?1:-1)*(2.6f*Ease(f)-1.3f);
                float r=Verse==0?202:323;
                Vector2 end=Origin+Ray(a)*r,normal=Side(Ray(a));
                Thread(Origin,end,21);
                for(int i=0;i<3;i++){
                    var q=end-Ray(a)*i*17;
                    Thread(q,q+normal*(17+12*(i%2)),11,4);
                }
                Band(10,Origin+Ray(a)*9,end,Verse==0?47:58,.94f);
                Seal(38,Origin+Ray(a)*35,43,43,a,.79f,true);
                Arc(Origin,r,r,a,-.40f,.8f,16,1);
                if(Verse!=0)Arc(Origin,r-19,r-19,a,-.33f,.66f,-2,4);
                Pin(end,.79f,a);break;
            }
            case 72: Eclipse();break;
            case 76: { // Three tributaries close, then a travelling broken tide opens behind you.
                float f=Verse==0?Frame/11f:(Frame-11)/13f;
                if(Verse==0) {
                    for(int j=-1;j<=1;j++) {
                        Vector2 start=At(74+186*(1-f),j*149*(1-f));
                        Bend(start,At(125,j*70),At(18),19,j==0?1:3);
                        Band(12,start,L(start,At(18),.74f),40,.67f);
                        Seal(j==0?21:41,start,86,59,(At(18)-start).ToRotation(),.85f,true);
                        Pin(start,.72f,angle+PI);
                    }
                } else {
                    float r=24+256*Ease(f);
                    for(int j=0;j<3;j++) {
                        float a=angle+j*Tau/3+f;
                        var last=Origin+Ray(a-1.05f)*r;
                        // The rising front is broken by three curling crests. Each local
                        // crest, including its leading rim, is part of this single note.
                        for(int k=1;k<=18;k++){
                            float step=k/18f;
                            float lip=Sin(step*PI)*Sin(3*step*PI+.91f*j)*23*f;
                            var crest=Origin+Ray(a-1.05f+2.10f*step)*(r+lip);
                            Thread(last,crest,22,j==2?3:j);
                            if((k==5||k==15)&&r>80){
                                var tangent=(crest-last).ToRotation();
                                Seal(0,crest,59,41,tangent,.78f,true);
                            }
                            if(k==9){
                                Cameo(13,crest,76,76,a,.91f);
                                Pin(crest,.67f,a);
                            }
                            last=crest;
                        }
                    }
                    Thread(At(8),At(r),17,1);
                    if(r>51)Band(12,At(10),At(r),40,.69f,false);
                }
                break;
            }
        }
    }
}
