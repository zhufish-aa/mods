using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
namespace Aftertides;

// A limited family of original percussive voices keeps repeated casts out of the way of the score.
internal static class Soundboard
{
    static readonly SoundStyle?[] calls=new SoundStyle?[20],notes=new SoundStyle?[5];
    static SoundStyle Make(string stem,float volume,float spread,int voices=2)=>new("Aftertides/Sounds/"+stem){
        Volume=volume,PitchVariance=spread,MaxInstances=voices,SoundLimitBehavior=SoundLimitBehavior.ReplaceOldest
    };
    internal static SoundStyle Call(int i)=>calls[i]??=Make("Call"+Atlas.Data[i].Key,.40f,.092f);
    static readonly SoundStyle[] touches={ Make("Touch0",.32f,.09f,2),Make("Touch1",.29f,.12f,2),Make("Touch2",.31f,.12f,2),Make("Touch3",.28f,.13f,2) };
    internal static SoundStyle Touch(int i)=>touches[i%4];
    internal static readonly SoundStyle Overture=Make("Overture",.67f,.06f,1);
    internal static readonly SoundStyle Reprise=Make("Reprise",.60f,.03f);
    internal static readonly SoundStyle SeaGlass=Make("SeaGlass",.66f,.035f,1);
    internal static void Chime(Vector2 p,int n)
    {
        if(Main.dedServ||n<1||n>5)return;
        var style=notes[n-1]??=Make("Mote"+n,n==5?.50f:.29f,.014f,1);
        SoundEngine.PlaySound(style,p);
    }
    internal static void Clear(){System.Array.Clear(notes);System.Array.Clear(calls);}
}
