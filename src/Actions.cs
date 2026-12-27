using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using UnityEngine;

namespace VPCheat
{
    public partial class Plugin
    {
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
            if (!(v is int)) throw new MissingFieldException(name);
            return (int)v;
        }

        static object GetS(Type t, string name)
        {
            if (t == null) return null;
            FieldInfo f = t.GetField(name, All);
            return f == null ? null : f.GetValue(null);
        }


        static object Call(Type type,string name,params object[] args)
        {
            return InvokeGame(type,null,name,args);
        }
        static object CallInst(Type type,object target,string name,params object[] args)
        {
            if(target==null) throw new Exception(name+" 未就绪");
            return InvokeGame(type,target,name,args);
        }
        static object InvokeGame(Type type,object target,string name,object[] args)
        {
            if(type==null) throw new MissingMethodException(name);
            foreach(MethodInfo m in type.GetMethods(target==null?All:Inst))
            {
                if(m.Name!=name || m.ContainsGenericParameters) continue;
                ParameterInfo[] ps=m.GetParameters();
                if(ps.Length!=args.Length) continue;
                bool valid=true;
                for(int i=0;i<ps.Length;i++)
                    if(args[i]==null?ps[i].ParameterType.IsValueType:!ps[i].ParameterType.IsInstanceOfType(args[i])) {valid=false;break;}
                if(!valid) continue;
                try { return m.Invoke(target,args); }
                catch(TargetInvocationException e) { throw new Exception(type.Name+"."+name+" · "+e.GetBaseException().Message,e); }
            }
            throw new MissingMethodException(type.Name,name);
        }
        static void ClearFlags(object p,string field)
        {
            Array a=Get(p,field) as Array;
            if(a!=null) Array.Clear(a,0,a.Length);
        }
        static int Limit(int v)
        {
            if(v<0 || v>99999999) throw new Exception("请输入 0 到 99999999 的整数");
            return v;
        }
        static int ReadNumber(string text)
        {
            int n;
            if(!int.TryParse(text,out n)) throw new Exception("请输入整数");
            return Limit(n);
        }
        int Value(int t)
        {
            if(t<4) return ((int[])Get(dau,"nature"))[t];
            if(t<7) return ((int[])Get(dau,"inAttri"))[t-4];
            switch(t) {
                case 7:return (int)Call(tData,"Coin");
                case 8:return (int)Call(tDau,"Mood");
                case 9:return GetI(dau,"motivation");
                case 10:return GetI(dau,"inspiration");
                case 11:return (int)GetS(tData,"energy");
                case 12:return (int)Call(tDau,"Fame");
                case 13:return GetI(dau,"talentPoint");
                case 14:return (int)Call(tDau,"Darkness");
                default:return GetI(dau,"favor");
            }
        }
        void Exact(int t,int n)
        {
            int delta=checked(Limit(n)-Value(t));
            if(delta!=0) {
                if(t<4) {
                    Call(tDau,"AddNature",t,delta,true);
                    // Upset scales gains. Finish the exact edit only when the game applied its modifier.
                    if(Value(t)!=n && Equals(GetS(tDau,"upset"),true)) ((int[])Get(dau,"nature"))[t]=n;
                }
                else if(t<7) Call(tDau,"AddInAttri",t-4,delta,true);
                else switch(t) {
                    case 7:Call(tData,"AddCoin",Enum.Parse(FindType("BillType"),"otherIncome"),delta,true,false);break;
                    case 8:Call(tDau,"AddMood",delta);break;
                    case 9:Call(tDau,"AddMotivation",delta);break;
                    case 10:Call(tDau,"AddInspiration",delta);break;
                    case 11:Call(tData,"AddEnergy",delta);break;
                    case 12:Call(tDau,"AddFame",delta,true);break;
                    case 13:Call(tDau,"AddTalentPoint",delta);break;
                    case 14:Call(tDau,"AddDarkness",delta);break;
                    case 15:CallInst(tDau,dau,"AddFavor",delta);break;
                }
            }
            int actual=Value(t);
            status=ExactNames[t]+"  →  "+actual+(actual==n?"":"  ·  目标 "+n+"，以游戏实际值为准");
            if(t<7 && actual!=n) throw new Exception(status);
        }
        void Add(int t,int delta) { Exact(t,Math.Max(0,checked(Value(t)+delta))); }
        void MaxNature() { for(int i=0;i<4;i++) Exact(i,9999); status="四维已设为 9999"; }
        void MaxAttri() { for(int i=4;i<7;i++) Exact(i,999); status="三维已设为 999"; }
        void AddCoin(int n) { Add(7,n); }
        void AddTalent() { Add(13,100); }
        void AddFame() { Add(12,9999); }
        void ExtraEnergy(int n)
        {
            Limit(checked(GetI(data,"maxEnergy")+n));
            Call(tData,"AddMaxEnergy",n);
        }
        void FullResource()
        {
            AddCoin(999999); ExtraEnergy(999);
            for(int i=8;i<=10;i++) Add(i,999);
            status="已补充金币、行动力上限、心情、动力与灵感";
        }
        void BoostFight()
        {
            object f=Call(FindType("FightSys"),"FightNpc","dau");
            if(f==null) throw new Exception("战斗系统未就绪");
            int[] values=(int[])Get(f,"extraFightAttri");
            int[] goals={99999,9999,9999,80,80};
            string[] names={"hp","atk","def","avoid","cri"};
            for(int i=0;i<names.Length;i++) {
                object key=Enum.Parse(FindType("FightAttri"),names[i]);
                int n=values[Convert.ToInt32(key)];
                if(n<goals[i]) CallInst(f.GetType(),f,"AddFightAttri",key,checked(goals[i]-n),true);
            }
            status="战斗属性已补足";
        }


