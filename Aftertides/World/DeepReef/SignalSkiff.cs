using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;
using static System.MathF;
using static Aftertides.VFXEasing;
using static Aftertides.Atlas;

namespace Aftertides;

public sealed partial class FieldJournal
{
    internal bool Lit;
    internal int Beam=-1,Beat;
    internal Vector2 Eye,Goal,Fish,Head;
    readonly Vector2[] trace=new Vector2[11];
    int wake,pause;
    internal ReadOnlySpan<Vector2> Tail=>trace.AsSpan(0,wake);
    bool HasLamp=>Wick || Player.HeldItem.ModItem is VotiveLamp;
    void CloseLamp(){Lit=false;Beam=-1;Beat=pause=wake=0;Goal=default;}
    // On a handmade bed or an older world the map can be blank. A direct
    // view of a dry cell above real water is still useful. Never label a
    // dry block sealed by a ceiling as an air pocket.
    static bool Airway(Player p,out Vector2 target)
    {
        target=default;
        var origin=p.Center.ToTileCoordinates();
        float best=29*29*256;
        for(int dy=0;dy<=26;dy++)
        for(int dx=-12;dx<=12;dx++)
        {
            int x=origin.X+dx,y=origin.Y-dy;
            if(!WorldGen.InWorld(x,y,8)||!Water(x,y+1)||Water(x,y)||
               Main.tile[x,y].LiquidAmount>=64||Main.tile[x,y-1].LiquidAmount>=64)continue;
            Vector2 at=new(x*16+8,y*16+8);
            float d=Vector2.DistanceSquared(at,p.Center);
            if(d>=best||Collision.SolidCollision(at-new Vector2(10,25),20,38)||!Visible(p,at))continue;
            target=at;best=d;
        }
        return target!=default;
    }
    // Figure out the direction at the start of a send, not on each draw.
    // A new blink is allowed to take a different branch.
    internal int CatchLight(Player p,out Vector2 dest)
    {
        dest=default;
        if(!DeepReef.HostChart && mode!=2)return -1;
        // A diver with the final bubbles left needs air, not a distant errand.
        if(p.wet && Dry(p) && p.breath*3<p.breathMax && Drowning(p))
        {
            if(Airway(p,out dest))return 1;
            if(DeepReef.HostChart && FieldTales.Bearing(p,out var air,out int life)&&life==1){dest=air;return 1;}
            return -1;
        }
        if(mode==2)return Marker(out dest)?9:-1;
        if(p.HeldItem.ModItem is DayWhale && Listening)
        {
            int choice=Choose(out dest);
            if(choice>=0)return 6+choice;
        }
        int kind=-1;
        if(DeepReef.HostChart && FieldTales.Bearing(p,out var next,out var signal))
            {dest=next;kind=signal;}
        if(kind!=1 && p.wet && Dry(p) && Drowning(p) && Airway(p,out var vent))
            {dest=vent;kind=1;}
        return kind;
    }
    internal string LampNotes()
    {
        if(!DeepReef.HostChart)return L("等海图同步 · 暂只照亮手边","Waiting for the chart. A plain light for now");
        if(!DeepReef.Present)return L("这里没有航标，潜水时灯鱼仍可找露出水面的空隙",
            "No markers here. It can still spot air above open water");
        if(!Lit)return L("看灯鱼游去的方向，绕过岩壁","Follow the fish's bearing around stone");
        return Beam switch {
            0=>L("灯鱼指向风种","The fish points to a windseed"),
            1=>L("灯鱼指向水面上的空气","The fish points to air"),
            2=>L("灯鱼指向仍在应声的鲸肋","The fish points to a living rib"),
            3=>L("灯鱼指向正在倒流的藤井","The fish points to a rising well"),
            4=>L("灯鱼指向风根入口","The fish points to the Windroots"),
            5=>L("灯鱼指向下一层的航标","The fish points to a survey mark"),
            >=6 and <=8=>Lesson(Beam-6),
            9=>L("灯鱼正循原路返航","The fish is retracing your steps"),
            _=>L("暂时看不见路，只照手边","No clear signal. Light only")
        };
    }
    void SendLight(Player p,bool calm)
    {
        if(!HasLamp && mode!=2 && !(p.HeldItem.ModItem is DayWhale && Listening))
            {CloseLamp();return;}
        // A held lamp uses the actual grip. An equipped case hangs off the
        // back hip and cannot paint an attack as the source of a clue.
        bool hand=p.HeldItem.ModItem is VotiveLamp;
        Eye=p.Center+new Vector2((hand?19:-13)*p.direction,hand?4:7);
        if(hand && Vector2.DistanceSquared(p.itemLocation,p.Center)<38*38 &&
           Vector2.DistanceSquared(p.itemLocation,p.Center)>5*5)
            Eye=VotiveLamp.WickAt(p);
        if(Local(p) && HasLamp)Lighting.AddLight(Eye,.71f,.48f,.24f);
        if(!calm || p.itemAnimation>0 || p.controlUseItem || p.controlUseTile)
            {CloseLamp();return;}
        if(Beam==9 && (!Marker(out _) || p.wet && p.breath*3<p.breathMax && Drowning(p)))CloseLamp();
        Lit=true;
        if(pause>0){pause--;return;}
        if(Beat>=26)
        {
            Beat=0;wake=0;
            pause=mode==2?3:31;
            return;
        }
        if(Beat==0)
        {
            Beam=CatchLight(p,out Goal);
            if(Beam<0 || Vector2.DistanceSquared(Goal,Eye)<10*10)
                {pause=mode==2?3:17;Beam=-1;return;}
            Head=(Goal-Eye).SafeNormalize(Vector2.UnitY);Fish=Eye;
        }
        Beat++;
        if(Beat<=6)return;
        // Curved push, downstream beat, and a small check at the end.
        // Wake samples follow the actual moving hand, not a fixed spline.
        float t=Unit((Beat-6)/20f),reach=mode==2?Min(57,Vector2.Distance(Eye,Goal)):50;
        float flex=Sin(t*PI)*Sin(1.74f*PI*t+.34f)*8;
        Vector2 cross=new(-Head.Y,Head.X);
        Fish=Eye+Head*((.35f*EaseOutExpo(t)+.65f*EaseInOutQuint(t))*reach)+cross*flex;
        if(wake>0&&Vector2.DistanceSquared(Fish,trace[0])>80*80){CloseLamp();return;}
        for(int n=Math.Min(wake,trace.Length-1);n>0;n--)trace[n]=trace[n-1];
        trace[0]=Fish;wake=Math.Min(wake+1,trace.Length);
    }
    internal bool BackMark(out Vector2 mark)=>Marker(out mark);
}

