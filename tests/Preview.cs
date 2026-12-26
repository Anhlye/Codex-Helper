using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

// Render the real controls with fixed examples. Never open a CLI or read a profile.
internal static class Preview {
    internal static void Render() {
        Application.EnableVisualStyles();
        foreach (string locale in new [] {"en-US","ru-RU"}) {
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
            using(var icon=new Icon(@"dist\helper.ico"))
            using(var menu=new ContextMenuStrip())
            using(var strip=new MiniWidget(menu,delegate {}))
            using(var w=new Widget(icon,menu,delegate {})) {
                var sample = new [] {
                    new Feed.Window {label="5h",used_percentage=77,resets_at=new DateTimeOffset(new DateTime(2026,12,15,14,10,0)).ToUnixTimeSeconds()},
                    new Feed.Window {label="7d",used_percentage=28,resets_at=new DateTimeOffset(new DateTime(2026,12,18,9,30,0)).ToUnixTimeSeconds()}
                };
                strip.ShowVpn(3);
                foreach(bool single in new [] {false,true}) {
                    strip.Display(single ? new [] {sample[1]} : sample,"",false);
                    using(var bitmap=new Bitmap(strip.Width,strip.Height)) {
                        strip.DrawToBitmap(bitmap,strip.ClientRectangle);
                        bitmap.Save(@"dist\mini-"+locale+(single ? "-weekly" : "")+".png",ImageFormat.Png);
                    }
                }
                int narrow=strip.Width;
                if(strip.AccessibleName.Contains("5h") || strip.AccessibleName.Contains("5ч"))
                    throw new Exception("Unexpected session limit");
                strip.Display(sample,"",false);
                if(strip.Width<=narrow) throw new Exception("Widget did not expand");
                w.Display(new[]{sample[1]},"",false);
                int compactHeight=w.Height;
                w.Display(sample,Strings.Pick("Updated at 11:42:08","Обновлено в 11:42:08"),false);
                if(w.Height<=compactHeight) throw new Exception("Details did not expand");
                w.ShowVpn(3);
                w.Opacity=0; w.Show();
                using(var image=new Bitmap(w.Width,w.Height)) {
                    w.DrawToBitmap(image,new Rectangle(Point.Empty,w.Size));
                    using(var panel=image.Clone(new Rectangle((w.Width-w.ClientSize.Width)/2,
                        w.Height-w.ClientSize.Height-(w.Width-w.ClientSize.Width)/2,
                        w.ClientSize.Width,w.ClientSize.Height),PixelFormat.Format32bppArgb))
                        panel.Save(@"dist\widget-"+locale+".png",ImageFormat.Png);
                }
            }
        }
    }
}
