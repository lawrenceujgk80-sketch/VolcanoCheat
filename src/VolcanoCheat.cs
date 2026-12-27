using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using UnityEngine;
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]
namespace VPCheat
{
    [BepInPlugin("local.lead.vpcheat", "VolcanoCheat", "1.0.1")]
    public partial class Plugin : BaseUnityPlugin
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        const BindingFlags Inst = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        bool show=true, ready, speedOn, fightLiveOn, protectedOnce, typing, clearFocus;
        int turnLockVal=-1, tab, saveSrc, saveDst=1, speedIndex=1;
        float uiScale=1f, priorSpeed, appliedSpeed, nextTick;
        readonly float[] speeds={1.5f,2f,3f};
        string status="选择一项属性即可调整数值", prompt="", version;
        Action pending;
        Type tDau,tData,tItem,tUi;
        object dau,data,item,cfg,bag,natures;
        readonly string[] keyTitles={"显示 / 隐藏","打开物品","打开好感","三维 999","四维 9999","金币 +10万","补充资源","天赋 +100","全物品包"};
        readonly string[] defaults={"F1","F8","F9","F2","F3","F4","F5","F6","F7"};
        string[] keyText;
        KeyCode[] keys;
        BepInEx.Configuration.ConfigEntry<string> keySetting;
        BepInEx.Configuration.ConfigEntry<int> scaleSetting,speedSetting,srcSetting,dstSetting;

