// 下雪蛙了 · 网络模块（上报 / 心跳 / 版本更新检查）
// 只跟自己的后台说话；地址可在 %APPDATA%\XiaXueWaLe\settings.txt 里用 server= 改
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

static class Net
{
    const string DefaultServer = "http://202.189.50.254";
    static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
    static Dictionary<string, string> cfg = new Dictionary<string, string>();
    static string cfgPath = "";
    static string deviceId = "";
    static string appVersion = "1.0.0";

    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr ShellExecuteW(IntPtr hwnd, string op, string file, string pars, string dir, int show);

    static string Base
    {
        get
        {
            string s = Raw("server");
            return string.IsNullOrWhiteSpace(s) ? DefaultServer : s.Trim().TrimEnd('/');
        }
    }

    static string Raw(string key)
    {
        string v;
        return cfg.TryGetValue(key, out v) ? v : null;
    }

    static void SaveValue(string key, string value)
    {
        cfg[key] = value;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(cfgPath));
            var lines = new List<string>();
            foreach (var kv in cfg) lines.Add(kv.Key + "=" + kv.Value);
            File.WriteAllLines(cfgPath, lines);
        }
        catch { }
    }

    /// 启动时调用：拿设备号、报一次 open、查一次版本，之后每 5 分钟心跳
    public static void Start(Dictionary<string, string> settings, string settingsPath)
    {
        cfg = settings;
        cfgPath = settingsPath;

        try
        {
            var v = typeof(Net).Assembly.GetName().Version;
            if (v != null) appVersion = v.Major + "." + v.Minor + "." + Math.Max(0, v.Build);

            deviceId = Raw("deviceId");
            if (string.IsNullOrEmpty(deviceId))
            {
                deviceId = Guid.NewGuid().ToString("N").Substring(0, 12);
                SaveValue("deviceId", deviceId);
            }
        }
        catch { }

        try
        {
            Task.Run(async () =>
            {
                await SendEvent("open", 0);
                await CheckUpdate();
            });
            var t = new Thread(HeartbeatLoop) { IsBackground = true, Name = "xiaxuewale-net" };
            t.Start();
        }
        catch { }
    }

    static void HeartbeatLoop()
    {
        while (true)
        {
            Thread.Sleep(TimeSpan.FromMinutes(5));
            try { SendEvent("hb", 5).GetAwaiter().GetResult(); } catch { }
        }
    }

    static async Task SendEvent(string evt, int mins)
    {
        try
        {
            string body = "{\"id\":\"" + deviceId + "\",\"kind\":\"coming\",\"evt\":\"" + evt + "\"," +
                          "\"version\":\"" + appVersion + "\",\"os\":\"" + Esc(OsName()) + "\"," +
                          "\"screen\":\"" + GetSystemMetrics(0) + "x" + GetSystemMetrics(1) + "\"," +
                          "\"mins\":" + mins + "}";
            using (var content = new StringContent(body, Encoding.UTF8, "application/json"))
            using (var resp = await http.PostAsync(Base + "/coming/api/evt", content).ConfigureAwait(false))
            {
            }
        }
        catch { /* 网络不通就算了，绝不影响玩 */ }
    }

    static string OsName()
    {
        try
        {
            var v = Environment.OSVersion.Version;
            return "Windows " + v.Major + "." + v.Minor + "." + v.Build;
        }
        catch { return "Windows"; }
    }

    static string Esc(string s)
    {
        if (s == null) return "";
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
    }

    /// 查线上版本：比本地新就问一句要不要下载；后台勾了"强制更新"则直接退出
    static async Task CheckUpdate()
    {
        string json;
        try
        {
            using (var resp = await http.GetAsync(Base + "/coming/api/latest").ConfigureAwait(false))
            {
                if (!resp.IsSuccessStatusCode) return;
                json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            }
        }
        catch { return; }
        if (string.IsNullOrEmpty(json)) return;

        string latest = JsonStr(json, "version");
        if (string.IsNullOrWhiteSpace(latest)) return;
        bool force = JsonBool(json, "force");
        string notes = JsonStr(json, "notes");
        string url = JsonStr(json, "url");
        if (string.IsNullOrWhiteSpace(url)) url = Base + "/download";

        Version a, b;
        if (!Version.TryParse(latest.TrimStart('v', 'V').Trim(), out a)) return;
        if (!Version.TryParse(appVersion, out b)) return;
        if (a <= b) return;

        string text = "下雪蛙了 " + latest + " 来了（当前 " + appVersion + "）\n\n" +
                      (string.IsNullOrWhiteSpace(notes) ? "" : notes + "\n\n") +
                      (force ? "这个版本必须更新，更新完才继续下奶蛙。" : "要不要现在去下载？");
        uint flags = 0x00000004u | 0x00000040u | 0x00040000u | 0x00010000u;  // YESNO | ICONINFO | TOPMOST | SETFOREGROUND
        int r = MessageBoxW(IntPtr.Zero, text, "下雪蛙了 · 有新版本", flags);
        if (r == 6)   // IDYES
        {
            try { ShellExecuteW(IntPtr.Zero, "open", url, null, null, 5); } catch { }
        }
        if (force) Environment.Exit(0);
    }

    // --- 极简 JSON 取值，够用就行 ---

    static string JsonStr(string json, string key)
    {
        string tag = "\"" + key + "\":\"";
        int i = json.IndexOf(tag, StringComparison.Ordinal);
        if (i < 0) return "";
        i += tag.Length;
        var sb = new StringBuilder();
        while (i < json.Length)
        {
            char c = json[i];
            if (c == '\\' && i + 1 < json.Length)
            {
                char n = json[i + 1];
                if (n == 'n') sb.Append('\n');
                else if (n == 't') sb.Append('\t');
                else sb.Append(n);
                i += 2;
                continue;
            }
            if (c == '"') break;
            sb.Append(c);
            i++;
        }
        return sb.ToString();
    }

    static bool JsonBool(string json, string key)
    {
        string tag = "\"" + key + "\":";
        int i = json.IndexOf(tag, StringComparison.Ordinal);
        if (i < 0) return false;
        int start = i + tag.Length;
        return json.Substring(start, Math.Min(4, json.Length - start)).StartsWith("true", StringComparison.OrdinalIgnoreCase);
    }
}
