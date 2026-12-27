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

        readonly string[] tabs={"养成","物品","好感","进阶","存档","设置"};
        readonly int[] icons={5,1,2,6,4,3};
        string turnText="1";
        void DrawWindow(int id)
        {
            _hint="";
            Tile(0,0,W,H,Dark); Tile(2,2,W-4,H-4,Paper);
            Tile(2,2,W-4,80,Dark);
            Tile(2,76,W-4,7,Dark); Tile(2,82,W-4,2,0xD28B50);
            Tile(22,16,50,50,0x91472E,0xCC8850); Glyph(29,22,36,0,0xFFDA91);
            Txt(87,10,218,36,"火山的女儿",24,0xFFF1D7,0,true);
            Txt(89,44,234,22,"V O L C A N O   /   v1.0.1",12,0xF1C594);
            Glyph(313,9,62,15,0xCA8055); Glyph(369,9,62,16,0xCA8055);
            Glyph(425,9,62,17,0xCA8055);
            if(clearFocus) { GUIUtility.keyboardControl=0; clearFocus=false; }
            if(ready) {
                Txt(520,13,108,23,"当前回合",13,0xF4C6A0,1);
                Txt(520,34,108,32,GetTurn().ToString(),21,0xFFF1D7,1,true);
            } else Txt(520,20,108,40,"等待读档",15,0xFFF1D7,1);
            Tile(641,20,1,42,0x995945);
            Txt(652,13,107,23,Compatible?"游戏版本":"版本待核对",13,0xF4C6A0,1);
            Txt(652,36,107,28,version,16,0xFFF1D7,1,true);
            if(pending==null) {
                Tile(769,23,36,36,Hover(769,23,36,36)?0xA9593F:0x81402E);
                Glyph(777,31,20,9,0xFFE6C7);
                if(Hit(769,23,36,36,true)) Hide();
                for(int i=0;i<6;i++)
                    if(Btn(18+132*i,94,130,40,tabs[i],tab==i?SelectedTab:Tab,true,icons[i])) Switch(i);
                Tile(18,136,792,1,Rim);
                if(!ready && tab<4) {
                    Tile(20,154,788,510,Card,Rim);
                    Glyph(382,300,64,0,Gold); Txt(44,383,740,36,"进入游戏并读档后，即可编辑角色",20,Dark,1,true);
                    Txt(44,431,740,25,"存档管理与快捷键设置仍然可用",14,Muted,1);
                } else {
                    try {
                        switch(tab) {
                            case 0:Home();break;
                            case 1:Items();break;
                            case 2:Friends();break;
                            case 3:Advanced();break;
                            case 4:SavePage();break;
                            case 5:Settings();break;
                        }
                    } catch(Exception ex) {
                        status="页面数据不可用 · "+ex.Message;
                        Txt(60,606,708,48,status,14,Rose,1,false,true);
                    }
                }
            } else {
                Tile(128,203,572,318,Card,Rim);
                Glyph(390,228,48,12,Gold);
                Txt(144,281,540,38,"确认这次修改？",22,Dark,1,true);
                Txt(163,325,502,72,prompt,16,Text,1,false,true);
                Txt(160,405,508,24,"Esc 取消  ·  修改可能触发不可逆的游戏事件",13,Muted,1);
                Action action=pending;
                if(Btn(222,450,180,44,"取消")) pending=null;
                if(Btn(426,450,180,44,"确认执行",Go)) { pending=null; action(); }
            }
            Tile(20,678,788,1,Rim);
            Glyph(23,691,17,12,Gold);
            Txt(49,681,588,36,string.IsNullOrEmpty(_hint)?status:_hint,13,Dark);
            Txt(642,681,162,36,(turnLockVal>=0?"锁回合  ":"")+(speedOn?speeds[speedIndex]+"×  ":"")+(fightLiveOn?"战斗  ":"")+Key(0)+"  收起",13,Sea,2,true);
            typing=(GUI.GetNameOfFocusedControl()??"").StartsWith("VP.",StringComparison.Ordinal);
            DragTitle();
        }
        void Title(int x,int y,int w,string heading,string sub="")
        {
            Tile(x,y+7,4,16,Gold);
            Txt(x+13,y,w-13,30,heading,17,Dark,0,true);
            Txt(x+w/2,y,w/2,30,sub,13,Muted,2);
        }
        void Pager(int x,int y,int w,int count,int size,ref int number,string unit="项")
        {
            int pages=Math.Max(1,(count+size-1)/size);
            number=Math.Min(pages-1,Math.Max(0,number));
            Txt(x,y,w-164,30,"共 "+count+" "+unit,13,Muted);
            if(Btn(x+w-150,y,34,30,"",Plain,number>0,10)) number--;
            Txt(x+w-116,y,82,30,(number+1)+" / "+pages,14,Text,1,true);
            if(Btn(x+w-34,y,34,30,"",Plain,number+1<pages,11)) number++;
        }
        void Home()
        {
            Title(22,149,784,"女儿的成长记录","点选卡片调整数值");
            for(int i=0;i<16;i++) {
                int x=20+i%4*199,y=190+i/4*66;
                bool chosen=setTarget==i;
                Tile(x,y,191,59,chosen?0xFCE2BD:Hover(x,y,191,59)?0xFFF2DA:Card,chosen?Gold:Rim);
                int accent=i<4?Gold:i<7?0x8A5741:Sea;
                Glyph(x+12,y+20,19,i<4?14:i<7?5:12,accent);
                Txt(x+39,y,54,59,ExactNames[i],15,Muted);
                Txt(x+93,y,83,59,Value(i).ToString("N0"),20,chosen?Gold:Text,2,true);
                if(Hit(x,y,191,59,true)) { setTarget=i; setVal=Value(i).ToString(); }
            }
            Tile(20,462,788,83,Card,Rim);
            Txt(36,471,210,24,"调整  /  "+ExactNames[setTarget],15,Dark,0,true);
            Txt(246,470,544,24,"快捷增加",13,Muted);
            setVal=Number(36,500,103,setVal,"stat");
            if(Btn(147,500,83,34,"设为此值",Go)) Run(delegate { Exact(setTarget,ReadNumber(setVal)); });
            int[] growth={9,99,999,9999};
            for(int i=0;i<4;i++) if(Btn(246+i*90,500,82,34,"+"+growth[i])) {
                int d=growth[i]; Run(delegate { Add(setTarget,d); });
            }
            if(Btn(609,500,85,34,"读取当前",Pick)) setVal=Value(setTarget).ToString();
            if(Btn(702,500,90,34,"设 "+Target(setTarget),Marked)) Run(delegate { Exact(setTarget,Target(setTarget)); });
            Title(22,556,784,"常用操作","快捷键可在设置页更改");
            string[] names={"三维 999","四维 9999","金币 +10万","补充资源","天赋 +100"};
            for(int i=0;i<5;i++) if(Btn(20+159*i,596,152,54,names[i]+"   "+Key(i+3),i==2?Go:Plain,true,-1,i==3?"金币 +999999，行动力上限、心情、动力与灵感各 +999":null)) Shortcut(i+3);
        }
        int Target(int i) { return i<4?9999:i<7?999:i==7?999999:i==8?100:999; }
        void Items()
        {
            Entries();
            query=Search(20,149,342,query,"搜索名称、编号、分类或描述");
            if(Btn(373,149,111,36,"重置筛选",Plain)) { category=-1; query=""; catPage=page=0; }
            Pager(511,152,296,categories.Count,8,ref catPage,"个分类");
            if(Btn(20,195,80,31,"全部",category<0?Go:Plain)) category=-1;
            for(int j=0;j<8 && catPage*8+j<categories.Count;j++) {
                int t=categories[catPage*8+j];
                if(Btn(108+88*j,195,81,31,CatName(t),category==t?Go:Plain)) category=t;
            }
            var list=Results();
            Pager(507,235,300,list.Count,8,ref page,"种");
            Txt(28,235,132,30,"物品名称",13,Muted);
            Txt(161,235,65,30,"持有",13,Muted,1);
            Txt(240,235,245,30,"当前范围  /  "+(category<0?"所有分类":CatName(category)),13,Muted);
            if(list.Count==0) Txt(30,343,760,90,"没有匹配的物品，试试重置筛选",16,Muted,1);
            for(int j=0;j<8 && page*8+j<list.Count;j++) {
                Entry e=list[page*8+j]; int y=273+j*40;
                int n=CountOf(e);
                Tile(20,y,788,37,j%2==0?Card:0xF5E8D4);
                if(Hover(20,y,788,37)) Tip("#"+e.id+" · "+CatName(e.type)+" · "+Get(e.value,"des"));
                Txt(29,y,131,37,e.name,14,Text,0,true);
                Txt(161,y,65,37,e.Furniture?(n==0?"未拥有":"已拥有"):n.ToString(),14,Sea,1,true);
                if(e.Furniture) {
                    Txt(240,y,290,37,"家具只切换归属，奖励无法撤销",13,Muted);
                    if(Btn(560,y+4,116,29,n==1?"移除家具":"获得家具",n==1?Risk:Pick)) ChangeItem(e,n==1?8:0);
                    if(Btn(685,y+4,114,29,"撤销",Plain,undo.ContainsKey(e.Key))) ChangeItem(e,7);
                    continue;
                }
                string[] labels={"+1","+10","+100","+1000","+1万","-1万","翻倍","撤销","清零"};
                for(int k=0;k<9;k++)
                    if(Btn(231+k*64,y+4,59,29,labels[k],k==8?Risk:k==6?Pick:Plain,k!=7 || undo.ContainsKey(e.Key),-1,k==6?"翻倍 · 持有为零时变为 1":null)) ChangeItem(e,k);
            }
            Tile(20,602,788,62,0xF0DFC5,Rim);
            Txt(32,604,138,58,"筛选结果  "+list.Count+" 种",14,Dark,0,true);
            if(category==38) {
                Txt(171,616,300,34,"仅更改归属，属性奖励不会撤回",14,Muted);
                if(Btn(492,616,145,34,"补齐筛选家具",Pick,list.Count>0))
                    Ask("补齐匹配的 "+list.Count+" 种家具，可能触发属性奖励。",delegate { Batch(list,1,false); });
                if(Btn(647,616,145,34,"移除筛选家具",Risk,list.Count>0))
                    Ask("移除匹配的 "+list.Count+" 种家具，已触发的奖励不会撤回。",delegate { Batch(list,0,false); });
                return;
            }
            batch=Number(169,616,89,batch,"batch");
            bool any=list.Count>0;
            if(Btn(267,616,103,34,"批量设值",Plain,any)) Guard(delegate {
                int amount=ReadNumber(batch);
                Ask("将全部 "+list.Count+" 个匹配项设为 "+amount+"（含其他页），家具按有无处理。",delegate { Batch(list,amount,false); });
            });
            if(Btn(378,616,107,34,"全部 +1万",Plain,any)) Ask("跨页增加 "+list.Count+" 种物品各 1 万，未拥有的家具会触发奖励。",delegate { Batch(list,10000,true); });
            if(Btn(493,616,108,34,"批量清零",Risk,any)) Ask("清零全部 "+list.Count+" 个匹配项（含其他页），家具奖励不会撤回。",delegate { Batch(list,0,false); });
            if(Btn(615,616,180,34,"全物品包  "+Key(8),Go)) AskPack();
        }

        void Friends()
        {
            string q=Search(20,151,308,favorQuery,"按角色姓名搜索");
            if(q!=favorQuery) { favorPage=0; favorQuery=q; }
            var list=Npcs().FindAll(p=>NameOf(p).IndexOf(q.Trim(),StringComparison.OrdinalIgnoreCase)>=0);
            if(Btn(345,151,145,36,"全员好感 999",Pick)) Ask("将所有角色的好感设为 999，包含未显示的角色。",AllFavor);
            if(Btn(500,151,149,36,"全员重置送礼")) Ask("重置所有角色的送礼记录？",ResetGifts);
            if(Btn(659,151,149,36,"全员恋爱剧情",Risk)) Ask("将所有角色的恋爱值设为 9999 并修改剧情标记，可能跳过事件。",AllLoverStory);
            Pager(504,630,304,list.Count,6,ref favorPage,"人");
            Txt(23,630,471,30,"好感条以 999 为刻度   /   顶部操作影响全部角色",13,Muted);
            if(list.Count==0) Txt(44,333,740,70,"没有找到匹配的角色",17,Muted,1);
            for(int j=0;j<6 && favorPage*6+j<list.Count;j++) {
                object p=list[favorPage*6+j];
                string name=NameOf(p);
                int x=20+j%2*399,y=202+j/2*141,n=GetI(p,"favor");
                Tile(x,y,389,131,Card,Rim);
                Tile(x+14,y+13,38,38,0xF9E4D1);
                Glyph(x+22,y+21,22,2,Gold);
                Txt(x+63,y+6,161,33,name,18,Dark,0,true);
                Txt(x+223,y+6,151,32,"好感 "+n+"   /   恋爱 "+GetI(p,"lover"),13,Muted,2);
                Tile(x+64,y+43,308,6,0xF0DFCF);
                Tile(x+64,y+43,Math.Min(999,Math.Max(0,n))*308/999,6,Gold);
                if(Btn(x+13,y+62,114,27,"好感 +10")) Run(delegate { SetFavor(p,n+10); });
                if(Btn(x+137,y+62,114,27,"好感 +100")) Run(delegate { SetFavor(p,n+100); });
                if(Btn(x+261,y+62,114,27,"设为 999",Pick)) Run(delegate { SetFavor(p,999); });
                if(Btn(x+13,y+95,114,26,"重置送礼",Quiet)) Ask(name+"  ·  重置送礼记录？",delegate { ResetNpcGift(p); });
                if(Btn(x+137,y+95,114,26,"恋爱 9999",Quiet)) Ask(name+"  ·  修改恋爱值？",delegate { SetNpcLoverMax(p); });
                if(Btn(x+261,y+95,114,26,"开启剧情",Quiet)) Ask(name+"  ·  修改剧情标记，可能跳过事件。",delegate { SetNpcStory(p); });
            }
        }
        void Advanced()
        {
            Title(21,145,784,"成长与探索","实验功能  /  请先在独立存档尝试");
            string[] names={"开局补给","天赋全开","课程全修","专业分 999","行动上限 +10","心情 -50",
                "战斗强化","解锁技能","清空状态","病患 +999","马匹解锁","马匹强化",
                "农场升级","炼金强化","烹饪食谱","书籍读完","开放地图","加入信件",
                "成就全开","真结局标记","名望 +9999","综合强化","结局选择","战斗补足"};
            Action[] acts={OpenBoost,UnlockTalents,LearnCourses,MaxMajorScore,
                delegate { ExtraEnergy(10); status="行动力上限 +10"; },delegate { Add(8,-50); },
                MaxFight,SkillsAll,ClearWorries,TreatAll,HorsesAll,MaxHorse,FarmMax,AlchemyMax,CookingMax,BooksMax,MapsAll,LettersAll,
                UnlockAchievements,UnlockCG,AddFame,MaxAll,OpenEndingSelection,BoostFight};
            for(int i=0;i<names.Length;i++) {
                int idx=i;
                if(Btn(20+i%6*133,184+i/6*46,123,38,names[i],i==21?Go:i>=18?Risk:Plain)) {
                    string warning=i==6?"战斗额外加成将继续累加，生命 +99999、攻防各 +9999、闪避和暴击各 +80。":i==21?"批量改动角色、背包、剧情、成就和真结局标记。恢复存档无法撤回所有解锁。":
                        i==22?"先提高三维、四维、名望和恋爱值，再打开结局选择。":
                        i==19?"写入游戏偏好的真结局标记。此标记不会随存档恢复。":
                        i==18?"触发成就记录，恢复存档可能无法撤回。":
                        i==9?"清空角色状态并增加病患计数。":
                        names[idx]+"  ·  此操作可能影响后续任务或剧情，确认继续？";
                    Ask(warning,acts[idx]);
                }
            }
            Title(21,376,784,"回合与阶段","当前 "+GetTurn()+"   /   上限 "+MaxTurn());
            Tile(20,414,788,109,Card,Rim);
            turnText=Number(34,429,95,turnText,"turn");
            bool unlocked=turnLockVal<0;
            if(Btn(139,429,93,34,"跳到回合",Go,unlocked)) Ask("跳到第 "+turnText+" 回合，可能跳过剧情。",delegate { SetTurn(ReadNumber(turnText)); });
            if(Btn(242,429,80,34,"-1",Plain,unlocked)) Ask("回退一个回合？事件不会自动回滚。",delegate { SetTurn(GetTurn()-1); });
            if(Btn(332,429,80,34,"+1",Plain,unlocked)) Ask("前进一个回合？可能跳过事件。",delegate { SetTurn(GetTurn()+1); });
            if(Btn(422,429,131,34,unlocked?"锁定当前回合":"解除锁定",unlocked?Plain:Pick)) {
                if(unlocked) Ask("每半秒校正回合，可能妨碍剧情推进。",delegate { turnLockVal=GetTurn(); });
                else turnLockVal=-1;
            }
            if(Btn(563,429,109,34,"少年期",Risk,unlocked)) Ask("调整为少年期起始回合，可能跳过剧情。",delegate { JumpStage(1); });
            if(Btn(682,429,110,34,"青年期",Risk,unlocked)) Ask("调整为青年期起始回合，可能跳过剧情。",delegate { JumpStage(2); });
            Txt(35,474,740,32,"仅改变回合数。已触发的任务不会重置，未触发的事件可能被跳过。",14,Muted);
            Title(21,536,784,"本次游戏","开关不会随配置保存");
            for(int i=0;i<3;i++) if(Btn(20+i*80,581,72,41,speeds[i]+"×",speedIndex==i?Marked:Plain,!speedOn)) speedSetting.Value=speedIndex=i;
            if(Btn(260,581,138,41,speedOn?"关闭加速":"开启加速",speedOn?Pick:Plain)) ToggleSpeed();
            if(Btn(408,581,182,41,fightLiveOn?"停止战斗补足":"持续补足战斗属性",fightLiveOn?Pick:Plain)) {
                if(fightLiveOn) fightLiveOn=false;
                else Ask("每半秒检查战斗加成，低于目标时补足。",delegate { BoostFight(); fightLiveOn=true; });
            }
            if(Btn(600,581,208,41,"关闭所有持续效果",Risk)) StopLive();
            Txt(23,631,780,32,"关闭持续效果会解除加速、战斗补足和回合锁定，已写入的属性仍会保留。",13,Muted);
        }
        void SavePage()
        {
            Title(21,149,451,"进度存档","请在主菜单使用");
            Pager(500,149,308,SlotCount,8,ref slotPage,"个槽");
            for(int j=0;j<8;j++) {
                int i=slotPage*8+j;
                int x=20+j%4*199,y=190+j/4*73;
                bool from=saveSrc==i,to=saveDst==i;
                Tile(x,y,191,65,from?0xFCE5C5:to?0xE1EFE5:Card,from?Gold:to?Sea:Rim);
                Txt(x+12,y+5,60,25,"槽 "+i,15,Dark,0,true);
                Txt(x+64,y+5,114,25,slots[i],13,Muted,2);
                if(Btn(x+9,y+33,82,25,from?"已选来源":"选来源",from?Go:Quiet)) srcSetting.Value=saveSrc=i;
                if(Btn(x+100,y+33,82,25,to?"已选目标":"选目标",to?Pick:Quiet)) dstSetting.Value=saveDst=i;
            }
            int a=saveSrc,b=saveDst;
            bool exists=slots[a]!=null && slots[a]!="空槽" && atTitle;
            if(Btn(20,342,210,38,"复制  "+a+"  →  "+b,Plain,exists && a!=b))
                Ask("将槽 "+a+" 复制到槽 "+b+"，覆盖目标进度及其备用文件。自动备份后执行，完成后请重启。",delegate { EditSlot(a,b,false); },false);
            if(Btn(241,342,152,38,"删除槽 "+a,Risk,exists))
                Ask("自动备份后删除槽 "+a+" 及备用文件，公共档保留。完成后请重启。",delegate { EditSlot(a,b,true); },false);
            if(Btn(482,342,126,38,"刷新列表")) Guard(Scan);
            if(Btn(619,342,189,38,"新建完整备份",Go,true,4)) Guard(delegate { Backup("手动"); });
            Title(21,400,784,"本地备份");
            Pager(505,400,303,backups.Count,3,ref backupPage,"份");
            if(backups.Count==0) Txt(20,472,788,66,"暂无备份，点击「新建完整备份」保存当前进度",15,Muted,1);
            for(int i=0;i<3 && i+backupPage*3<backups.Count;i++) {
                string path=backups[i+backupPage*3],name=Path.GetFileName(path);
                string[] pieces=name.Split('_');
                DateTime time;
                if(pieces.Length>=5 && DateTime.TryParseExact(pieces[0]+pieces[1]+pieces[2],"yyyyMMddHHmmssfff",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out time))
                    name=time.ToString("yyyy / MM / dd    HH:mm:ss")+"     ·     "+pieces[3]+"     ·     "+pieces[4];
                int y=440+i*51;
                Tile(20,y,788,45,Card,Rim); Glyph(34,y+12,21,4,Sea);
                Txt(70,y,580,45,name,14,Text);
                if(Btn(668,y+6,128,33,"校验并恢复",Risk,atTitle)) Ask("恢复 "+name+" 的进度和公共档。备份范围内未收录的槽将被移除。完成后请重启。",delegate { Restore(path); },false);
            }
            Txt(22,602,782,27,"复制、删除和恢复前会自动备份已有存档。恢复后请直接重启，避免游戏回写。",14,Dark);
            Txt(22,633,782,26,@"备份目录   BepInEx\plugins\VolcanoCheat\backups",13,Muted);
        }
        void Settings()
        {
            Title(21,150,784,"面板显示","自动适配屏幕边界");
            Tile(20,193,788,76,Card,Rim);
            Txt(39,206,165,49,"缩放  "+Math.Round(uiScale*100)+"%",17,Text,0,true);
            int[] sizes={60,75,90,100,110,120,135};
            for(int i=0;i<7;i++)
                if(Btn(220+82*i,213,73,36,sizes[i]+"%",Math.Abs(uiScale*100-sizes[i])<1?Go:Plain)) {
                    scaleSetting.Value=sizes[i]; uiScale=sizes[i]/100f; _lastWidth=0;
                }
            Title(21,289,784,"自定义快捷键","输入键名，例如 F10、Home、K");
            for(int i=0;i<9;i++) {
                int x=20+i%3*266,y=334+i/3*67;
                Tile(x,y,256,58,Card,Rim);
                Txt(x+14,y,116,58,keyTitles[i],15,Text,0,true);
                keyText[i]=Number(x+136,y+12,106,keyText[i],"key"+i);
            }
            Txt(23,544,454,41,"不支持重复键、组合键、鼠标键和 Esc",14,Muted);
            if(Btn(486,544,148,41,"填入默认键")) keyText=(string[])defaults.Clone();
            if(Btn(645,544,163,41,"保存快捷键",Go)) Guard(ApplyKeys);
            Tile(20,608,788,51,0xEFE2CA);
            Txt(34,609,760,49,@"配置保存在 BepInEx\config\local.lead.vpcheat.cfg   ·   输入时暂停修改热键",14,Dark);
        }



    }
}
