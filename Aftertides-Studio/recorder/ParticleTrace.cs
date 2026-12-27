// Compiled only into a disposable copy of Aftertides for the Linux recorder.
// Capture the calls made by the gameplay effect controllers at 60 Hz, including OnHitNPC.
// Units, y axis and rotation follow the native Bridge.cpp conventions.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Microsoft.Xna.Framework.Graphics;
using Aftertides.Effects;

namespace Aftertides;
internal sealed class ParticleTrace {
    // Use the shipping grip code for every WakeTrace attack. The three
    // original melee gifts have their own player-driven hand controller.
    internal static Vector3 CutStance(Player player) => player.GetModPlayer<WakeGrip>().Stance;
    internal static DrawData? WeaponPose(Player player) {
        var item=player.HeldItem;
        int i=GaleSmith.Index(item);
        if(i<0)return WakeGrip.HeldPose(player,true);
        var hand=player.GetModPlayer<BladeHand>();
        hand.Frame(item,i);
        var blade=GaleSmith.Blades[i];
        var frame=new Rectangle(i%4*64,i/4*64,64,64);
        return new DrawData(Ink.Art("Armory/GaleSmith"),hand.Grip(player)-Main.screenPosition,
            frame,Color.White,hand.Facing(player).ToRotation()-(blade.Tip-blade.Socket).ToRotation(),
            blade.Socket,hand.Size,SpriteEffects.None,0);
    }

    static readonly List<List<object[]>> frames = new();
    static readonly List<ParticleTrace> attached = new();
    static List<object[]> commands;
    static int serial;
    readonly int id;
    Entity parent;
    bool alive = true;

    internal static void Sound(string file,float gain) => commands?.Add(new object[]{0,"sound",file,gain});
    internal static bool CanRun => commands != null;
    internal static void Begin() {
        frames.Clear();
        attached.Clear();
        commands = new();
        serial = 0;
    }
    internal static void Tick() {
        foreach(var item in attached)
            if(item.parent != null && item.alive) {
                if(item.parent.active) item.SetPosition(item.parent.Center);
                else item.StopRoot();
            }
        frames.Add(commands);
        commands = new();
    }
    internal static void Finish(string file,int leadIn) {
        if(serial == 0) throw new InvalidOperationException("Missing effect events");
        File.WriteAllText(file,JsonSerializer.Serialize(new {
            width=Main.screenWidth, height=Main.screenHeight, units=100, leadIn, frames
        }));
        commands = null;
        frames.Clear();
        attached.Clear();
    }
    ParticleTrace() { id = ++serial; }
    internal static ParticleTrace Play(string name,Vector2 pos,EffectRenderLayer layer,int priority,int seed,int start=0) {
        var item = new ParticleTrace();
        commands.Add(new object[]{item.id,"play",name,(int)layer,priority,seed,start});
        return item.SetPosition(pos);
    }
    internal bool IsAlive() => alive;
    internal ParticleTrace SetPosition(Vector2 pos) {
        if(alive) {
            pos -= Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight)*.5f;
            commands.Add(new object[]{id,"position",pos.X,-pos.Y});
        }
        return this;
    }
    internal ParticleTrace SetRotation(float angle) {
        if(alive) commands.Add(new object[]{id,"rotation",-angle});
        return this;
    }
    internal ParticleTrace SetScale(float scale) => SetScale(new Vector3(scale));
    internal ParticleTrace SetScale(Vector3 scale) {
        if(alive) commands.Add(new object[]{id,"scale",scale.X,scale.Y,scale.Z});
        return this;
    }
    internal ParticleTrace SetSpeed(float speed) {
        if(alive) commands.Add(new object[]{id,"speed",speed});
        return this;
    }
    internal ParticleTrace SetColor(Color color) {
        if(alive) commands.Add(new object[]{id,"color",color.R,color.G,color.B,color.A});
        return this;
    }
    ParticleTrace Attach(Entity entity) {
        parent=entity;
        attached.Add(this);
        return SetPosition(entity.Center);
    }
    internal ParticleTrace AttachToNPC(NPC n) => Attach(n);
    internal ParticleTrace AttachToProjectile(Projectile p) => Attach(p);
    internal void StopRoot() {
        if(alive) commands.Add(new object[]{id,"root"});
        parent=null;
    }
    internal void Stop() {
        if(alive) commands.Add(new object[]{id,"stop"});
        parent=null;
        alive=false;
    }
}
