const { contextBridge, ipcRenderer } = require("electron");

contextBridge.exposeInMainWorld("OrbitNative", {
  platform: "windows",
  saveFile(filename, mimeType, content) {
    ipcRenderer
      .invoke("orbit:save-file", {
        filename: String(filename || "orbit-export"),
        mimeType: String(mimeType || "application/octet-stream"),
        content: typeof content === "string" ? content : ""
      })
      .then((result) => {
        if (typeof window.orbitNativeSaveComplete === "function") {
          window.orbitNativeSaveComplete(Boolean(result && result.ok));
        }
      })
      .catch(() => {
        if (typeof window.orbitNativeSaveComplete === "function") {
          window.orbitNativeSaveComplete(false);
        }
      });
  },
  setSystemBarStyle(lightBackground) {
    ipcRenderer.send("orbit:set-theme", Boolean(lightBackground));
  }
});
