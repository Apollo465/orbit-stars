const {
  app,
  BrowserWindow,
  Menu,
  dialog,
  ipcMain,
  nativeTheme,
  net,
  protocol,
  screen,
  session,
  shell
} = require("electron");
const fs = require("fs");
const path = require("path");

const APP_SCHEME = "app";
const APP_HOST = "orbit";
const APP_ROOT = path.resolve(__dirname, "..");
const WINDOW_STATE_FILE = "window-state.json";

const MIME_TYPES = {
  ".html": "text/html; charset=utf-8",
  ".js": "application/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".json": "application/json; charset=utf-8",
  ".woff2": "font/woff2",
  ".woff": "font/woff",
  ".ttf": "font/ttf",
  ".svg": "image/svg+xml",
  ".png": "image/png",
  ".jpg": "image/jpeg",
  ".jpeg": "image/jpeg",
  ".ico": "image/x-icon"
};

// Register a fixed, secure custom origin so localStorage and IndexedDB persist
// reliably across install locations and app updates (mirroring Android WebViewAssetLoader).
protocol.registerSchemesAsPrivileged([
  {
    scheme: APP_SCHEME,
    privileges: {
      standard: true,
      secure: true,
      supportFetchAPI: true,
      corsEnabled: true,
      stream: true
    }
  }
]);

let mainWindow = null;

