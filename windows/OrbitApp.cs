using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("铸星 · Orbit")]
[assembly: AssemblyDescription("深空星体自律观测台 — 纯本地离线习惯打卡应用")]
[assembly: AssemblyCompany("Orbit")]
[assembly: AssemblyProduct("铸星 Orbit")]
[assembly: AssemblyCopyright("Copyright © 2026 Orbit")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace OrbitDesktop
{
    internal static class NativeMethods
    {
        public const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int HWND_BROADCAST = 0xffff;
        public const int SW_RESTORE = 9;

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern uint RegisterWindowMessage(string message);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wparam, IntPtr lparam);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("kernel32.dll")]
        public static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        public static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);

        [DllImport("psapi.dll")]
        public static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        [DllImport("kernel32.dll")]
        public static extern IntPtr OpenProcess(uint desiredAccess, bool inheritHandle, int processId);

        [DllImport("kernel32.dll")]
        public static extern bool CloseHandle(IntPtr handle);

        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint PROCESS_SET_QUOTA = 0x0100;

        public static void TrimProcessById(int pid)
        {
            if (pid <= 0) return;
            IntPtr h = IntPtr.Zero;
            try
            {
                h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION | PROCESS_SET_QUOTA, false, pid);
                if (h != IntPtr.Zero)
                {
                    EmptyWorkingSet(h);
                    SetProcessWorkingSetSize(h, new IntPtr(-1), new IntPtr(-1));
                }
            }
            catch
            {
            }
            finally
            {
                if (h != IntPtr.Zero) CloseHandle(h);
            }
        }

        public static void TrimMemory()
        {
            try
            {
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, false);
                GC.WaitForPendingFinalizers();
                IntPtr p = GetCurrentProcess();
                EmptyWorkingSet(p);
                SetProcessWorkingSetSize(p, new IntPtr(-1), new IntPtr(-1));
            }
            catch
            {
            }
        }

        public static void SetTitleBarDarkMode(IntPtr handle, bool dark)
        {
            if (handle == IntPtr.Zero) return;
            try
            {
                int val = dark ? 1 : 0;
                if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref val, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref val, sizeof(int));
                }
            }
            catch
            {
            }
        }
    }

    internal sealed class WindowStateData
    {
        public int x;
        public int y;
        public bool hasPos;
        public int width;
        public int height;
        public bool maximized;
    }

    internal sealed class OrbitForm : Form
    {
        private const string APP_VERSION = "1.1.0";
        private const string VIRTUAL_HOST = "orbit.app";
        private const string GITHUB_REPO = "Apollo465/orbit-stars";
        private const string RELEASES_PAGE = "https://github.com/Apollo465/orbit-stars/releases/latest";

        private readonly uint activateMessage;
        private readonly string dataRoot;
        private readonly string webViewDataDir;
        private readonly string windowStatePath;
        private readonly string assetsDir;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();

        private WebView2 webView;
        private CoreWebView2Environment webViewEnv;
        private System.Windows.Forms.Timer suspendTimer;
        private System.Windows.Forms.Timer idleTrimTimer;
        private System.Windows.Forms.Timer startupTrimTimer;
        private bool isSuspended = false;
        private bool isFullscreen = false;
        private FormBorderStyle prevBorderStyle;
        private FormWindowState prevWindowState;
        private Rectangle prevBounds;

        public OrbitForm(uint activateMsg)
        {
            activateMessage = activateMsg;
            json.MaxJsonLength = 64 * 1024 * 1024; // Allow large JSON backups with embedded photos

            dataRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "OrbitStars"
            );
            webViewDataDir = Path.Combine(dataRoot, "WebView2");
            windowStatePath = Path.Combine(dataRoot, "window-state.json");
            Directory.CreateDirectory(dataRoot);

            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string candidateAssets = Path.Combine(exeDir, "assets");
            assetsDir = Directory.Exists(candidateAssets) ? candidateAssets : exeDir;

            Text = "铸星 · Orbit";
            BackColor = Color.FromArgb(16, 21, 41);
            MinimumSize = new Size(460, 660);
            KeyPreview = true;

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }

            ApplySavedWindowState();

            webView = new WebView2();
            webView.Dock = DockStyle.Fill;
            webView.DefaultBackgroundColor = Color.FromArgb(16, 21, 41);
            Controls.Add(webView);

            suspendTimer = new System.Windows.Forms.Timer();
            suspendTimer.Interval = 2000;
            suspendTimer.Tick += OnSuspendTimerTick;

            idleTrimTimer = new System.Windows.Forms.Timer();
            idleTrimTimer.Interval = 15000;
            idleTrimTimer.Tick += OnIdleTrimTick;

            startupTrimTimer = new System.Windows.Forms.Timer();
            startupTrimTimer.Interval = 3000;
            startupTrimTimer.Tick += OnStartupTrimTick;

            Load += OnFormLoad;
            Resize += OnFormResize;
            Deactivate += OnFormDeactivate;
            Activated += OnFormActivated;
            FormClosing += OnFormClosing;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.SetTitleBarDarkMode(Handle, true);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == (int)activateMessage && activateMessage != 0)
            {
                if (WindowState == FormWindowState.Minimized)
                {
                    NativeMethods.ShowWindow(Handle, NativeMethods.SW_RESTORE);
                }
                Activate();
                NativeMethods.SetForegroundWindow(Handle);
                return;
            }
            base.WndProc(ref m);
        }

        private void ApplySavedWindowState()
        {
            int defW = 1120;
            int defH = 800;
            try
            {
                if (File.Exists(windowStatePath))
                {
                    string raw = File.ReadAllText(windowStatePath, Encoding.UTF8);
                    WindowStateData st = json.Deserialize<WindowStateData>(raw);
                    if (st != null && st.width >= 460 && st.height >= 660)
                    {
                        int w = Math.Min(3840, st.width);
                        int h = Math.Min(2160, st.height);
                        Size = new Size(w, h);
                        if (st.hasPos && IsRectVisible(new Rectangle(st.x, st.y, w, h)))
                        {
                            StartPosition = FormStartPosition.Manual;
                            Location = new Point(st.x, st.y);
                        }
                        else
                        {
                            StartPosition = FormStartPosition.CenterScreen;
                        }
                        if (st.maximized)
                        {
                            WindowState = FormWindowState.Maximized;
                        }
                        return;
                    }
                }
            }
            catch
            {
            }

            Rectangle wa = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.WorkingArea : new Rectangle(0, 0, 1366, 768);
            Size = new Size(Math.Min(defW, wa.Width - 40), Math.Min(defH, wa.Height - 40));
            StartPosition = FormStartPosition.CenterScreen;
        }

        private static bool IsRectVisible(Rectangle rect)
        {
            foreach (Screen sc in Screen.AllScreens)
            {
                Rectangle wa = sc.WorkingArea;
                if (rect.Right > wa.Left + 80 && rect.Left < wa.Right - 80 &&
                    rect.Bottom > wa.Top + 80 && rect.Top < wa.Bottom - 80)
                {
                    return true;
                }
            }
            return false;
        }

        private void SaveWindowState()
        {
            try
            {
                bool isMax = WindowState == FormWindowState.Maximized;
                Rectangle b = (WindowState == FormWindowState.Normal) ? Bounds : RestoreBounds;
                WindowStateData st = new WindowStateData();
                st.x = b.X;
                st.y = b.Y;
                st.hasPos = true;
                st.width = Math.Max(460, b.Width);
                st.height = Math.Max(660, b.Height);
                st.maximized = isMax;
                File.WriteAllText(windowStatePath, json.Serialize(st), Encoding.UTF8);
            }
            catch
            {
            }
        }

        private async void OnFormLoad(object sender, EventArgs e)
        {
            try
            {
                string ver = null;
                try
                {
                    ver = CoreWebView2Environment.GetAvailableBrowserVersionString();
                }
                catch
                {
                    ver = null;
                }

                if (string.IsNullOrEmpty(ver))
                {
                    DialogResult dr = MessageBox.Show(
                        this,
                        "运行「铸星 · Orbit」轻量版需要 Windows 内置的 Microsoft Edge WebView2 运行时。\n\n是否立即打开微软官方页面下载安装（约 2 MB 在线引导程序）？",
                        "缺少 WebView2 运行时",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information
                    );
                    if (dr == DialogResult.Yes)
                    {
                        OpenExternalUrl("https://go.microsoft.com/fwlink/p/?LinkId=2124703");
                    }
                    Close();
                    return;
                }

                // Ultra-lightweight WebView2 browser arguments:
                // Orbit only uses a 2D canvas + CSS (zero WebGL), so disabling GPU/3D eliminates
                // the ~160 MB Chromium GPU driver process while keeping UI & 2D canvas crisp.
                string args = string.Join(" ", new string[]
                {
                    "--disable-gpu",
                    "--disable-gpu-compositing",
                    "--disable-webgl",
                    "--disable-webgl2",
                    "--disable-3d-apis",
                    "--renderer-process-limit=1",
                    "--disable-background-networking",
                    "--disable-component-update",
                    "--disable-sync",
                    "--disable-extensions",
                    "--disable-print-preview",
                    "--disable-speech-api",
                    "--no-first-run",
                    "--disable-features=msSmartScreenProtection,msEdgeOnRamp,Translate,BackForwardCache,MediaRouter,CalculateNativeWinOcclusion",
                    "--js-flags=--max-old-space-size=64"
                });

                CoreWebView2EnvironmentOptions options = new CoreWebView2EnvironmentOptions(args);
                webViewEnv = await CoreWebView2Environment.CreateAsync(null, webViewDataDir, options);
                await webView.EnsureCoreWebView2Async(webViewEnv);

                CoreWebView2 core = webView.CoreWebView2;
                core.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low;
                core.Settings.AreDevToolsEnabled = Environment.GetEnvironmentVariable("ORBIT_DEVTOOLS") == "1";
                core.Settings.IsStatusBarEnabled = false;
                core.Settings.IsZoomControlEnabled = false;
                core.Settings.AreDefaultContextMenusEnabled = true;
                core.Settings.IsPasswordAutosaveEnabled = false;
                core.Settings.IsGeneralAutofillEnabled = false;
                core.Settings.AreBrowserAcceleratorKeysEnabled = true;

                // Map local assets folder to a fixed secure HTTPS origin (persistent localStorage & IndexedDB!)
                core.SetVirtualHostNameToFolderMapping(
                    VIRTUAL_HOST,
                    assetsDir,
                    CoreWebView2HostResourceAccessKind.Allow
                );

                // Inject window.OrbitNative bridge before document scripts run
                await core.AddScriptToExecuteOnDocumentCreatedAsync(BuildBridgeScript());

                core.WebMessageReceived += OnWebMessageReceived;
                core.NewWindowRequested += OnNewWindowRequested;
                core.DownloadStarting += OnDownloadStarting;
                core.NavigationCompleted += OnNavigationCompleted;

                // Handle F11 fullscreen from WebView2 keyboard focus
                webView.KeyDown += OnWebViewKeyDown;

                core.Navigate("https://" + VIRTUAL_HOST + "/index.html");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "启动观测台失败：\n" + ex.Message,
                    "铸星 · Orbit",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                Close();
            }
        }

        private static string BuildBridgeScript()
        {
            return @"(function() {
  if (window.OrbitNative) return;
  const pendingUpdates = new Map();
  let reqSeq = 1;

  window.__orbitResolveUpdate = function(id, payload) {
    const fn = pendingUpdates.get(id);
    if (fn) {
      pendingUpdates.delete(id);
      fn(payload);
    }
  };

  window.OrbitNative = {
    platform: 'windows',
    appVersion: '" + APP_VERSION + @"',
    saveFile: function(filename, mimeType, content) {
      window.chrome.webview.postMessage(JSON.stringify({
        type: 'saveFile',
        filename: String(filename || 'orbit-export'),
        mimeType: String(mimeType || 'application/octet-stream'),
        content: typeof content === 'string' ? content : ''
      }));
    },
    setSystemBarStyle: function(lightBackground) {
      window.chrome.webview.postMessage(JSON.stringify({
        type: 'setTheme',
        light: Boolean(lightBackground)
      }));
    },
    openExternal: function(url) {
      window.chrome.webview.postMessage(JSON.stringify({
        type: 'openExternal',
        url: String(url || '')
      }));
    },
    checkForUpdates: function() {
      return new Promise(function(resolve) {
        const id = reqSeq++;
        pendingUpdates.set(id, resolve);
        window.chrome.webview.postMessage(JSON.stringify({
          type: 'checkUpdate',
          id: id
        }));
      });
    }
  };
})();";
        }

        private async void OnNavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            // Trim initial startup working set on the UI thread once first paint settles
            NativeMethods.TrimMemory();
            startupTrimTimer.Stop();
            startupTrimTimer.Start();

            if (Environment.GetEnvironmentVariable("ORBIT_SMOKE_TEST") == "1")
            {
                try
                {
                    await Task.Delay(1400);
                    string res = await webView.CoreWebView2.ExecuteScriptAsync(
                        "JSON.stringify({ title: document.title, hasBridge: Boolean(window.OrbitNative && window.OrbitNative.saveFile), platform: window.OrbitNative && window.OrbitNative.platform, canvas: Boolean(document.getElementById('cosmos')), origin: location.origin })"
                    );
                    string smokeOut = Environment.GetEnvironmentVariable("ORBIT_SMOKE_OUT");
                    if (!string.IsNullOrEmpty(smokeOut))
                    {
                        File.WriteAllText(smokeOut, res, Encoding.UTF8);
                    }
                }
                catch (Exception ex)
                {
                    string smokeOut = Environment.GetEnvironmentVariable("ORBIT_SMOKE_OUT");
                    if (!string.IsNullOrEmpty(smokeOut))
                    {
                        File.WriteAllText(smokeOut, "ERR:" + ex.Message, Encoding.UTF8);
                    }
                }
                Close();
            }
        }

        private void OnWebViewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F11)
            {
                ToggleFullscreen();
                e.Handled = true;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F11)
            {
                ToggleFullscreen();
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        private void ToggleFullscreen()
        {
            if (!isFullscreen)
            {
                prevBorderStyle = FormBorderStyle;
                prevWindowState = WindowState;
                prevBounds = Bounds;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Normal;
                Bounds = Screen.FromHandle(Handle).Bounds;
                isFullscreen = true;
            }
            else
            {
                FormBorderStyle = prevBorderStyle;
                Bounds = prevBounds;
                WindowState = prevWindowState;
                isFullscreen = false;
            }
        }

        private void TrimAllWebViewProcesses()
        {
            NativeMethods.TrimMemory();
            HashSet<int> pids = new HashSet<int>();
            try
            {
                if (webView != null && webView.CoreWebView2 != null)
                {
                    int bpid = (int)webView.CoreWebView2.BrowserProcessId;
                    if (bpid > 0) pids.Add(bpid);
                }
            }
            catch
            {
            }
            if (webViewEnv != null)
            {
                try
                {
                    IReadOnlyList<CoreWebView2ProcessInfo> procs = webViewEnv.GetProcessInfos();
                    if (procs != null)
                    {
                        foreach (CoreWebView2ProcessInfo info in procs)
                        {
                            if (info.ProcessId > 0) pids.Add(info.ProcessId);
                        }
                    }
                }
                catch
                {
                }
            }
            foreach (int pid in pids)
            {
                NativeMethods.TrimProcessById(pid);
            }
        }

        private void OnStartupTrimTick(object sender, EventArgs e)
        {
            startupTrimTimer.Stop();
            TrimAllWebViewProcesses();
        }

        private void OnFormResize(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized)
            {
                idleTrimTimer.Stop();
                SetJsPaused(true);
                suspendTimer.Stop();
                suspendTimer.Start();
            }
            else
            {
                suspendTimer.Stop();
                if (webView != null && !webView.Visible)
                {
                    webView.Visible = true;
                }
                if (isSuspended && webView != null && webView.CoreWebView2 != null)
                {
                    try
                    {
                        webView.CoreWebView2.Resume();
                    }
                    catch
                    {
                    }
                    isSuspended = false;
                }
                SetJsPaused(false);
            }
        }

        private async void OnSuspendTimerTick(object sender, EventArgs e)
        {
            suspendTimer.Stop();
            if (WindowState != FormWindowState.Minimized) return;
            if (webView != null && webView.CoreWebView2 != null && !isSuspended)
            {
                try
                {
                    // WebView2 requires the control to be hidden before TrySuspendAsync() succeeds!
                    webView.Visible = false;
                    bool ok = await webView.CoreWebView2.TrySuspendAsync();
                    if (ok) isSuspended = true;
                }
                catch
                {
                }
            }
            TrimAllWebViewProcesses();
        }

        private void OnFormDeactivate(object sender, EventArgs e)
        {
            if (WindowState != FormWindowState.Minimized)
            {
                idleTrimTimer.Stop();
                idleTrimTimer.Start();
            }
        }

        private void OnFormActivated(object sender, EventArgs e)
        {
            idleTrimTimer.Stop();
        }

        private void OnIdleTrimTick(object sender, EventArgs e)
        {
            idleTrimTimer.Stop();
            TrimAllWebViewProcesses();
        }

        private void SetJsPaused(bool paused)
        {
            if (webView == null || webView.CoreWebView2 == null) return;
            try
            {
                webView.CoreWebView2.ExecuteScriptAsync(
                    "window.__orbitSetPaused && window.__orbitSetPaused(" + (paused ? "true" : "false") + ");"
                );
            }
            catch
            {
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            suspendTimer.Stop();
            idleTrimTimer.Stop();
            startupTrimTimer.Stop();
            SaveWindowState();
        }

        private void OnNewWindowRequested(object sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
            if (!string.IsNullOrEmpty(e.Uri) &&
                (e.Uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                 e.Uri.StartsWith("http://", StringComparison.OrdinalIgnoreCase)))
            {
                OpenExternalUrl(e.Uri);
            }
        }

        private void OnDownloadStarting(object sender, CoreWebView2DownloadStartingEventArgs e)
        {
            try
            {
                string fileName = SanitizeFilename(Path.GetFileName(e.ResultFilePath));
                string downloads = GetDownloadsFolder();
                e.ResultFilePath = Path.Combine(downloads, fileName);
            }
            catch
            {
            }
        }

        private async void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string raw = e.TryGetWebMessageAsString();
                if (string.IsNullOrEmpty(raw)) return;

                Dictionary<string, object> msg = json.Deserialize<Dictionary<string, object>>(raw);
                if (msg == null || !msg.ContainsKey("type")) return;

                string type = Convert.ToString(msg["type"]);
                if (type == "setTheme")
                {
                    bool light = msg.ContainsKey("light") && Convert.ToBoolean(msg["light"]);
                    NativeMethods.SetTitleBarDarkMode(Handle, !light);
                    Color bg = light ? Color.FromArgb(253, 242, 223) : Color.FromArgb(16, 21, 41);
                    BackColor = bg;
                    if (webView != null) webView.DefaultBackgroundColor = bg;
                }
                else if (type == "saveFile")
                {
                    string filename = msg.ContainsKey("filename") ? Convert.ToString(msg["filename"]) : "orbit-export";
                    string mimeType = msg.ContainsKey("mimeType") ? Convert.ToString(msg["mimeType"]) : "application/octet-stream";
                    string content = msg.ContainsKey("content") ? Convert.ToString(msg["content"]) : "";
                    bool ok = HandleSaveFile(filename, mimeType, content);
                    if (webView != null && webView.CoreWebView2 != null)
                    {
                        await webView.CoreWebView2.ExecuteScriptAsync(
                            "window.orbitNativeSaveComplete && window.orbitNativeSaveComplete(" + (ok ? "true" : "false") + ");"
                        );
                    }
                }
                else if (type == "openExternal")
                {
                    string url = msg.ContainsKey("url") ? Convert.ToString(msg["url"]) : "";
                    OpenExternalUrl(url);
                }
                else if (type == "checkUpdate")
                {
                    int reqId = msg.ContainsKey("id") ? Convert.ToInt32(msg["id"]) : 0;
                    Dictionary<string, object> result = await Task.Run(() => FetchLatestRelease());
                    if (webView != null && webView.CoreWebView2 != null && !IsDisposed)
                    {
                        string serialized = json.Serialize(result);
                        await webView.CoreWebView2.ExecuteScriptAsync(
                            "window.__orbitResolveUpdate && window.__orbitResolveUpdate(" + reqId + ", " + serialized + ");"
                        );
                    }
                }
            }
            catch
            {
            }
        }

        private bool HandleSaveFile(string filename, string mimeType, string content)
        {
            string safeName = SanitizeFilename(filename);
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "保存文件";
                dlg.InitialDirectory = GetDownloadsFolder();
                dlg.FileName = safeName;
                dlg.Filter = BuildFilter(safeName, mimeType);
                dlg.OverwritePrompt = true;

                if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(dlg.FileName))
                {
                    return false;
                }

                try
                {
                    byte[] bytes;
                    if (!string.IsNullOrEmpty(content) && content.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                    {
                        int comma = content.IndexOf(',');
                        if (comma < 0) throw new InvalidOperationException("Invalid data URL");
                        bytes = Convert.FromBase64String(content.Substring(comma + 1));
                    }
                    else
                    {
                        bytes = Encoding.UTF8.GetBytes(content ?? "");
                    }
                    File.WriteAllBytes(dlg.FileName, bytes);
                    return true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "无法写入文件：\n" + ex.Message, "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
        }

        private static string BuildFilter(string filename, string mimeType)
        {
            string lowerName = (filename ?? "").ToLowerInvariant();
            string lowerMime = (mimeType ?? "").ToLowerInvariant();
            if (lowerMime.Contains("json") || lowerName.EndsWith(".json"))
                return "Orbit 备份文件 (*.json)|*.json|所有文件 (*.*)|*.*";
            if (lowerMime.Contains("png") || lowerName.EndsWith(".png"))
                return "PNG 图片 (*.png)|*.png|所有文件 (*.*)|*.*";
            if (lowerMime.Contains("jpeg") || lowerMime.Contains("jpg") || lowerName.EndsWith(".jpg") || lowerName.EndsWith(".jpeg"))
                return "JPEG 图片 (*.jpg;*.jpeg)|*.jpg;*.jpeg|所有文件 (*.*)|*.*";
            return "所有文件 (*.*)|*.*";
        }

        private static string SanitizeFilename(string name)
        {
            string s = string.IsNullOrWhiteSpace(name) ? "orbit-export" : name.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                s = s.Replace(c, '_');
            }
            return string.IsNullOrWhiteSpace(s) ? "orbit-export" : s;
        }

        private static string GetDownloadsFolder()
        {
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string dl = Path.Combine(profile, "Downloads");
            if (Directory.Exists(dl)) return dl;
            return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        private static void OpenExternalUrl(string rawUrl)
        {
            if (string.IsNullOrWhiteSpace(rawUrl)) return;
            if (!rawUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                !rawUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(rawUrl);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch
            {
            }
        }

        private Dictionary<string, object> HttpGetJson(string url, string accept)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Accept = accept;
            req.UserAgent = "Orbit-Stars-Windows/" + APP_VERSION;
            req.Timeout = 12000;
            req.ReadWriteTimeout = 12000;
            req.AllowAutoRedirect = true;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;

            using (HttpWebResponse res = (HttpWebResponse)req.GetResponse())
            {
                int code = (int)res.StatusCode;
                if (code < 200 || code >= 300) return null;
                using (Stream st = res.GetResponseStream())
                using (StreamReader sr = new StreamReader(st, Encoding.UTF8))
                {
                    string body = sr.ReadToEnd();
                    return json.Deserialize<Dictionary<string, object>>(body);
                }
            }
        }

        private Dictionary<string, object> FetchLatestRelease()
        {
            Dictionary<string, object> outObj = new Dictionary<string, object>();
            try
            {
                // 1. Try GitHub REST API first (full notes + exact asset sizes)
                Dictionary<string, object> apiData = null;
                try
                {
                    apiData = HttpGetJson(
                        "https://api.github.com/repos/" + GITHUB_REPO + "/releases/latest",
                        "application/vnd.github+json"
                    );
                }
                catch
                {
                    apiData = null;
                }

                if (apiData != null && apiData.ContainsKey("tag_name") && !string.IsNullOrEmpty(Convert.ToString(apiData["tag_name"])))
                {
                    outObj["ok"] = true;
                    outObj["tagName"] = Convert.ToString(apiData["tag_name"]);
                    outObj["name"] = apiData.ContainsKey("name") ? Convert.ToString(apiData["name"]) : outObj["tagName"];
                    outObj["body"] = apiData.ContainsKey("body") ? Convert.ToString(apiData["body"]) : "";
                    outObj["htmlUrl"] = apiData.ContainsKey("html_url") ? Convert.ToString(apiData["html_url"]) : RELEASES_PAGE;
                    outObj["publishedAt"] = apiData.ContainsKey("published_at") ? Convert.ToString(apiData["published_at"]) : "";

                    List<Dictionary<string, object>> dstAssets = new List<Dictionary<string, object>>();
                    if (apiData.ContainsKey("assets") && apiData["assets"] is System.Collections.IEnumerable)
                    {
                        foreach (object item in (System.Collections.IEnumerable)apiData["assets"])
                        {
                            Dictionary<string, object> a = item as Dictionary<string, object>;
                            if (a == null) continue;
                            Dictionary<string, object> mapped = new Dictionary<string, object>();
                            mapped["name"] = a.ContainsKey("name") ? Convert.ToString(a["name"]) : "";
                            mapped["size"] = a.ContainsKey("size") ? Convert.ToInt64(a["size"]) : 0L;
                            mapped["downloadUrl"] = a.ContainsKey("browser_download_url") ? Convert.ToString(a["browser_download_url"]) : "";
                            dstAssets.Add(mapped);
                        }
                    }
                    outObj["assets"] = dstAssets;
                    return outObj;
                }

                // 2. Rate-limit-free fallback via github.com web JSON endpoint
                Dictionary<string, object> webData = HttpGetJson(RELEASES_PAGE, "application/json");
                if (webData != null && webData.ContainsKey("tag_name") && !string.IsNullOrEmpty(Convert.ToString(webData["tag_name"])))
                {
                    string tag = Convert.ToString(webData["tag_name"]);
                    string encTag = Uri.EscapeDataString(tag);
                    outObj["ok"] = true;
                    outObj["tagName"] = tag;
                    outObj["name"] = "铸星 · Orbit " + tag;
                    outObj["body"] = "";
                    outObj["htmlUrl"] = "https://github.com/" + GITHUB_REPO + "/releases/tag/" + encTag;
                    outObj["publishedAt"] = "";

                    List<Dictionary<string, object>> dstAssets = new List<Dictionary<string, object>>();
                    Dictionary<string, object> winAsset = new Dictionary<string, object>();
                    winAsset["name"] = "Orbit-" + tag + "-Windows-Setup.exe";
                    winAsset["size"] = 0L;
                    winAsset["downloadUrl"] = "https://github.com/" + GITHUB_REPO + "/releases/download/" + encTag + "/Orbit-" + encTag + "-Windows-Setup.exe";
                    dstAssets.Add(winAsset);

                    Dictionary<string, object> apkAsset = new Dictionary<string, object>();
                    apkAsset["name"] = "Orbit-" + tag + ".apk";
                    apkAsset["size"] = 0L;
                    apkAsset["downloadUrl"] = "https://github.com/" + GITHUB_REPO + "/releases/download/" + encTag + "/Orbit-" + encTag + ".apk";
                    dstAssets.Add(apkAsset);

                    outObj["assets"] = dstAssets;
                    return outObj;
                }

                outObj["ok"] = false;
                outObj["error"] = "Unable to fetch latest release";
                return outObj;
            }
            catch (Exception ex)
            {
                outObj["ok"] = false;
                outObj["error"] = ex.Message;
                return outObj;
            }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            // Enable TLS 1.2 + TLS 1.3 for GitHub HTTPS requests on .NET Framework 4.8
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288;
            }
            catch
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            }

            try
            {
                NativeMethods.SetProcessDpiAwarenessContext(NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
            }
            catch
            {
            }

            uint activateMsg = NativeMethods.RegisterWindowMessage("ORBIT_STARS_DESKTOP_ACTIVATE");
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\OrbitStarsDesktopSingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    NativeMethods.PostMessage(new IntPtr(NativeMethods.HWND_BROADCAST), activateMsg, IntPtr.Zero, IntPtr.Zero);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new OrbitForm(activateMsg));
            }
        }
    }
}
