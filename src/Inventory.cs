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

        class Entry
        {
            public object value;
            public int id,type,ui;
            public string name,search;
            public bool Furniture { get {return type==38;} }
            public string Key { get {return type+"/"+id;} }
        }
        struct Edit { public int before,after; }
        readonly Dictionary<string,List<Edit>> undo=new Dictionary<string,List<Edit>>();
        List<Entry> catalog,filtered;
        List<int> categories;
        int category=-1,catPage,page,favorPage;
        string query="",favorQuery="",batch="999",lastQuery;
        int lastCategory;
        static string NameOf(object x) { return (Get(x,"chName") as string)??""; }
        List<Entry> Entries()
        {
            if(catalog!=null) return catalog;
            var list=new List<Entry>();
            categories=new List<int>();
            Array items=Get(cfg,"items") as Array;
            if(items==null) throw new Exception("物品表未就绪");
            for(int i=0;i<items.Length;i++) {
                object it=items.GetValue(i);
                string name=NameOf(it);
                if(string.IsNullOrWhiteSpace(name)) continue;
                int id=GetI(it,"index"), type=GetI(it,"type");
                if(id!=i) continue;
                list.Add(new Entry{value=it,id=id,type=type,name=name,ui=GetI(it,"uiType"),
                    search=name+" "+id+" "+CatName(type)+" "+Get(it,"des")});
                if(!categories.Contains(type)) categories.Add(type);
            }
            categories.Sort(); lastQuery=null;
            return catalog=list;
        }
        List<Entry> Results()
        {
            List<Entry> list=Entries();
            if(lastQuery!=query || lastCategory!=category) {
                lastQuery=query; lastCategory=category; page=0;
                filtered=list.FindAll(e=>(category<0 || category==e.type) && e.search.IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0);
            }
            return filtered;
        }
        int CountOf(Entry e)
        {
            if(e.Furniture) return ((IList)Get(item,"ownFurnitures")).Contains(e.id)?1:0;
            var dict=(IDictionary)bag;
            return dict.Contains(e.id)?(int)dict[e.id]:0;
        }
        bool SetCount(Entry e,int target,bool remember=true)
        {
            Limit(target);
            int before=CountOf(e);
            if(e.Furniture && target>0) target=1;
            if(before==target) return false;
            if(e.Furniture) {
                if(target==1) CallInst(tItem,item,"AddFurniture",e.value);
                else {
                    var owned=(IList)Get(item,"ownFurnitures");
                    while(owned.Contains(e.id)) owned.Remove(e.id);
                }
            } else {
                // Keep equipment in the bag rather than auto-equipping and replacing a worn item.
                Call(tItem,"AddItem",e.id,checked(target-before),false,false);
            }
            if(CountOf(e)!=target) throw new Exception(e.name+" 数量与目标不符");
            if(remember) {
                List<Edit> edits;
                if(!undo.TryGetValue(e.Key,out edits)) undo[e.Key]=edits=new List<Edit>();
                if(edits.Count>0 && edits[edits.Count-1].after!=before) edits.Clear();
                if(edits.Count>=20) edits.RemoveAt(0);
                edits.Add(new Edit{before=before,after=target});
            }
            return true;
        }
        void UndoItem(Entry e)
        {
            List<Edit> edits;
            if(!undo.TryGetValue(e.Key,out edits) || edits.Count==0) throw new Exception("无可撤销记录");
            Edit change=edits[edits.Count-1];
            if(CountOf(e)!=change.after) { undo.Remove(e.Key); throw new Exception("持有量已经变化，已取消撤销"); }
            SetCount(e,change.before,false);
            edits.RemoveAt(edits.Count-1);
            if(edits.Count==0) undo.Remove(e.Key);
            status=e.name+"  已恢复到 "+change.before;
        }
        void Batch(List<Entry> list,int amount,bool add)
        {
            int ok=0,skip=0,fail=0;
            foreach(Entry e in list) {
                try {
                    if(SetCount(e,add?checked(CountOf(e)+amount):amount)) ok++; else skip++;
                } catch(Exception ex) { fail++; Logger.LogWarning(e.Key+" "+ex); }
            }
            status="已修改 "+ok+" 种  ·  未变化 "+skip+" 种  ·  异常 "+fail+" 种";
            if(fail!=0) throw new Exception(status);
        }
        void AllItems()
        {
            Batch(Entries(),999,true);
            Type t=FindType("CollectSys");
            bool[] clothes=Get(Instan(t),"clothesUnlocked") as bool[];
            if(clothes==null) throw new Exception(status+" · 未找到服装表");
            for(int i=0;i<clothes.Length;i++) clothes[i]=true;
        }
        void AskPack() { Ask("全部物品 +999，补齐家具并解锁服装。奖励不可撤销。",AllItems); }
        void ChangeItem(Entry e,int action)
        {
            int before=CountOf(e);
            Action apply=delegate {
                if(before!=CountOf(e)) throw new Exception("数量已变化，请重试");
                if(action==7) { UndoItem(e); return; }
                int target=action==8?0:action==6?Math.Max(1,checked(before*2)):
                    Math.Max(0,checked(before+new[]{1,10,100,1000,10000,-10000}[action]));
                SetCount(e,target);
                status=e.name+"  ·  持有 "+CountOf(e);
            };
            if(e.Furniture) Ask(e.name+"  ·  更改家具归属，已触发的属性奖励不会撤回。",apply);
            else if(action==5 || action==8) Ask(e.name+"  ·  "+(action==8?"清零":"减少 1 万，最低为 0")+"？",apply);
            else Run(apply);
        }


    }
}