        void OpenBoost()
        {
            AddCoin(100000);
            for(int i=8;i<=11;i++) Add(i,9999);
            status = "已补充开局金币与资源";
        }

        void UnlockTalents()
        {
            bool[] o = Get(dau, "talentLevelOpen") as bool[];
            if (o != null) for (int i = 0; i < o.Length; i++) o[i] = true;
            Array ts = Get(Get(data, "dataCfg"), "talents") as Array;
            if(ts==null || o==null) throw new Exception("天赋未就绪");
            for (int i = 0; i < ts.Length; i++)
                {
                    object t = ts.GetValue(i);
                    if (t == null) continue;
                    SetF(t, "level", GetI(t, "maxLevel"));
                }
            Add(13,999);
            status = "天赋全开";
        }

        void LearnCourses()
        {
            Type tC = FindType("CourseSys");
            object cs = tC == null ? null : Instan(tC);
            if (cs == null) throw new Exception("课程系统未就绪");
            System.Collections.IDictionary dic = Get(Get(data, "dataCfg"), "courseDic") as System.Collections.IDictionary;
            if (dic == null) throw new Exception("找不到课程表");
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
            CallInst(tC, cs, "StartUpdatePlanUi");
            status = "课程修完 " + n + " 门";
        }

        void MaxMajorScore()
        {
            Type tN = FindType("NpcSys");
            object npc = tN == null ? null : Call(tN, "GetNpc", "dau");
            int[] ms = Get(npc, "majorScore") as int[];
            if (ms == null) throw new Exception("找不到专业分");
            for (int i = 0; i < ms.Length; i++) ms[i] = 999;
            status = "专业分全满";
        }

        void MaxFight()
        {
            Type tF = FindType("FightSys");
            object fn = tF == null ? null : Call(tF, "FightNpc", "dau");
            if (fn == null) throw new Exception("战斗系统未就绪");
            Type tA = FindType("FightAttri");
            if (tA == null) throw new Exception("找不到 FightAttri");
            int[] values=(int[])Get(fn,"extraFightAttri");
            int[] gains={99999,9999,9999,80,80};
            string[] names={"hp","atk","def","avoid","cri"};
            for(int i=0;i<names.Length;i++) {
                object key=Enum.Parse(tA,names[i]);
                Limit(checked(values[Convert.ToInt32(key)]+gains[i]));
                CallInst(fn.GetType(),fn,"AddFightAttri",key,gains[i],true);
            }
            status = "已增加战斗属性";
        }

