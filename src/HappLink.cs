using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// No keyboard hooks or window titles. Identify the foreground window by
// the installed package family and executable, independent of its version.
internal sealed class HappLink {
    internal const string AppFamily = "OpenAI.Codex_2p2nqsd0c76g0";
    internal const string ConnectUri = "happ://connect";
    internal static readonly string HappPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"FlyFrogLLC\Happ\Happ.exe");
    static readonly string EnabledFile = Path.Combine(Paths.Folder, "happ.enabled");
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern int GetPackageFamilyName(IntPtr process, ref uint length, StringBuilder family);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
    static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder file, ref uint length);

    internal static bool IsChat(uint pid) {
        IntPtr h=OpenProcess(0x1000,false,pid);
        if(h==IntPtr.Zero) return false;
        try {
            uint n=256;
            var family=new StringBuilder((int)n);
            if(GetPackageFamilyName(h,ref n,family)!=0 ||
               !String.Equals(family.ToString(),AppFamily,StringComparison.OrdinalIgnoreCase)) return false;
            n=1024;
            var path=new StringBuilder((int)n);
            return QueryFullProcessImageName(h,0,path,ref n) &&
                String.Equals(Path.GetFileName(path.ToString()),"ChatGPT.exe",StringComparison.OrdinalIgnoreCase);
        } finally {CloseHandle(h);}
    }
    internal static bool Active() {
        try {
            foreach(var nic in NetworkInterface.GetAllNetworkInterfaces())
                if(nic.OperationalStatus==OperationalStatus.Up &&
                   (nic.Description.Equals("Happ Tunnel",StringComparison.OrdinalIgnoreCase) ||
                    nic.Name.Equals("happ-xray",StringComparison.OrdinalIgnoreCase)) && nic.GetIPProperties().UnicastAddresses.Count>0) return true;
        } catch (NetworkInformationException) {}
        // In proxy mode there may be no tunnel adapter. Never count a separate
        // Xray installation: only a core launched by Happ's service qualifies.
        try {
            // A core alone can be starting up or shutting down. In proxy mode
            // require Windows to have the local system proxy enabled, too.
            using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings")) {
                if(k==null || !object.Equals(k.GetValue("ProxyEnable"),1)) return false;
                var addr=k.GetValue("ProxyServer") as string;
                if(String.IsNullOrEmpty(addr) || !(addr.StartsWith("127.0.0.1:") || addr.StartsWith("localhost:"))) return false;
            }
            var parents=new HashSet<uint>();
            var cores=new List<uint>();
            using(var query=new ManagementObjectSearcher("SELECT Name,ProcessId,ParentProcessId FROM Win32_Process WHERE Name='happd.exe' OR Name='xray.exe' OR Name='sing-box.exe'"))
            using(var rows=query.Get()) {
                foreach(ManagementObject row in rows) using(row) {
                    if(String.Equals((string)row["Name"],"happd.exe",StringComparison.OrdinalIgnoreCase))
                        parents.Add((uint)row["ProcessId"]);
                    else cores.Add((uint)row["ParentProcessId"]);
                }
            }
            foreach(uint parent in cores) if(parents.Contains(parent)) return true;
        } catch (Exception) { /* connect is one-way, never toggle */ }
        return false;
    }
    internal static ProcessStartInfo StartInfo() {
        return new ProcessStartInfo(HappPath,ConnectUri) {
            WorkingDirectory=Path.GetDirectoryName(HappPath),
            UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Minimized
        };
    }
    static void Launch() {
        if(!File.Exists(HappPath)) throw new FileNotFoundException();
        using(var child=Process.Start(StartInfo())) {
            if(child==null) throw new InvalidOperationException();
        }
    }
    internal sealed class Edge {
        bool wasChat;
        internal bool Observe(bool chat) {
            bool entered=chat && !wasChat;
            wasChat=chat;
            return entered;
        }
    }
    internal sealed class Gate {
        internal int State=1, Ready, Failed, Pending;
        internal bool Requested, Started;
        long deadline, confirmAt;
        internal void Request(int id,long now) {
            if(id!=0) { Pending=id; Ready=Failed=0; }
            if(!Requested) {
                Requested=true; Started=false; deadline=now+20000; confirmAt=0;
            }
        }
        internal void Fail() {
            Failed=Pending; Pending=Ready=0; State=4; Requested=Started=false;
        }
        internal void Cancel() {
            Failed=Pending; Pending=Ready=0; State=1; Requested=Started=false;
        }
        internal void Sample(bool up,long now,Action connect) {
            if(Requested && now>=deadline) {Fail();return;}
            if(up) {
                if(Started && confirmAt==0) { confirmAt=now+450; return; }
                if(Started && now<confirmAt) return;
                State=3;
                if(Pending!=0) Ready=Pending;
                Pending=0; Requested=Started=false;
                return;
            }
            Ready=0; confirmAt=0;
            if(!Requested) {if(State!=4) State=1; return;}
            State=2;
            if(!Started) {
                Started=true;
                try {connect();} catch {Fail();}
            }
        }
    }
    // The message contains a correlation number only. The helper cannot
    // accept paths, command lines, credentials or server names from the mod.
    internal sealed class Bridge : NativeWindow {
        const int ConnectMessage=0x8000+0x537;
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern bool SetProp(IntPtr h,string name,IntPtr value);
        readonly Action<int> request;
        public Bridge(Action<int> callback) {
            request=callback;
            var p=new CreateParams {Parent=new IntPtr(-3),Caption="CodexHelper.Happ.7E1C6C40.v1"};
            CreateHandle(p);
        }
        protected override void WndProc(ref Message msg) {
            if(msg.Msg==ConnectMessage) {
                long id=msg.WParam.ToInt64();
                if(id>0 && id<=0x40000000 && msg.LParam==IntPtr.Zero) request((int)id);
                msg.Result=IntPtr.Zero;
                return;
            }
            base.WndProc(ref msg);
        }
        internal void Publish(Gate gate,bool enabled) {
            SetProp(Handle,"CI.Manual",enabled?IntPtr.Zero:new IntPtr(1));
            SetProp(Handle,"CI.Failed",new IntPtr(gate.Failed));
            SetProp(Handle,"CI.State",new IntPtr(gate.State));
            SetProp(Handle,"CI.Ready",new IntPtr(gate.Ready));
            SetProp(Handle,"CI.Pulse",new IntPtr(Environment.TickCount));
        }
    }
    readonly Edge edge=new Edge();
    readonly Gate gate=new Gate();
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly Bridge bridge;
    uint lastPid;
    bool enabled=File.Exists(EnabledFile) && File.Exists(HappPath),closed;
    long next;
    int generation,inFlight;
    sealed class Probe {internal int Generation;internal bool Up;}
    Probe result;
    string notice;
    internal HappLink() {
        bridge=new Bridge(Request);
        bridge.Publish(gate,enabled);
    }
    internal int State { get { return enabled ? gate.State : 0; } }
    internal bool Enabled { get { return enabled; } }
    internal void SetEnabled(bool value) {
        if(value) File.WriteAllText(EnabledFile,"");
        else File.Delete(EnabledFile);
        enabled=value;
        lastPid=0; edge.Observe(false);
        generation++; gate.Cancel(); next=0;
        bridge.Publish(gate,enabled);
    }
    internal void Stop(){closed=true;bridge.DestroyHandle();}
    internal string TakeNotice(){return Interlocked.Exchange(ref notice,null);}
    void Request(int id) {
        if(closed || !enabled) return;
        gate.Request(id,clock.ElapsedMilliseconds);
        generation++; next=0;
        bridge.Publish(gate,enabled);
        Check();
    }
    void Check() {
        if(Interlocked.CompareExchange(ref inFlight,1,0)!=0) return;
        int version=generation;
        ThreadPool.QueueUserWorkItem(delegate {
            bool up=false;
            try {up=Active();} catch {}
            Interlocked.Exchange(ref result,new Probe{Generation=version,Up=up});
            Interlocked.Exchange(ref inFlight,0);
        });
    }
    internal void Poll() {
        if(closed) return;
        if(!enabled) {bridge.Publish(gate,false); return;}
        uint pid;
        if(enabled) {
            IntPtr hwnd=GetForegroundWindow();
            if(hwnd!=IntPtr.Zero && GetWindowThreadProcessId(hwnd,out pid)!=0 && pid!=0 && lastPid!=pid) {
                lastPid=pid;
                if(edge.Observe(IsChat(pid)) && !gate.Requested) Request(0);
            }
        }
        long now=clock.ElapsedMilliseconds;
        Probe sample=Interlocked.Exchange(ref result,null);
        if(sample!=null && sample.Generation==generation) {
            int prev=gate.State;
            bool requested=gate.Requested;
            gate.Sample(sample.Up,now,Launch);
            if(gate.State==4 && (prev!=4 || requested))
                notice=Strings.Pick("Check your Happ server and try again.","Проверьте сервер Happ и повторите попытку.");
            next=now+(gate.Requested?250:1500);
        }
        if(now>=next) Check();
        bridge.Publish(gate,enabled);
    }
}