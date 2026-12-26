using System;
using System.IO;
using System.Windows.Forms;
using Map=System.Collections.Generic.Dictionary<string,object>;
class Test {
    static void Check(bool ok) {if(!ok) throw new Exception("Check failed");}
    static void Invalid(Map result) {
        try {Feed.Parse(result,1900000000); throw new Exception("Bad value accepted");}
        catch(InvalidDataException) {}
    }
    sealed class TestMenu : System.Windows.Forms.ContextMenuStrip {
        internal void Reopen() { OnOpening(new System.ComponentModel.CancelEventArgs()); }
    }

    static void CheckStartup() {
        const string exe = @"C:\My Apps\Тест\CodexHelper.exe";
        object entry = null;
        int writes = 0, warnings = 0;
        bool denyRead = false, denyWrite = false;
        using (var menu = new TestMenu()) {
            var item = WindowsStartup.AddStartupItem(menu, exe, delegate {
                if (denyRead) throw new UnauthorizedAccessException();
                return entry;
            }, delegate(string value) {
                if (denyWrite) throw new UnauthorizedAccessException();
                writes++;
                entry = value;
            }, delegate { warnings++; });
            Check(item.DropDownItems.Count == 3);
            var off = (ToolStripMenuItem)item.DropDownItems[0];
            var widget = (ToolStripMenuItem)item.DropDownItems[1];
            var tray = (ToolStripMenuItem)item.DropDownItems[2];
            Action<ToolStripMenuItem> selected = delegate(ToolStripMenuItem expected) {
                Check(item.Enabled);
                foreach (ToolStripMenuItem mode in item.DropDownItems)
                    Check(mode.Checked == (mode == expected));
            };
            var quoted = "\"" + exe + "\"";
            menu.Reopen();
            selected(off);
            off.PerformClick();
            Check(writes == 0 && entry == null);

            tray.PerformClick();
            selected(tray);
            Check(writes == 1 && (string)entry == quoted + " --tray");
            Check(WindowsStartup.IsTrayOnly(new[] { ((string)entry).Substring(quoted.Length + 1) }));
            Check(!WindowsStartup.IsTrayOnly(new string[0]));
            menu.Reopen();
            selected(tray);
            tray.PerformClick();
            Check(writes == 1);
            widget.PerformClick();
            selected(widget);
            Check(writes == 2 && (string)entry == quoted);
            denyWrite = true;
            tray.PerformClick();
            selected(widget);
            Check(warnings == 1 && writes == 2);
            denyWrite = false;
            tray.PerformClick();
            selected(tray);
            off.PerformClick();
            selected(off);
            Check(writes == 4 && entry == null);
            widget.PerformClick();
            selected(widget);
            off.PerformClick();
            Check(writes == 6 && entry == null);

            // Older installations have just the quoted path. Refresh never migrates it.
            entry = quoted.ToLowerInvariant();
            menu.Reopen();
            selected(widget);
            entry = quoted + " --TRAY";
            menu.Reopen();
            selected(tray);
            Check(WindowsStartup.IsTrayOnly(new[] { "--TRAY" }));
            // Never overwrite a different command, even if changed while the menu is open.
            entry = quoted + " --stop";
            off.PerformClick();
            Check(!item.Enabled && writes == 6 && (string)entry == quoted + " --stop");
            entry = "unrelated.exe";
            menu.Reopen();
            Check(!item.Enabled && writes == 6);
            denyRead = true;
            menu.Reopen();
            Check(!item.Enabled && writes == 6);
            denyRead = false;
            entry = null;
            menu.Reopen();
            selected(off);
            Check(writes == 6);
        }
        Console.WriteLine("PASS startup menu: off, widget, tray, legacy command, conflicts and access errors (in memory)");
    }

    [STAThread]
    public static void Main(string[] args) { if(args.Length>0 && args[0]=="--preview") { Preview.Render(); return; }
        Map a=new Map{{"windowDurationMins",300},{"resetsAt",1900001100},{"usedPercent",7}},
            b=new Map{{"windowDurationMins",10080},{"resetsAt",1900401100},{"usedPercent",1}};
        Map bucket=new Map{{"limitId","codex"},{"primary",b},{"secondary",a}};
        Map result=new Map{{"rateLimits",bucket}};
        var windows=Feed.Parse(result,1900000000);
        Check(windows[0].used_percentage==7&&windows[1].used_percentage==1);
        string json=Feed.Format(windows);

        var parsed=Feed.Json.DeserializeObject(json) as Map;
        Check(parsed.Count==3 && (string)parsed["icon"]==Paths.IconFile&&parsed["windows"] is object[]&&parsed["name"].Equals("Codex"));
        result["rateLimitsByLimitId"]=new Map{{"other",bucket}};
        Invalid(result);
        result["rateLimitsByLimitId"]=new Map{{"codex",bucket}};
        Check(Feed.Format(Feed.Parse(result,1900000000))==json);
        foreach(object bad in new object[]{null,"7",true,-1,101}) {a["usedPercent"]=bad;Invalid(result);}
        a["usedPercent"]=0;b["usedPercent"]=100;
        Check(Feed.Parse(result,1900000000)[1].used_percentage==100);
        foreach(object bad in new object[]{null,1900000000,1900000000000L}) {a["resetsAt"]=bad;Invalid(result);}
        a["resetsAt"]=1900001100;
        a["windowDurationMins"]=10080;Invalid(result);
        bucket["secondary"]=null;
        var weekly=Feed.Parse(result,1900000000);
        Check(weekly.Length==1 && weekly[0].label=="7d");
        Check(MiniWidget.StripWidth(1)==78 && MiniWidget.StripWidth(2)==120);
        Check(!Feed.Format(weekly).Contains("5h"));
        Check(Strings.Remaining(weekly[0])=="0%");
        bucket["secondary"]=b; bucket["primary"]=null;
        Check(Feed.Parse(result,1900000000)[0].label=="7d");
        a["windowDurationMins"]=300; bucket["secondary"]=a;
        Check(Feed.Parse(result,1900000000)[0].label=="5h");
        Check(Strings.Remaining(Feed.Parse(result,1900000000)[0])=="100%");
        bucket["secondary"]=null;
        bucket["primary"]=null;Invalid(result);
        bucket["primary"]=a; a["windowDurationMins"]=60; Invalid(result);
        a["windowDurationMins"]=300; bucket["limitId"]="other"; Invalid(result);
        bucket["limitId"]="codex"; bucket["primary"]="invalid"; Invalid(result);
        var file=Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")+".json");
        Feed.Publish(file,"initial"); Feed.Publish(file,json);
        using(var hold=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
            try{Feed.Publish(file,"broken");throw new Exception("lock ignored");}catch(IOException){}
        }
        Check(File.ReadAllText(file)==json); File.Delete(file);
        var dir=Path.Combine(Path.GetTempPath(),"Codex тест "+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var cli=Path.Combine(dir,"codex.exe");
        try {
            File.WriteAllText(cli,"dummy");
            Check(Paths.FindCli(null,dir,";.;relative;\""+dir+"\"")==cli);
            Check(Paths.FindCli("missing.exe",dir,dir)==null);
            Check(Paths.FindCli(cli,dir,"")==cli);
            Check(Paths.FindCli(null,dir,".;relative")==null);
        } finally { File.Delete(cli); Directory.Delete(dir); }
        CheckStartup();
        CheckHapp.Main();
        Console.WriteLine("PASS: both response formats, ordering, percentage bounds, missing/duplicate windows, resets, file lock and atomic replacement.");
    }
}