        void MaxHorse()
        {
            Type tH = FindType("HorseSys");
            object hs = tH == null ? null : Instan(tH);
            if (hs == null) throw new Exception("马场未就绪");
            System.Collections.IList hh = (Get(hs, "ownHorse") as System.Collections.IList) ?? (Get(hs, "ownHorses") as System.Collections.IList);
            int n = 0;
            if(hh==null) throw new Exception("马场未就绪");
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
            if(st==null) throw new Exception("状态未就绪");
            st.Clear();
            Add(8,999);
            status = "烦恼已清空";
        }

        void UnlockAchievements()
        {
            Type tC = FindType("CollectSys");
            object cs = tC == null ? null : Instan(tC);
            Array ach = Get(Get(data, "dataCfg"), "achievements") as Array;
            if (cs == null || ach == null) throw new Exception("成就系统未就绪");
            for (int i = 0; i < ach.Length; i++) CallInst(tC, cs, "DoneAchievement", i);
            status = "成就全解锁 " + ach.Length;
        }

        void UnlockCG()
        {
            PlayerPrefs.SetInt("openTrueEnd", 1);
            status = "已开启真结局标记";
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
            Limit(checked(GetI(dau,"lover")+9999)); Call(tDau, "AddLover", 9999);
            status = "全体恋爱 9999，剧情全开";
        }

        void ResetGifts()
        {
            System.Collections.Generic.List<object> npcs = Npcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                ClearFlags(npcs[i],"sendGiftBools");
                ClearFlags(npcs[i],"haveSentFavItems");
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
            ClearFlags(p,"sendGiftBools");
            ClearFlags(p,"haveSentFavItems");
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
            int[] a = GetS(tItem, "alchemyNumByLevels") as int[];
            if (a == null) throw new Exception("找不到炼金数据");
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
            if (r == null || items == null) throw new Exception("食谱未就绪");
            {
                for (int i = 0; i < items.Length; i++)
                {
                    object it = items.GetValue(i);
                    if (it == null || GetI(it, "type") != 30) continue;
                    int idx;
                    if (int.TryParse(Get(it,"data") as string,out idx) && !r.Contains(idx)) { Call(tItem,"AddRecipe",idx); n++; }
                }
            }
            status = "烹饪满级，食谱 +" + n;
        }

        void BooksMax()
        {
            Array books = Get(Get(data, "dataCfg"), "books") as Array;
            int n = 0;
            if(books==null) throw new Exception("books 未就绪");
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
            if (fn == null) throw new Exception("战斗系统未就绪");
            Array skills = Get(Get(data, "dataCfg"), "skills") as Array;
            int n = 0;
            if(skills==null) throw new Exception("skills 未就绪");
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
            if(mps==null) throw new Exception("mps 未就绪");
            for (int i = 0; i < mps.Length; i++)
                {
                    object mp = mps.GetValue(i);
                    if (mp == null) continue;
                    SetF(mp, "finished", true);
                    n++;
                }
            if(maps==null) throw new Exception("maps 未就绪");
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
            if (chat == null) throw new Exception("聊天系统未就绪");
            object q = Get(chat, "letters");
            Array ls = Get(Get(data, "dataCfg"), "npcLetters") as Array;
            if (q == null || ls == null) throw new Exception("找不到信件数据");
            MethodInfo enq = q.GetType().GetMethod("Enqueue");
            int n = 0;
            if(enq==null) throw new Exception("enq 未就绪");
            for (int i = 0; i < ls.Length; i++)
                {
                    object l = ls.GetValue(i);
                    if (l == null) continue;
                    enq.Invoke(q, new object[] { l }); n++;
                }
            CallInst(tChat, chat, "TurnUpdateLetterBtnUi");
            status = "信件 +" + n;
        }

