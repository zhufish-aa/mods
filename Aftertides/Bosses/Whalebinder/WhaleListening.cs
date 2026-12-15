using Microsoft.Xna.Framework;
using Terraria;
using Beat=Aftertides.WhaleCable.Beat;

namespace Aftertides;

public sealed partial class Whalebinder
{
    readonly WhaleCable.Pass[] passages=new WhaleCable.Pass[Main.maxPlayers];
    public Vector2 QuietWater=>Rope.StillWater;
    public int ActionLength=>Rope.Duration;
    bool folding,turned,sheared,answered,cutOne,ledOne;

    void ListenForPassage()
    {
        if(!Rope.Still && !(Rope.Move==Beat.Wind && Rope.ToGo==0))return;
        foreach(var traveller in Main.ActivePlayers)
        {
            if(traveller.dead || traveller.ghost || (uint)traveller.whoAmI>=passages.Length)continue;
            if(Vector2.DistanceSquared(traveller.Center,Rope.Mouth)>840*840)continue;
            if(!Rope.Thread(traveller.Center,ref passages[traveller.whoAmI]))continue;
            CancelScutes();
            NPC.netUpdate=true;
            break;
        }
    }

    // These are beats in the story of the knotted line, not a chat log of
    // every action. Each cue can be heard only once per encounter.
    void DescribeBeat()
    {
        if(Rope.Age>1 && Rope.FeatherBand!=0)return;
        if(Rope.Move==Beat.Hoist && Rope.Age==0)WhalebinderWorld.Say(Rope.Phase==1?"Lay":"Home");
        if(!folding && Rope.Move==Beat.LoopSign)
        {
            folding=true; WhalebinderWorld.Say("Gate");
        }
        if(!turned && Rope.Move==Beat.TailSign)
        {
            turned=true; WhalebinderWorld.Say("Turn");
        }
        if(!sheared && Rope.Shearing)
        {
            sheared=true; WhalebinderWorld.Say("Shear");
        }
        if(Rope.Duet)
        {
            if(!answered){answered=true;WhalebinderWorld.Say("Duet");}
            return;
        }
        if(!cutOne && Rope.Cuts>0){cutOne=true;WhalebinderWorld.Say("Mother");}
        if(!ledOne && Rope.Escapes>0){ledOne=true;WhalebinderWorld.Say("Calf");}
    }
}