public sealed class SkiffChart : ModMapLayer
{
    public override void Draw(ref MapOverlayDrawContext context,ref string text)
    {
        if(Main.dedServ||Main.gameMenu||Main.myPlayer>=Main.maxPlayers||!Main.mapEnabled||
            Crossing.Running||ShoreBook.Current>=0||Landfall.Tracked>=0||Busy())return;
        var p=Main.LocalPlayer;
        if(!p.active||p.dead||p.ghost)return;
        var f=p.GetModPlayer<FieldJournal>();
        if(f.mode==2)
        {
            bool clear=f.BackMark(out var mark);
            if(!clear && !f.LostTurn(out mark))return;
            if(context.Draw(Ink.Art("DeepReef/DayWhale"),mark/16,Color.White,
                new Terraria.DataStructures.SpriteFrame(1,1),.59f,.78f,Alignment.Center).IsMouseOver)
                text=clear?L("沿原路折返","Retrace your steps"):f.BearingNote(mark);
            return;
        }
        if(!DeepReef.HostChart || !DeepReef.Chorus || !NPC.downedMoonlord ||
            !p.HasItem(ModContent.ItemType<RibChart>()))return;
        for(int i=0;i<3;i++)
        {
            if(!DeepReef.Oxbow(p.Center,i,out Point cell))continue;
            var target=DeepReef.Aim(cell,i);
            if(!Main.mapFullscreen && Vector2.DistanceSquared(p.Center,target)>70*70*256)continue;
            string id=i==0?"WindMark":i==1?"BreathMark":"BellMark";
            if(!context.Draw(Ink.Art("DeepReef/"+id),target/16,Alignment.Center).IsMouseOver)continue;
            text=(i switch {0=>L("风根 · 折枝","Windroot bough"),1=>L("潮穴 · 换气","Air bell"),
                _=>L("长藤 · 回流","Returning tide")})+"\n"+FieldJournal.Lesson(i);
            if((f.Witnessed&(1<<i))!=0)text+="\n"+L("已记入白昼鲸歌","Heard by the whale");
        }
    }
}

public sealed class SignalSkiff : ModSystem
{
    static readonly Spectrum Thread=new(new Color(16,35,62),new Color(33,227,199),new Color(255,247,212));