function sanitizeFilename(filename) {
  const safe = String(filename || "orbit-export")
    .replace(/[\\/:*?"<>|\x00-\x1f]/g, "_")
    .trim();
  return safe || "orbit-export";
}

function getFileFilters(filename, mimeType) {
  const lowerName = filename.toLowerCase();
  const lowerMime = String(mimeType || "").toLowerCase();
  if (lowerMime.includes("json") || lowerName.endsWith(".json")) {
    return [
      { name: "Orbit 备份文件 (*.json)", extensions: ["json"] },
      { name: "所有文件", extensions: ["*"] }
    ];
  }
  if (lowerMime.includes("png") || lowerName.endsWith(".png")) {
    return [
      { name: "PNG 图片 (*.png)", extensions: ["png"] },
      { name: "所有文件", extensions: ["*"] }
    ];
  }
  if (
    lowerMime.includes("jpeg") ||
    lowerMime.includes("jpg") ||
    lowerName.endsWith(".jpg") ||
    lowerName.endsWith(".jpeg")
  ) {
    return [
      { name: "JPEG 图片 (*.jpg)", extensions: ["jpg", "jpeg"] },
      { name: "所有文件", extensions: ["*"] }
    ];
  }
  return [{ name: "所有文件", extensions: ["*"] }];
}

function getWindowStatePath() {
  return path.join(app.getPath("userData"), WINDOW_STATE_FILE);
}

function loadWindowState() {
  const defaults = { width: 1120, height: 800, maximized: false };
  try {
    const raw = fs.readFileSync(getWindowStatePath(), "utf8");
    const parsed = JSON.parse(raw);
    const width = Math.max(460, Math.min(3840, Number(parsed.width) || defaults.width));
    const height = Math.max(660, Math.min(2160, Number(parsed.height) || defaults.height));
    const state = {
      width,
      height,
      maximized: Boolean(parsed.maximized)
    };
    if (typeof parsed.x === "number" && typeof parsed.y === "number") {
      const visible = screen.getAllDisplays().some((d) => {
        const b = d.workArea;
        return (
          parsed.x + width > b.x + 80 &&
          parsed.x < b.x + b.width - 80 &&
          parsed.y + height > b.y + 80 &&
          parsed.y < b.y + b.height - 80
        );
      });
      if (visible) {
        state.x = parsed.x;
        state.y = parsed.y;
      }
    }
    return state;
  } catch (_) {
    return defaults;
  }
}

function saveWindowState(win) {
  if (!win || win.isDestroyed()) return;
  try {
    const isMax = win.isMaximized();
    const bounds = isMax ? win.getNormalBounds() : win.getBounds();
    const payload = {
      x: bounds.x,
      y: bounds.y,
      width: bounds.width,
      height: bounds.height,
      maximized: isMax
    };
    fs.writeFileSync(getWindowStatePath(), JSON.stringify(payload), "utf8");
  } catch (_) {
    // Non-fatal
  }
}

function resolveAppAsset(requestUrl) {
  const url = new URL(requestUrl);
  if (url.hostname !== APP_HOST) {
    return null;
  }
  let relPath = decodeURIComponent(url.pathname || "/");
  if (relPath === "/" || relPath === "") {
    relPath = "/index.html";
  }
  const normalized = path.posix.normalize(relPath).replace(/^\/+/, "");
  if (normalized.startsWith("..") || path.isAbsolute(normalized)) {
    return null;
  }
  // Only allow index.html and fonts/*
  if (normalized !== "index.html" && !normalized.startsWith("fonts/")) {
    return null;
  }
  const fullPath = path.resolve(APP_ROOT, normalized);
  if (!fullPath.startsWith(APP_ROOT)) {
    return null;
  }
  return fullPath;
}

function registerAppProtocol() {
  protocol.handle(APP_SCHEME, async (request) => {
    try {
      const filePath = resolveAppAsset(request.url);
      if (!filePath || !fs.existsSync(filePath)) {
        return new Response("Not Found", { status: 404 });
      }
      const data = await fs.promises.readFile(filePath);
      const ext = path.extname(filePath).toLowerCase();
      const contentType = MIME_TYPES[ext] || "application/octet-stream";
      return new Response(data, {
        status: 200,
        headers: {
          "Content-Type": contentType,
          "Cache-Control": ext === ".html" ? "no-cache" : "public, max-age=31536000, immutable"
        }
      });
    } catch (err) {
      return new Response("Internal Error", { status: 500 });
    }
  });
}

function attachContextMenu(win) {
  win.webContents.on("context-menu", (_event, params) => {
    const items = [];
    if (params.isEditable) {
      items.push(
        { label: "撤销", role: "undo", enabled: params.editFlags.canUndo },
        { label: "重做", role: "redo", enabled: params.editFlags.canRedo },
        { type: "separator" },
        { label: "剪切", role: "cut", enabled: params.editFlags.canCut },
        { label: "复制", role: "copy", enabled: params.editFlags.canCopy },
        { label: "粘贴", role: "paste", enabled: params.editFlags.canPaste },
        { type: "separator" },
        { label: "全选", role: "selectAll", enabled: params.editFlags.canSelectAll }
      );
    } else if (params.selectionText && params.selectionText.trim().length > 0) {
      items.push({ label: "复制", role: "copy" });
    }
    if (items.length > 0) {
      Menu.buildFromTemplate(items).popup({ window: win });
    }
  });
}

function createMainWindow() {
  const state = loadWindowState();
  const iconPath = path.join(APP_ROOT, "desktop", "build", "icon.png");

  nativeTheme.themeSource = "dark";

  const win = new BrowserWindow({
    title: "铸星 · Orbit",
    width: state.width,
    height: state.height,
    x: state.x,
    y: state.y,
    minWidth: 420,
    minHeight: 640,
    backgroundColor: "#101529",
    icon: fs.existsSync(iconPath) ? iconPath : undefined,
    show: false,
    autoHideMenuBar: true,
    webPreferences: {
      preload: path.join(__dirname, "preload.js"),
      contextIsolation: true,
      nodeIntegration: false,
      sandbox: true,
      spellcheck: false
    }
  });

  if (state.maximized) {
    win.maximize();
  }

  win.once("ready-to-show", () => {
    win.show();
    if (process.env.ORBIT_CAPTURE_DIR) {
      const outDir = process.env.ORBIT_CAPTURE_DIR;
      const runCapture = async () => {
        try {
          fs.mkdirSync(outDir, { recursive: true });
          const pages = [
            { id: "home", btn: "#navHomeBtn", file: "win-page1-home.png" },
            { id: "record", btn: "#navRecordBtn", file: "win-page2-record.png" },
            { id: "cosmos", btn: "#navCosmosBtn", file: "win-page3-cosmos.png" }
          ];
          await new Promise((r) => setTimeout(r, 1200));
          for (const p of pages) {
            await win.webContents.executeJavaScript(`document.querySelector('${p.btn}')?.click()`);
            await new Promise((r) => setTimeout(r, 650));
            const img = await win.webContents.capturePage();
            fs.writeFileSync(path.join(outDir, p.file), img.toPNG());
          }
          console.log("ORBIT_CAPTURE_OK");
          app.quit();
        } catch (err) {
          console.error("ORBIT_CAPTURE_ERR=" + err.message);
          app.exit(1);
        }
      };
      runCapture();
      return;
    }
    if (process.env.ORBIT_SMOKE_TEST === "1") {
      setTimeout(() => {
        win.webContents
          .executeJavaScript(
            `JSON.stringify({
              title: document.title,
              hasBridge: Boolean(window.OrbitNative && typeof window.OrbitNative.saveFile === 'function'),
              platform: window.OrbitNative && window.OrbitNative.platform,
              canvas: Boolean(document.getElementById('cosmos')),
              origin: location.origin
            })`
          )
          .then((res) => {
            console.log("ORBIT_SMOKE_RESULT=" + res);
            app.quit();
          })
          .catch((err) => {
            console.error("ORBIT_SMOKE_ERROR=" + err.message);
            app.exit(1);
          });
      }, 1500);
    }
  });

  let saveTimer = null;
  const scheduleSave = () => {
    clearTimeout(saveTimer);
    saveTimer = setTimeout(() => saveWindowState(win), 250);
  };
  win.on("resize", scheduleSave);
  win.on("move", scheduleSave);
  win.on("maximize", scheduleSave);
  win.on("unmaximize", scheduleSave);
  win.on("close", () => {
    clearTimeout(saveTimer);
    saveWindowState(win);
  });
  win.on("closed", () => {
    mainWindow = null;
  });

  // Prevent unexpected popup windows; open http(s) links in the system browser if any exist.
  win.webContents.setWindowOpenHandler(({ url }) => {
    if (url.startsWith("https://") || url.startsWith("http://")) {
      shell.openExternal(url).catch(() => {});
    }
    return { action: "deny" };
  });

  // Keyboard shortcuts: F11 for fullscreen toggle.
  win.webContents.on("before-input-event", (event, input) => {
    if (input.type === "keyDown" && input.key === "F11") {
      win.setFullScreen(!win.isFullScreen());
      event.preventDefault();
    }
  });

  attachContextMenu(win);
  win.loadURL(`${APP_SCHEME}://${APP_HOST}/index.html`);
  mainWindow = win;
  return win;
}

ipcMain.handle("orbit:save-file", async (event, payload) => {
  const win = BrowserWindow.fromWebContents(event.sender) || mainWindow;
  const safeName = sanitizeFilename(payload && payload.filename);
  const mimeType = (payload && payload.mimeType) || "application/octet-stream";
  const content = (payload && payload.content) || "";

  const defaultDir = app.getPath("downloads") || app.getPath("documents");
  const { canceled, filePath } = await dialog.showSaveDialog(win, {
    title: "保存文件",
    defaultPath: path.join(defaultDir, safeName),
    filters: getFileFilters(safeName, mimeType)
  });

  if (canceled || !filePath) {
    return { ok: false };
  }

  try {
    let buffer;
    if (content.startsWith("data:")) {
      const comma = content.indexOf(",");
      if (comma < 0) {
        throw new Error("Invalid data URL");
      }
      buffer = Buffer.from(content.slice(comma + 1), "base64");
    } else {
      buffer = Buffer.from(content, "utf8");
    }
    await fs.promises.writeFile(filePath, buffer);
    return { ok: true, filePath };
  } catch (err) {
    dialog.showErrorBox("保存失败", `无法写入文件：\n${err.message}`);
    return { ok: false };
  }
});

ipcMain.on("orbit:set-theme", (event, lightBackground) => {
  const isLight = Boolean(lightBackground);
  nativeTheme.themeSource = isLight ? "light" : "dark";
  const win = BrowserWindow.fromWebContents(event.sender) || mainWindow;
  if (win && !win.isDestroyed()) {
    win.setBackgroundColor(isLight ? "#FDF2DF" : "#101529");
  }
});

ipcMain.handle("orbit:check-update", async () => {
  const apiUrl = "https://api.github.com/repos/Apollo465/orbit-stars/releases/latest";
  const webLatestUrl = "https://github.com/Apollo465/orbit-stars/releases/latest";
  const ua = `Orbit-Stars-Windows/${app.getVersion()}`;

  const fetchJsonWithTimeout = async (url, accept) => {
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), 12000);
    try {
      const res = await net.fetch(url, {
        method: "GET",
        signal: controller.signal,
        headers: { Accept: accept, "User-Agent": ua }
      });
      if (!res.ok) return { ok: false, status: res.status };
      const data = await res.json();
      return { ok: true, data };
    } finally {
      clearTimeout(timer);
    }
  };

  try {
    // 1. Try GitHub REST API first (includes full release notes & exact asset sizes)
    const apiRes = await fetchJsonWithTimeout(apiUrl, "application/vnd.github+json");
    if (apiRes.ok && apiRes.data && apiRes.data.tag_name) {
      const data = apiRes.data;
      return {
        ok: true,
        tagName: String(data.tag_name || ""),
        name: String(data.name || data.tag_name || ""),
        body: String(data.body || ""),
        htmlUrl: String(data.html_url || webLatestUrl),
        publishedAt: String(data.published_at || ""),
        assets: Array.isArray(data.assets)
          ? data.assets.map((a) => ({
              name: String(a.name || ""),
              size: Number(a.size || 0),
              downloadUrl: String(a.browser_download_url || "")
            }))
          : []
      };
    }

    // 2. Fallback to rate-limit-free github.com web JSON endpoint (never hits 60/hr API quota!)
    const webRes = await fetchJsonWithTimeout(webLatestUrl, "application/json");
    if (webRes.ok && webRes.data && webRes.data.tag_name) {
      const tag = String(webRes.data.tag_name);
      return {
        ok: true,
        tagName: tag,
        name: `铸星 · Orbit ${tag}`,
        body: "",
        htmlUrl: `https://github.com/Apollo465/orbit-stars/releases/tag/${encodeURIComponent(tag)}`,
        publishedAt: "",
        assets: [
          {
            name: `Orbit-${tag}-Windows-Setup.exe`,
            size: 0,
            downloadUrl: `https://github.com/Apollo465/orbit-stars/releases/download/${encodeURIComponent(tag)}/Orbit-${encodeURIComponent(tag)}-Windows-Setup.exe`
          },
          {
            name: `Orbit-${tag}.apk`,
            size: 0,
            downloadUrl: `https://github.com/Apollo465/orbit-stars/releases/download/${encodeURIComponent(tag)}/Orbit-${encodeURIComponent(tag)}.apk`
          }
        ]
      };
    }

    return { ok: false, error: apiRes.status ? `HTTP ${apiRes.status}` : "Network error" };
  } catch (err) {
    return { ok: false, error: err && err.message ? err.message : "Network error" };
  }
});

