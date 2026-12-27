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

        string SaveDir { get { return Application.persistentDataPath; } }
        string BackupDir { get { return Path.Combine(Paths.PluginPath,"VolcanoCheat","backups"); } }
        readonly List<string> backups=new List<string>();
        const int SlotCount=24;
        const string FullHeader="VolcanoCheat slots=24\n";
        readonly string[] slots=new string[SlotCount];
        int backupPage,slotPage;
        static string Slot(int i)
        {
            if(i<0 || i>=SlotCount) throw new ArgumentOutOfRangeException("slot");
            return "ArchiveSave_new"+i+".sav";
        }
        static bool ValidFile(string name)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(name,@"\A(?:ArchiveSave_new(?:[0-9]|1[0-9]|2[0-3])|ArchiveSave[0-7]|CommonArchive(?:_new)?0)\.sav(?:\.bak)?\z");
        }
        static bool LegacyFile(string name)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(name,@"\A(?:ArchiveSave(?:_new)?[0-7]|CommonArchive(?:_new)?0)\.sav(?:\.bak)?\z");
        }
        static void PlainPath(string path)
        {
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0) throw new IOException("不处理链接文件");
        }
        static List<string> Files(string dir)
        {
            var names=new List<string>();
            PlainPath(dir);
            foreach(string file in Directory.GetFiles(dir)) {
                string name=Path.GetFileName(file);
                if(!ValidFile(name)) continue;
                PlainPath(file); names.Add(name);
            }
            names.Sort(StringComparer.Ordinal);
            return names;
        }
        static string Digest(string path)
        {
            PlainPath(path);
            using(var input=File.OpenRead(path))
            using(var sha=System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
        }
        static Dictionary<string,string> State(string dir)
        {
            var map=new Dictionary<string,string>();
            foreach(string name in Files(dir)) map.Add(name,Digest(Path.Combine(dir,name)));
            return map;
        }
        static string Manifest(Dictionary<string,string> map)
        {
            var names=new List<string>(map.Keys);
            names.Sort(StringComparer.Ordinal);
            var lines=new List<string>();
            foreach(string name in names) lines.Add(name+" "+map[name]);
            return string.Join("\n",lines.ToArray());
        }
        static Dictionary<string,string> Verify(string path)
        {
            bool full;
            return Verify(path,out full);
        }
        static Dictionary<string,string> Verify(string path,out bool full)
        {
            var state=State(path);
            string manifest=File.ReadAllText(Path.Combine(path,"manifest.txt"));
            full=manifest.StartsWith(FullHeader,StringComparison.Ordinal);
            if(state.Count==0 || manifest!=(full?FullHeader:"")+Manifest(state)
                || (!full && new List<string>(state.Keys).Exists(n=>!LegacyFile(n))))
                throw new IOException("备份不完整或校验失败");
            return state;
        }
        void Scan()
        {
            backups.Clear();
            if(Directory.Exists(BackupDir)) {
                foreach(string dir in Directory.GetDirectories(BackupDir))
                    if(File.Exists(Path.Combine(dir,"manifest.txt"))) backups.Add(dir);
                backups.Sort(StringComparer.Ordinal); backups.Reverse();
            }
            for(int i=0;i<SlotCount;i++) {
                var info=new FileInfo(Path.Combine(SaveDir,Slot(i)));
                slots[i]=info.Exists?info.LastWriteTime.ToString("MM/dd  HH:mm"):"空槽";
            }
        }
        string Backup(string reason)
        {
            var state=State(SaveDir);
            if(state.Count==0) throw new IOException("没有找到可备份的存档");
            string dir=Path.Combine(BackupDir,DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+"_"+reason+"_"+Guid.NewGuid().ToString("N").Substring(0,6));
            Directory.CreateDirectory(dir);
            foreach(string name in state.Keys) File.Copy(Path.Combine(SaveDir,name),Path.Combine(dir,name));
            string manifest=Manifest(state);
            if(manifest!=Manifest(State(dir)) || manifest!=Manifest(State(SaveDir)))
                throw new IOException("存档发生变化，请等待游戏保存完成");
            File.WriteAllText(Path.Combine(dir,"manifest.txt"),FullHeader+manifest);
            Verify(dir);
            backupPage=0;
            Scan();
            status="已校验并备份  "+state.Count+" 个存档文件";
            return dir;
        }
        void WriteOne(string name,string from,string hash)
        {
            if(!ValidFile(name)) throw new IOException("无法识别的文件名");
            string to=Path.Combine(SaveDir,name);
            if(File.Exists(to)) PlainPath(to);
            if(from==null) { File.Delete(to); return; }
            string tmp=to+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.Copy(from,tmp);
                if(Digest(tmp)!=hash) throw new IOException("写入前校验失败");
                if(File.Exists(to)) File.Replace(tmp,to,null);
                else File.Move(tmp,to);
            } finally { if(File.Exists(tmp)) File.Delete(tmp); }
        }
        // A null source deletes a file. All other sources live in verified snapshots.
        void Transaction(string previous, Dictionary<string,string> changes, Dictionary<string,string> hashes)
        {
            var before=previous==null?new Dictionary<string,string>():Verify(previous);
            var expected=new Dictionary<string,string>(before);
            if(Manifest(before)!=Manifest(State(SaveDir))) throw new IOException("存档已变化，操作已取消");
            var touched=new List<string>();
            try {
                foreach(var op in changes) {
                    if(op.Value==null) expected.Remove(op.Key); else expected[op.Key]=hashes[op.Key];
                    WriteOne(op.Key,op.Value,op.Value==null?null:hashes[op.Key]);
                    touched.Add(op.Key);
                }
                if(Manifest(expected)!=Manifest(State(SaveDir))) throw new IOException("写入后校验失败");
            } catch(Exception e) {
                bool failed=false;
                foreach(string n in touched) {
                    try { WriteOne(n,before.ContainsKey(n)?Path.Combine(previous,n):null,before.ContainsKey(n)?before[n]:null); }
                    catch(Exception rollback) { failed=true; Logger.LogWarning(rollback); }
                }
                throw new IOException(failed?"回滚不完整，请检查备份目录":"写入中止 · "+e.Message,e);
            }
            undo.Clear(); protectedOnce=false; Scan();
            status="磁盘文件已更新，请勿继续保存，重启游戏后读档";
        }
        void EditSlot(int source,int destination,bool remove)
        {
            StopLive();
            string a=Slot(source), b=remove?a:Slot(destination);
            if(!remove && a==b) throw new IOException("请选择不同的目标槽");
            if(!File.Exists(Path.Combine(SaveDir,a))) throw new IOException("来源槽为空");
            string prev=Backup(remove?"删除前":"复制前");
            var before=Verify(prev);
            if(!before.ContainsKey(a)) throw new IOException("来源槽已变化");
            var edits=new Dictionary<string,string>();
            var hashes=new Dictionary<string,string>();
            foreach(string suffix in new[]{"",".bak"}) {
                bool copy=!remove && before.ContainsKey(a+suffix);
                edits[b+suffix]=copy?Path.Combine(prev,a+suffix):null;
                if(copy) hashes[b+suffix]=before[a+suffix];
            }
            Transaction(prev,edits,hashes);
        }
        void Restore(string path)
        {
            StopLive();
            if(!backups.Contains(path)) throw new IOException("请刷新备份列表");
            bool full;
            var from=Verify(path,out full);
            if(!new List<string>(from.Keys).Exists(n=>n.EndsWith(".sav",StringComparison.Ordinal))) throw new IOException("备份中缺少主存档");
            Directory.CreateDirectory(SaveDir);
            string prev=Files(SaveDir).Count==0?null:Backup("恢复前");
            var changes=new Dictionary<string,string>();
            foreach(string n in Files(SaveDir)) if(full || LegacyFile(n)) changes[n]=null;
            foreach(string n in from.Keys) changes[n]=Path.Combine(path,n);
            Transaction(prev,changes,from);
        }


    }
}
