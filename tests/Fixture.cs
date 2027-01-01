using System;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using PickAnyCard;
using G=System.Drawing;

namespace BepInEx {
 public class BaseUnityPlugin { public bool enabled; public Log Logger=new Log(); public Cfg Config = new Cfg(); }
 public class Cfg { public Configuration.ConfigEntry<T> Bind<T>(string a,string b,T x,object d){return new Configuration.ConfigEntry<T>{Value=x};} }
 public class Log { public void LogInfo(object x){} public void LogError(object x){throw new Exception(x.ToString());} public void LogWarning(object x){throw new Exception(x.ToString());} }
 public class BepInProcess:Attribute { public BepInProcess(string s){} }
 public class BepInPlugin:Attribute { public BepInPlugin(string a,string b,string c){} }
}
namespace BepInEx.Configuration {
 public class ConfigEntry<T> { public T Value; }
 public class ConfigDescription { public ConfigDescription(string s,object o){} }
 public class AcceptableValueRange<T> { public AcceptableValueRange(T a,T b){} }
}
namespace HarmonyLib {
 public class HarmonyPatch:Attribute { public HarmonyPatch(Type t,string s,params Type[] a){} }
 public class HarmonyPriority:Attribute { public int priority; public HarmonyPriority(int priority){this.priority=priority;} }
 public static class Priority { public const int First=800; }
 public class Harmony { public static int unpatchCalls; public Harmony(string s){} public void PatchAll(Assembly a){} public void UnpatchSelf(){unpatchCalls++;} }
 public class AccessTools { public static FieldInfo Field(Type t,string s){return t.GetField(s);} public static MethodInfo Method(Type t,string s,Type[] a){return t.GetMethod(s);} }
}
namespace ExitGames.Client.Photon {public class Hashtable:Dictionary<object,object>{}}
namespace Photon.Realtime {
 public class RoomOptions { public ExitGames.Client.Photon.Hashtable CustomRoomProperties; }
 public class NetUser { public ExitGames.Client.Photon.Hashtable CustomProperties=new ExitGames.Client.Photon.Hashtable(); }
 public class Room:NetUser { public Dictionary<int,NetUser> Players=new Dictionary<int,NetUser>(); public int MasterClientId=1; }
}
namespace Photon.Pun {
 public static class PhotonNetwork { public static bool InRoom,OfflineMode=true; public static Photon.Realtime.Room CurrentRoom; public static Photon.Realtime.NetUser LocalPlayer; public static void SetPlayerCustomProperties(object o){} }
}
public class NetworkConnectionHandler {}
public class TimeHandler {}
public class GM_ArmsRace {public static GM_ArmsRace instance=new GM_ArmsRace();public int roundsToWinGame; public bool isActiveAndEnabled=true;}
public class UIHandler {public static UIHandler instance=new UIHandler();public void SetNumberOfRounds(int n){}}
public class MainMenuHandler {public static MainMenuHandler instance=new MainMenuHandler();public bool isOpen=true;}
public class GameManager {public static GameManager instance=new GameManager();public bool isPlaying;}
public class FakeStat {public bool IsEmpty;public string GetLocalizedString(){return "test";}}
public class CardInfoStat { public bool positive, throwSimple; public string stat,amount; public int simepleAmount; public FakeStat LocalizedStat; public FakeStat GetLocalizedAmount(){return null;} public string GetSimpleAmount(){if(throwSimple)throw new InvalidOperationException("bad stat");return "";} }
public class CardInfo:Component { public int rarity; public bool allowMultiple=true;public CardInfo sourceCard; public string CardName,CardDescription,name; public CardInfoStat[] cardStats; }
public class CardChoice {
 public CardInfo[] cards; public List<GameObject> spawnedCards=new List<GameObject>(); public int currentlySelectedCard, pickrID,picks=1; public bool IsPicking=true,isActiveAndEnabled=true;
 public CardInfo result; public int calls;
 public void Pick(GameObject go,bool clear){calls++;result=go.GetComponent<CardInfo>().sourceCard;}
}
namespace UnityEngine {
 public class Object { public static void Destroy(GameObject g){g.SetActive(false);} }
 public class Component:Object {public GameObject gameObject;public Transform transform{get{return gameObject.transform;}}}
 public class GameObject:Object {
   public bool activeSelf=true;public Transform transform;public Dictionary<Type,Component> components=new Dictionary<Type,Component>();
   public GameObject(string name,params Type[] parts){transform=new RectTransform{gameObject=this};foreach(var part in parts) if(part!=typeof(RectTransform)) Add(part);}
   public void SetActive(bool b){activeSelf=b;}
   Component Add(Type t){var c=(Component)Activator.CreateInstance(t);c.gameObject=this;components[t]=c;return c;}
   public T AddComponent<T>() where T:Component{return (T)Add(typeof(T));}
   public T GetComponent<T>() where T:Component{return components.ContainsKey(typeof(T))?(T)components[typeof(T)]:null;}
 }
 public class Transform:Component { public Transform parent; public List<Transform> children=new List<Transform>();public void SetParent(Transform p,bool world){parent=p;p.children.Add(this);} }
 public class RectTransform:Transform {public Vector2 anchorMin,anchorMax,pivot,anchoredPosition,sizeDelta;public Vector3 localScale;}
 public class Vector3 {public static Vector3 one=new Vector3();public static Vector3 operator *(Vector3 v,float f){return v;}}
 public struct Vector2 {public float x,y;public static Vector2 zero;public Vector2(float a,float b){x=a;y=b;}}
 public class Canvas:Component {public int sortingOrder;public RenderMode renderMode;}
 public enum RenderMode {ScreenSpaceOverlay}
 public enum TextAnchor {MiddleCenter,MiddleLeft,MiddleRight,UpperLeft}
 public enum FontStyle {Bold,Normal}
 public enum CursorLockMode {None,Locked}
 public class Font {public static Font CreateDynamicFontFromOSFont(string[] s,int h){return new Font();}}
 public class Resources {public static T GetBuiltinResource<T>(string s){return default(T);}}
 public struct Color {public G.Color c;public Color(float a,float b,float d,float alpha){c=G.Color.FromArgb((int)(alpha*255),(int)(a*255),(int)(b*255),(int)(d*255));} public static Color white=new Color(1,1,1,1);public static Color Lerp(Color a,Color b,float t){return a;}}
 public class Mathf {public static int Clamp(int n,int min,int max){return Math.Max(min,Math.Min(max,n));}public static float Max(float x,float y){return Math.Max(x,y);}}
 public static class Screen {public static int width=1280,height=720;}
 public static class Time {public static int frameCount; public static float realtimeSinceStartup; }
 public static class Cursor {public static CursorLockMode lockState=CursorLockMode.Locked;public static bool visible;}
 public enum KeyCode {None,F6,Home,F7,F8,F9,F10,PageDown,PageUp,Tab,LeftArrow,RightArrow,UpArrow,DownArrow,Return,KeypadEnter}
 public class RectTransformUtility { public static bool RectangleContainsScreenPoint(RectTransform r,Vector2 p,object cam){return p.x>=r.anchoredPosition.x&&p.x<r.anchoredPosition.x+r.sizeDelta.x&&p.y>=-r.anchoredPosition.y&&p.y< -r.anchoredPosition.y+r.sizeDelta.y;} }
 public static class Input {public static Vector2 mousePosition,mouseScrollDelta;public static KeyCode key;public static bool click;public static bool GetKeyDown(KeyCode k){return k==key;} public static bool GetMouseButtonDown(int i){return click;}}
}
namespace UnityEngine.UI {
 public class GraphicRaycaster:Component{}
 public class Image:Component{public Color color;public bool raycastTarget;public RectTransform rectTransform{get{return (RectTransform)transform;}}}
 public class Text:Component{public Color color;public bool raycastTarget,resizeTextForBestFit,supportRichText;public Font font;public string text;public int fontSize,resizeTextMinSize,resizeTextMaxSize;public TextAnchor alignment;public FontStyle fontStyle;}
}
class Fixture {
 const BindingFlags flags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
 static Plugin p=new Plugin();
 static int tests;
 static void Check(bool x,string s){if(!x)throw new Exception(s);tests++;}
 static object Get(string s){return typeof(Plugin).GetField(s,flags).GetValue(p);}
 static object Hook(string type,string m,params object[] args){return typeof(Plugin).GetNestedType(type,flags).GetMethod(m,flags).Invoke(null,args);}
 static void Tick(KeyCode key=KeyCode.None,int x=-1,int y=-1){
   Time.frameCount++;Time.realtimeSinceStartup+=.3f;
   Input.key=key;Input.mousePosition=new Vector2(x,y);Input.click=x>=0;
   typeof(Plugin).GetMethod("Tick",flags).Invoke(p,null);Input.key=KeyCode.None;Input.click=false;
 }
 static void Render(string name){
   var r=(RectTransform)Get("board");
   using(var bmp=new G.Bitmap((int)r.sizeDelta.x,(int)r.sizeDelta.y))
   using(var g=G.Graphics.FromImage(bmp)){
     g.Clear(G.Color.FromArgb(18,22,29));
     g.TextRenderingHint=G.Text.TextRenderingHint.AntiAliasGridFit;
     foreach(RectTransform child in r.children){
       var img=child.gameObject.GetComponent<UnityEngine.UI.Image>();
       var txt=child.gameObject.GetComponent<UnityEngine.UI.Text>();
       var rect=new G.RectangleF(child.anchoredPosition.x,-child.anchoredPosition.y,child.sizeDelta.x,child.sizeDelta.y);
       if(img!=null){using(var fill=new G.SolidBrush(img.color.c))g.FillRectangle(fill,rect);}
       if(txt!=null)using(var font=new G.Font("Microsoft YaHei UI",txt.fontSize,txt.fontStyle==FontStyle.Bold?G.FontStyle.Bold:G.FontStyle.Regular,G.GraphicsUnit.Pixel))
       using(var fill=new G.SolidBrush(txt.color.c))using(var f=new G.StringFormat()){
         f.Alignment=txt.alignment==TextAnchor.MiddleCenter?G.StringAlignment.Center:txt.alignment==TextAnchor.MiddleRight?G.StringAlignment.Far:G.StringAlignment.Near;
         f.LineAlignment=txt.alignment==TextAnchor.UpperLeft?G.StringAlignment.Near:G.StringAlignment.Center;
         g.DrawString(txt.text,font,fill,rect,f);
       }
     }
     bmp.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name+".png"),G.Imaging.ImageFormat.Png);
   }
 }
 static IEnumerator Simulate(CardChoice game,bool mismatch){
   yield return null;
   for(int i=0;i<5;i++){
     object[] args={game,null};
     bool random=(bool)Hook("Draw","Prefix",args);
     Check(i==0||random,"override escaped first draw");
     var obj=new GameObject("card");
     obj.AddComponent<CardInfo>().sourceCard=random||mismatch?game.cards[i]:((GameObject)args[1]).GetComponent<CardInfo>();
     if(game.spawnedCards!=null)game.spawnedCards.Add(obj);
     yield return null;
   }
   game.picks--;
 }
 static IEnumerator Begin(CardChoice game,bool mismatch=false){
   object[] args={game,null,Simulate(game,mismatch)};
   Hook("Deal","Postfix",args);
   var it=(IEnumerator)args[2];Check(it.MoveNext(),"missing coroutine");
   Tick();return it;
 }
 static void Finish(IEnumerator e){int remaining=20;while(e.MoveNext()){if(--remaining==0)throw new Exception("stuck");Tick();} Tick();Check(Get("draft")==null,"stale draft");Check(!Cursor.visible,"restore cursor");}
 static void Main(){
   typeof(Plugin).GetMethod("Awake",flags).Invoke(p,null);
   Tick(); Render("menu");
   Tick(KeyCode.None,280,70);Tick();
   Check(((BepInEx.Configuration.ConfigEntry<int>)Get("wins")).Value==11,"increase");
   Tick(KeyCode.F7);Check(((BepInEx.Configuration.ConfigEntry<int>)Get("wins")).Value==10,"decrease");
   Tick(KeyCode.None,200,130);Tick();Check(!((BepInEx.Configuration.ConfigEntry<bool>)Get("free")).Value,"random menu");
   Tick(KeyCode.None,60,130);Tick();Check(((BepInEx.Configuration.ConfigEntry<bool>)Get("free")).Value,"free menu");
   MainMenuHandler.instance.isOpen=false;GameManager.instance.isPlaying=true;
   Hook("Begin","Prefix",GM_ArmsRace.instance);Time.realtimeSinceStartup+=5f;Tick();
   Check((int)Get("view")==0,"hidden");
   var cards=Enumerable.Range(0,65).Select(i=>{var a=new GameObject("Prefab").AddComponent<CardInfo>();a.rarity=i%3;a.name=a.CardName="测试卡牌 "+(i+1);a.CardDescription="示例效果说明，用来检查中文卡名、描述与属性的排版。";a.cardStats=new[]{new CardInfoStat{stat="伤害",amount="+15%",positive=true},new CardInfoStat{stat="弹药",amount="-2"}};return a;}).ToArray();
   for(int i=0;i<65;i++){
     var game=new CardChoice{cards=cards,pickrID=i%2};
     var it=Begin(game);
     Check((int)Get("view")==3,"book");
     if(i==0)Render("book");
     Check(!(bool)Hook("InputGuard","Prefix",game),"guard input");
     for(int page=0;page<i/20;page++)Tick(KeyCode.PageDown);
     Tick(KeyCode.None,44+179*(i%4),155+80*((i%20)/4)); Tick();
     Tick(KeyCode.None,900,550); Finish(it);
     Check(game.calls==1&&game.result==cards[i]&&game.pickrID==-1,"confirm "+i);
   }
   var c=new CardChoice{cards=cards};var ci=Begin(c);Tick(KeyCode.Tab);Tick(KeyCode.RightArrow);Tick(KeyCode.Return);Finish(ci);
   Check(c.result==cards[3],"tier");
   var b=new CardChoice{cards=cards};var bi=Begin(b);Tick(KeyCode.F9);Finish(bi);
   Check(b.calls==0&&b.spawnedCards.Count==5,"fallback");
   b=new CardChoice{cards=cards};bi=Begin(b,true);Tick(KeyCode.RightArrow);Tick(KeyCode.Return);Finish(bi);Check(b.calls==0,"mismatch");
   b=new CardChoice{cards=cards};bi=Begin(b);b.IsPicking=false;Finish(bi);Check(b.calls==0,"exit");
   b=new CardChoice{cards=cards};bi=Begin(b);Hook("StopMode","Prefix");Finish(bi);Check(b.calls==0,"cancel");
   var pass=new CardChoice{cards=cards};var orig=Simulate(pass,false);object[] unwrapped={pass,null,orig};Hook("Deal","Postfix",unwrapped);Check(unwrapped[2]==orig,"vanilla");
   var drawPrefix=typeof(Plugin).GetNestedType("Draw",flags).GetMethod("Prefix",flags);
   var prios=drawPrefix.GetCustomAttributes(typeof(HarmonyLib.HarmonyPriority),false);
   Check(prios.Length==1&&((HarmonyLib.HarmonyPriority)prios[0]).priority==HarmonyLib.Priority.First,"draw priority");
   var savedUi=UIHandler.instance;UIHandler.instance=null;GM_ArmsRace.instance.roundsToWinGame=5;Hook("Begin","Prefix",GM_ArmsRace.instance);Check(GM_ArmsRace.instance.roundsToWinGame==10,"null ui handler");UIHandler.instance=savedUi;
   var statMethod=typeof(Plugin).GetMethod("Stat",flags);
   var brokenStat=new CardInfoStat{stat="伤害",amount="",simepleAmount=1,throwSimple=true};
   Check((string)statMethod.Invoke(null,new object[]{brokenStat})=="伤害","stat null and throwing fallback");
   var nullSpawn=new CardChoice{cards=cards,spawnedCards=null};
   var nullIt=Begin(nullSpawn);Tick(KeyCode.Return);Finish(nullIt);Check(nullSpawn.calls==0,"null spawnedCards");
   var beforeUnpatch=HarmonyLib.Harmony.unpatchCalls;
   typeof(Plugin).GetMethod("OnDestroy",flags).Invoke(p,null);
   Check(HarmonyLib.Harmony.unpatchCalls==beforeUnpatch+1&&Get("panel")==null&&Get("self")==null,"on destroy cleanup");
   Console.WriteLine("PASS "+tests+" card picker and interface checks with simulated game and Unity components");
 }
}
