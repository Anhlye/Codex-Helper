using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string, object>;

internal static class Feed {
    internal static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
    internal static object Get(Map m, string key) {
        object v;
        return m != null && m.TryGetValue(key, out v) ? v : null;
    }
    internal static decimal Number(object v) {
        if (!(v is int || v is long || v is decimal || v is double)) throw new InvalidDataException();
        return Convert.ToDecimal(v);
    }
    internal sealed class Window {
        public string label;
        public decimal used_percentage;
        public long resets_at;
    }
    internal static Window[] Parse(Map result, long now) {
        object byId = Get(result,"rateLimitsByLimitId");
        Map bucket = Get(byId == null ? result : byId as Map, byId == null ? "rateLimits" : "codex") as Map;
        object id = Get(bucket,"limitId");
        if (bucket == null || (id != null && !object.Equals(id,"codex"))) throw new InvalidDataException();
        Window[] windows = new Window[2];
        foreach (string k in new [] {"primary","secondary"}) {
            Map w = Get(bucket,k) as Map;
            if (Get(bucket,k) == null) continue;
            decimal mins = Number(Get(w,"windowDurationMins"));
            int i = mins == 300 ? 0 : mins == 10080 ? 1 : -1;
            decimal used = Number(Get(w,"usedPercent")), reset = Number(Get(w,"resetsAt"));
            if (i < 0 || windows[i] != null || used < 0 || used > 100 || reset <= now ||
                reset >= 100000000000m || reset != decimal.Truncate(reset)) throw new InvalidDataException();
            windows[i] = new Window {label = i == 0 ? "5h" : "7d", used_percentage = used, resets_at = (long)reset};
        }
        if (windows[0] == null && windows[1] == null) throw new InvalidDataException();
        return Array.FindAll(windows, w => w != null);
    }
    internal static string Format(Window[] windows) {
        return Json.Serialize(new {name = "Codex", icon = Paths.IconFile, windows = windows}) + "\n";
    }
    internal static void Publish(string file, string text) {
        string tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try {
            File.WriteAllText(tmp,text,new UTF8Encoding(false));
            if (File.Exists(file)) File.Replace(tmp,file,null);
            else File.Move(tmp,file);
        } finally { try { File.Delete(tmp); } catch {} }
    }
}