    public override void PostDrawTiles()
    {
        if(!Main.dedServ && Main.myPlayer<Main.maxPlayers)Paint(Main.LocalPlayer);
    }
    public override void ModifyInterfaceLayers(System.Collections.Generic.List<GameInterfaceLayer> layers)
    {
        int at=layers.FindIndex(l=>l.Name=="Vanilla: Mouse Text");
        if(at>=0)layers.Insert(at,new LegacyGameInterfaceLayer("Aftertides: Surf and soundings",Sign,InterfaceScaleType.UI));
    }
    static bool Sign()
    {
        if(!Main.dedServ && Main.myPlayer<Main.maxPlayers)Plaque(Main.LocalPlayer);
        return true;
    }
    static void Plaque(Player p)
    {
        if(Main.gameMenu||Main.playerInventory||Main.mapFullscreen||Main.ingameOptionsWindow||
            Main.InGameUI?.IsVisible==true || p.talkNPC>=0 || !TideHud.QuietSurvey ||
            Crossing.Running||ShoreBook.Current>=0||Landfall.Tracked>=0||Busy()||
            !p.active||p.dead||p.ghost)return;
        var f=p.GetModPlayer<FieldJournal>();
        bool shore=p.HeldItem.ModItem is TideAtlas && FieldJournal.Coastal(p);
        bool whale=p.HeldItem.ModItem is DayWhale;
        if(!shore && !whale || DeepReef.Prompt(p).Code!=0)return;
        var at=Vector2.Transform(p.Bottom-Main.screenPosition,Main.GameViewMatrix.TransformationMatrix)/Max(.1f,Main.UIScale);
        string icon="SongMark";
        string text=shore?f.ShoreText(out icon):f.Legend(true);
        DeepReef.PaintDiscovery(Main.spriteBatch,at,new DeepReef.Cue(icon,text,new Color(188,246,225),80),.94f);
    }

    static void Paint(Player p)
    {
        if(Main.gameMenu||p==null||!p.active||p.dead||p.ghost||Crossing.Running||Busy())return;
        var f=p.GetModPlayer<FieldJournal>();
        var w=p.GetModPlayer<WhaleRider>();
        if(w.Held>0||w.Rising||w.Transit>0||w.Attending>0||w.Drift>0)return;
        Vector2 cam=Main.screenPosition;
        float tick=Main.GameUpdateCount%432000u;
        if(f.Grip>0||f.KickAge<24)Knot(p,f,tick,cam);
        if(f.Charging>0||f.Pouring>0||f.BubbleAge<19)Gills(p,f,tick,cam);
        if(f.Lit)Lantern(p,f,tick,cam);
        if(f.Airborne+f.Plunge+f.Ember>0||f.SurfAge<23)Tideland(p,f,tick,cam);
        if(f.SealAge<30)Witness(p,f,tick,cam);
    }
    static void Burst(Player p,int key,int age,int high,Vector2 from,Vector2 motion,Sigil shape,int life,float gravity)
    {
        if((uint)age>=high)return;
        TideFX.Flash(from,key==7?34:23,Thread,age,.68f);
        TideFX.Spray(unchecked(0x531000+p.whoAmI*128+key),from,motion,shape,Thread,shape==Sigil.Feather?4:6,1.7f,life,7.7f,gravity);
    }

    // The strand follows the last real centres. No stack of fading copies.
    static void Ribbon(ReadOnlySpan<Vector2> path,Vector2 cam,float tick,float width,float gain,float dissolve)
    {
        if(path.Length<2)return;
        Span<Vector2> band=stackalloc Vector2[12];
        for(int i=0;i<path.Length;i++)band[i]=path[i]-cam;
        int count=TideFX.WakeShoulder(band[..path.Length],2.2f,ref width,ref gain);
        if(count>=2)TideFX.Trail(band[..count],width,Thread,gain,-tick*.028f,dissolve);
    }

