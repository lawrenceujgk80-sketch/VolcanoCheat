using System;
using System.Reflection;
using BepInEx;
using UnityEngine;

namespace VPCheat
{
    [BepInPlugin("local.lead.vpcheat", "VolcanoCheat", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        const BindingFlags Inst = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        bool show = true;
        float uiScale = 1f;
        int tab = 0;
        Rect rect = new Rect(30, 30, 780, 920);
        GUIStyle lbl, btn, ttl, tgl;
        Font font;
        string status = "";

        Type tDau, tData, tItem, tUi;
        object dau, data, item;

        void Awake()
        {
            font = Font.CreateDynamicFontFromOSFont(new string[] { "Microsoft YaHei", "SimHei", "Arial" }, 15);
            Logger.LogInfo("VolcanoCheat loaded");
        }

        bool dumped = false;
        GUIStyle winStyle;
        Texture2D solidTex;
        bool showFavor = true;
        Rect favorRect = new Rect(1150, 20, 560, 640);
        int favorPage = 0;
        bool showItems = true;
        Rect itemsRect = new Rect(470, 20, 660, 740);
        string query = "";
        string favorQuery = "";
        bool speedOn; float speedVal = 2f;
        bool raceWinOn; float raceTimer;
        bool fightLiveOn; float fightTimer;
        string batchSetText = "999";
        bool turnCtrlOn; string turnText = "100"; int turnLockVal = -1; float turnTimer;
        bool hotkeyCustom;
        string[] hotkeyText = { "F1", "F8", "F9", "F2", "F3", "F4", "F5", "F6", "F7" };
        KeyCode[] hotkeys = { KeyCode.F1, KeyCode.F8, KeyCode.F9, KeyCode.F2, KeyCode.F3, KeyCode.F4, KeyCode.F5, KeyCode.F6, KeyCode.F7 };
        static readonly KeyCode[] defKeys = { KeyCode.F1, KeyCode.F8, KeyCode.F9, KeyCode.F2, KeyCode.F3, KeyCode.F4, KeyCode.F5, KeyCode.F6, KeyCode.F7 };
        static readonly string[] hotkeyNames = { "开关面板", "物品页", "好感度页", "四维全满", "三维全满", "金币+10万", "资源全满", "天赋+100", "物品全满" };
        int saveSrc = 0, saveDst = 1;
        bool stageRiskOn, endingRiskOn;
        int catType = -1;
        int page = 0;
        int[] cats;
        const int PageSize = 12;

        void DumpItems()
        {
            try
            {
                object cfg = Get(data, "dataCfg");
                Array items = Get(cfg, "items") as Array;
                if (items == null) return;
                System.Collections.Generic.List<string> lines = new System.Collections.Generic.List<string>();
                System.Collections.IDictionary own = Get(item, "ownItems") as System.Collections.IDictionary;
                lines.Add("count=" + items.Length + " ownItems=" + (own == null ? -1 : own.Count));
                for (int i = 0; i < items.Length; i++)
                {
                    object it = items.GetValue(i);
                    if (it == null) { lines.Add("null"); continue; }
                    string des = Get(it, "des") as string;
                    if (des != null) des = des.Replace("\r", " ").Replace("\n", " ");
                    if (des != null && des.Length > 28) des = des.Substring(0, 28);
                    lines.Add(GetI(it, "index") + "|t=" + GetI(it, "type") + "|ui=" + GetI(it, "uiType") + "|" + Get(it, "chName") + "|" + des);
                }
                System.IO.File.WriteAllLines(@"D:\Deepseek\mod\items.txt", lines.ToArray());
                Logger.LogInfo("items dumped " + items.Length);
            }
            catch (Exception e) { Logger.LogInfo("dump fail " + e.Message); }
        }

        void DoHotkey(int i)
        {
            if (i == 0) { show = !show; return; }
            if (i == 1) { tab = 1; show = true; return; }
            if (i == 2) { tab = 2; show = true; return; }
            if (!Ready()) return;
            if (i == 3) MaxAttri();
            else if (i == 4) MaxNature();
            else if (i == 5) AddCoin(100000);
            else if (i == 6) FullResource();
            else if (i == 7) AddTalent();
            else if (i == 8) AllItems();
        }

        void Update()
        {
            for (int i = 0; i < 9; i++)
            {
                KeyCode k = hotkeyCustom ? hotkeys[i] : defKeys[i];
                if (Input.GetKeyDown(k)) DoHotkey(i);
            }
            if (speedOn) Time.timeScale = speedVal;
            if (!Ready()) return;
            if (!dumped) { dumped = true; DumpItems(); }
            if (raceWinOn) { raceTimer -= Time.unscaledDeltaTime; if (raceTimer <= 0f) { raceTimer = 2f; HorseRaceWin(); } }
            if (fightLiveOn) { fightTimer -= Time.unscaledDeltaTime; if (fightTimer <= 0f) { fightTimer = 1f; MaxFight(); } }
            if (turnLockVal >= 0) { turnTimer -= Time.unscaledDeltaTime; if (turnTimer <= 0f) { turnTimer = 0.5f; SetTurn(turnLockVal); } }
        }

        bool Ready()
        {
            if (tDau == null) tDau = FindType("DauSys");
            if (tData == null) tData = FindType("DataSys");
            if (tItem == null) tItem = FindType("ItemSys");
            if (tUi == null) tUi = FindType("UiSys");
            if (dau == null && tDau != null) dau = Instan(tDau);
            if (data == null && tData != null) data = Instan(tData);
            if (item == null && tItem != null) item = Instan(tItem);
            return tDau != null && tData != null && dau != null && data != null;
        }

        static Type FindType(string name)
        {
            Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < asms.Length; i++)
            {
                Type t = asms[i].GetType(name, false);
                if (t != null) return t;
            }
            return null;
        }

        static object Instan(Type t)
        {
            FieldInfo f = t.GetField("Instan", All);
            if (f != null) return f.GetValue(null);
            PropertyInfo p = t.GetProperty("Instan", All);
            if (p != null) return p.GetValue(null, null);
            return null;
        }

        static object Get(object o, string name)
        {
            if (o == null) return null;
            FieldInfo f = o.GetType().GetField(name, Inst);
            if (f != null) return f.GetValue(o);
            PropertyInfo p = o.GetType().GetProperty(name, Inst);
            if (p != null) return p.GetValue(o, null);
            return null;
        }

        static int GetI(object o, string name)
        {
            object v = Get(o, name);
            return v is int ? (int)v : 0;
        }

        static object GetS(Type t, string name)
        {
            if (t == null) return null;
            FieldInfo f = t.GetField(name, All);
            return f == null ? null : f.GetValue(null);
        }

        object Call(Type t, string name, params object[] args)
        {
            if (t == null) return null;
            MethodInfo[] ms = t.GetMethods(All);
            for (int i = 0; i < ms.Length; i++)
            {
                if (ms[i].Name != name) continue;
                ParameterInfo[] ps = ms[i].GetParameters();
                if (ps.Length != args.Length) continue;
                bool ok = true;
                for (int k = 0; k < ps.Length; k++)
                {
                    if (args[k] == null) continue;
                    if (!ps[k].ParameterType.IsInstanceOfType(args[k])) { ok = false; break; }
                }
                if (!ok) continue;
                try { return ms[i].Invoke(null, args); }
                catch (Exception e) { status = name + " 失败: " + e.GetType().Name; }
            }
            status = name + " 没找到可用的重载";
            return null;
        }

        object BillType(string val)
        {
            Type t = FindType("BillType");
            if (t == null) return null;
            try { return Enum.Parse(t, val); } catch (Exception) { }
            try { return Enum.ToObject(t, 1); } catch (Exception) { }
            return null;
        }

        // ---------- 动作 ----------
        void MaxNature()
        {
            for (int i = 0; i < 4; i++) Call(tDau, "AddNature", i, 9999, true);
            status = "四维 → 9999";
        }

        void MaxAttri()
        {
            for (int i = 0; i < 3; i++) Call(tDau, "AddInAttri", i, 999, true);
            status = "三维 → 999";
        }

        void AddCoin(int n)
        {
            object bt = BillType("otherIncome");
            if (bt == null) { status = "找不到 BillType"; return; }
            Call(tData, "AddCoin", bt, n, true, false);
            status = "金币 +" + n;
        }

        void FullResource()
        {
            AddCoin(999999);
            Call(tData, "AddMaxEnergy", 999);
            Call(tDau, "AddMood", 999);
            Call(tDau, "AddMotivation", 999);
            Call(tDau, "AddInspiration", 999);
            status = "资源全满";
        }

        void AddTalent()
        {
            Call(tDau, "AddTalentPoint", 100);
            status = "天赋点 +100";
        }

        void AddFame()
        {
            Call(tDau, "AddFame", 9999, true);
            status = "名望 +9999";
        }

        object CallInst(Type t, object inst, string name, params object[] args)
        {
            if (t == null || inst == null) return null;
            MethodInfo[] ms = t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            for (int i = 0; i < ms.Length; i++)
            {
                if (ms[i].Name != name) continue;
                ParameterInfo[] ps = ms[i].GetParameters();
                if (ps.Length != args.Length) continue;
                bool ok = true;
                for (int k = 0; k < ps.Length; k++)
                {
                    if (args[k] == null) continue;
                    if (!ps[k].ParameterType.IsInstanceOfType(args[k])) { ok = false; break; }
                }
                if (!ok) continue;
                try { return ms[i].Invoke(inst, args); }
                catch (Exception e) { status = name + " 失败: " + e.GetType().Name; }
            }
            status = name + " 没找到可用的重载";
            return null;
        }

        void AllItems()
        {
            object cfg = Get(data, "dataCfg");
            object itemsObj = Get(cfg, "items");
            Array items = itemsObj as Array;
            if (items == null) { status = "找不到 items 配置表"; return; }
            int added = 0, furn = 0, failed = 0;
            for (int i = 0; i < items.Length; i++)
            {
                object it = items.GetValue(i);
                if (it == null) continue;
                int type = GetI(it, "type");
                if (type == 38)
                {
                    object r = CallInst(tItem, item, "AddFurniture", it);
                    if (r == null && status.StartsWith("AddFurniture")) { failed++; status = ""; }
                    furn++;
                }
                else
                {
                    int idx = GetI(it, "index");
                    object r = Call(tItem, "AddItem", idx, 999, false, true);
                    if (r == null && status.StartsWith("AddItem")) { failed++; status = ""; }
                    added++;
                }
            }
            // 解锁服装
            Type tColl = FindType("CollectSys");
            object coll = tColl == null ? null : Instan(tColl);
            bool[] clo = Get(coll, "clothesUnlocked") as bool[];
            if (clo != null) for (int i = 0; i < clo.Length; i++) clo[i] = true;

            status = "物品 +" + added + " 种×999，家具 +" + furn + " 种" + (failed > 0 ? "，失败 " + failed : "");
            Logger.LogInfo(status);
        }

        // ---------- 扩展功能 v0.2 ----------
        void OpenBoost()
        {
            AddCoin(100000);
            Call(tData, "AddEnergy", 9999);
            Call(tDau, "AddMood", 9999);
            Call(tDau, "AddMotivation", 9999);
            Call(tDau, "AddInspiration", 9999);
            status = "一键开局：金币+10万，行动力/心情/动力/灵感回满";
        }

        void BackupSave()
        {
            try
            {
                string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData\\LocalLow\\EggHatcher\\VolcanoPrincess");
                if (!System.IO.Directory.Exists(dir)) { status = "找不到存档目录: " + dir; return; }
                string dst = @"D:\Deepseek\mod\saves-backup\" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                System.IO.Directory.CreateDirectory(dst);
                foreach (string f in System.IO.Directory.GetFiles(dir))
                    System.IO.File.Copy(f, System.IO.Path.Combine(dst, System.IO.Path.GetFileName(f)), true);
                status = "存档已备份到 " + dst;
            }
            catch (Exception e) { status = "备份失败: " + e.Message; }
        }

        void UnlockTalents()
        {
            bool[] o = Get(dau, "talentLevelOpen") as bool[];
            if (o != null) for (int i = 0; i < o.Length; i++) o[i] = true;
            Array ts = Get(Get(data, "dataCfg"), "talents") as Array;
            if (ts != null)
                for (int i = 0; i < ts.Length; i++)
                {
                    object t = ts.GetValue(i);
                    if (t == null) continue;
                    SetF(t, "level", GetI(t, "maxLevel"));
                }
            Call(tDau, "AddTalentPoint", 999);
            status = "天赋全开";
        }

        void LearnCourses()
        {
            Type tC = FindType("CourseSys");
            object cs = tC == null ? null : Instan(tC);
            if (cs == null) { status = "课程系统未就绪"; return; }
            System.Collections.IDictionary dic = Get(Get(data, "dataCfg"), "courseDic") as System.Collections.IDictionary;
            if (dic == null) { status = "找不到课程表"; return; }
            System.Collections.IList own = Get(cs, "ownCourses") as System.Collections.IList;
            System.Collections.IList fin = Get(cs, "finishedCourses") as System.Collections.IList;
            int n = 0;
            foreach (System.Collections.DictionaryEntry kv in dic)
            {
                object c = kv.Value;
                if (c == null) continue;
                string en = Get(c, "enName") as string;
                if (own != null && en != null && !own.Contains(en)) own.Add(en);
                if (fin != null && en != null && !fin.Contains(en)) fin.Add(en);
                SetF(c, "prg", 100);
                SetF(c, "owned", true);
                n++;
            }
            CallInst(tC, cs, "UpdatePlanUi");
            status = "课程修完 " + n + " 门";
        }

        void MaxMajorScore()
        {
            Type tN = FindType("NpcSys");
            object npc = tN == null ? null : Call(tN, "GetNpc", "dau");
            int[] ms = Get(npc, "majorScore") as int[];
            if (ms == null) { status = "找不到专业分"; return; }
            for (int i = 0; i < ms.Length; i++) ms[i] = 999;
            status = "专业分全满";
        }

        void MaxFight()
        {
            Type tF = FindType("FightSys");
            object fn = tF == null ? null : Call(tF, "FightNpc", "dau");
            if (fn == null) { status = "战斗系统未就绪"; return; }
            Type tA = FindType("FightAttri");
            if (tA == null) { status = "找不到 FightAttri"; return; }
            CallInst(fn.GetType(), fn, "AddFightAttri", Enum.Parse(tA, "hp"), 99999, true);
            CallInst(fn.GetType(), fn, "AddFightAttri", Enum.Parse(tA, "atk"), 9999, true);
            CallInst(fn.GetType(), fn, "AddFightAttri", Enum.Parse(tA, "def"), 9999, true);
            CallInst(fn.GetType(), fn, "AddFightAttri", Enum.Parse(tA, "avoid"), 80, true);
            CallInst(fn.GetType(), fn, "AddFightAttri", Enum.Parse(tA, "cri"), 80, true);
            status = "战斗属性全满";
        }

        void MaxHorse()
        {
            Type tH = FindType("HorseSys");
            object hs = tH == null ? null : Instan(tH);
            if (hs == null) { status = "马场未就绪"; return; }
            System.Collections.IList hh = (Get(hs, "ownHorse") as System.Collections.IList) ?? (Get(hs, "ownHorses") as System.Collections.IList);
            int n = 0;
            if (hh != null)
                foreach (object h in hh)
                {
                    if (h == null) continue;
                    SetF(h, "natures", new int[] { 999, 999, 999, 999 });
                    SetF(h, "favor", 100);
                    n++;
                }
            status = "马场：" + n + " 匹全满";
        }

        void ClearWorries()
        {
            System.Collections.IList st = Get(dau, "ownState") as System.Collections.IList;
            if (st != null) st.Clear();
            Call(tDau, "AddMood", 999);
            status = "烦恼已清空";
        }

        void UnlockAchievements()
        {
            Type tC = FindType("CollectSys");
            object cs = tC == null ? null : Instan(tC);
            Array ach = Get(Get(data, "dataCfg"), "achievements") as Array;
            if (cs == null || ach == null) { status = "成就系统未就绪"; return; }
            for (int i = 0; i < ach.Length; i++) CallInst(tC, cs, "DoneAchievement", i);
            status = "成就全解锁 " + ach.Length;
        }

        void UnlockCG()
        {
            PlayerPrefs.SetInt("openTrueEnd", 1);
            status = "CG / 真结局已解锁";
        }

        void AllLoverStory()
        {
            System.Collections.Generic.List<object> npcs = Npcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                object p = npcs[i];
                SetF(p, "lover", 9999);
                SetF(p, "eveStage", 999);
                bool[] rb = Get(p, "relationBools") as bool[];
                if (rb != null) for (int k = 0; k < rb.Length; k++) rb[k] = true;
            }
            Call(tDau, "AddLover", 9999);
            status = "全体恋爱 9999，剧情全开";
        }

