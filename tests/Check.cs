using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Photon.Realtime;
using Wire = ExitGames.Client.Photon.Protocol;
using Props = ExitGames.Client.Photon.Hashtable;

class Check {
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    static int tests;
    static void Expect(int actual, int expected, string name) {
        if (actual!=expected) throw new Exception(name + ": " + actual + " != " + expected);
        tests++;
    }
    static void Main(string[] args) {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs evt) {
            var name = new AssemblyName(evt.Name).Name + ".dll";
            foreach (var dir in args.Take(2)) {
                string f=Path.Combine(dir,name);
                if (File.Exists(f)) return Assembly.LoadFrom(f);
            }
            return null;
        };
        CheckSettings(args[2]);
        try { CheckScores(Path.Combine(args[0],"Assembly-CSharp.dll")); } catch(Exception e) { for(;e!=null;e=e.InnerException) { Console.WriteLine(e.GetType().Name); Console.WriteLine(e.Message); Console.WriteLine(e.StackTrace); } Environment.Exit(1); }
        Console.WriteLine("PASS " + tests + " assertions");
    }
    static T Blank<T>() { return (T)FormatterServices.GetUninitializedObject(typeof(T)); }
    static void CheckSettings(string dll) {
        var plugin = Assembly.LoadFrom(dll).GetType("PickAnyCard.Plugin",true);
        var method = plugin.GetMethod("Resolve",All);
        var goal = (string)plugin.GetField("Goal",All).GetRawConstantValue();
        var ready = (string)plugin.GetField("Ready",All).GetRawConstantValue();
        var room=Blank<Room>();
        var players = new Dictionary<int,Player>();
        typeof(Room).GetField("players",All).SetValue(room,players);
        typeof(RoomInfo).GetField("customProperties",All).SetValue(room,new Props());
        typeof(RoomInfo).GetField("masterClientId",All).SetValue(room,7);
        Func<bool,int,int> read = (off,local) => (int)method.Invoke(null,new object[]{room,off,local});
        Expect(read(true,10),10,"offline");
        Expect(read(true,50),20,"clamp");
        Expect(read(false,11),5,"empty");
        var guest = Blank<Player>(); guest.CustomProperties=new Props();
        var host = Blank<Player>(); host.CustomProperties=new Props();
        players.Add(7,host);
        room.CustomProperties[goal]=10;
        Expect(read(false,10),5,"waiting");
        players.Add(12,guest);
        Expect(read(false,10),5,"guest unmodded");
        host.CustomProperties[ready]=true;
        Expect(read(false,10),5,"host marker ignored");
        typeof(Player).GetField("IsLocal",All).SetValue(guest,true);
        if (!guest.SetCustomProperties(new Props { {ready,true} })) throw new Exception("Could not add guest property");
        for(int n=5;n<=20;n++) {
            room.CustomProperties[goal]=n;
            var guestProps=guest.CustomProperties;
            guest.CustomProperties=(Props)Wire.Deserialize(Wire.Serialize(guestProps));
            Expect(read(false,5),n,"host");
            guest.CustomProperties=guestProps;
            var received=(Props)Wire.Deserialize(Wire.Serialize(room.CustomProperties));
            typeof(RoomInfo).GetField("customProperties",All).SetValue(room,received);
            Expect(read(false,17),n,"guest");
        }
        room.CustomProperties[goal]="10"; Expect(read(false,10),5,"string target");
        room.CustomProperties[goal]=21; Expect(read(false,10),5,"too large");
        room.CustomProperties[goal]=4; Expect(read(false,10),5,"too small");
        room.CustomProperties.Remove(goal); Expect(read(false,10),5,"vanilla host or quickmatch");
        var canDraft = plugin.GetMethod("CanDraft",All);
        var offer = (string)plugin.GetField("Offer",All).GetRawConstantValue();
        var support = (string)plugin.GetField("Support",All).GetRawConstantValue();
        Func<bool,bool,bool> free = (off,want) => (bool)canDraft.Invoke(null,new object[]{room,off,want});
        Expect(free(true,true)?1:0,1,"offline free");
        Expect(free(true,false)?1:0,0,"offline vanilla");
        foreach (object allow in new object[]{null,false,true,"on"})
        foreach (object feature in new object[]{null,false,true,1})
        foreach (object marker in new object[]{null,false,true})
        foreach (int target in new int[]{4,5,10,20,99}) {
            var roomProps=new Props {{goal,target}};
            var playerProps=new Props();
            if(allow!=null) roomProps[offer]=allow;
            if(feature!=null) playerProps[support]=feature;
            if(marker!=null) playerProps[ready]=marker;
            typeof(RoomInfo).GetField("customProperties",All).SetValue(room,(Props)Wire.Deserialize(Wire.Serialize(roomProps)));
            guest.CustomProperties=(Props)Wire.Deserialize(Wire.Serialize(playerProps));
            int expected=(true.Equals(allow)&&true.Equals(marker)&&true.Equals(feature)&&target>=5&&target<=20)?1:0;
            Expect(free(false,false)?1:0,expected,"guest mode");
            Expect(free(false,true)?1:0,expected,"host mode");
            Expect(read(false,14),true.Equals(marker)&&target>=5&&target<=20?target:5,"rounds compatibility");
        }
        room.CustomProperties.Remove(goal);
        room.CustomProperties[offer]=true;guest.CustomProperties[support]=true;
        Expect(free(false,true)?1:0,0,"no private room marker");
        Console.WriteLine("PASS free pick handshake, legacy fallback, local mode");
        Console.WriteLine("PASS compiled plugin, Photon player properties and private-room snapshots");
    }

    // Create a memory-only copy to run the scoring branches without the Unity
    // player. Replace callbacks for visuals, logging and game events with probes.
    static void CheckScores(string path) {
        var resolver=new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(path));
        var asm = AssemblyDefinition.ReadAssembly(path,new ReaderParameters {AssemblyResolver=resolver});
        var choice=asm.MainModule.GetType("CardChoice");
        foreach(var name in new[]{"ReplaceCards","GetRandomCard","DoPlayerSelect","Pick","SpawnUniqueCard"}) choice.Methods.Single(m=>m.Name==name);
        foreach(var name in new[]{"spawnedCards","currentlySelectedCard","cards","picks","IsPicking","pickrID"}) choice.Fields.Single(f=>f.Name==name);
        var mode=asm.MainModule.GetType("GM_ArmsRace");
        var score=mode.Methods.Single(m=>m.Name=="RPCA_NextRound");
        var code=score.Body.Instructions;
        foreach(var name in new[]{"OnEnable","DoStartGame"}) mode.Methods.Single(m=>m.Name==name);
        var net = asm.MainModule.GetType("NetworkConnectionHandler");
        foreach(var name in new[]{"CreateRoomOptionsPrivate","OnLeftRoom"}) net.Methods.Single(m=>m.Name==name);
        asm.MainModule.GetType("UIHandler").Methods.Single(m=>m.Name=="SetNumberOfRounds" && m.Parameters.Count==1);
        var marker=mode.Fields.Single(f=>f.Name=="currentWinningTeamID");
        foreach(var ins in code) {
            var f = ins.Operand as FieldReference;
            var m = ins.Operand as MethodReference;
            if (f!=null && f.DeclaringType.Name=="GameManager" && f.Name=="battleOngoing") {
                Nop(ins.Previous.Previous); Nop(ins.Previous); Nop(ins);
            }
            if(m==null) continue;
            var owner=m.DeclaringType.Name;
            if(owner=="GameManager" || owner=="PlayerManager") {
                var prev=ins.Previous;
                for(int x=0;x<=m.Parameters.Count;x++) { Nop(prev); prev=prev.Previous; }
                Nop(ins);
            }
            if(owner=="Debug" || owner=="Action") { ins.OpCode=OpCodes.Pop; ins.Operand=null; }
            if(owner=="GM_ArmsRace") {
                int val=Array.IndexOf(new[]{"PointOver","RoundOver","GameOver"},m.Name);
                if(val<0) throw new Exception(m.Name);
                if(m.Parameters.Count==2) Nop(ins.Previous.Previous);
                ins.Previous.OpCode=OpCodes.Ldc_I4; ins.Previous.Operand=val;
                ins.OpCode=OpCodes.Stfld; ins.Operand=marker;
            }
        }
        var mem=new MemoryStream(); asm.Write(mem);
        var modeType=Assembly.Load(mem.ToArray()).GetType("GM_ArmsRace",true);
        var check=modeType.GetMethod("RPCA_NextRound",All);
        for(int n=5;n<=20;n++) for(int team=0;team<2;team++) for(int r=0;r<n;r++) for(int p=0;p<2;p++) {
            var obj=FormatterServices.GetUninitializedObject(modeType);
            modeType.GetField("pointsToWinRound",All).SetValue(obj,2);
            modeType.GetField("roundsToWinGame",All).SetValue(obj,n);
            modeType.GetField("currentWinningTeamID",All).SetValue(obj,-1);
            check.Invoke(obj,new object[]{1-team,team,p,p,r,r});
            Expect((int)modeType.GetField("currentWinningTeamID",All).GetValue(obj),p==0?0:r+1==n?2:1,"scoring");
        }
        Console.WriteLine("PASS ROUNDS score branches for both teams, 5..20 wins, 2 points per round");
    }
    static void Nop(Instruction i) {i.OpCode=OpCodes.Nop; i.Operand=null;}
}
