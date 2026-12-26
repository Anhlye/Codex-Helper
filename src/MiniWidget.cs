using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

// One column per reported window. A missing window is different from 0% remaining.
internal sealed class MiniWidget : Form {
    readonly ToolTip tip = new ToolTip {InitialDelay=300,ReshowDelay=120,AutoPopDelay=12000};
    readonly Action details;
    readonly float scale;
    readonly string positionFile=Path.Combine(Paths.Folder,"position.txt");
    Feed.Window[] windows = new Feed.Window[0];
    string message=Strings.Pick("Connecting to Codex…","Подключение к Codex…");
    bool failed, dragging, pressed;
    Point anchor, origin;
    int vpnState;

    internal MiniWidget(ContextMenuStrip menu,Action openDetails) {
        Text="Codex Helper";
        details=openDetails;
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        AutoScaleMode=AutoScaleMode.None;
        TopMost=true;
        StartPosition=FormStartPosition.Manual;
        DoubleBuffered=true;
        BackColor=Color.FromArgb(9,10,13);
        ContextMenuStrip=menu;
        Cursor=Cursors.Hand;
        using(var g=CreateGraphics()) scale=g.DpiX/96f;
        ResizeStrip();
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        Location=new Point(area.Right-Width-Px(18),area.Bottom-Height-Px(18));
        try {
            if(File.Exists(positionFile)) {
                var xy=File.ReadAllText(positionFile).Split(',');
                var saved=new Point(int.Parse(xy[0]),int.Parse(xy[1]));
                if(Screen.FromPoint(saved).WorkingArea.Contains(new Rectangle(saved,Size))) Location=saved;
            }
        } catch(Exception) { /* Return to the visible corner if settings are damaged. */ }
        UpdateTip();
        FormClosing += delegate(object sender,FormClosingEventArgs e) {
            if(e.CloseReason==CloseReason.UserClosing) { e.Cancel=true; Hide(); }
        };
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void Dispose(bool disposing) {
        if(disposing) tip.Dispose();
        base.Dispose(disposing);
    }
    int Px(int n) { return (int)Math.Round(n*scale); }
    internal static int StripWidth(int count) { return count==1 ? 78 : 120; }
    internal static string Caption(Feed.Window w) {
        return w.label=="5h" ? Strings.Pick("5h","5ч") : Strings.Pick("7d","Нед.");
    }
    internal static Color Tint(decimal left) {
        return left<=10 ? Color.FromArgb(255,80,69) : left<=30 ? Color.FromArgb(255,214,10) : Color.FromArgb(48,215,103);
    }
    void ResizeStrip() {
        int width=Px(StripWidth(windows.Length));
        if(ClientSize.Width==width && ClientSize.Height==Px(34)) return;
        int edge=Right;
        var area=Screen.FromRectangle(Bounds).WorkingArea;
        ClientSize=new Size(width,Px(34));
        Left=Math.Max(area.Left,Math.Min(area.Right-Width,edge-Width));
        using(var path=new GraphicsPath()) {
            int d=Px(24);
            path.AddArc(0,0,d,d,180,90);
            path.AddArc(Width-d,0,d,d,270,90);
            path.AddArc(Width-d,Height-d,d,d,0,90);
            path.AddArc(0,Height-d,d,d,90,90);
            path.CloseFigure();
            Region=new Region(path);
        }
    }
    internal void Display(Feed.Window[] data,string status,bool error) {
        windows=data ?? new Feed.Window[0];
        message=status;
        failed=error;
        if(windows.Length>0) ResizeStrip();
        UpdateTip(); Invalidate();
    }
    internal void ShowVpn(int value) {
        if(vpnState==value) return;
        vpnState=value; UpdateTip(); Invalidate();
    }
    void UpdateTip() {
        string text=message;
        foreach(var w in windows) {
            text+="\n"+Caption(w)+" · "+Strings.Remaining(w)+Strings.Pick(" left · resets "," осталось · сброс ")+
                DateTimeOffset.FromUnixTimeSeconds(w.resets_at).LocalDateTime.ToString("dd.MM HH:mm");
        }
        if(vpnState!=0) text+="\n"+Strings.Vpn(vpnState);
        text+=Strings.Pick("\nClick for details · Right-click for settings","\nКлик — подробнее · Правая кнопка — настройки");
        tip.SetToolTip(this,text);
        AccessibleName="Codex Helper · "+text;
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left) return;
        pressed=true; dragging=false; anchor=Cursor.Position; origin=Location; Capture=true;
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        if(!pressed || e.Button!=MouseButtons.Left) return;
        var p=Cursor.Position;
        int dx=p.X-anchor.X,dy=p.Y-anchor.Y;
        if(!dragging && Math.Abs(dx)+Math.Abs(dy)<Px(4)) return;
        dragging=true;
        var a=Screen.FromPoint(p).WorkingArea;
        Location=new Point(Math.Max(a.Left,Math.Min(a.Right-Width,origin.X+dx)),
                           Math.Max(a.Top,Math.Min(a.Bottom-Height,origin.Y+dy)));
    }
    protected override void OnMouseUp(MouseEventArgs e) {
        base.OnMouseUp(e);
        if(!pressed || e.Button!=MouseButtons.Left) return;
        Capture=false; pressed=false;
        if(!dragging) { details(); return; }
        try { File.WriteAllText(positionFile,Left+","+Top); } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        Graphics g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var pen=new Pen(Color.White,2.1f*scale)) {
            pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawArc(pen,Px(7),Px(7),Px(20),Px(20),45,268);
            g.DrawArc(pen,Px(12),Px(12),Px(10),Px(10),45,208);
        }
        if(vpnState!=0) {
            using(var dot=new SolidBrush(vpnState==3 ? Tint(100) : vpnState==2 ? Tint(20) :
                      vpnState==4 ? Tint(0) : Color.Gray)) {
                g.FillEllipse(Brushes.Black,Px(20),Px(20),Px(10),Px(10));
                g.FillEllipse(dot,Px(22),Px(22),Px(6),Px(6));
            }
        }
        const TextFormatFlags style=TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        using(var label=new Font("Segoe UI",10*scale,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var value=new Font("Segoe UI",12*scale,FontStyle.Bold,GraphicsUnit.Pixel)) {
            if(windows.Length==0) {
                TextRenderer.DrawText(g,failed ? Strings.Pick("Error","Ошибка") : "Codex …",value,
                    new Rectangle(Px(30),0,Width-Px(36),Height),failed ? Tint(20) : Color.White,style);
            }
            for(int i=0;i<windows.Length;i++) {
                int x=Px(32+42*i);
                var w=windows[i];
                TextRenderer.DrawText(g,Caption(w),label,new Rectangle(x,Px(2),Px(42),Px(13)),Color.Silver,style);
                TextRenderer.DrawText(g,Strings.Remaining(w),value,new Rectangle(x,Px(13),Px(42),Px(17)),
                    Tint(100-w.used_percentage),style);
            }
        }
    }
}