        static KeyCode[] ParseKeys(string[] text)
        {
            if(text.Length!=9) throw new Exception("请填写全部九个快捷键");
            KeyCode[] a=new KeyCode[9];
            for(int i=0;i<a.Length;i++) {
                KeyCode k;
                string name=text[i].Trim();
                if(!Enum.TryParse(name,true,out k) || k==KeyCode.None || !Enum.IsDefined(typeof(KeyCode),k)
                    || !string.Equals(name,k.ToString(),StringComparison.OrdinalIgnoreCase)
                    || k>=KeyCode.Mouse0 || k==KeyCode.Escape)
                    throw new Exception("第 "+(i+1)+" 项不是可用键名");
                if(Array.IndexOf(a,k)>=0) throw new Exception("快捷键重复  "+k);
                a[i]=k;
            }
            return a;
        }
        string Key(int i) { return keys[i].ToString(); }
        void ApplyKeys()
        {
            KeyCode[] a=ParseKeys(keyText);
            string[] names=Array.ConvertAll(a,k=>k.ToString());
            keySetting.Value=string.Join(",",names);
            keys=a; keyText=names; status="快捷键已保存";
        }
        void Awake()
        {
            version=Application.version;
            keySetting=Config.Bind("Panel","Keys",string.Join(",",defaults));
            scaleSetting=Config.Bind("Panel","Scale",100);
            speedSetting=Config.Bind("Panel","Speed",1);
            srcSetting=Config.Bind("Panel","Source",0);
            dstSetting=Config.Bind("Panel","Destination",1);
            uiScale=Mathf.Clamp(scaleSetting.Value,60,135)/100f;
            speedIndex=Mathf.Clamp(speedSetting.Value,0,2);
            saveSrc=Mathf.Clamp(srcSetting.Value,0,SlotCount-1); saveDst=Mathf.Clamp(dstSetting.Value,0,SlotCount-1);
            keyText=keySetting.Value.Split(',');
            try { keys=ParseKeys(keyText); }
            catch(Exception e) { Logger.LogWarning(e); keyText=(string[])defaults.Clone(); keys=ParseKeys(keyText); status="键位配置异常，暂用默认键"; }
            tDau=FindType("DauSys"); tData=FindType("DataSys"); tItem=FindType("ItemSys"); tUi=FindType("UiSys");
            // The verified 2.03.10 build reports the Unity product version "1.0".
            if(tData!=null && tData.Module.ModuleVersionId==new Guid("6e0767fc-cb77-481b-8660-0110647d5aa1"))
                version="2.03.10";
            else if(version=="1.0") version="未知构建";
            Logger.LogInfo("VolcanoCheat 1.0.1 / "+version);
            if(!Compatible) Logger.LogWarning("Expected 2.03.10, found "+version);
        }
        bool Compatible { get { return (version??"").TrimStart('v','V')=="2.03.10"; } }
        void Error(Exception e)
        {
            status="未完成 · "+e.Message;
            Logger.LogWarning(e);
        }
        void Guard(Action a) { try { a(); } catch(Exception e) { Error(e); } }
        void Run(Action a)
        {
            Guard(delegate {
                if(!ready) throw new Exception("请先进入游戏并读档");
                if(!protectedOnce) {
                    if(Directory.Exists(SaveDir) && Files(SaveDir).Count>0) Backup("首次修改");
                    protectedOnce=true;
                }
                a();
            });
        }
        void Ask(string label,Action a,bool game=true)
        {
            prompt=label;
            pending=delegate { if(game) Run(a); else Guard(a); };
        }
        void StopLive()
        {
            if(speedOn && Time.timeScale==appliedSpeed) Time.timeScale=priorSpeed;
            speedOn=fightLiveOn=false; turnLockVal=-1;
        }
        void ToggleSpeed()
        {
            if(speedOn) { if(Time.timeScale==appliedSpeed) Time.timeScale=priorSpeed; speedOn=false; }
            else if(Time.timeScale>0) {
                priorSpeed=Time.timeScale;
                Time.timeScale=appliedSpeed=speeds[speedIndex]; speedOn=true;
            } else status="请先解除游戏暂停";
        }
        void OnDisable() { StopLive(); pending=null; }
        void OnDestroy()
        {
            StopLive();
            foreach(var entry in _tiles.Values) Destroy(entry.normal.background);
            foreach(var tex in _icons.Values) Destroy(tex);
            if(font!=null) Destroy(font);
        }
        bool atTitle;
        Transform title;
        void Refresh()
        {
            object d=tData==null?null:Instan(tData), a=tDau==null?null:Instan(tDau), it=tItem==null?null:Instan(tItem);
            object c=Get(d,"dataCfg"), b=Get(it,"ownItems"), n=Get(a,"nature");
            // UiSys.OpenTitleWnd controls the title child of uiTrans[49].
            if(title==null && tUi!=null) {
                var nodes=Get(Instan(tUi),"uiTrans") as Transform[];
                if(nodes!=null && nodes.Length>49 && nodes[49]!=null) title=nodes[49].Find("title");
            }
            bool menu=title!=null && title.gameObject.activeInHierarchy;
            if(d!=data || a!=dau || it!=item || cfg!=c || bag!=b || natures!=n || menu!=atTitle) {
                atTitle=menu;
                StopLive(); pending=null; undo.Clear(); catalog=null; protectedOnce=false; ready=false;
                data=d; dau=a; item=it; cfg=c; bag=b; natures=n;
            }
            ready=title!=null && !atTitle && cfg!=null && n is int[] && ((int[])n).Length>=4 && Get(dau,"inAttri") is int[] && ((int[])Get(dau,"inAttri")).Length>=3 && bag!=null;
        }
        void Switch(int i) { tab=i; show=true; typing=false; clearFocus=true; if(i==4) Guard(Scan); }
        void Hide() { show=false; pending=null; typing=false; clearFocus=true; }
        void Shortcut(int i)
        {
            if(i==0) { if(show) Hide(); else show=true; return; }
            if(i==1 || i==2) { Switch(i); return; }
            if(i==3) Run(MaxAttri);
            if(i==4) Run(MaxNature);
            if(i==5) Run(delegate { AddCoin(100000); });
            if(i==6) Run(FullResource);
            if(i==7) Run(AddTalent);
            if(i==8 && ready) { Switch(1); AskPack(); }
        }
        void Update()
        {
            try {
                Refresh();
                if(pending!=null) { if(Input.GetKeyDown(KeyCode.Escape)) pending=null; return; }
                for(int i=0;i<keys.Length;i++)
                    if((!typing || i==0) && Input.GetKeyDown(keys[i])) { Shortcut(i); break; }
                if(!ready || pending!=null || Time.unscaledTime<nextTick) return;
                nextTick=Time.unscaledTime+.5f;
                string message=status;
                if(turnLockVal>=0 && GetTurn()!=turnLockVal) SetTurn(turnLockVal);
                if(fightLiveOn) BoostFight();
                status=message;
            } catch(Exception e) { StopLive(); Error(e); }
        }



    }
}
