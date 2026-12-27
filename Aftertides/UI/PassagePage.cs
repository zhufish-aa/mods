using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Audio;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public sealed partial class TideHud
{
    static bool passage, tempest;
    static int tryChapter=-1,phrase;
    static readonly Vector2[] Landfalls={new(46,84),new(114,48),new(170,78),new(242,54),new(306,82)};
    internal static void ForgetPassage(){PutAway();fromBoss=worldChart=outfitting=passage=tempest=false;tryChapter=-1;phrase=0;}
    static string S(string cn,string en)=>Atlas.L(cn,en);
    static void ReadLetter()
    {
        ForgetPassage();
        RememberLetter();
        if(Crossing.Running){
            selected=Crossing.Route;tempest=Crossing.Storm;worldChart=Crossing.Offshore;chapter=selected/5;passage=true;
        }else if(Crossing.AnchorNotice>0&&Crossing.LastTier==0&&Crossing.LastReturn>=0&&!Atlas.Busy()){
            selected=Crossing.LastReturn;chapter=selected/5;passage=true;worldChart=Landfall.Site(selected,out _);
        }else if(unread>=0&&Voyage.Cleared(unread)&&!Atlas.Busy()){
            ReadNotes(unread);unread=-1;
        }else if(Landfall.Tracked>=0&&!Atlas.Busy()){
            selected=Landfall.Tracked;chapter=selected/5;passage=worldChart=true;
        }else if(ShoreBook.Current>=0&&Voyage.Cleared(ShoreBook.Current)&&!Atlas.Busy()){
            ReadNotes(ShoreBook.Current);
        }else if(shorePin>=0&&!Atlas.Busy()){
            ashore=true;Turn(shorePin);
        }
        Crossing.AnchorNotice=0;
    }
    static void Button(int x,int y,int w,int h,Color tint,string label,bool available,bool hot,float size=.91f)
    {
        KeyFace(x,y,w,h,tint,available,hot);
        bool back=label.StartsWith("< ",StringComparison.Ordinal);
        bool next=label.EndsWith(" >",StringComparison.Ordinal);
        if(next||back){
            Chevron(back?x+16:x+w-16,y+h/2,back,hot);
            label=back?label[1..].TrimStart():label[..^1].TrimEnd();
        }
        Txt(label,x+w/2f+(back?7:next?-7:0),y+h/2f-13*size,size,available?White:Mist,.5f,w-(next||back?38:20));
    }
    static void CallButtons(bool click,string reason)
    {
        var tint=Atlas.Data[selected].Pearl;
        if(Crossing.Running)reason=S("正在远征","Underway");
        bool available=reason=="",hot=Over(415,484,236,55),explore=Over(664,484,201,55);
        string action=available?(Voyage.Cleared(selected)?S("再 战","REMATCH"):S("唤 醒 潮 主","CALL THE TIDE")):reason;
        Button(415,484,236,55,tint,action,available,hot,1.01f);
        var alt=Atlas.Course(selected);
        if(hot&&alt!="")Main.instance.MouseText(alt);
        KeyFace(664,484,201,55,Sea,true,explore);
        Crossing.Sign(Batch,selected,V(692,510),z*.70f);
        Txt(S("远 征","PASSAGE"),773,490,.86f,explore?White:Sea,.5f,134);
        Txt(Soundings.At(selected).Title,773,512,.70f,Bone,.5f,137);
        if(!click)return;
        if(hot&&available){Close();Atlas.RequestCall(Main.LocalPlayer,selected);}
        else if(explore){passage=true;tempest=false;worldChart=true;fromBoss=outfitting=false;SoundEngine.PlaySound(SoundID.MenuTick);}
    }
    static void Audition(bool click,bool learned,Color tint)
    {
        if(tryChapter!=selected){tryChapter=selected;phrase=Songbook.Playing(selected)?Songbook.Movement:0;}
        int count=Songbook.Movements(selected);
        if(!learned){Txt(Atlas.Data[selected].Song,203,515,.79f,tint,.5f,311);return;}
        bool live=Songbook.Playing(selected)&&Songbook.Movement==phrase;
        bool hot=Over(32,503,249,48),rotate=Over(285,503,87,48);
        if(click&&(hot||rotate)){
            int next=rotate?(phrase+1)%count:phrase;
            if(hot||live)Songbook.Toggle(selected,next);
            // A missing slot must not leave the selector claiming a different
            // movement from the one still playing.
            if(rotate)phrase=live?Songbook.Movement:next;
            live=Songbook.Playing(selected)&&Songbook.Movement==phrase;
            SoundEngine.PlaySound(SoundID.MenuTick);
        }
        TabFace(32,503,249,48,live,hot);
        Txt(Atlas.Data[selected].Song,156,506,.65f,hot?Bone:Mist,.5f,226);
        var song=Songbook.Title(selected,phrase);
        Txt((live?S("停播","STOP"):S("试听","PLAY"))+"  /  "+song,156,523,.79f,hot?White:tint,.5f,226);
        Button(285,503,87,48,rotate?Bone:Mist,$"{phrase+1}/{count}  >",true,rotate,.76f);
        if(rotate)Tooltip((live?S("切换播放：","Play next: "):S("下一首：","Next: "))+
            Songbook.Sleeve(selected,(phrase+1)%count));
        else if(hot)Tooltip(Songbook.Sleeve(selected,phrase));
    }
    static void Map(bool click)
    {
        var t=Main.GlobalTimeWrappedHourly;
        Batch.Draw(Ink.Art("Passages/Sea"+chapter),R(31,255,364,132),Color.White);
        Mount(Plate.Rim,31,255,364,132);
        for(int j=0;j<5;j++){
            int id=chapter*5+j;
            var pos=Landfalls[j]+new Vector2(31,255);
            var p=V(pos.X,pos.Y);
            var c=Atlas.Data[id].Pearl;
            bool here=id==selected,active=Voyage.Cleared(id);
            bool hover=Over((int)pos.X-26,(int)pos.Y-28,52,56);
            if(here||hover)Ink.Haze(Batch,p,c,.75f,47*z);
            if(here)CameoAt(p,.86f);
            Crossing.Sign(Batch,id,p+new Vector2(0,here&&!Glass.Quiet?z*Sin(t*3)*2:0),z*(here?.87f:.66f),0,active||here?1:.63f);
            int stars=Crossing.Stars(id);
            for(int k=0;k<stars;k++)Patch(Station,280,260,10,10,(int)(pos.X+(k-(stars-1)*.5f)*11)-5,(int)pos.Y+22,Color.White);
            if(hover)Main.instance.MouseText(Crossing.Banner(id)+" · "+Soundings.At(id).Title);
            if(hover&&click){selected=id;tempest=false;SoundEngine.PlaySound(SoundID.MenuTick);}
        }
    }
    // A paired task (wake + jump, gather + plant, fend off + light) is one
    // objective. The number of protocol transitions is not a number of stops.
    static string CourseSize(int route)
    {
        int steps=Soundings.At(route).Steps;
        int pairs=steps/2;
        return route switch
        {
            0 => S($"{pairs} 座潮池",$"{pairs} pools"),
            1 => S($"{steps} 盏苇灯",$"{steps} lamps"),
            2 => S($"{steps} 个风眼",$"{steps} rings"),
            3 => S($"{steps} 条瓷缝",$"{steps} seams"),
            4 => S($"{pairs} 座炉",$"{pairs} fires"),
            5 => S($"{steps} 枚霜印",$"{steps} tracks"),
            6 => S($"{steps} 次咬合",$"{steps} cogs"),
            7 => S($"{pairs} 株树苗",$"{pairs} roots"),
            8 => S($"{steps} 轮日蚀",$"{steps} eclipses"),
            9 => S("三组风舵","Three vane sets"),
            10 => S($"{steps} 扇倒影",$"{steps} reflections"),
            11 => S($"{pairs} 盏烛灯",$"{pairs} candles"),
            12 => S($"去回各 {pairs} 印",$"{pairs} out, {pairs} back"),
            13 => S($"{steps} 个音符",$"{steps} notes"),
            14 => S($"{steps} 支舞",$"{steps} dances"),
            15 => S($"{steps/4} 轮开花",$"{steps/4} blooms"),
            16 => S($"{steps} 颗星",$"{steps} stars"),
            17 => S($"{pairs} 座浮标",$"{pairs} buoys"),
            18 => S($"{steps} 次平衡",$"{steps} balances"),
            _ => S("寄一封回信","Return one letter")
        };
    }
    static Texture2D ChapterThread(int page) => Ink.Art("Passages/"+(page switch
    {
        0=>"SoundingSilk",1=>"LanternGlass",2=>"OrbitAmber",_=>"SeabedInk"
    }));
    static void DrawPassage(bool click)
    {
        var tint=Atlas.Data[selected].Pearl;
        var route=Soundings.At(selected);
        int stars=Crossing.Stars(selected);
        bool learned=Voyage.Cleared(selected);
        if(stars==0)tempest=false;
        if(outfitting){int prior=school;OutfitPage(click);if(prior!=school)choseSchool=true;return;}
        if(worldChart){WorldPage(click);return;}
        bool sailing=Crossing.Running,owner=sailing&&Crossing.Captain==Main.myPlayer;
        bool world=Over(30,210,234,40);
        Button(30,210,234,40,Sea,S("< 实地海图","< WORLD CHART"),true,world,.8f);
        if(world&&click){worldChart=true;SoundEngine.PlaySound(SoundID.MenuTick);return;}
        Txt(S($"金帆  {Crossing.Gold}",$"GOLD  {Crossing.Gold}"),391,219,.79f,Bone,1,128);
        int prev=selected;
        Map(click);if(selected!=prev)return;
        Txt(Soundings.Trophy(stars),32,395,.8f,stars>0?Bone:Mist,0,96);
        if(stars>0)Txt(S($"归航 {Crossing.Total(selected)}  ·  最快 {Crossing.Fastest(selected)}",
              $"x{Crossing.Total(selected)}  ·  BEST {Crossing.Fastest(selected)}"),393,395,.74f,Mist,1,250);
        string filed=selected==19?FiledLetter():"";
        Para(filed!=""?filed:stars>0?route.Ending:route.Story,32,425,359,.78f,White,22);
        Rule(31,478,364);
        bool choice=HasKeepsake(selected)&&Landfall.Site(selected,out _);
        if(choice){
            Txt(FieldNote(selected),35,495,.78f,Sea,0,323);
            bool detail=Over(30,483,365,49);
            Chevron(376,506,false,detail);
            if(detail){
                Tooltip(FieldStory(selected));
                if(click){worldChart=true;TickPage();return;}
            }
        }else{
            Insignia(Batch,Enamel.Letter,V(53,511),31*z);
            Txt(S($"邮戳   {IsletPost.Stamps}/8",$"Post   {IsletPost.Stamps}/8"),79,500,.78f,White,0,110);
            Insignia(Batch,Enamel.Swallow,V(217,511),31*z);
            Txt(S($"引航   {SkyRelay.Next()}/4",$"Guides   {SkyRelay.Next()}/4"),242,500,.78f,White,0,149);
            if(Over(30,483,162,51))Tooltip(IsletPost.Hint(Main.LocalPlayer));
            if(Over(197,483,198,51))Tooltip(SkyRelay.Hint(Main.LocalPlayer));
        }
        Rule(405,218,330,true);
        Txt(Crossing.Banner(selected)+"   /   "+(tempest?S("逆风","Gale"):S("顺风","Fair")),424,217,.74f,Sea,0,234);
        Txt(CourseSize(selected)+"   ·   "+(route.Seconds*(tempest?44:60)/60)+S(" 秒","s"),868,217,.74f,Mist,1,196);
        Txt(route.Title,424,242,1.23f,White,0,441);
        Para(LocalCourse(selected,route.Notes),424,279,445,.77f,Bone,22);
        string mat=Soundings.SpoolName(chapter);
        string material=Lang.GetItemNameValue(Atlas.Material(chapter));
        string station=chapter==0?S("砧","Anvil"):chapter==1?S("秘银砧","Mythril Anvil"):S("远古操纵机","Ancient Manipulator");
        string cost=$"{mat} ×{WakeBook.Cost(selected)}  +  {material} ×{WakeBook.Ore(selected)}  /  {station}";
        Rule(424,346,445);
        // The four schools share a material from this chapter, but not a guaranteed prize.
        Stamp(ChapterThread(chapter),445,370,37);
        Txt(S($"归航   {mat} ×{(tempest?"7–8":"4–5")}",
              $"Reward   {mat} ×{(tempest?"7–8":"4–5")}"),471,357,.78f,Sea,0,397);
        for(int j=0;j<4;j++){
            int x=423+j*113;
            bool hover=Over(x,387,106,76);
            int item=WakeBook.For(selected,j);
            bool craft=WakeBook.Valid(selected*4+j);
            string art=craft?"Armory/"+WakeBook.Arts[selected*4+j].Key:"Gear/"+Atlas.Rewards[selected].Key;
            Mount(hover?Plate.Hover:craft?Plate.Slot:Plate.Selected,x,387,106,76);
            if(hover)Mount(Plate.Glaze,x,387,106,76,(craft?tint:Bone)*.53f);
            Stamp(Ink.Art(art),x+53,412,43);
            Txt(Soundings.School(j),x+53,435,.77f,craft?White:Bone,.5f,94);
            if(hover&&click){choseSchool=true;school=j;readPart=0;outfitting=true;SoundEngine.PlaySound(SoundID.MenuTick);return;}
            if(hover){
                var line=Lang.GetItemNameValue(item)+"   /   "+(craft?S("制作","CRAFT"):S("潮主必掉","BOSS PRIZE"));
                Main.instance.MouseText(line+"\n"+WakeBook.Hint(selected,j)+(craft?"\n"+cost:""));
            }
        }
        bool back=Over(424,478,112,55),mode=Over(546,478,106,55),launch=Over(663,478,207,55);
        bool valid=learned&&!Atlas.Busy()&&!sailing;
        var label=sailing?(owner?S("收帆","WITHDRAW"):S("远征进行中","UNDERWAY")):
            !learned?S("先击败此潮主","CLEAR THIS BOSS"):Atlas.Busy()?S("战斗中","IN BATTLE"):S("就地启航","SET SAIL");
        Button(424,478,112,55,Mist,S("返回","BACK"),true,back);
        Button(546,478,106,55,tempest?Bone:Sea,tempest?S("逆风","GALE"):S("顺风","FAIR"),stars>0&&!sailing,mode);
        Button(663,478,207,55,owner?Bone:tint,label,valid||owner,launch);
        if(mode)Main.instance.MouseText(stars==0?S("先完成本航线一次。","Finish this passage first."):S("逆风航程较短，失误两次以内得金帆与和鸣碎片。","Gale: less time. At most two misses for gold and a Harmonic Shard."));
        if(launch&&!sailing&&learned&&choice)Tooltip(FieldStory(selected));
        if(chapter>0){
            int fork=chapter*5+3;
            var sea=Atlas.Alternate(fork);
            Txt(Atlas.SoundingName(fork)+(sea?S("  ·  通航","  ·  OPEN"):S("  ·  绕行","  ·  Shortcut")),646,540,.74f,sea?Sea:Bone,.5f,445);
            if(Over(421,535,449,32))Main.instance.MouseText(Atlas.Course(fork));
        }
        if(!click)return;
        if(back){if(BackToNine())return;passage=false;tempest=false;SoundEngine.PlaySound(SoundID.MenuTick);}
        else if(mode&&stars>0&&!sailing){tempest=!tempest;SoundEngine.PlaySound(SoundID.MenuTick);}
        else if(launch&&(valid||owner)){
            Close();
            if(owner)Crossing.Withdraw(Main.LocalPlayer);else Crossing.Request(Main.LocalPlayer,selected,tempest);
        }
    }
    static void DrawVoyage(int w,int h) => VoyagePlate(w,h);
    static void DrawInvitation(int w,int h) => LandedPlate(w,h);
}
