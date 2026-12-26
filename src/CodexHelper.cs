// .NET Framework 4.8, Windows Forms. Uses the installed CLI for authentication.
using System;
using System.Collections.Concurrent;
using System.Windows.Forms;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Reflection;
using System.Runtime.InteropServices;
using Map = System.Collections.Generic.Dictionary<string, object>;
[assembly: AssemblyTitle("Codex Helper")]
[assembly: AssemblyCompany("Anhlye")]
[assembly: AssemblyProduct("Codex Helper")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyCopyright("Copyright 2026 Anhlye · GPL-3.0-only")]

internal sealed class CodexHelper : ApplicationContext {
    const string Key = @"Local\CodexHelper.7E1C6C40.";
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    static string T(string en,string ru) { return Strings.Pick(en,ru); }
    readonly Widget widget;
    readonly MiniWidget strip;
    readonly Icon icon;
    readonly ToolStripMenuItem status = new ToolStripMenuItem(T("Connecting…","Подключение…"));
    readonly ToolStripMenuItem amount = new ToolStripMenuItem(T("Waiting for limits","Ожидание данных"));
    readonly HappLink happ = new HappLink();
    readonly EventWaitHandle stop, refresh;
    readonly NotifyIcon tray = new NotifyIcon();
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer { Interval=250 };
    readonly ConcurrentQueue<Tuple<Process,string>> queue = new ConcurrentQueue<Tuple<Process,string>>();
    Process server;
    int request, waiting, errors;
    bool ready, manual, pending, stopping;
    DateTime due, deadline, lastRead, lastWrite;
    string published;
    [STAThread]
    public static void Main(string[] args) {
        SetProcessDPIAware();
        bool first;
        using (var mutex = new Mutex(true,Key+"running",out first))
        using (var close = new EventWaitHandle(false,EventResetMode.AutoReset,Key+"quit"))
        using (var update = new EventWaitHandle(false,EventResetMode.AutoReset,Key+"update")) {
            if(args.Length == 1 && args[0] == "--stop") { if (!first) close.Set(); return; }
            bool trayOnly = WindowsStartup.IsTrayOnly(args);
            if (!first) {
                // A second tray launch must not reveal a hidden widget.
                if (!trayOnly) update.Set();
                return;
            }
            Application.EnableVisualStyles();
            try { Directory.CreateDirectory(Paths.Folder); }
            catch(Exception) {
                MessageBox.Show(T("Cannot create the local data folder.","Не удалось создать папку данных."),"Codex Helper");
                return;
            }
            using (var app = new CodexHelper(close,update)) {
                if(!trayOnly) app.strip.Show();
                try { Application.Run(app); } finally { app.Shutdown(); }
            }
            GC.KeepAlive(mutex);
        }
    }
    CodexHelper(EventWaitHandle close, EventWaitHandle update) {
        stop=close; refresh=update;
        icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        try {
            using(var big=new Icon(icon,32,32))
            using(var bmp=big.ToBitmap()) bmp.Save(Paths.IconFile,System.Drawing.Imaging.ImageFormat.Png);
        } catch(Exception) { /* The optional Windhawk icon is not required for the widget. */ }
        var menu = new ContextMenuStrip();
        widget = new Widget(icon,menu,RefreshNow);
        strip = new MiniWidget(menu,OpenDetails);
        status.Enabled=false; amount.Enabled=false;
        menu.Items.Add(status); menu.Items.Add(amount); menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(T("Show widget","Показать виджет"),null,delegate { Reveal(); });
        menu.Items.Add(T("Hide widget","Скрыть виджет"),null,delegate { strip.Hide(); widget.Hide(); });
        menu.Items.Add(T("Details","Подробнее"),null,delegate { OpenDetails(); });
        menu.Items.Add(T("Refresh now","Обновить сейчас"),null,delegate { RefreshNow(); });
        var pin = new ToolStripMenuItem(T("Always on top","Поверх других окон")) {CheckOnClick=true,Checked=true};
        pin.CheckedChanged += delegate { strip.TopMost=pin.Checked; };
        menu.Items.Add(pin);
        WindowsStartup.Attach(menu, delegate(string message) {
            MessageBox.Show(message, "Codex Helper", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        });
        var vpn = new ToolStripMenuItem(T("Auto-connect Happ for ChatGPT","Подключать Happ для ChatGPT"));
        vpn.Checked=happ.Enabled;
        vpn.Enabled=File.Exists(HappLink.HappPath) || happ.Enabled;
        if(!vpn.Enabled) vpn.ToolTipText=T("Happ not found","Happ не найден");
        vpn.Click += delegate {
            try { happ.SetEnabled(!happ.Enabled); vpn.Checked=happ.Enabled; }
            catch(Exception) { tray.ShowBalloonTip(3500,"Happ",T("Cannot save setting","Не удалось сохранить настройку"),ToolTipIcon.Warning); }
        };
        menu.Items.Add(vpn);
        var choose=menu.Items.Add(T("Choose codex.exe…","Выбрать codex.exe…"),null,delegate { ChooseCli(); });
        choose.Enabled=String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CODEX_HELPER_CLI"));
        menu.Items.Add(T("Open data folder","Открыть папку данных"),null,delegate {
            try { Process.Start(new ProcessStartInfo(Paths.Folder) {UseShellExecute=true}); }
            catch(Exception) { MessageBox.Show(Paths.Folder,"Codex Helper"); }
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(T("Quit","Выйти"),null,delegate { ExitThread(); });
        tray.ContextMenuStrip=menu;
        tray.Icon=icon;
        tray.Text="Codex Helper";
        tray.MouseClick += delegate(object sender,MouseEventArgs e) { if(e.Button==MouseButtons.Left) Reveal(); };
        tray.Visible=true;
        tick.Tick += delegate { Pump(); };
        tick.Start();
    }
    void ChooseCli() {
        using(var dialog=new OpenFileDialog {Filter="Codex CLI|codex.exe",CheckFileExists=true,RestoreDirectory=true}) {
            if(dialog.ShowDialog()!=DialogResult.OK) return;
            if(!Paths.LocalExe(dialog.FileName) || !String.Equals(Path.GetFileName(dialog.FileName),"codex.exe",StringComparison.OrdinalIgnoreCase)) {
                MessageBox.Show(T("Select a local codex.exe","Выберите локальный файл codex.exe"),"Codex Helper");
                return;
            }
            try {
                File.WriteAllText(Paths.CliFile,dialog.FileName);
                Disconnect(); errors=0; RefreshNow();
            } catch(Exception) {
                MessageBox.Show(T("Cannot save the path","Не удалось сохранить путь"),"Codex Helper");
            }
        }
    }
    void Reveal() {
        strip.Show(); strip.BringToFront();
    }
    void OpenDetails() {
        var a=Screen.FromControl(strip).WorkingArea;
        widget.Location=new Point(Math.Max(a.Left,Math.Min(a.Right-widget.Width,strip.Right-widget.Width)),
            strip.Top-widget.Height-8>=a.Top ? strip.Top-widget.Height-8 : strip.Bottom+8);
        widget.Show(); widget.WindowState=FormWindowState.Normal; widget.Activate();
    }
    void Shutdown() {
        stopping=true; happ.Stop(); tick.Stop(); tick.Dispose();
        Disconnect();
        strip.Dispose(); tray.Visible=false; tray.ContextMenuStrip.Dispose(); tray.Dispose(); widget.Dispose(); icon.Dispose();
    }
    void Disconnect() {
        var p=server; server=null; waiting=0; ready=false;
        if(p==null) return;
        try { p.StandardInput.Close(); } catch {}
        try { if(!p.WaitForExit(1200)) p.Kill(); } catch {}
        p.Dispose();
    }
    void Failed(string reason) {
        Disconnect();
        int retry = Math.Min(300,15 << Math.Min(errors++,5));
        due=DateTime.UtcNow.AddSeconds(retry);
        status.Text=reason+T(" · retry in "," · повтор через ")+retry+T("s"," с");
        widget.Display(null,reason,true); strip.Display(null,status.Text,true);
        tray.Text="Codex · "+reason;
        if (lastRead!=default(DateTime)) amount.Text=T("Last read at ","Последние данные за ")+lastRead.ToLocalTime().ToString("HH:mm:ss");
        if (manual) { tray.ShowBalloonTip(3000,"Codex",status.Text,ToolTipIcon.Warning); manual=false; }
    }
    void RefreshNow() { manual=true; due=DateTime.MinValue; }
    void Send(object msg) { server.StandardInput.WriteLine(Feed.Json.Serialize(msg)); server.StandardInput.Flush(); }
    void Ask(string method,object parameters) {
        waiting=++request; deadline=DateTime.UtcNow.AddSeconds(35);
        Send(new {id=waiting,method=method,@params=parameters});
    }
    void Connect() {
        string codex=Paths.SelectedCli();
        if(codex==null) { Failed(T("Select codex.exe in Settings","Выберите codex.exe в настройках")); return; }
        var p=new Process();
        p.StartInfo = new ProcessStartInfo(codex,"app-server") {
            WorkingDirectory=Paths.Folder, UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=new UTF8Encoding(false)
        };
        p.OutputDataReceived += delegate(object sender,DataReceivedEventArgs e) {
            if (e.Data!=null) queue.Enqueue(Tuple.Create(p,e.Data));
        };
        p.ErrorDataReceived += delegate {};
        server=p;
        p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
        Ask("initialize",new {clientInfo=new {name="codex_helper",title="Codex Helper",version="1.2.0"},capabilities=(object)null});
    }
    void ReadLimits() {
        pending=false;
        Ask("account/rateLimits/read",new {excludeResetCreditDetails=true});
    }
    void Handle(string line) {
        if(String.IsNullOrWhiteSpace(line)) return;
        Map msg=Feed.Json.DeserializeObject(line) as Map;
        if (msg==null) return;
        if (msg.ContainsKey("method")) {
            // A notification can be partial. Always fetch both windows together.
            if(ready && !msg.ContainsKey("id") && object.Equals(Feed.Get(msg,"method"),"account/rateLimits/updated"))
                pending=true;
            return;
        }
        if(waiting==0 || !object.Equals(Feed.Get(msg,"id"),waiting)) return;
        waiting=0;
        Map result=Feed.Get(msg,"result") as Map;
        if (Feed.Get(msg,"error")!=null || result==null) { Failed(T("Check your network and Codex login","Проверьте сеть и вход в Codex")); return; }
        if(!ready) { Send(new {method="initialized"}); ready=true; ReadLimits(); return; }
        DateTime now=DateTime.UtcNow;
        var windows=Feed.Parse(result,DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var json=Feed.Format(windows);
        // Keep the optional integration file fresh without rewriting it on every poll.
        bool exportFailed=false;
        try {
            if(manual || published!=json || now>=lastWrite.AddMinutes(5) || !File.Exists(Paths.Output) ||
           File.ReadAllText(Paths.Output)!=json) {
                Feed.Publish(Paths.Output,json); published=json; lastWrite=now;
            }
        } catch(IOException) { exportFailed=true; }
          catch(UnauthorizedAccessException) { exportFailed=true; }
        lastRead=now; due=now.AddSeconds(30); errors=0;
        long nextReset=windows[0].resets_at;
        foreach(var w in windows) nextReset=Math.Min(nextReset,w.resets_at);
        var next=DateTimeOffset.FromUnixTimeSeconds(nextReset).UtcDateTime.AddSeconds(1);
        if(next<due) due=next;
        string text=String.Join(" · ", Array.ConvertAll(windows,w=>
            (w.label=="5h" ? T("5h ","5 ч ") : T("7d ","7 дн ")) + Strings.Remaining(w)));
        status.Text=T("Updated at ","Обновлено в ")+now.ToLocalTime().ToString("HH:mm:ss");
        if(exportFailed) status.Text+=T(" · JSON not saved"," · JSON не записан");
        amount.Text=T("Remaining   ","Осталось   ")+text;
        widget.Display(windows,status.Text,false); strip.Display(windows,status.Text,false);
        tray.Text="Codex · "+text+" · "+now.ToLocalTime().ToString("HH:mm:ss");
        if(manual) { tray.ShowBalloonTip(2500,T("Codex remaining","Остаток Codex"),text,ToolTipIcon.Info); manual=false; }
    }
    void Pump() {
        if(stopping) return;
        if(stop.WaitOne(0)) {ExitThread(); return;}
        try {
            happ.Poll();
            widget.ShowVpn(happ.State); strip.ShowVpn(happ.State);
            string notice=happ.TakeNotice();
            if(notice!=null && happ.Enabled) tray.ShowBalloonTip(4500,"Happ",notice,ToolTipIcon.Warning);
        } catch (Exception) { /* VPN integration must not stop the usage feed. */ }
        if(refresh.WaitOne(0)) { Reveal(); RefreshNow(); }
        try {
            Tuple<Process,string> item;
            for(int i=0;i<100 && queue.TryDequeue(out item);i++)
                if(item.Item1==server) Handle(item.Item2);
            var now=DateTime.UtcNow;
            if(server!=null && server.HasExited) {Failed(T("Codex disconnected","Codex завершил подключение"));return;}
            if(waiting!=0) {
                if(now>=deadline) Failed(T("Codex timed out","Нет ответа от Codex"));
                return;
            }
            if(server==null) {if(now>=due) Connect();return;}
            if(ready && (now>=due || (pending && now>=lastRead.AddSeconds(5)))) ReadLimits();
        } catch (InvalidDataException) {Failed(T("No supported Codex limits","Неполные данные от Codex"));}
          catch (UnauthorizedAccessException) {Failed(T("Access denied","Нет доступа к файлу"));}
          catch (IOException) {Failed(T("Cannot read or write usage data","Ошибка обмена или записи JSON"));}
          catch (Exception) {Failed(T("Cannot connect to Codex","Ошибка подключения к Codex"));}
    }
}