ipcMain.handle("orbit:open-external", async (_event, rawUrl) => {
  try {
    const parsed = new URL(String(rawUrl || ""));
    if (parsed.protocol !== "https:" && parsed.protocol !== "http:") {
      return { ok: false };
    }
    await shell.openExternal(parsed.toString());
    return { ok: true };
  } catch (_) {
    return { ok: false };
  }
});

const gotLock = app.requestSingleInstanceLock();
if (!gotLock) {
  app.quit();
} else {
  app.setAppUserModelId("com.orbit.stars");

  app.on("second-instance", () => {
    if (mainWindow) {
      if (mainWindow.isMinimized()) mainWindow.restore();
      mainWindow.focus();
    }
  });

  app.whenReady().then(() => {
    Menu.setApplicationMenu(null);
    registerAppProtocol();

    // Fallback handler for any standard browser <a download> triggers.
    session.defaultSession.on("will-download", (_event, item) => {
      const safeName = sanitizeFilename(item.getFilename());
      const defaultDir = app.getPath("downloads") || app.getPath("documents");
      item.setSaveDialogOptions({
        title: "保存文件",
        defaultPath: path.join(defaultDir, safeName),
        filters: getFileFilters(safeName, item.getMimeType())
      });
    });

    createMainWindow();

    app.on("activate", () => {
      if (BrowserWindow.getAllWindows().length === 0) {
        createMainWindow();
      }
    });
  });

  app.on("window-all-closed", () => {
    if (process.platform !== "darwin") {
      app.quit();
    }
  });
}