        void HorsesAll()
        {
            Type tH = FindType("HorseSys");
            object hs = tH == null ? null : Instan(tH);
            if (hs == null) throw new Exception("马场未就绪");
            System.Collections.IList hh = (Get(hs, "ownHorse") as System.Collections.IList) ?? (Get(hs, "ownHorses") as System.Collections.IList);
            if (hh == null) throw new Exception("找不到马列表");
            object cfg = Get(data, "dataCfg");
            Array cfgHorses = Get(cfg, "horses") as Array;
            string[] names = Get(cfg, "horseNames") as string[];
            int added = 0;
            if(cfgHorses==null) throw new Exception("cfgHorses 未就绪");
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
            if(st==null) throw new Exception("状态未就绪");
            st.Clear();
            Limit(checked((int)GetS(tDau,"patient")+999)); Call(tDau, "AddPatient", 999);
            status = "已清除状态并增加病患计数";
        }

        // ---------- 精确设置 ----------
        static readonly string[] ExactNames = { "体质", "智力", "情感", "想象", "武力", "头脑", "魅力", "金币", "心情", "动力", "灵感", "行动力", "名望", "天赋点", "黑暗", "父好感" };
        int setTarget = 0;
        string setVal = "100";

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

        static readonly BindingFlags InstF = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        static void SetF(object o, string name, object v)
        {
            if (o == null) throw new Exception("未就绪 "+name);
            FieldInfo f = o.GetType().GetField(name, InstF);
            if (f != null) { f.SetValue(o, v); return; }
            PropertyInfo p = o.GetType().GetProperty(name, InstF);
            if (p != null && p.CanWrite) p.SetValue(o, v, null);
            else throw new MissingFieldException(name);
        }

        System.Collections.Generic.List<object> Npcs()
        {
            System.Collections.Generic.List<object> list = new System.Collections.Generic.List<object>();
            Array people = Get(Get(data, "dataCfg"), "people") as Array;
            if (people == null) throw new Exception("角色未就绪");
            for (int i = 0; i < people.Length; i++)
            {
                object p = people.GetValue(i);
                if (p == null) continue;
                object isn = Get(p, "isNpc");
                if (!(isn is bool) || !(bool)isn) continue;
                list.Add(p);
            }
            return list;
        }

        void SetFavor(object p,int v)
        {
            Limit(v);
            int delta=checked(v-GetI(p,"favor"));
            if(delta!=0) CallInst(p.GetType(),p,"AddFavor",delta,false,false);
            status=NameOf(p)+"  好感 "+GetI(p,"favor");
        }

        void AllFavor()
        {
            List<object> list=Npcs();
            int ok=0;
            foreach(object p in list) {
                try { SetFavor(p,999); if(GetI(p,"favor")==999) ok++; }
                catch(Exception e) { Logger.LogWarning(e); }
            }
            status="好感达到 999 的角色  "+ok+" / "+list.Count;
            if(ok<list.Count) throw new Exception(status);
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
            for (int i = 0; i < fs.Length; i++) { try { fs[i](); } catch(Exception e) { Logger.LogWarning(e); fail++; } }
            status = "综合强化结束，出现异常的步骤 " + fail + " 项";
        }


        int GetTurn() { return GetI(data,"turn"); }
        int MaxTurn() { return (int)GetS(FindType("Constant"),"totalTurn"); }
        void SetTurn(int n)
        {
            if(n<0 || n>MaxTurn()) throw new Exception("回合范围为 0 至 "+MaxTurn());
            SetF(data,"turn",n);
            Call(tUi,"UpdateTimeUI");
            status="当前回合  "+GetTurn();
        }
        void JumpStage(int stage)
        {
            Type t=FindType("Constant");
            SetTurn(checked((int)GetS(t,"stage1Turn")+(stage==1?0:(int)GetS(t,"stageTurn"))));
        }
        void OpenEndingSelection()
        {

            Type tE = FindType("EndingSys");
            object es = tE == null ? null : Instan(tE);
            if (es == null) throw new Exception("结局系统未就绪");
            MaxAttri(); MaxNature(); AddFame(); Limit(checked(GetI(dau,"lover")+9999)); Call(tDau, "AddLover", 9999);
            CallInst(tE, es, "ChooseEnding");
            status = "已打开结局选择（会按当前数值判定）";
        }

    }
}
