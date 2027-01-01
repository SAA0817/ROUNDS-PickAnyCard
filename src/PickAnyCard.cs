using System;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine.UI;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Props = ExitGames.Client.Photon.Hashtable;

[assembly: AssemblyTitle("PickAnyCard")]
[assembly: AssemblyProduct("ROUNDS-PickAnyCard")]
[assembly: AssemblyVersion("2.0.1.0")]
[assembly: AssemblyFileVersion("2.0.1.0")]

namespace PickAnyCard
{
    [BepInPlugin(Id, "Pick Any Card", "2.0.1")]
    [BepInProcess("ROUNDS.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        // Keep the original ID so existing configuration files continue to load.
        public const string Id = "mao.rounds.firstto";
        // Changing the wire protocol requires new property names on BOTH sides.
        internal const string Goal = "mao.ft1.goal";
        internal const string Ready = "mao.ft1.ready";
        const int Vanilla = 5, Max = 20;
        static Plugin self;
        Harmony harmony;
        ConfigEntry<int> wins;
        static MethodInfo redraw;
        string notice;
        float expires;

        int lastFrame = -1;
        float retryAfter;
        const string Offer = "mao.ft2.free", Support = "mao.ft2.support";
        ConfigEntry<bool> free;
        bool activeFree;
        bool collapsed;
        static readonly string[] tiers = { "全部", "普通", "罕见", "稀有" };

        void Awake()
        {
            self = this;
            wins = Config.Bind("Match", "RoundsToWin", 10,
                new ConfigDescription("First to this many rounds. Set before hosting a private room.",
                    new AcceptableValueRange<int>(Vanilla, Max)));
            free = Config.Bind("Match", "FreePick", true, "Allow a choice from all cards in compatible private matches.");
            redraw = AccessTools.Method(typeof(UIHandler), "SetNumberOfRounds", new[] { typeof(int) });
            if (redraw == null) { Logger.LogError("Unsupported ROUNDS scoreboard."); enabled = false; return; }
            harmony = new Harmony(Id);
            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
                Logger.LogInfo("Pick Any Card ready. F6 or Home for status. F7/F8 or PgDn/PgUp before hosting.");
            }
            catch (Exception error)
            {
                harmony.UnpatchSelf();
                harmony = null;
                enabled = false;
                Logger.LogError(error);
            }
        }

        void OnDestroy()
        {
            CancelDraft();
            if (harmony != null)
            {
                harmony.UnpatchSelf();
                harmony = null;
            }
            if (panel != null)
            {
                panel.SetActive(false);
                UnityEngine.Object.Destroy(panel);
                panel = null;
                board = null;
                buttons.Clear();
            }
            if (self == this) self = null;
        }

        // Both players evaluate the same room snapshot. Nothing received from
        // the network is used as a score or an unbounded UI allocation.
        internal static int Resolve(Room room, bool offline, int local)
        {
            if (offline) return Math.Max(Vanilla, Math.Min(Max, local));
            if (room == null || room.Players.Count != 2) return Vanilla;
            object value;
            if (!room.CustomProperties.TryGetValue(Goal, out value) || !(value is int)) return Vanilla;
            int target = (int)value;
            if (target < Vanilla || target > Max || !room.Players.ContainsKey(room.MasterClientId)) return Vanilla;
            foreach (var pair in room.Players)
            {
                if (pair.Key == room.MasterClientId) continue;
                object ack;
                if (pair.Value != null && pair.Value.CustomProperties.TryGetValue(Ready, out ack)
                    && true.Equals(ack)) return target;
            }
            return Vanilla;
        }

        static int Target()
        {
            return Resolve(PhotonNetwork.CurrentRoom, PhotonNetwork.OfflineMode, self.wins.Value);
        }

        // Both Steam invitations and room codes use this factory. Do not
        // publish the private target in the public matchmaking lobby.
        [HarmonyPatch(typeof(NetworkConnectionHandler), "CreateRoomOptionsPrivate")]
        static class Host
        {
            static void Postfix(RoomOptions __result)
            {
                if (__result == null) return;
                if (__result.CustomRoomProperties == null) __result.CustomRoomProperties = new Props();
                __result.CustomRoomProperties[Goal] = self.wins.Value;
                __result.CustomRoomProperties[Offer] = self.free.Value;
                self.Show("先赢 " + self.wins.Value + " 轮", "等待好友加入");
            }
        }

        // Photon includes local player properties in the join request. This
        // avoids an extra RPC that might arrive after one client starts.
        [HarmonyPatch(typeof(PhotonNetwork), "JoinRoom", new[] { typeof(string), typeof(string[]) })]
        static class Guest
        {
            static void Prefix()
            {
                if (!PhotonNetwork.OfflineMode && !PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer != null)
                    PhotonNetwork.SetPlayerCustomProperties(new Props { { Ready, true }, { Support, true } });
            }
        }

        [HarmonyPatch(typeof(NetworkConnectionHandler), "OnLeftRoom")]
        static class Leave
        {
            static void Postfix()
            {
                var player = PhotonNetwork.LocalPlayer;
                if (player != null && !PhotonNetwork.InRoom) {
                    player.CustomProperties.Remove(Ready);
                    player.CustomProperties.Remove(Support);
                }
                self.activeFree = false;
                self.CancelDraft();
            }
        }

        // OnEnable already builds both scoreboards from roundsToWinGame.
        [HarmonyPatch(typeof(GM_ArmsRace), "OnEnable")]
        static class EnableMode
        {
            static void Prefix(GM_ArmsRace __instance) { __instance.roundsToWinGame = Target(); }
        }

        // The mode can be enabled before the second player arrives. The
        // original DoStartGame factory runs for both initial games and rematches.
        [HarmonyPatch(typeof(GM_ArmsRace), "DoStartGame")]
        static class Begin
        {
            static void Prefix(GM_ArmsRace __instance)
            {
                int n = Target();
                if (__instance.roundsToWinGame != n)
                {
                    if (UIHandler.instance != null && redraw != null) redraw.Invoke(UIHandler.instance, new object[] { n });
                    __instance.roundsToWinGame = n;
                }
                self.CancelDraft();
                self.activeFree = CanDraft(PhotonNetwork.CurrentRoom, PhotonNetwork.OfflineMode, self.free.Value);
                self.Status(n);
                self.Logger.LogInfo("First to " + n + " rounds | FreePick=" + self.activeFree);
            }
        }


        internal static bool CanDraft(Room room, bool offline, bool preference)
        {
            if (offline) return preference;
            object value;
            if (room == null || room.Players.Count != 2 || !room.Players.ContainsKey(room.MasterClientId)
                || !room.CustomProperties.TryGetValue(Goal, out value) || !(value is int)
                || (int)value < Vanilla || (int)value > Max
                || !room.CustomProperties.TryGetValue(Offer, out value) || !true.Equals(value)) return false;
            foreach (var p in room.Players)
                if (p.Key != room.MasterClientId && p.Value != null)
                    return p.Value.CustomProperties.TryGetValue(Ready, out value) && true.Equals(value)
                        && p.Value.CustomProperties.TryGetValue(Support, out value) && true.Equals(value);
            return false;
        }

        // In this game build only the picking client runs ReplaceCards(null,...).
        // The post-pick cleanup calls the same method with a non-null card.
        sealed class Draft
        {
            public CardChoice owner;
            public int player, tier, index;
            public bool confirmed, random;
            public CardInfo selected;
            public List<CardInfo> pool = new List<CardInfo>();
            public float opened;
            public bool oldVisible;
            public CursorLockMode oldLock;
        }
        Draft draft;
        CardChoice forcedOwner;
        GameObject forcedCard;
        static readonly FieldInfo spawned = AccessTools.Field(typeof(CardChoice), "spawnedCards");
        static readonly FieldInfo current = AccessTools.Field(typeof(CardChoice), "currentlySelectedCard");

        [HarmonyPatch(typeof(CardChoice), "ReplaceCards")]
        static class Deal
        {
            static void Postfix(CardChoice __instance, GameObject __0, ref IEnumerator __result)
            {
                if (!self.activeFree || __0 != null || __instance.picks != 1 || !__instance.IsPicking
                    || __instance.pickrID < 0 || __instance.cards == null || __instance.cards.Length == 0
                    || GM_ArmsRace.instance == null || !GM_ArmsRace.instance.isActiveAndEnabled
                    || spawned == null || current == null || self.draft != null) return;
                if (!PhotonNetwork.OfflineMode && !CanDraft(PhotonNetwork.CurrentRoom, false, false)) return;
                __result = self.Choose(__instance, __result);
            }
        }

        // Limit the substitution to the first draw inside this specific
        // coroutine step. All spawns and the actual Pick use the game RPCs.
        [HarmonyPatch(typeof(CardChoice), "GetRandomCard")]
        static class Draw
        {
            [HarmonyPriority(Priority.First)]
            static bool Prefix(CardChoice __instance, ref GameObject __result)
            {
                if (self.forcedCard == null || self.forcedOwner != __instance) return true;
                __result = self.forcedCard;
                self.forcedCard = null;
                return false;
            }
        }

        [HarmonyPatch(typeof(CardChoice), "DoPlayerSelect")]
        static class InputGuard
        {
            static bool Prefix(CardChoice __instance)
            {
                var d = self.draft;
                return d == null || d.owner != __instance || d.random;
            }
        }

        [HarmonyPatch(typeof(GM_ArmsRace), "OnDisable")]
        static class StopMode
        {
            static void Prefix() { self.activeFree = false; self.CancelDraft(); }
        }

        void RestorePointer(Draft d)
        {
            Cursor.lockState = d.oldLock;
            Cursor.visible = d.oldVisible;
        }
        void CancelDraft()
        {
            var old = draft;
            draft = null;
            forcedOwner = null;
            forcedCard = null;
            if (old != null) RestorePointer(old);
            dirty = true;
        }
        static bool Alive(Draft d)
        {
            return d.owner != null && d.owner.isActiveAndEnabled && d.owner.IsPicking && d.owner.pickrID == d.player;
        }
        static int Tier(CardInfo card) { return Mathf.Clamp((int)card.rarity + 1, 1, 3); }
        static void Filter(Draft d, int tier)
        {
            d.tier = tier;
            d.index = 0;
            d.pool.Clear();
            foreach (var item in d.owner.cards)
                if (item != null && (tier == 0 || Tier(item) == tier) && !d.pool.Contains(item)) d.pool.Add(item);
        }
        IEnumerator Choose(CardChoice owner, IEnumerator vanilla)
        {
            var d = new Draft { owner = owner, player = owner.pickrID, opened = Time.realtimeSinceStartup,
                oldVisible = Cursor.visible, oldLock = Cursor.lockState };
            draft = d;
            dirty = true;
            try
            {
                try
                {
                    Filter(d, 0);
                    d.random = d.pool.Count == 0;
                    Logger.LogInfo("Card book opened for P" + (d.player + 1) + ", cards=" + d.pool.Count);
                }
                catch (Exception ex) { Logger.LogWarning(ex); d.random = true; }
                while (!d.confirmed && !d.random)
                {
                    if (draft != d || !Alive(d)) yield break;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    if (Input.GetKeyDown(KeyCode.F9) || (Time.realtimeSinceStartup - d.opened > 4f && !bookVisible))
                        d.random = true;
                    yield return null;
                }
                if (draft != d || !Alive(d)) yield break;
                RestorePointer(d);
                dirty = true;
                if (d.random || d.selected == null)
                {
                    draft = null;
                    while (vanilla.MoveNext()) yield return vanilla.Current;
                    yield break;
                }
                bool consumed = false;
                var list = (List<GameObject>)spawned.GetValue(owner);
                if (list == null || list.Count != 0) { draft = null; while (vanilla.MoveNext()) yield return vanilla.Current; yield break; }
                current.SetValue(owner, 0);
                while (true)
                {
                    if (draft != d || !Alive(d)) yield break;
                    bool more;
                    try
                    {
                        if (!consumed && list.Count == 0)
                        {
                            forcedOwner = owner;
                            forcedCard = d.selected.gameObject;
                        }
                        more = vanilla.MoveNext();
                        if (forcedOwner != null && forcedCard == null) consumed = true;
                    }
                    finally { forcedCard = null; forcedOwner = null; }
                    if (!more) break;
                    yield return vanilla.Current;
                }
                yield return null;
                if (draft != d || !Alive(d)) yield break;
                list = (List<GameObject>)spawned.GetValue(owner);
                int count = list != null ? list.Count : -1;
                CardInfo first = count > 0 && list[0] != null ? list[0].GetComponent<CardInfo>() : null;
                if (!consumed || first == null || first.sourceCard != d.selected || owner.picks != 0)
                {
                    string got = first != null && first.sourceCard != null ? first.sourceCard.name : "null";
                    string want = d.selected != null ? d.selected.name : "null";
                    Logger.LogInfo("Card mismatch: consumed=" + consumed + ", spawned=" + count
                        + ", got=" + got + ", want=" + want + ", picks=" + owner.picks);
                    Show("请用原版界面选卡", "本次未能核对所选卡牌");
                    yield break;
                }
                Logger.LogInfo("Confirmed first slot for P" + (d.player + 1) + ": " + d.selected.name);
                owner.Pick(list[0], false);
                owner.pickrID = -1;
            }
            finally
            {
                if (draft == d) CancelDraft();
                var cleanup = vanilla as IDisposable;
                if (cleanup != null) cleanup.Dispose();
            }
        }

        [HarmonyPatch(typeof(TimeHandler), "Update")]
        static class GameLoop { static void Postfix() { self.Tick(); } }
        void Update() { Tick(); }
        void Status(int n) { Show("先赢 " + n + " 轮", activeFree ? "自由选卡" : "原版随机"); }
        void Show(string title, string detail)
        {
            notice = title + "\n" + detail;
            expires = Time.realtimeSinceStartup + 3.5f;
            dirty = true;
            Logger.LogInfo(title + " | " + detail);
        }
        bool Menu()
        {
            return MainMenuHandler.instance != null && MainMenuHandler.instance.isOpen
                && (GameManager.instance == null || !GameManager.instance.isPlaying)
                && (!PhotonNetwork.InRoom || PhotonNetwork.OfflineMode);
        }
        void Change(int delta)
        {
            if (!Menu()) return;
            wins.Value = Math.Max(Vanilla, Math.Min(Max, wins.Value + delta));
            collapsed = false;
            dirty = true;
        }
        void SetMode(bool enabledFree)
        {
            if (!Menu()) return;
            free.Value = enabledFree;
            dirty = true;
        }
        void Inspect()
        {
            if (Menu()) { collapsed = !collapsed; dirty = true; return; }
            var gm = GM_ArmsRace.instance;
            if (gm != null && gm.isActiveAndEnabled && GameManager.instance != null && GameManager.instance.isPlaying)
                Status(gm.roundsToWinGame);
            else if (PhotonNetwork.InRoom && !PhotonNetwork.OfflineMode)
            {
                var room = PhotonNetwork.CurrentRoom;
                object n;
                if (room != null && room.Players.Count == 1 && room.CustomProperties.TryGetValue(Goal, out n) && n is int)
                    Show("先赢 " + n + " 轮", "等待好友加入");
                else Show("先赢 " + Target() + " 轮", CanDraft(room, false, false) ? "自由选卡" : "原版随机");
            }
            else Show("先赢 " + wins.Value + " 轮", free.Value ? "自由选卡" : "原版随机");
        }


        const int PageSize = 20;
        bool dirty = true, bookVisible;
        int view, previousWidth, previousHeight;
        GameObject panel;
        RectTransform board;
        Font font;
        readonly List<Hit> buttons = new List<Hit>();
        sealed class Hit
        {
            public Image face;
            public Color baseColor;
            public Action action;
        }
        static Color C(int rgb, float alpha = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);
        }
        static readonly Color ink = C(0x111824), white = C(0xF1F5FC), muted = C(0xAEBDD1),
            slate = C(0x28354B), teal = C(0x65E3CA), orange = C(0xFFB270);
        static Color TierColor(int t) { return t == 3 ? orange : t == 2 ? C(0x87BBFF) : muted; }
        static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }
        Image Box(float x, float y, float w, float h, Color color, bool block = false)
        {
            var img = Node(board, "Surface", x, y, w, h).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = block;
            return img;
        }
        void TextAt(string s, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            var text = Node(board, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            text.raycastTarget = false;
            text.font = font;
            text.color = color;
            text.alignment = align;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Math.Min(12, size);
            text.resizeTextMaxSize = size;
            text.supportRichText = false;
            text.text = s;
        }
        void ButtonAt(string name, float x, float y, float w, float h, Action action, bool highlight = false, int size = 17)
        {
            var fill = highlight ? teal : slate;
            var face = Box(x, y, w, h, fill, true);
            TextAt(name, x+4, y, w-8, h, size, highlight ? ink : white, TextAnchor.MiddleCenter, highlight);
            buttons.Add(new Hit { face = face, baseColor = fill, action = action });
        }
        void Pointer()
        {
            Action click = null;
            var point = Input.mousePosition;
            bool pressed = Input.GetMouseButtonDown(0);
            foreach (var button in buttons)
            {
                if (button.face == null) continue;
                bool over = RectTransformUtility.RectangleContainsScreenPoint(button.face.rectTransform, point, null);
                button.face.color = over ? Color.Lerp(button.baseColor, Color.white, 0.21f) : button.baseColor;
                if (pressed && over) click = button.action;
            }
            if (click != null) click();
        }
        void CanvasFor(int mode)
        {
            if (panel == null)
            {
                if (font == null)
                {
                    font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "Arial" }, 20);
                    if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                panel = new GameObject("Pick Any Card HUD", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
                var canvas = panel.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32000;
                Logger.LogInfo("Pick Any Card HUD initialized.");
            }
            if (board != null) { board.gameObject.SetActive(false); UnityEngine.Object.Destroy(board.gameObject); }
            buttons.Clear();
            int w = mode == 3 ? 1110 : 324;
            int h = mode == 3 ? 634 : mode == 2 ? 80 : collapsed ? 52 : 210;
            float scale = Math.Min(Screen.width / 1280f, Screen.height / 720f);
            scale = Mathf.Max(0.35f, scale);
            board = Node(panel.transform, "Pick Any Card", 0, 0, w, h);
            board.localScale = Vector3.one * scale;
            if (mode == 3)
            {
                board.anchorMin = board.anchorMax = board.pivot = new Vector2(.5f, .5f);
                board.anchoredPosition = Vector2.zero;
                Box(-Screen.width/scale, -Screen.height/scale, Screen.width*3/scale, Screen.height*3/scale, C(0x050812, .7f), true);
            }
            else
            {
                board.anchorMin = board.anchorMax = board.pivot = new Vector2(1, 1);
                board.anchoredPosition = new Vector2(-16*scale, -16*scale);
            }
            Box(0, 0, w, h, C(0x111824,.98f), mode != 2);
            Box(0, 0, 4, h, teal);
            if (mode == 1) MenuPanel();
            if (mode == 2) TextAt(notice, 18, 5, w-36, h-10, 19, white, TextAnchor.MiddleCenter);
            if (mode == 3) Book(draft);
        }
        void MenuPanel()
        {
            TextAt(collapsed ? wins.Value + " 轮   /   " + (free.Value ? "自由选卡" : "原版随机") : "私人对局", 20, 6, 196, 40, 20, white, TextAnchor.MiddleLeft, true);
            ButtonAt(collapsed ? "展开" : "收起", 240, 10, 66, 32, delegate { collapsed = !collapsed; dirty = true; }, false, 14);
            if (collapsed) return;
            TextAt("获胜轮数", 20, 54, 104, 42, 17, muted);
            ButtonAt("−", 137, 54, 44, 42, delegate { Change(-1); }, false, 23);
            TextAt(wins.Value.ToString(), 182, 54, 79, 42, 26, white, TextAnchor.MiddleCenter, true);
            ButtonAt("+", 262, 54, 44, 42, delegate { Change(1); }, false, 23);
            ButtonAt("自由选卡", 20, 112, 138, 42, delegate { SetMode(true); }, free.Value);
            ButtonAt("原版随机", 168, 112, 138, 42, delegate { SetMode(false); }, !free.Value);
            TextAt(free.Value ? "每次从全卡册选一张   ·   房主设置" : "保留原版随机候选   ·   房主设置", 20, 164, 290, 34, 14, muted);
        }

        static string Clean(string s)
        {
            if (String.IsNullOrEmpty(s)) return "";
            return Regex.Replace(s, "<[^>]*>", "").Replace("\\n", "\n").Trim();
        }
        static string Title(CardInfo card)
        {
            try { string name = Clean(card.CardName); if (name.Length != 0) return name; }
            catch { }
            return card.name;
        }
        static string Description(CardInfo card)
        {
            try { string s = Clean(card.CardDescription); if (s != card.name) return s; } catch { }
            return "";
        }
        static string Stat(CardInfoStat stat)
        {
            string key = stat.stat, amount = stat.amount;
            try
            {
                if (stat.LocalizedStat != null && !stat.LocalizedStat.IsEmpty) key = stat.LocalizedStat.GetLocalizedString();
                if (String.IsNullOrEmpty(amount) && (int)stat.simepleAmount != 0)
                {
                    var localizedAmount = stat.GetLocalizedAmount();
                    if (localizedAmount != null && !localizedAmount.IsEmpty) amount = localizedAmount.GetLocalizedString();
                }
            }
            catch { }
            if (String.IsNullOrEmpty(amount) && (int)stat.simepleAmount != 0)
            {
                try { amount = stat.GetSimpleAmount(); }
                catch { }
            }
            return Clean(amount + "  " + key);
        }
        void SelectIndex(Draft d, int n)
        {
            if (d.pool.Count == 0) return;
            d.index = Mathf.Clamp(n, 0, d.pool.Count-1);
            dirty = true;
        }
        void Page(Draft d, int step)
        {
            int start = (d.index / PageSize + step)*PageSize;
            if (start >= 0 && start < d.pool.Count) SelectIndex(d, start);
        }
        void Accept(Draft d)
        {
            if (d != draft || !Alive(d) || d.confirmed || d.random || d.pool.Count == 0 || Time.realtimeSinceStartup - d.opened < .25f) return;
            d.selected = d.pool[d.index];
            d.confirmed = true;
            dirty = true;
        }
        void Book(Draft d)
        {
            TextAt("选择一张卡", 28, 14, 260, 55, 29, white, TextAnchor.MiddleLeft, true);
            TextAt("玩家 " + (d.player+1) + "    /    " + d.pool.Count + " 张", 293, 16, 200, 52, 16, muted);
            for (int i = 0; i < 4; i++)
            {
                int t = i;
                ButtonAt(tiers[t], 28+i*107, 82, 98, 37, delegate { Filter(d,t); dirty = true; }, d.tier == t, 16);
            }
            ButtonAt("本次用原版随机   F9", 879, 24, 202, 38, delegate { d.random = true; dirty = true; }, false, 15);
            int start = d.index / PageSize * PageSize;
            int pages = Math.Max(1,(d.pool.Count + PageSize - 1)/PageSize);
            for (int i = 0; i < PageSize && start+i < d.pool.Count; i++)
            {
                int at = start+i, x = 28+i%4*179, y = 141+i/4*80;
                var card = d.pool[at];
                var fill = at == d.index ? C(0x22544F) : C(0x212E41);
                var surface = Box(x,y,169,70,fill,true);
                buttons.Add(new Hit { face = surface, baseColor = fill, action = delegate { SelectIndex(d,at); } });
                Box(x,y,3,70,at == d.index ? teal : TierColor(Tier(card)));
                TextAt(Title(card), x+12,y+4,149,36,17,white,TextAnchor.MiddleLeft,true);
                TextAt(tiers[Tier(card)], x+12,y+41,140,22,13,TierColor(Tier(card)));
            }
            ButtonAt("上一页", 28, 558, 99, 45, delegate { Page(d,-1); },false,15);
            TextAt((start/PageSize+1)+"  /  "+pages,128,558,100,45,17,white,TextAnchor.MiddleCenter);
            ButtonAt("下一页",228,558,99,45,delegate { Page(d,1); },false,15);
            TextAt("滚轮翻页   ·   方向键选择   ·   回车确认",345,557,386,46,15,muted,TextAnchor.MiddleRight);
            Box(760,82,321,521,C(0x1B2738));
            if (d.pool.Count == 0) { TextAt("此分类暂无卡牌",782,105,280,50,20,muted); return; }
            CardInfo chosen = d.pool[d.index];
            TextAt(tiers[Tier(chosen)] + "   /   " + (chosen.allowMultiple ? "可以叠加" : "不可叠加"),782,97,280,30,15,TierColor(Tier(chosen)));
            TextAt(Title(chosen),782,128,276,60,25,white,TextAnchor.MiddleLeft,true);
            Box(782,196,276,1,slate);
            TextAt(Description(chosen),782,210,276,117,17,white,TextAnchor.UpperLeft);
            var stats = chosen.cardStats;
            if (stats != null)
            {
                int count = Math.Min(8,stats.Length), h = 188/Math.Max(6,count);
                for (int i=0;i<count;i++)
                    if (stats[i]!=null) TextAt(Stat(stats[i]),782,333+i*h,276,h,16,stats[i].positive ? teal : orange);
            }
            ButtonAt("确认选择",782,533,276,50,delegate { Accept(d); },true,19);
        }

        void BookKeys(Draft d)
        {
            if (Input.GetKeyDown(KeyCode.F9)) { d.random = true; return; }
            if (Input.GetKeyDown(KeyCode.Tab)) { Filter(d, (d.tier+1)%4); dirty = true; }
            if (Input.GetKeyDown(KeyCode.LeftArrow)) SelectIndex(d,d.index-1);
            if (Input.GetKeyDown(KeyCode.RightArrow)) SelectIndex(d,d.index+1);
            if (Input.GetKeyDown(KeyCode.UpArrow)) SelectIndex(d,d.index-4);
            if (Input.GetKeyDown(KeyCode.DownArrow)) SelectIndex(d,d.index+4);
            if (Input.GetKeyDown(KeyCode.PageDown) || Input.mouseScrollDelta.y < 0) Page(d,1);
            if (Input.GetKeyDown(KeyCode.PageUp) || Input.mouseScrollDelta.y > 0) Page(d,-1);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Accept(d);
        }
        void Tick()
        {
            if (lastFrame == Time.frameCount || Time.realtimeSinceStartup < retryAfter) return;
            lastFrame = Time.frameCount;
            try
            {
                if (MainMenuHandler.instance == null && GameManager.instance == null) return;
                if (draft != null && !Alive(draft)) CancelDraft();
                if (draft != null && !draft.confirmed && !draft.random) BookKeys(draft);
                else if (draft == null)
                {
                    if (Input.GetKeyDown(KeyCode.F6) || Input.GetKeyDown(KeyCode.Home)) Inspect();
                    if (Input.GetKeyDown(KeyCode.F8) || Input.GetKeyDown(KeyCode.PageUp)) Change(1);
                    if (Input.GetKeyDown(KeyCode.F7) || Input.GetKeyDown(KeyCode.PageDown)) Change(-1);
                    if (Input.GetKeyDown(KeyCode.F10)) SetMode(!free.Value);
                }
                int mode = draft != null ? (!draft.confirmed && !draft.random ? 3 : 0)
                    : Menu() ? 1 : notice != null && Time.realtimeSinceStartup < expires ? 2 : 0;
                if (mode == 0)
                {
                    if (panel != null && panel.activeSelf) panel.SetActive(false);
                    view = 0; bookVisible = false;
                    return;
                }
                if (dirty || mode != view || panel == null || board == null || previousWidth != Screen.width || previousHeight != Screen.height)
                {
                    CanvasFor(mode);
                    dirty = false; view = mode; previousWidth = Screen.width; previousHeight = Screen.height;
                }
                if (!panel.activeSelf) panel.SetActive(true);
                bookVisible = mode == 3;
                if (mode != 2) Pointer();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex);
                if (panel != null) panel.SetActive(false);
                dirty = true; bookVisible = false;
                if (draft != null && !draft.confirmed) draft.random = true;
                retryAfter = Time.realtimeSinceStartup + 2f;
            }
        }
    }
}