        void ResetGifts()
        {
            System.Collections.Generic.List<object> npcs = Npcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                SetF(npcs[i], "sendGiftBools", new bool[10]);
                SetF(npcs[i], "haveSentFavItems", new bool[20]);
            }
            status = "送礼记录已重置";
        }

        void SetNpcStory(object p)
        {
            SetF(p, "eveStage", 999);
            bool[] rb = Get(p, "relationBools") as bool[];
            if (rb != null) for (int i = 0; i < rb.Length; i++) rb[i] = true;
            status = (Get(p, "chName") as string) + " 剧情全开";
        }

        void SetNpcLoverMax(object p)
        {
            SetF(p, "lover", 9999);
            status = (Get(p, "chName") as string) + " 恋爱 9999";
        }

        void ResetNpcGift(object p)
        {
            SetF(p, "sendGiftBools", new bool[10]);
            SetF(p, "haveSentFavItems", new bool[20]);
            status = (Get(p, "chName") as string) + " 送礼记录已重置";
        }

        // ---------- 扩展功能 v0.4 ----------
        void FarmMax()
        {
            SetF(item, "farmLevel", 5);
            SetF(item, "farmExp", 9999);
            SetF(item, "maxSeed", 9);
            SetF(item, "farmPrg", 100);
            status = "农场已满级";
        }

        void AlchemyMax()
        {
            int[] a = Get(item, "alchemyNumByLevels") as int[];
            if (a == null) { status = "找不到炼金数据"; return; }
            for (int i = 0; i < a.Length; i++) a[i] = 999;
            status = "炼金全满";
        }

        void CookingMax()
        {
            SetF(item, "cookingLevel", 5);
            SetF(item, "cookingExp", 9999);
            System.Collections.IList r = Get(item, "ownRecipes") as System.Collections.IList;
            Array items = Get(Get(data, "dataCfg"), "items") as Array;
            int n = 0;
            if (r != null && items != null)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    object it = items.GetValue(i);
                    if (it == null || GetI(it, "type") != 39) continue;
                    int idx = GetI(it, "index");
                    if (!r.Contains(idx)) { r.Add(idx); n++; }
                }
            }
            status = "烹饪满级，食谱 +" + n;
        }

        void BooksMax()
        {
            Array books = Get(Get(data, "dataCfg"), "books") as Array;
            int n = 0;
            if (books != null)
                for (int i = 0; i < books.Length; i++)
                {
                    object b = books.GetValue(i);
                    if (b == null) continue;
                    SetF(b, "prg", 100);
                    n++;
                }
            status = "书籍全满 " + n;
        }

        void SkillsAll()
        {
            Type tF = FindType("FightSys");
            object fn = tF == null ? null : Call(tF, "FightNpc", "dau");
            if (fn == null) { status = "战斗系统未就绪"; return; }
            Array skills = Get(Get(data, "dataCfg"), "skills") as Array;
            int n = 0;
            if (skills != null)
                for (int i = 0; i < skills.Length; i++)
                {
                    object sk = skills.GetValue(i);
                    if (sk == null) continue;
                    CallInst(fn.GetType(), fn, "AddSkill", GetI(sk, "index"));
                    n++;
                }
            Type tConst = FindType("Constant");
            object maxLv = tConst == null ? null : GetS(tConst, "maxFightLevel");
            if (maxLv is int) SetF(fn, "level", (int)maxLv);
            status = "技能全开 " + n;
        }

        void MapsAll()
        {
            object cfg = Get(data, "dataCfg");
            Array mps = Get(cfg, "mapPoints") as Array;
            Array maps = Get(cfg, "maps") as Array;
            int n = 0;
            if (mps != null)
                for (int i = 0; i < mps.Length; i++)
                {
                    object mp = mps.GetValue(i);
                    if (mp == null) continue;
                    SetF(mp, "finished", true);
                    n++;
                }
            if (maps != null)
                for (int i = 0; i < maps.Length; i++)
                {
                    object md = maps.GetValue(i);
                    if (md == null) continue;
                    SetF(md, "openTurn", 0);
                }
            status = "地图全解锁 " + n;
        }

        void LettersAll()
        {
            Type tChat = FindType("ChatSys");
            object chat = tChat == null ? null : Instan(tChat);
            if (chat == null) { status = "聊天系统未就绪"; return; }
            object q = Get(chat, "letters");
            Array ls = Get(Get(data, "dataCfg"), "npcLetters") as Array;
            if (q == null || ls == null) { status = "找不到信件数据"; return; }
            MethodInfo enq = q.GetType().GetMethod("Enqueue");
            int n = 0;
            if (enq != null)
                for (int i = 0; i < ls.Length; i++)
                {
                    object l = ls.GetValue(i);
                    if (l == null) continue;
                    try { enq.Invoke(q, new object[] { l }); n++; } catch (Exception) { }
                }
            CallInst(tChat, chat, "TurnUpdateLetterBtnUi");
            status = "信件 +" + n;
        }

        void HorsesAll()
        {
            Type tH = FindType("HorseSys");
            object hs = tH == null ? null : Instan(tH);
            if (hs == null) { status = "马场未就绪"; return; }
            System.Collections.IList hh = (Get(hs, "ownHorse") as System.Collections.IList) ?? (Get(hs, "ownHorses") as System.Collections.IList);
            if (hh == null) { status = "找不到马列表"; return; }
            object cfg = Get(data, "dataCfg");
            Array cfgHorses = Get(cfg, "horses") as Array;
            string[] names = Get(cfg, "horseNames") as string[];
            int added = 0;
            if (cfgHorses != null)
                for (int i = 0; i < cfgHorses.Length; i++)
                {
                    object hd = cfgHorses.GetValue(i);
                    if (hd == null) continue;
                    bool exists = false;
                    foreach (object h in hh) { if (h != null && GetI(h, "index") == GetI(hd, "index")) { exists = true; break; } }
                    if (exists) continue;
                    object nh = Call(tH, "NewHorse", hd, false);
                    if (nh == null) continue;
                    if (names != null && names.Length > 0) SetF(nh, "name", names[added % names.Length] + (added + 1));
                    hh.Add(nh);
                    added++;
                }
            CallInst(tH, hs, "UpdateStableUi");
            status = "新解锁马 " + added + " 匹";
        }

        void TreatAll()
        {
            System.Collections.IList st = Get(dau, "ownState") as System.Collections.IList;
            if (st != null) st.Clear();
            Call(tDau, "AddPatient", 999);
            status = "已治疗所有病患";
        }

        // ---------- 精确设置 ----------
        static readonly string[] ExactNames = { "体质", "智力", "情感", "想象", "武力", "头脑", "魅力", "金币", "心情", "动力", "灵感", "行动力", "名望", "天赋点", "黑暗", "父好感" };
        int setTarget = 0;
        string setVal = "100";

        void ApplyExact()
        {
            int v;
            if (!int.TryParse(setVal.Trim(), out v)) { status = "请输入整数"; return; }
            int t = setTarget;
            if (t < 4)
            {
                int[] nat = Get(dau, "nature") as int[];
                int cur = (nat != null && t < nat.Length) ? nat[t] : 0;
                Call(tDau, "AddNature", t, v - cur, true);
                status = ExactNames[t] + " → " + v;
                return;
            }
            if (t < 7)
            {
                int i = t - 4;
                int[] att = Get(dau, "inAttri") as int[];
                int cur = (att != null && i < att.Length) ? att[i] : 0;
                Call(tDau, "AddInAttri", i, v - cur, true);
                status = ExactNames[t] + " → " + v;
                return;
            }
            switch (t)
            {
                case 7:
                    {
                        int cur = 0;
                        object c = Call(tData, "Coin");
                        if (c != null) { try { cur = Convert.ToInt32(c); } catch (Exception) { } }
                        AddCoin(v - cur);
                        status = "金币 → " + v;
                        break;
                    }
                case 8:
                    {
                        int cur = 0;
                        object c = Call(tDau, "Mood");
                        if (c != null) { try { cur = Convert.ToInt32(c); } catch (Exception) { } }
                        Call(tDau, "AddMood", v - cur);
                        status = "心情 → " + v;
                        break;
                    }
                case 9:
                    {
                        int cur = GetI(dau, "motivation");
                        Call(tDau, "AddMotivation", v - cur);
                        status = "动力 → " + v;
                        break;
                    }
                case 10:
                    {
                        int cur = GetI(dau, "inspiration");
                        Call(tDau, "AddInspiration", v - cur);
                        status = "灵感 → " + v;
                        break;
                    }
                case 11:
                    {
                        int cur = 0;
                        object c = GetS(tData, "energy");
                        if (c is int) cur = (int)c;
                        Call(tData, "AddEnergy", v - cur);
                        status = "行动力 → " + v;
                        break;
                    }
                case 12:
                    {
                        int cur = 0;
                        object c = Call(tDau, "Fame");
                        if (c != null) { try { cur = Convert.ToInt32(c); } catch (Exception) { } }
                        Call(tDau, "AddFame", v - cur, true);
                        status = "名望 → " + v;
                        break;
                    }
                case 13:
                    {
                        int cur = GetI(dau, "talentPoint");
                        Call(tDau, "AddTalentPoint", v - cur);
                        status = "天赋点 → " + v;
                        break;
                    }
                case 14:
                    {
                        int cur = 0;
                        object c = Call(tDau, "Darkness");
                        if (c != null) { try { cur = Convert.ToInt32(c); } catch (Exception) { } }
                        Call(tDau, "AddDarkness", v - cur);
                        status = "黑暗 → " + v;
                        break;
                    }
                default:
                    SetF(dau, "favor", v);
                    status = "父好感 → " + v;
                    break;
            }
        }

        // ---------- 界面 ----------
        void Style()
        {
            if (lbl != null) return;
            lbl = new GUIStyle(GUI.skin.label);
            lbl.font = font; lbl.fontSize = 15; lbl.normal.textColor = Color.white;
            btn = new GUIStyle(GUI.skin.button);
            btn.font = font; btn.fontSize = 15;
            ttl = new GUIStyle(lbl);
            ttl.fontSize = 18; ttl.fontStyle = FontStyle.Bold;
            tgl = new GUIStyle(GUI.skin.toggle);
            tgl.font = font; tgl.fontSize = 16;
            tgl.normal.textColor = Color.white; tgl.onNormal.textColor = Color.white;
            tgl.hover.textColor = Color.white; tgl.onHover.textColor = Color.white;
            tgl.active.textColor = Color.white; tgl.onActive.textColor = Color.white;

            solidTex = new Texture2D(1, 1);
            solidTex.SetPixel(0, 0, Color.white);
            solidTex.Apply();
            winStyle = new GUIStyle(GUI.skin.window);
            winStyle.normal.background = solidTex;
            winStyle.hover.background = solidTex;
            winStyle.active.background = solidTex;
            winStyle.focused.background = solidTex;
            winStyle.onNormal.background = solidTex;
            winStyle.font = font;
            winStyle.fontSize = 15;
            winStyle.normal.textColor = Color.white;
            winStyle.onNormal.textColor = Color.white;
            winStyle.hover.textColor = Color.white;
            winStyle.active.textColor = Color.white;
        }

        // ---------- 物品界面 ----------
        static string CatName(int t)
        {
            switch (t)
            {
                case 0: return "其他";
                case 1: return "礼物药水";
                case 2: return "书籍";
                case 3: return "鲜花";
                case 4: return "杂物";
                case 5: return "徽章";
                case 6: return "收藏";
                case 7: return "日常";
                case 8: return "化肥";
                case 9: return "香水";
                case 10: return "骰子";
                case 11: return "服装";
                case 13: return "种子";
                case 14: return "食材";
                case 15: return "料理";
                case 20: return "酒";
                case 21: return "昆虫";
                case 22: return "卷轴";
                case 23: return "魔物素材";
                case 24: return "画作";
                case 25: return "武器";
                case 26: return "弓";
                case 27: return "饰品";
                case 28: return "精石";
                case 29: return "特殊";
                case 30: return "食谱";
                case 31: return "海报";
                case 32: return "书籍二";
                case 34: return "宠物";
                case 35: return "画作二";
                case 36: return "礼物";
                case 37: return "药剂";
                case 38: return "家具";
                case 39: return "蚯蚓";
                case 40: return "鱼";
                default: return "类" + t;
            }
        }

        int[] GetCats()
        {
            if (cats != null) return cats;
            object cfg = Get(data, "dataCfg");
            Array items = Get(cfg, "items") as Array;
            if (items == null) return new int[0];
            System.Collections.Generic.List<int> tmp = new System.Collections.Generic.List<int>();
            for (int i = 0; i < items.Length; i++)
            {
                object it = items.GetValue(i);
                if (it == null) continue;
                int t = GetI(it, "type");
                if (!tmp.Contains(t)) tmp.Add(t);
            }
            tmp.Sort();
            cats = tmp.ToArray();
            return cats;
        }

        object ItemAt(object it)
        {
            return it;
        }

        int OwnCount(System.Collections.IDictionary own, object it)
        {
            int idx = GetI(it, "index");
            int t = GetI(it, "type");
            if (t == 38)
            {
                System.Collections.IList fl = Get(item, "ownFurnitures") as System.Collections.IList;
                return (fl != null && fl.Contains(idx)) ? 1 : 0;
            }
            if (own != null && own[idx] != null) return (int)own[idx];
            return 0;
        }

        void AddOne(object it, int num)
        {
            int t = GetI(it, "type");
            if (t == 38) { CallInst(tItem, item, "AddFurniture", it); status = "家具 +1"; return; }
            int idx = GetI(it, "index");
            Call(tItem, "AddItem", idx, num, false, true);
            status = "物品 +" + num;
        }

        System.Collections.Generic.Dictionary<int, int> itemUndo = new System.Collections.Generic.Dictionary<int, int>();

        void Remember(object it, int cur)
        {
            int idx = GetI(it, "index");
            itemUndo[idx] = cur;
        }

        void SetCount(System.Collections.IDictionary own, object it, int target)
        {
            int idx = GetI(it, "index");
            int t = GetI(it, "type");
            if (t == 38)
            {
                System.Collections.IList fl = Get(item, "ownFurnitures") as System.Collections.IList;
                if (fl == null) return;
                if (target <= 0) { if (fl.Contains(idx)) fl.Remove(idx); }
                else if (!fl.Contains(idx)) CallInst(tItem, item, "AddFurniture", it);
                return;
            }
            if (own == null) return;
            if (target <= 0) { if (own.Contains(idx)) own.Remove(idx); }
            else own[idx] = target;
        }

        void UndoItem(System.Collections.IDictionary own, object it)
        {
            int idx = GetI(it, "index");
            int prev;
            if (!itemUndo.TryGetValue(idx, out prev)) { status = "没有可还原的记录"; return; }
            SetCount(own, it, prev);
            itemUndo.Remove(idx);
            status = "已还原为 " + prev;
        }

        void DrawItems(int id)
        {
            GUI.backgroundColor = Color.white;
            GUILayout.Space(4);
            if (!Ready())
            {
                GUILayout.Label("还没进游戏，读档后再开。", lbl);
               
                return;
            }
            Style();
            object cfg = Get(data, "dataCfg");
            Array items = Get(cfg, "items") as Array;
            if (items == null) { GUILayout.Label("找不到 items 配置表", lbl); return; }
            System.Collections.IDictionary own = Get(item, "ownItems") as System.Collections.IDictionary;

            GUILayout.BeginHorizontal();
            GUILayout.Label("搜索", lbl, GUILayout.Width(36));
            string nq = GUILayout.TextField(query, GUILayout.Width(240));
            if (nq != query) { query = nq; page = 0; }
            if (GUILayout.Button("清搜索", btn, GUILayout.Width(70))) { query = ""; page = 0; }
            GUILayout.EndHorizontal();

            // 分类标签
            int[] ts = GetCats();
            int perRow = 8;
            int cols = 0;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("全部", catType < 0 ? btn : btn, GUILayout.Width(70))) { catType = -1; page = 0; }
            cols++;
            for (int i = 0; i < ts.Length; i++)
            {
                if (cols >= perRow) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); cols = 0; }
                string lab = (catType == ts[i] ? "●" : "") + CatName(ts[i]);
                if (GUILayout.Button(lab, btn, GUILayout.Width(70))) { catType = ts[i]; page = 0; }
                cols++;
            }
            GUILayout.EndHorizontal();

            // 过滤
            System.Collections.Generic.List<object> list = new System.Collections.Generic.List<object>();
            for (int i = 0; i < items.Length; i++)
            {
                object it = items.GetValue(i);
                if (it == null) continue;
                if (catType >= 0 && GetI(it, "type") != catType) continue;
                string nm = Get(it, "chName") as string;
                if (query.Length > 0 && (nm == null || nm.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                list.Add(it);
            }
            int pages = list.Count == 0 ? 1 : (list.Count + PageSize - 1) / PageSize;
            if (page >= pages) page = pages - 1;
            if (page < 0) page = 0;
            int start = page * PageSize;
            int end = Math.Min(start + PageSize, list.Count);
            GUILayout.Label("共 " + list.Count + " 种，第 " + (page + 1) + "/" + pages + " 页", lbl);

            for (int i = start; i < end; i++)
            {
                object it = list[i];
                string nm = Get(it, "chName") as string;
                int idx = GetI(it, "index");
                int t = GetI(it, "type");
                string tag = t == 38 ? "家具" : ("持有 " + OwnCount(own, it));
                GUILayout.BeginHorizontal();
                GUILayout.Label((nm ?? ("#" + idx)) + "   (" + tag + ")", lbl, GUILayout.Width(230));
                if (GUILayout.Button("+1", btn, GUILayout.Width(40))) { Remember(it, OwnCount(own, it)); AddOne(it, 1); }
                if (GUILayout.Button("+10", btn, GUILayout.Width(44))) { Remember(it, OwnCount(own, it)); AddOne(it, 10); }
                if (GUILayout.Button("+100", btn, GUILayout.Width(52))) { Remember(it, OwnCount(own, it)); AddOne(it, 100); }
                if (GUILayout.Button("+1000", btn, GUILayout.Width(62))) { Remember(it, OwnCount(own, it)); AddOne(it, 1000); }
                if (GUILayout.Button("+1万", btn, GUILayout.Width(48))) { Remember(it, OwnCount(own, it)); AddOne(it, 10000); }
                if (GUILayout.Button("-1万", btn, GUILayout.Width(48)))
                {
                    int cur = OwnCount(own, it);
                    Remember(it, cur);
                    int tgt = Math.Max(0, cur - 10000);
                    SetCount(own, it, tgt);
                    status = "物品 → " + tgt;
                }
                if (GUILayout.Button("复制", btn, GUILayout.Width(44)))
                {
                    int cur = OwnCount(own, it);
                    Remember(it, cur);
                    int tgt = cur <= 0 ? 1 : cur * 2;
                    SetCount(own, it, tgt);
                    status = "已复制到 " + tgt;
                }
                if (GUILayout.Button("还原", btn, GUILayout.Width(44))) UndoItem(own, it);
                if (GUILayout.Button("清零", btn, GUILayout.Width(44)))
                {
                    int cur = OwnCount(own, it);
                    Remember(it, cur);
                    SetCount(own, it, 0);
                    status = "已清零";
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUILayout.Label("批量设值", lbl, GUILayout.Width(66));
            batchSetText = GUILayout.TextField(batchSetText, GUILayout.Width(70));
            if (GUILayout.Button("当前列表全部设为该值", btn, GUILayout.Width(200)))
            {
                int v;
                if (int.TryParse(batchSetText, out v))
                {
                    int n = 0;
                    for (int i = 0; i < list.Count; i++)
                    {
                        Remember(list[i], OwnCount(own, list[i]));
                        SetCount(own, list[i], v);
                        n++;
                    }
                    status = "批量设值 " + v + "：共 " + n + " 种";
                }
                else status = "输入的不是数字";
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("上一页", btn, GUILayout.Width(90))) { page--; }
            GUILayout.Label(" " + (page + 1) + " / " + pages + " ", lbl, GUILayout.Width(90));
            if (GUILayout.Button("下一页", btn, GUILayout.Width(90))) { page++; }
            if (GUILayout.Button("当前列表全部 +1万", btn, GUILayout.Width(160)))
            {
                int n = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    object it = list[i];
                    if (GetI(it, "type") == 38) continue;
                    Remember(it, OwnCount(own, it));
                    AddOne(it, 10000);
                    n++;
                }
                status = "批量 +1万：共 " + n + " 种";
            }
            if (GUILayout.Button("当前列表全部清零", btn, GUILayout.Width(160)))
            {
                int n = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    object it = list[i];
                    Remember(it, OwnCount(own, it));
                    SetCount(own, it, 0);
                    n++;
                }
                status = "批量清零：共 " + n + " 种";
            }
            GUILayout.EndHorizontal();

            GUILayout.Label(status, lbl);
           
        }

        void OnGUI()
        {
            if (!show) return;
            Style();
            Color old = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.10f, 0.10f, 0.12f, 1f);
            if (uiScale != 1f)
                GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
            rect = GUI.Window(0x7A31, rect, Draw, "火山的女儿 · 内部修改器  (F1 开关)", winStyle);
            GUI.matrix = Matrix4x4.identity;
            GUI.backgroundColor = old;
        }

        bool resizing;

        void Grip(float w, float h)
        {
            Rect g = new Rect(w - 26, h - 26, 24, 24);
            Color oc = GUI.backgroundColor;
            GUI.backgroundColor = resizing ? new Color(0.55f, 0.65f, 0.9f, 1f) : new Color(0.3f, 0.34f, 0.42f, 1f);
            GUI.DrawTexture(g, solidTex);
            GUI.backgroundColor = oc;
            Event e = Event.current;
            if (!Input.GetMouseButton(0)) resizing = false;
            if (e.type == EventType.MouseDown && g.Contains(e.mousePosition)) { resizing = true; e.Use(); }
            if (resizing)
            {
                if (e.type == EventType.MouseDrag)
                {
                    float maxH = Mathf.Min(1040f, Screen.height - 30f);
                    float nw = Mathf.Clamp(e.mousePosition.x + 6f, 480f, 1400f);
                    float nh = Mathf.Clamp(e.mousePosition.y + 6f, 420f, maxH);
                    rect.width = nw;
                    rect.height = nh;
                    e.Use();
                }
                if (e.type == EventType.MouseUp || !Input.GetMouseButton(0)) { resizing = false; e.Use(); }
            }
        }

        void Draw(int id)
        {
            GUI.backgroundColor = Color.white;
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(tab == 0 ? "● 总览" : "总览", btn)) tab = 0;
            if (GUILayout.Button(tab == 1 ? "● 物品" : "物品", btn)) tab = 1;
            if (GUILayout.Button(tab == 2 ? "● 好感度" : "好感度", btn)) tab = 2;
            if (GUILayout.Button(tab == 3 ? "● 风险功能" : "风险功能", btn)) tab = 3;
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("-", btn, GUILayout.Width(28))) uiScale = Mathf.Max(0.6f, uiScale - 0.1f);
            GUILayout.Label(((int)Mathf.Round(uiScale * 100)) + "%", lbl, GUILayout.Width(48));
            if (GUILayout.Button("+", btn, GUILayout.Width(28))) uiScale = Mathf.Min(1.2f, uiScale + 0.1f);
            GUILayout.Space(6);
            if (GUILayout.Button("×", btn, GUILayout.Width(28))) { show = false; }
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
            if (tab == 0) DrawMain();
            else if (tab == 1) DrawItems(0);
            else if (tab == 2) DrawFavor(0);
            else DrawRisk();
            Grip(rect.width, rect.height);
            GUI.DragWindow(new Rect(0, 0, rect.width - 40, 20));
        }

        Vector2 scroll;

        void Sec(string t)
        {
            GUILayout.Space(6);
            GUILayout.Label("── " + t + " ──", ttl);
        }

        // 一行：名字 当前值 +9 +99 +999 +9999 满（满 = 传 1000000 给 add）
        void Row(string name, string cur, System.Action<int> add)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name + "  " + cur, lbl, GUILayout.Width(190));
            if (GUILayout.Button("+9", btn, GUILayout.Width(44))) add(9);
            if (GUILayout.Button("+99", btn, GUILayout.Width(50))) add(99);
            if (GUILayout.Button("+999", btn, GUILayout.Width(56))) add(999);
            if (GUILayout.Button("+9999", btn, GUILayout.Width(64))) add(9999);
            if (GUILayout.Button("满", btn, GUILayout.Width(60))) add(1000000);
            GUILayout.EndHorizontal();
        }

        int NatVal(int i)
        {
            int[] a = Get(dau, "nature") as int[];
            return (a != null && i < a.Length) ? a[i] : 0;
        }

        int AttVal(int i)
        {
            int[] a = Get(dau, "inAttri") as int[];
            return (a != null && i < a.Length) ? a[i] : 0;
        }

        void DrawMain()
        {
            GUI.backgroundColor = Color.white;
            if (!Ready())
            {
                GUILayout.Label("还没进游戏，读档后按 F1 刷新。", lbl);
                if (GUILayout.Button("重试连接", btn)) { tDau = null; dau = null; }
                return;
            }

            int[] nat = Get(dau, "nature") as int[];
            int[] att = Get(dau, "inAttri") as int[];
            object coin = Call(tData, "Coin");
            object mood = Call(tDau, "Mood");
            object fame = Call(tDau, "Fame");
            int talent = GetI(dau, "talentPoint");

            GUILayout.Label("体质 " + A(nat, 0) + "   智力 " + A(nat, 1) + "   情感 " + A(nat, 2) + "   想象 " + A(nat, 3), lbl);
            GUILayout.Label("武力 " + A(att, 0) + "   头脑 " + A(att, 1) + "   魅力 " + A(att, 2), lbl);
            GUILayout.Label("金币 " + coin + "     心情 " + mood + "     名望 " + fame + "     天赋 " + talent, lbl);
            GUILayout.Label("行动力 " + GetS(tData, "energy") + "/" + Get(data, "maxEnergy") + "     心情 " + mood + "/" + GetS(tDau, "maxMood"), lbl);
            GUILayout.Label("动力 " + V(dau, "motivation") + "   灵感 " + V(dau, "inspiration") + "   父好感 " + V(dau, "favor") + "   恋爱 " + Call(tDau, "Lover") + "   黑暗 " + Call(tDau, "Darkness"), lbl);

            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(rect.height - 300));

            Sec("精确设置");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 8; i++)
            {
                int k = i;
                if (GUILayout.Button((setTarget == k ? "●" : "") + ExactNames[k], btn, GUILayout.Width(78))) setTarget = k;
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            for (int i = 8; i < 16; i++)
            {
                int k = i;
                if (GUILayout.Button((setTarget == k ? "●" : "") + ExactNames[k], btn, GUILayout.Width(78))) setTarget = k;
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("当前：" + ExactNames[setTarget], lbl, GUILayout.Width(130));
            GUILayout.Label("值", lbl, GUILayout.Width(20));
            setVal = GUILayout.TextField(setVal, GUILayout.Width(120));
            if (GUILayout.Button("设为该值", btn, GUILayout.Width(110))) ApplyExact();
            GUILayout.EndHorizontal();

            Sec("四维");
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                Row(i == 0 ? "体质" : i == 1 ? "智力" : i == 2 ? "情感" : "想象", NatVal(idx).ToString(), v =>
                {
                    int delta = v >= 1000000 ? 9999 - NatVal(idx) : v;
                    if (delta <= 0) return;
                    Call(tDau, "AddNature", idx, delta, true);
                    status = "四维[" + idx + "] +" + delta;
                });
            }

            Sec("三维");
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                Row(i == 0 ? "武力" : i == 1 ? "头脑" : "魅力", AttVal(idx).ToString(), v =>
                {
                    int delta = v >= 1000000 ? 999 - AttVal(idx) : v;
                    if (delta <= 0) return;
                    Call(tDau, "AddInAttri", idx, delta, true);
                    status = "三维[" + idx + "] +" + delta;
                });
            }

            Sec("资源");
            Row("金币", coin == null ? "-" : coin.ToString(), v =>
            {
                int delta = v >= 1000000 ? 1000000 : v;
                AddCoin(delta);
            });
            Row("心情", mood == null ? "-" : mood.ToString(), v =>
            {
                int delta = v >= 1000000 ? 9999 : v;
                Call(tDau, "AddMood", delta);
                status = "心情 +" + delta;
            });
            Row("动力", V(dau, "motivation"), v =>
            {
                int delta = v >= 1000000 ? 9999 : v;
                Call(tDau, "AddMotivation", delta);
                status = "动力 +" + delta;
            });
            Row("灵感", V(dau, "inspiration"), v =>
            {
                int delta = v >= 1000000 ? 9999 : v;
                Call(tDau, "AddInspiration", delta);
                status = "灵感 +" + delta;
            });
            Row("行动力", GetS(tData, "energy") + "/" + Get(data, "maxEnergy"), v =>
            {
                int delta = v >= 1000000 ? 9999 : v;
                Call(tData, "AddEnergy", delta);
                status = "行动力 +" + delta;
            });
            Row("名望", fame == null ? "-" : fame.ToString(), v =>
            {
                int delta = v >= 1000000 ? 9999 : v;
                Call(tDau, "AddFame", delta, true);
                status = "名望 +" + delta;
            });
            Row("天赋点", talent.ToString(), v =>
            {
                int delta = v >= 1000000 ? 999 : v;
                Call(tDau, "AddTalentPoint", delta);
                status = "天赋点 +" + delta;
            });

            Sec("快捷");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("资源全满", btn)) FullResource();
            if (GUILayout.Button("四维全满", btn)) MaxNature();
            if (GUILayout.Button("三维全满", btn)) MaxAttri();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("一键开局状态", btn)) OpenBoost();
            if (GUILayout.Button("物品全满", btn)) AllItems();
            if (GUILayout.Button("存档备份", btn)) BackupSave();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("行动力上限 +10", btn)) { Call(tData, "AddMaxEnergy", 10); status = "行动力上限+10"; }
            if (GUILayout.Button("心情 -50", btn)) { Call(tDau, "AddMood", -50); status = "心情-50"; }
            if (GUILayout.Button("好感度面板 (F9)", btn)) { tab = 2; }
            GUILayout.EndHorizontal();

            if (GUILayout.Button("★ 一键全满（MAX）", btn)) MaxAll();

            Sec("解锁 / 剧情");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("天赋全开", btn)) UnlockTalents();
            if (GUILayout.Button("课程全修", btn)) LearnCourses();
            if (GUILayout.Button("专业分满", btn)) MaxMajorScore();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("战斗全满", btn)) MaxFight();
            if (GUILayout.Button("马场全满", btn)) MaxHorse();
            if (GUILayout.Button("消除烦恼", btn)) ClearWorries();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("成就全开", btn)) UnlockAchievements();
            if (GUILayout.Button("CG/真结局解锁", btn)) UnlockCG();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("农场满级", btn)) FarmMax();
            if (GUILayout.Button("炼金全满", btn)) AlchemyMax();
            if (GUILayout.Button("烹饪全满", btn)) CookingMax();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("书籍全满", btn)) BooksMax();
            if (GUILayout.Button("技能全开", btn)) SkillsAll();
            if (GUILayout.Button("地图全开", btn)) MapsAll();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("信件全开", btn)) LettersAll();
            if (GUILayout.Button("马匹全解锁", btn)) HorsesAll();
            if (GUILayout.Button("治疗病患", btn)) TreatAll();
            GUILayout.EndHorizontal();

            GUILayout.EndScrollView();
            GUILayout.Space(4);
            GUILayout.Label(status, lbl);
            GUILayout.Label("改完去游戏里动一下，面板才会刷新。", lbl);
        }

        static readonly BindingFlags InstF = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        static void SetF(object o, string name, object v)
        {
            if (o == null) return;
            FieldInfo f = o.GetType().GetField(name, InstF);
            if (f != null) { f.SetValue(o, v); return; }
            PropertyInfo p = o.GetType().GetProperty(name, InstF);
            if (p != null && p.CanWrite) p.SetValue(o, v, null);
        }

        System.Collections.Generic.List<object> Npcs()
        {
            System.Collections.Generic.List<object> list = new System.Collections.Generic.List<object>();
            Array people = Get(Get(data, "dataCfg"), "people") as Array;
            if (people == null) return list;
            for (int i = 0; i < people.Length; i++)
            {
                object p = people.GetValue(i);
                if (p == null) continue;
                object isn = Get(p, "isNpc");
                if (!(isn is bool) || !(bool)isn) continue;
                list.Add(p);
            }
            if (list.Count == 0)
            {
                for (int i = 0; i < people.Length; i++)
                {
                    object p = people.GetValue(i);
                    if (p == null) continue;
                    if (string.IsNullOrEmpty(Get(p, "chName") as string)) continue;
                    list.Add(p);
                }
            }
            return list;
        }

        void SetFavor(object p, int v)
        {
            SetF(p, "favor", v);
            SetF(p, "relationLevel", 5);
            status = (Get(p, "chName") as string) + " 好感 → " + v;
        }

        void AllFavor()
        {
            System.Collections.Generic.List<object> npcs = Npcs();
            for (int i = 0; i < npcs.Count; i++) { SetF(npcs[i], "favor", 999); SetF(npcs[i], "relationLevel", 5); }
            status = "全部 " + npcs.Count + " 人好感 → 999";
        }

        void MaxAll()
        {
            int fail = 0;
            System.Action[] fs = new System.Action[] {
                MaxAttri, MaxNature, delegate { AddCoin(100000); }, FullResource, AddTalent, AllItems,
                UnlockTalents, LearnCourses, MaxMajorScore, MaxFight, MaxHorse, ClearWorries,
                UnlockAchievements, UnlockCG, FarmMax, AlchemyMax, CookingMax, BooksMax, SkillsAll,
                MapsAll, LettersAll, HorsesAll, TreatAll, AllFavor, AllLoverStory
            };
            for (int i = 0; i < fs.Length; i++) { try { fs[i](); } catch { fail++; } }
            status = "一键全满完成，失败 " + fail + " 项";
        }

        int GetTurn() { return GetI(data, "turn"); }

        void SetTurn(int v)
        {
            if (v < 0) v = 0;
            SetF(data, "turn", v);
            try { if (tUi != null) Call(tUi, "UpdateTimeUI"); } catch { }
            status = "回合 → " + v;
        }

        int MaxTurn()
        {
            try
            {
                Type tc = FindType("Constant");
                if (tc == null) return 0;
                FieldInfo f = tc.GetField("totalTurn", All);
                if (f == null) return 0;
                object o = f.GetValue(null);
                return o is int ? (int)o : 0;
            }
            catch { return 0; }
        }

        void JumpStage(int s)
        {
            try
            {
                Type tc = FindType("Constant");
                if (tc == null) { status = "找不到 Constant"; return; }
                FieldInfo f1 = tc.GetField("stage1Turn", All), f2 = tc.GetField("stageTurn", All);
                int t1 = f1 != null ? (int)f1.GetValue(null) : 0;
                int t2 = f2 != null ? (int)f2.GetValue(null) : 0;
                int t = s == 1 ? t1 : t1 + t2;
                SetTurn(t);
                status = "已跳到 " + (s == 1 ? "少年期" : "青年期") + "（回合 " + t + "）";
            }
            catch (Exception e) { status = "跳阶段失败：" + e.Message; }
        }

        void HorseRaceWin()
        {
            Type tH = FindType("HorseSys");
            object hs = tH == null ? null : Instan(tH);
            if (hs == null) return;
            System.Collections.IList hh = (Get(hs, "ownHorse") as System.Collections.IList) ?? (Get(hs, "ownHorses") as System.Collections.IList);
            int n = 0;
            if (hh != null)
                foreach (object h in hh)
                {
                    if (h == null) continue;
                    int[] rw = Get(h, "raceWin") as int[];
                    if (rw != null) { for (int i = 0; i < rw.Length; i++) rw[i] = 99; n++; }
                }
            status = "赛马胜场已拉满（" + n + " 匹）";
        }

        void OpenEndingSelection()
        {
            MaxAttri(); MaxNature(); Call(tDau, "AddFame", 9999, true);
            Call(tDau, "AddLover", 9999);
            Type tE = FindType("EndingSys");
            object es = tE == null ? null : Instan(tE);
            if (es == null) { status = "结局系统未就绪"; return; }
            CallInst(tE, es, "ChooseEnding");
            status = "已打开结局选择（会按当前数值判定）";
        }

        string SaveDir()
        {
            return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"AppData\LocalLow\EggHatcher\VolcanoPrincess");
        }

        void CopySlot()
        {
            if (saveSrc == saveDst) { status = "源槽和目标槽相同"; return; }
            try
            {
                string d = SaveDir();
                string a = System.IO.Path.Combine(d, "ArchiveSave_new" + saveSrc + ".sav");
                string b = System.IO.Path.Combine(d, "ArchiveSave_new" + saveDst + ".sav");
                if (!System.IO.File.Exists(a)) { status = "源槽 " + saveSrc + " 没有存档"; return; }
                System.IO.File.Copy(a, b, true);
                string ca = System.IO.Path.Combine(d, "CommonArchive_new" + saveSrc + ".sav");
                string cb = System.IO.Path.Combine(d, "CommonArchive_new" + saveDst + ".sav");
                if (System.IO.File.Exists(ca)) System.IO.File.Copy(ca, cb, true);
                status = "已把槽 " + saveSrc + " 复制到槽 " + saveDst + "（重启游戏后生效）";
            }
            catch (Exception e) { status = "复制存档失败：" + e.Message; }
        }

        void DeleteSlot(int i)
        {
            try
            {
                string d = SaveDir();
                string a = System.IO.Path.Combine(d, "ArchiveSave_new" + i + ".sav");
                string c = System.IO.Path.Combine(d, "CommonArchive_new" + i + ".sav");
                if (System.IO.File.Exists(a)) System.IO.File.Delete(a);
                if (System.IO.File.Exists(c)) System.IO.File.Delete(c);
                status = "槽 " + i + " 已删除";
            }
            catch (Exception e) { status = "删除存档失败：" + e.Message; }
        }

        void ApplyHotkeys()
        {
            for (int i = 0; i < 9; i++)
            {
                KeyCode k;
                if (!Enum.TryParse(hotkeyText[i].Trim(), true, out k))
                {
                    status = "热键 " + (i + 1) + " 无法识别：" + hotkeyText[i];
                    return;
                }
                hotkeys[i] = k;
            }
            status = "热键已应用";
        }

        void DrawRisk()
        {
            GUI.backgroundColor = Color.white;
            GUILayout.Space(4);
            if (!Ready()) { GUILayout.Label("还没进游戏，读档后再开。", lbl); return; }
            GUILayout.Label("以下功能可能影响剧情推进，建议先做「存档备份」。", lbl);

            speedOn = GUILayout.Toggle(speedOn, "游戏加速（Time.timeScale）", tgl);
            if (speedOn)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("1.5x", btn, GUILayout.Width(70))) speedVal = 1.5f;
                if (GUILayout.Button("2x", btn, GUILayout.Width(70))) speedVal = 2f;
                if (GUILayout.Button("3x", btn, GUILayout.Width(70))) speedVal = 3f;
                GUILayout.Label("当前 " + speedVal + "x", lbl, GUILayout.Width(120));
                GUILayout.EndHorizontal();
            }
            if (!speedOn && Time.timeScale != 0f) Time.timeScale = 1f;

            raceWinOn = GUILayout.Toggle(raceWinOn, "赛马必胜（每 2 秒把马匹胜场写满）", tgl);

            turnCtrlOn = GUILayout.Toggle(turnCtrlOn, "回合控制", tgl);
            if (turnCtrlOn)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("当前回合 " + GetTurn() + " / " + MaxTurn(), lbl, GUILayout.Width(200));
                if (GUILayout.Button("回合 -1", btn, GUILayout.Width(90))) SetTurn(Math.Max(0, GetTurn() - 1));
                if (GUILayout.Button("回合 +1", btn, GUILayout.Width(90))) SetTurn(GetTurn() + 1);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("跳到", lbl, GUILayout.Width(40));
                turnText = GUILayout.TextField(turnText, GUILayout.Width(90));
                if (GUILayout.Button("设为该回合", btn, GUILayout.Width(130)))
                {
                    int t;
                    if (int.TryParse(turnText, out t)) SetTurn(t); else status = "输入的不是数字";
                }
                if (GUILayout.Button(turnLockVal >= 0 ? ("解除锁定（锁在 " + turnLockVal + "）") : "锁定当前回合", btn, GUILayout.Width(210)))
                    turnLockVal = turnLockVal >= 0 ? -1 : GetTurn();
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4);
            GUILayout.Label("存档槽（重启游戏后生效）", ttl);
            GUILayout.BeginHorizontal();
            GUILayout.Label("源槽", lbl, GUILayout.Width(40));
            if (GUILayout.Button("-", btn, GUILayout.Width(28))) saveSrc = Math.Max(0, saveSrc - 1);
            GUILayout.Label(saveSrc.ToString(), lbl, GUILayout.Width(24));
            if (GUILayout.Button("+", btn, GUILayout.Width(28))) saveSrc = Math.Min(7, saveSrc + 1);
            GUILayout.Label("目标槽", lbl, GUILayout.Width(56));
            if (GUILayout.Button("-", btn, GUILayout.Width(28))) saveDst = Math.Max(0, saveDst - 1);
            GUILayout.Label(saveDst.ToString(), lbl, GUILayout.Width(24));
            if (GUILayout.Button("+", btn, GUILayout.Width(28))) saveDst = Math.Min(7, saveDst + 1);
            if (GUILayout.Button("复制", btn, GUILayout.Width(60))) CopySlot();
            if (GUILayout.Button("删除目标槽", btn, GUILayout.Width(110))) DeleteSlot(saveDst);
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            hotkeyCustom = GUILayout.Toggle(hotkeyCustom, "自定义热键（开启后生效，关掉用回 F1~F9 默认）", tgl);
            if (hotkeyCustom)
            {
                for (int i = 0; i < 9; i++)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(hotkeyNames[i], lbl, GUILayout.Width(96));
                    hotkeyText[i] = GUILayout.TextField(hotkeyText[i], GUILayout.Width(70));
                    GUILayout.EndHorizontal();
                }
                if (GUILayout.Button("应用热键", btn, GUILayout.Width(120))) ApplyHotkeys();
            }

            GUILayout.Space(8);
            GUILayout.Label("—— 其他风险 ——", ttl);
            stageRiskOn = GUILayout.Toggle(stageRiskOn, "年龄/学年跳转（按回合）", tgl);
            if (stageRiskOn)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("跳到少年期", btn, GUILayout.Width(130))) JumpStage(1);
                if (GUILayout.Button("跳到青年期", btn, GUILayout.Width(130))) JumpStage(2);
                GUILayout.EndHorizontal();
            }
            endingRiskOn = GUILayout.Toggle(endingRiskOn, "指定结局", tgl);
            if (endingRiskOn)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("打开结局选择", btn, GUILayout.Width(140))) OpenEndingSelection();
                GUILayout.Label("按当前数值判定结局", lbl);
                GUILayout.EndHorizontal();
            }
            fightLiveOn = GUILayout.Toggle(fightLiveOn, "战斗实时修改（每 1 秒把战斗属性写满）", tgl);

            GUILayout.Space(6);
            GUILayout.Label(status, lbl);
        }

        void DrawFavor(int id)
        {
            GUI.backgroundColor = Color.white;
            GUILayout.Space(4);
            if (!Ready())
            {
                GUILayout.Label("还没进游戏，读档后再开。", lbl);
               
                return;
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("搜索", lbl, GUILayout.Width(36));
            string nfq = GUILayout.TextField(favorQuery, GUILayout.Width(200));
            if (nfq != favorQuery) { favorQuery = nfq; favorPage = 0; }
            if (GUILayout.Button("清搜索", btn, GUILayout.Width(70))) { favorQuery = ""; favorPage = 0; }
            GUILayout.EndHorizontal();
            System.Collections.Generic.List<object> npcs = Npcs();
            int npcTotal = npcs.Count;
            if (favorQuery.Length > 0)
            {
                System.Collections.Generic.List<object> f = new System.Collections.Generic.List<object>();
                for (int i = 0; i < npcs.Count; i++)
                {
                    string n = Get(npcs[i], "chName") as string;
                    if (n != null && n.IndexOf(favorQuery, StringComparison.OrdinalIgnoreCase) >= 0) f.Add(npcs[i]);
                }
                npcs = f;
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("共 " + npcs.Count + " / " + npcTotal + " 位 NPC", lbl, GUILayout.Width(180));
            if (GUILayout.Button("全体好感 → 999", btn, GUILayout.Width(150))) AllFavor();
            if (GUILayout.Button("恋爱剧情全拉满", btn, GUILayout.Width(150))) AllLoverStory();
            if (GUILayout.Button("重置送礼", btn, GUILayout.Width(100))) ResetGifts();
            GUILayout.EndHorizontal();

            int pages = npcs.Count == 0 ? 1 : (npcs.Count + PageSize - 1) / PageSize;
            if (favorPage >= pages) favorPage = pages - 1;
            if (favorPage < 0) favorPage = 0;
            int start = favorPage * PageSize;
            int end = Math.Min(start + PageSize, npcs.Count);

            for (int i = start; i < end; i++)
            {
                object p = npcs[i];
                string nm = Get(p, "chName") as string;
                int fav = GetI(p, "favor");
                int rel = GetI(p, "relationLevel");
                GUILayout.BeginHorizontal();
                GUILayout.Label((nm ?? "?") + "   好感 " + fav + "   关系Lv " + rel, lbl, GUILayout.Width(230));
                if (GUILayout.Button("+10", btn, GUILayout.Width(46))) SetFavor(p, fav + 10);
                if (GUILayout.Button("+100", btn, GUILayout.Width(52))) SetFavor(p, fav + 100);
                if (GUILayout.Button("设999", btn, GUILayout.Width(54))) SetFavor(p, 999);
                if (GUILayout.Button("剧情全开", btn, GUILayout.Width(70))) SetNpcStory(p);
                if (GUILayout.Button("恋爱9999", btn, GUILayout.Width(74))) SetNpcLoverMax(p);
                if (GUILayout.Button("送礼重置", btn, GUILayout.Width(70))) ResetNpcGift(p);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("上一页", btn, GUILayout.Width(90))) favorPage--;
            GUILayout.Label(" " + (favorPage + 1) + " / " + pages + " ", lbl, GUILayout.Width(90));
            if (GUILayout.Button("下一页", btn, GUILayout.Width(90))) favorPage++;
            GUILayout.EndHorizontal();
            GUILayout.Label(status, lbl);
           
        }

        static string V(object o, string name)
        {
            object v = Get(o, name);
            return v == null ? "-" : v.ToString();
        }

        static string A(int[] a, int i)
        {
            return (a != null && i < a.Length) ? a[i].ToString() : "-";
        }
    }
}