    static void Knot(Player p,FieldJournal f,float t,Vector2 cam)
    {
        if(f.Grip>0)
        {
            Vector2 mark=p.Center-cam+new Vector2(f.Side*p.width*.5f,5);
            float strength=EaseInCubic(f.Grip/12f);
            // Both strands are pinned at the wall. The upper filament goes
            // behind the shoulder; the loose one swings below the heel.
            // Expose the vane beside the silhouette, not inside the torso.
            float unfold=EaseOutExpo(f.Grip/12f);
            float side=f.Side;
            float lift=Sin(.13f*t)*2.2f;
            Vector2 bridle=mark+new Vector2(-side*(18+11*unfold),9-13*strength+lift);
            TideFX.Branch(BranchLaw.Pinion,Sigil.Feather,bridle,
                new(17+15*unfold,20+10*strength),side*(.46f-.69f*strength),Thread,
                .57f+.31f*unfold,t*.012f,flipX:f.Side>0,load:strength);
            Span<Vector2> thread=stackalloc Vector2[13];
            for(int k=0;k<(Glass.Quiet?1:2);k++)
            {
                for(int n=0;n<thread.Length;n++)
                {
                    float u=n/12f;
                    float lag=Sin(.17f*t-3*u+k);
                    float arc=k==0?-26+6*strength:20-3*strength;
                    var tuft=bridle+new Vector2(6*side,6);
                    thread[n]=Vector2.Lerp(mark,tuft,u)+
                        new Vector2(side*(3+lag*3),arc+lag*5)*Sin(PI*u);
                }
                TideFX.Trail(thread,5-k,Thread,.53f+.17f*strength,t*(.011f+k*.008f));
            }
        }
        if(f.KickAge>=24)return;
        float r=Unit(f.KickAge/24f),fade=EaseInCubic(r);
        var nail=f.Nail-cam;
        Burst(p,1,f.KickAge,3,nail,new Vector2(f.Side*1.8f,-.66f),Sigil.Feather,20,.13f);
        Ribbon(f.Seam,cam,t,10,.76f*(1-fade),fade);
        float spring=EaseOutExpo(r);
        TideFX.Branch(BranchLaw.Pinion,Sigil.Pleura,nail+new Vector2(-5*f.Side*spring,-3),
            new(11+19*spring,26-8*r),1.76f*f.Side*spring,Thread,.72f*(1-fade),t*.011f,fade,flipX:f.Side<0,load:1-r);
    }
    static void Gills(Player p,FieldJournal f,float t,Vector2 cam)
    {
        var cheek=p.Center-cam+new Vector2(11*p.direction,-10);
        if(f.Charging>0 || f.Pouring>0)
        {
            float fill=f.Charging>0 ? EaseInCubic(f.Charging/60f):Unit(f.Pouring/20f);
            float reserve=Unit(f.Air/(float)FieldJournal.Capacity);
            Vector2 socket=cheek+new Vector2(4*p.direction,6);
            TideFX.Branch(BranchLaw.Lung,Sigil.Conch,socket,new(14+10*fill+7*reserve,16+13*fill),
                .32f*p.direction,Thread,.47f+fill*.26f,t*.012f,flipX:p.direction<0,load:fill,vertical:true);
        }
        if(f.BubbleAge>=19)return;
        var point=f.Puff-cam;
        Burst(p,2,f.BubbleAge,2,point,new Vector2(.4f*p.direction,-1.45f),Sigil.Foam,17,-.024f);
        float r=Unit(f.BubbleAge/19f),rise=EaseOutExpo(r),fade=EaseInCubic(r);
        Span<Vector2> stream=stackalloc Vector2[16];
        // Constrain the roll to the chord normal. Every step still travels
        // upward along that chord, even at the crest of the secondary wave.
        Vector2 chord=new((5*Sin(t*.14f)-2)*rise,-(5+18*rise+15*r*r));
        Vector2 cross=new Vector2(-chord.Y,chord.X).SafeNormalize(Vector2.UnitX);
        for(int i=0;i<stream.Length;i++)
        {
            float u=1-i/15f;
            float bend=Sin(PI*u)*(5+3*Sin(4.3f*u-t*.14f))*rise;
            stream[i]=point+u*chord+cross*bend;
        }
        TideFX.Trail(stream,7-3*r,Thread,.71f*(1-fade),t*-.017f,fade);
        TideFX.Surfing(Sigil.Foam,stream,18,Thread,.71f*(1-fade),t,fade,true,false,.93f,motion:Current.Breaker);
    }
    static void Lantern(Player p,FieldJournal f,float t,Vector2 cam)
    {
        var eye=f.Eye-cam;
        float charge=EaseInCubic(f.Beat/6f)*(1-EaseInCubic((f.Beat-6)/3f));
        TideFX.Branch(BranchLaw.Cinder,Sigil.Wick,eye,new(18-4*charge,23+7*charge),.11f*Sin(t*.14f),
            Thread,.51f+.27f*charge,t*.021f,load:.36f+.62f*charge,vertical:true);
        if(f.Beat is >=1 and <=6)
        {
            var back=eye+f.Head*(13-11*charge);
            TideFX.Branch(BranchLaw.Pinion,Sigil.SharpSpark,back,new(9+charge*7,8),
                Atan2(f.Head.Y,f.Head.X),Thread,.43f+.38f*charge,t*.028f,load:charge);
        }
        if(f.Beat<=6)return;
        int age=f.Beat-7;
        float fizzle=EaseInCubic((age-10)/10f),strike=EaseOutExpo((age+1)/8f);
        Burst(p,3,age,2,eye,f.Head*1.44f,Sigil.SharpSpark,13,.033f);
        Ribbon(f.Tail,cam,t,8,.61f*(1-fizzle),fizzle);
        float nose=Atan2(f.Head.Y,f.Head.X);
        if(f.Tail.Length>3)
        {
            var step=f.Fish-f.Tail[3];
            if(Vector2.Dot(step,f.Head)>2)nose=Atan2(step.Y,step.X);
        }
        TideFX.Branch(BranchLaw.Fin,Sigil.TideFish,f.Fish-cam,
            new(24+20*strike,19+12*strike),nose,Thread,.92f*(1-fizzle),t*.028f,
            fizzle,load:.48f+.42f*Sin(.37f*age));
    }
    static void Tideland(Player p,FieldJournal f,float t,Vector2 cam)
    {
        if(f.SurfAge>=23)
        {
            float load=EaseInCubic(f.Ember>0?f.Ember/90f:f.Airborne>0?f.Airborne/22f:f.Plunge/34f);
            var shape=f.Ember>0?Sigil.Wick:f.Airborne>0?Sigil.Feather:Sigil.Conch;
            var muscle=f.Ember>0?BranchLaw.Cinder:f.Airborne>0?BranchLaw.Pinion:BranchLaw.Lung;
            Vector2 open=p.Center-cam+new Vector2((21-6*load)*p.direction,4);
            TideFX.Branch(muscle,shape,open,new(20+3*load,26),Sin(.19f*t)*.25f,Thread,
                .44f+.27f*load,t*.019f,load:load,vertical:true);
            return;
        }
        int k=f.SurfKind;
        Vector2 at=f.SurfAt-cam;
        float r=Unit(f.SurfAge/23f),growth=EaseOutExpo(r),fade=EaseInCubic(r);
        var bits=k==0?Sigil.Feather:k==1?Sigil.Foam:Sigil.SharpSpark;
        Burst(p,4+k,f.SurfAge,k==1?2:3,at,new Vector2(-p.direction,-1.35f),bits,k==0?20:17,k==1?-.018f:.09f);
        if(k==1)
        {
            TideFX.Infuse(Sigil.Foam,at-new Vector2(0,9*growth),new(19+22*growth,25+r*18),
                .22f,Thread,.82f*(1-fade),t,fade,motion:Current.Breaker);
            return;
        }
        for(int wing=-1;wing<=1;wing+=2)
        {
            var law=k==0?BranchLaw.Pinion:BranchLaw.Cinder;
            float offset=(k==0?1.1f:.49f)*growth;
            var lip=at+new Vector2(wing*(4+7*growth),-4-r*(10+wing*2));
            TideFX.Branch(law,k==0?Sigil.Feather:Sigil.Pleura,lip,new(21,13+20*growth),
                offset*wing,Thread,.73f*(1-fade),t*.023f,fade,flipX:wing<0,load:1-r);
        }
    }
    static void Witness(Player p,FieldJournal f,float t,Vector2 cam)
    {
        int age=f.SealAge;
        var socket=f.SealAt-cam;
        float r=Unit(age/30f),rise=EaseOutExpo(r*.67f),fade=EaseInCubic(r);
        Burst(p,7,age,3,socket,new Vector2(0,-1.8f),Sigil.SharpSpark,23,.076f);
        Span<Vector2> vein=stackalloc Vector2[15];
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<vein.Length;i++)
            {
                float u=1-i/14f;
                float flex=Sin(.16f*t-u*4.7f+side);
                float sweep=(30+3*f.SealLeg+11*flex)*u*rise;
                vein[i]=socket+new Vector2(side*sweep,-(24+5*flex)*Sin(u*2.57f)*rise+r*6);
            }
            TideFX.Trail(vein,9,Thread,.64f*(1-fade),t*.019f,fade);
            if(Glass.Quiet)continue;
            TideFX.Branch(BranchLaw.Voice,Sigil.Pleura,vein[6],new(25+6*rise,22+7*r),
                side*(1.38f-.74f*rise),Thread,.66f*(1-fade),t*.012f,fade,flipX:side<0,load:rise);
        }
    }
}
