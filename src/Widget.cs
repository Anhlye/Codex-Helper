using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

internal static class Strings {
    internal static string Pick(string en, string ru) {
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? ru : en;
    }

    internal static string Remaining(Feed.Window w) {
        return String.Format("{0:0}%", 100 - w.used_percentage);
    }

    internal static string Vpn(int state) {
        switch (state) {
            case 1: return Pick("Happ disconnected", "Happ отключён");
            case 2: return Pick("Connecting to Happ…", "Happ подключается…");
            case 3: return Pick("Happ active", "Happ активен");
            case 4: return Pick("Check Happ", "Проверьте Happ");
            default: return Pick("Happ integration off", "Happ выключен в настройках");
        }
    }
}

internal sealed class Widget : Form {
    static readonly Color Ink = Color.FromArgb(242, 246, 250);
    static readonly Color Muted = Color.FromArgb(169, 181, 197);
    static readonly Color Mint = Color.FromArgb(94, 225, 185);
    static readonly Color Blue = Color.FromArgb(134, 179, 255);
    static readonly Color Amber = Color.FromArgb(255, 195, 115);
    readonly Button menu, refresh;
    readonly float scale;
    Feed.Window[] windows = new Feed.Window[0];
    string message = Strings.Pick("Connecting to Codex…","Подключение к Codex…");
    int vpnState;
    bool failed;

    internal Widget(Icon icon, ContextMenuStrip options, Action update) {
        Text = "Codex Helper";
        Icon = icon;
        DoubleBuffered = true;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(20, 25, 34);
        using (var g = CreateGraphics()) scale = g.DpiX / 96f;
        ClientSize = new Size(Px(386), Px(332));
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(Math.Max(area.Left,area.Right-Width-Px(18)),
                             Math.Max(area.Top,area.Bottom-Height-Px(18)));
        refresh = AddButton(Strings.Pick("Refresh", "Обновить"), 22, 178, true);
        refresh.Click += delegate { update(); };
        menu = AddButton(Strings.Pick("Settings", "Настройки"), 211, 153, false);
        menu.Click += delegate { options.Show(menu, new Point(0,menu.Height)); };
        FormClosing += delegate(object sender, FormClosingEventArgs e) {
            if(e.CloseReason == CloseReason.UserClosing) { e.Cancel=true; Hide(); }
        };
    }

    int Px(int n) { return (int)Math.Round(n*scale); }
    Button AddButton(string label, int x, int width, bool primary) {
        var b = new Button {
            FlatStyle=FlatStyle.Flat, Text=label,
            Font=new Font("Segoe UI",10,FontStyle.Bold),
            BackColor=primary ? Mint : Color.FromArgb(43,52,67),
            ForeColor=primary ? BackColor : Ink,
            Bounds=new Rectangle(Px(x),Px(273),Px(width),Px(38)),
            Cursor=Cursors.Hand
        };
        b.FlatAppearance.BorderSize=0;
        Controls.Add(b);
        return b;
    }

    internal void Display(Feed.Window[] data, string status, bool error) {
        windows=data ?? new Feed.Window[0];
        int shift=windows.Length<=1 ? 78 : 0;
        int bottom=Bottom;
        ClientSize=new Size(Px(386),Px(332-shift));
        if(Visible) Top=Math.Max(Screen.FromControl(this).WorkingArea.Top,bottom-Height);
        refresh.Top=menu.Top=Px(273-shift);
        message=status;
        failed=error;
        AccessibleName="Codex Helper · "+status;
        Invalidate();
    }
    internal void ShowVpn(int state) {
        if(vpnState==state) return;
        vpnState=state;
        Invalidate();
    }

    static void LabelAt(Graphics g,string text,int size,Color color,int x,int y,int width,bool bold=false,bool right=false) {
        using(var f = new Font(bold ? "Segoe UI Semibold" : "Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var brush = new SolidBrush(color))
        using(var format = new StringFormat {Alignment=right ? StringAlignment.Far : StringAlignment.Near,
                  FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter}) {
            g.DrawString(text,f,brush,new RectangleF(x,y,width,size*2),format);
        }
    }
    void Quota(Graphics g,string id,string name,int y,Color color) {
        var w=Array.Find(windows, v=>v.label==id);
        LabelAt(g,name,16,Ink,20,y,220,true);
        LabelAt(g,w==null ? "—" : Strings.Remaining(w),24,w==null ? Muted : color,252,y-8,115,true,true);
        using(var track = new SolidBrush(Color.FromArgb(48,58,75)))
        using(var bar = new SolidBrush(color)) {
            g.FillRectangle(track,22,y+30,342,7);
            if(w!=null) g.FillRectangle(bar,22,y+30,342*(float)(100-w.used_percentage)/100,7);
        }
        string reset = w==null ? Strings.Pick("No data", "Нет данных") :
            Strings.Pick("Resets ", "Сброс ") + DateTimeOffset.FromUnixTimeSeconds(w.resets_at)
                .LocalDateTime.ToString("ddd, d MMM · HH:mm", CultureInfo.CurrentUICulture);
        LabelAt(g,reset,13,Muted,20,y+43,347);
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        var g=e.Graphics;
        g.ScaleTransform(scale,scale);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        LabelAt(g,Strings.Pick("Codex remaining","Остаток Codex"),21,Ink,19,13,350,true);
        LabelAt(g,message,13,failed ? Amber : Muted,20,44,350);
        bool weeklyOnly=windows.Length==1 && windows[0].label=="7d";
        if(windows.Length==0) {
            LabelAt(g,Strings.Pick("Waiting for usage data","Ожидание данных Codex"),16,Muted,20,80,345);
        } else if(!weeklyOnly) Quota(g,"5h",Strings.Pick("5 hours","5 часов"),79,Mint);
        if(weeklyOnly || windows.Length==2)
            Quota(g,"7d",Strings.Pick("7 days","7 дней"),weeklyOnly ? 79 : 157,Blue);
        if(windows.Length<=1) g.TranslateTransform(0,-78);
        using(var dot = new SolidBrush(vpnState==3 ? Mint : vpnState>=2 ? Amber : Muted))
            g.FillEllipse(dot,23,240,8,8);
        LabelAt(g,Strings.Vpn(vpnState),14,Muted,38,233,325);
    }
}
