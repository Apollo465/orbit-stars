package com.orbit.stars;

import android.app.Activity;
import android.content.ClipData;
import android.content.Intent;
import android.graphics.Color;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.provider.MediaStore;
import android.view.View;
import android.view.Window;
import android.view.WindowInsets;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.ValueCallback;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Toast;

import androidx.core.content.FileProvider;
import androidx.webkit.WebViewAssetLoader;

import java.io.BufferedReader;
import java.io.File;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.Locale;

import org.json.JSONArray;
import org.json.JSONObject;

public final class MainActivity extends Activity {
    private static final int FILE_CHOOSER_REQUEST = 4101;
    private static final int SAVE_FILE_REQUEST = 4102;
    private static final String APP_ASSET_URL = "https://appassets.androidplatform.net/assets/index.html";

    private WebView webView;
    private ValueCallback<Uri[]> fileCallback;
    private Uri cameraUri;
    private File pendingCameraFile;
    private String pendingSaveName;
    private String pendingSaveMime;
    private String pendingSaveContent;
    private int safeTopDp = 0;
    private int safeBottomDp = 0;
    private boolean webPageReady = false;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);

        safeTopDp = readStatusBarHeightDp();

        webView = new WebView(this);
        webView.setBackgroundColor(Color.rgb(16, 21, 41));
        webView.setOverScrollMode(View.OVER_SCROLL_NEVER);
        webView.setHorizontalScrollBarEnabled(false);
        setContentView(webView);

        // Configure Edge-to-Edge strictly AFTER setContentView() and defensively wrapped!
        configureEdgeToEdge();

        try {
            webView.setOnApplyWindowInsetsListener((view, insets) -> {
                try {
                    float density = getResources().getDisplayMetrics().density;
                    int[] tb = extractSystemBarInsetsPx(insets);
                    if (tb[0] > 0) {
                        safeTopDp = Math.round(tb[0] / Math.max(1f, density));
                    }
                    safeBottomDp = Math.max(0, Math.round(tb[1] / Math.max(1f, density)));
                    if (webPageReady) {
                        pushSafeInsetsToWeb();
                    }
                } catch (Throwable ignored) {
                }
                return insets;
            });
        } catch (Throwable ignored) {
        }

        WebViewAssetLoader assetLoader = new WebViewAssetLoader.Builder()
                .addPathHandler("/assets/", new WebViewAssetLoader.AssetsPathHandler(this))
                .build();

        WebSettings settings = webView.getSettings();
        settings.setJavaScriptEnabled(true);
        settings.setDomStorageEnabled(true);
        settings.setDatabaseEnabled(true);
        settings.setCacheMode(WebSettings.LOAD_NO_CACHE);
        settings.setAllowFileAccess(false);
        settings.setAllowContentAccess(true);
        settings.setSupportZoom(false);
        settings.setBuiltInZoomControls(false);
        settings.setDisplayZoomControls(false);
        settings.setUseWideViewPort(true);
        settings.setLoadWithOverviewMode(false);
        settings.setLoadsImagesAutomatically(true);
        settings.setDefaultTextEncodingName("UTF-8");
        settings.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        try {
            webView.clearCache(true);
        } catch (Throwable ignored) {
        }

        webView.setWebViewClient(new WebViewClient() {
            @Override
            public android.webkit.WebResourceResponse shouldInterceptRequest(WebView view, WebResourceRequest request) {
                return assetLoader.shouldInterceptRequest(request.getUrl());
            }

            @Override
            @SuppressWarnings("deprecation")
            public android.webkit.WebResourceResponse shouldInterceptRequest(WebView view, String url) {
                return assetLoader.shouldInterceptRequest(Uri.parse(url));
            }

            @Override
            public void onPageFinished(WebView view, String url) {
                super.onPageFinished(view, url);
                webPageReady = true;
                pushSafeInsetsToWeb();
            }
        });

        webView.setWebChromeClient(new WebChromeClient() {
            @Override
            public boolean onShowFileChooser(WebView view, ValueCallback<Uri[]> callback, FileChooserParams params) {
                if (fileCallback != null) {
                    fileCallback.onReceiveValue(null);
                }
                fileCallback = callback;
                openFilePicker(params);
                return true;
            }
        });

        webView.addJavascriptInterface(new OrbitNativeBridge(), "OrbitNative");
        webView.loadUrl(APP_ASSET_URL);
        webView.post(() -> {
            applySystemBarAppearance(false);
            try {
                webView.requestApplyInsets();
            } catch (Throwable ignored) {
            }
        });
    }

    private int readStatusBarHeightDp() {
        try {
            int resId = getResources().getIdentifier("status_bar_height", "dimen", "android");
            if (resId > 0) {
                int px = getResources().getDimensionPixelSize(resId);
                float density = getResources().getDisplayMetrics().density;
                return Math.max(0, Math.round(px / Math.max(1f, density)));
            }
        } catch (Throwable ignored) {
        }
        return 24;
    }

    private int[] extractSystemBarInsetsPx(WindowInsets insets) {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
            return Api30Helper.getSystemBarTopBottom(insets);
        }
        @SuppressWarnings("deprecation")
        int top = insets.getSystemWindowInsetTop();
        @SuppressWarnings("deprecation")
        int bottom = insets.getSystemWindowInsetBottom();
        return new int[]{top, bottom};
    }

    @SuppressWarnings("deprecation")
    private void configureEdgeToEdge() {
        try {
            Window window = getWindow();
            if (window == null) return;
            window.clearFlags(WindowManager.LayoutParams.FLAG_TRANSLUCENT_STATUS | WindowManager.LayoutParams.FLAG_TRANSLUCENT_NAVIGATION);
            window.addFlags(WindowManager.LayoutParams.FLAG_DRAWS_SYSTEM_BAR_BACKGROUNDS);
            window.setStatusBarColor(Color.TRANSPARENT);
            window.setNavigationBarColor(Color.TRANSPARENT);
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
                Api28Helper.setCutoutShortEdges(window);
            }
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                Api29Helper.disableBarContrast(window);
            }
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
                Api30Helper.setDecorFitsSystemWindows(window, false);
            } else {
                View decor = window.getDecorView();
                if (decor != null) {
                    decor.setSystemUiVisibility(
                            View.SYSTEM_UI_FLAG_LAYOUT_STABLE
                                    | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN
                                    | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION
                    );
                }
            }
        } catch (Throwable ignored) {
        }
    }

    @SuppressWarnings("deprecation")
    private void applySystemBarAppearance(boolean lightBackground) {
        try {
            Window window = getWindow();
            if (window != null) {
                if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
                    Api30Helper.setLightSystemBars(window, lightBackground);
                } else {
                    View decor = window.getDecorView();
                    if (decor != null) {
                        int flags = decor.getSystemUiVisibility();
                        if (lightBackground) {
                            flags |= View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
                            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
                                flags |= View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR;
                            }
                        } else {
                            flags &= ~View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
                            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
                                flags &= ~View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR;
                            }
                        }
                        decor.setSystemUiVisibility(flags);
                    }
                }
            }
            if (webView != null) {
                webView.setBackgroundColor(lightBackground ? Color.rgb(253, 242, 223) : Color.rgb(16, 21, 41));
            }
        } catch (Throwable ignored) {
        }
    }

    private static final class Api28Helper {
        static void setCutoutShortEdges(Window window) {
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
                WindowManager.LayoutParams lp = window.getAttributes();
                lp.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES;
                window.setAttributes(lp);
            }
        }
    }

    private static final class Api29Helper {
        static void disableBarContrast(Window window) {
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                window.setStatusBarContrastEnforced(false);
                window.setNavigationBarContrastEnforced(false);
            }
        }
    }

    private static final class Api30Helper {
        static void setDecorFitsSystemWindows(Window window, boolean fits) {
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
                window.setDecorFitsSystemWindows(fits);
            }
        }

        static void setLightSystemBars(Window window, boolean light) {
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
                android.view.WindowInsetsController controller = window.getInsetsController();
                if (controller != null) {
                    int mask = android.view.WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS
                            | android.view.WindowInsetsController.APPEARANCE_LIGHT_NAVIGATION_BARS;
                    controller.setSystemBarsAppearance(light ? mask : 0, mask);
                }
            }
        }

        static int[] getSystemBarTopBottom(WindowInsets insets) {
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
                android.graphics.Insets sys = insets.getInsets(
                        WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout()
                );
                return new int[]{sys.top, sys.bottom};
            }
            return new int[]{0, 0};
        }
    }

    private void pushSafeInsetsToWeb() {
        if (webView == null) return;
        String js = "document.documentElement.style.setProperty('--safe-top','" + safeTopDp + "px');"
                + "document.documentElement.style.setProperty('--safe-bottom','" + safeBottomDp + "px');";
        webView.evaluateJavascript(js, null);
    }

    private void openFilePicker(WebChromeClient.FileChooserParams params) {
        String[] acceptTypes = params.getAcceptTypes();
        boolean wantsImages = false;
        for (String type : acceptTypes) {
            if (type != null && type.toLowerCase(Locale.ROOT).startsWith("image/")) {
                wantsImages = true;
                break;
            }
        }

        // Direct one-tap launch into the native Android Camera when HTML requests capture="environment"
        if (wantsImages && params.isCaptureEnabled()) {
            Intent camera = createCameraIntent();
            if (camera != null) {
                try {
                    startActivityForResult(camera, FILE_CHOOSER_REQUEST);
                    return;
                } catch (Exception ignored) {
                    if (pendingCameraFile != null) {
                        pendingCameraFile.delete();
                    }
                    cameraUri = null;
                    pendingCameraFile = null;
                }
            }
        }

        Intent picker = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        picker.addCategory(Intent.CATEGORY_OPENABLE);
        picker.setType(wantsImages ? "image/*" : "*/*");
        picker.putExtra(Intent.EXTRA_ALLOW_MULTIPLE, params.getMode() == WebChromeClient.FileChooserParams.MODE_OPEN_MULTIPLE);
        if (!wantsImages) {
            picker.putExtra(Intent.EXTRA_MIME_TYPES, new String[]{"application/json", "text/json", "text/plain"});
        }

        Intent chooser = Intent.createChooser(picker, wantsImages ? "选择照片" : "选择备份文件");
        if (wantsImages) {
            Intent camera = createCameraIntent();
            if (camera != null) {
                chooser.putExtra(Intent.EXTRA_INITIAL_INTENTS, new Intent[]{camera});
            }
        }

        try {
            startActivityForResult(chooser, FILE_CHOOSER_REQUEST);
        } catch (Exception error) {
            fileCallback = null;
            Toast.makeText(this, "无法打开文件选择器", Toast.LENGTH_SHORT).show();
        }
    }

    private Intent createCameraIntent() {
        try {
            File directory = new File(getCacheDir(), "camera");
            if (!directory.exists() && !directory.mkdirs()) {
                return null;
            }
            File photo = File.createTempFile("orbit-camera-", ".jpg", directory);
            pendingCameraFile = photo;
            cameraUri = FileProvider.getUriForFile(this, getPackageName() + ".fileprovider", photo);

            Intent camera = new Intent(MediaStore.ACTION_IMAGE_CAPTURE);
            camera.putExtra(MediaStore.EXTRA_OUTPUT, cameraUri);
            camera.setClipData(ClipData.newRawUri("Orbit camera photo", cameraUri));
            camera.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION | Intent.FLAG_GRANT_WRITE_URI_PERMISSION);
            return camera;
        } catch (Exception error) {
            cameraUri = null;
            pendingCameraFile = null;
            return null;
        }
    }

    @Override
    @SuppressWarnings("deprecation")
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode == FILE_CHOOSER_REQUEST) {
            Uri[] results = null;
            if (resultCode == RESULT_OK) {
                if (data != null && data.getData() != null) {
                    results = new Uri[]{data.getData()};
                } else if (cameraUri != null) {
                    results = new Uri[]{cameraUri};
                }
            }
            if (fileCallback != null) {
                fileCallback.onReceiveValue(results);
                fileCallback = null;
            }
            boolean selectedCameraPhoto = results != null && cameraUri != null && results[0].equals(cameraUri);
            if (!selectedCameraPhoto && pendingCameraFile != null) {
                pendingCameraFile.delete();
            }
            cameraUri = null;
            pendingCameraFile = null;
            return;
        }

        if (requestCode == SAVE_FILE_REQUEST) {
            if (resultCode == RESULT_OK && data != null && data.getData() != null) {
                writePendingFile(data.getData());
            } else {
                clearPendingFile();
                Toast.makeText(this, "已取消保存", Toast.LENGTH_SHORT).show();
                notifyWebSaveResult(false);
            }
        }
    }

    private void writePendingFile(Uri destination) {
        try {
            byte[] bytes;
            if (pendingSaveContent != null && pendingSaveContent.startsWith("data:")) {
                int comma = pendingSaveContent.indexOf(',');
                if (comma < 0) {
                    throw new IllegalArgumentException("Invalid image data");
                }
                bytes = android.util.Base64.decode(pendingSaveContent.substring(comma + 1), android.util.Base64.DEFAULT);
            } else {
                bytes = (pendingSaveContent == null ? "" : pendingSaveContent).getBytes(StandardCharsets.UTF_8);
            }

            try (OutputStream output = getContentResolver().openOutputStream(destination, "w")) {
                if (output == null) {
                    throw new IllegalStateException("Unable to open destination");
                }
                output.write(bytes);
                output.flush();
            }
            Toast.makeText(this, "已保存到所选位置", Toast.LENGTH_LONG).show();
            notifyWebSaveResult(true);
        } catch (Exception error) {
            Toast.makeText(this, "保存失败，请重试", Toast.LENGTH_LONG).show();
            notifyWebSaveResult(false);
        } finally {
            clearPendingFile();
        }
    }

    private void clearPendingFile() {
        pendingSaveName = null;
        pendingSaveMime = null;
        pendingSaveContent = null;
    }

    private void requestSaveFile(String filename, String mimeType, String content) {
        if (pendingSaveContent != null) {
            Toast.makeText(this, "已有保存操作正在进行", Toast.LENGTH_SHORT).show();
            return;
        }
        pendingSaveName = sanitizeFilename(filename);
        pendingSaveMime = mimeType == null || mimeType.isEmpty() ? "application/octet-stream" : mimeType;
        pendingSaveContent = content;

        Intent intent = new Intent(Intent.ACTION_CREATE_DOCUMENT);
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        intent.setType(pendingSaveMime);
        intent.putExtra(Intent.EXTRA_TITLE, pendingSaveName);
        try {
            startActivityForResult(intent, SAVE_FILE_REQUEST);
        } catch (Exception error) {
            clearPendingFile();
            Toast.makeText(this, "无法打开保存位置选择器", Toast.LENGTH_SHORT).show();
            notifyWebSaveResult(false);
        }
    }

    private void notifyWebSaveResult(boolean success) {
        if (webView != null) {
            String result = success ? "true" : "false";
            webView.evaluateJavascript("window.orbitNativeSaveComplete && window.orbitNativeSaveComplete(" + result + ")", null);
        }
    }

    private String sanitizeFilename(String filename) {
        String safe = filename == null ? "orbit-export" : filename.replaceAll("[\\\\/:*?\"<>|]", "_").trim();
        return safe.isEmpty() ? "orbit-export" : safe;
    }

    private JSONObject httpGetJson(String rawUrl, String acceptHeader) throws Exception {
        HttpURLConnection conn = null;
        try {
            URL url = new URL(rawUrl);
            conn = (HttpURLConnection) url.openConnection();
            conn.setInstanceFollowRedirects(true);
            conn.setRequestMethod("GET");
            conn.setConnectTimeout(12000);
            conn.setReadTimeout(12000);
            conn.setRequestProperty("Accept", acceptHeader);
            conn.setRequestProperty("User-Agent", "Orbit-Stars-Android/1.1.0");
            int code = conn.getResponseCode();
            if (code >= 200 && code < 300) {
                StringBuilder sb = new StringBuilder();
                try (BufferedReader br = new BufferedReader(new InputStreamReader(conn.getInputStream(), StandardCharsets.UTF_8))) {
                    String line;
                    while ((line = br.readLine()) != null) {
                        sb.append(line);
                    }
                }
                return new JSONObject(sb.toString());
            }
            return null;
        } finally {
            if (conn != null) {
                conn.disconnect();
            }
        }
    }

    private void fetchLatestReleaseForWeb() {
        new Thread(() -> {
            JSONObject out = new JSONObject();
            try {
                // 1. Try GitHub REST API first (full notes & asset sizes)
                JSONObject data = httpGetJson(
                        "https://api.github.com/repos/Apollo465/orbit-stars/releases/latest",
                        "application/vnd.github+json"
                );
                if (data != null && !data.optString("tag_name", "").isEmpty()) {
                    out.put("ok", true);
                    out.put("tagName", data.optString("tag_name", ""));
                    out.put("name", data.optString("name", data.optString("tag_name", "")));
                    out.put("body", data.optString("body", ""));
                    out.put("htmlUrl", data.optString("html_url", "https://github.com/Apollo465/orbit-stars/releases/latest"));
                    out.put("publishedAt", data.optString("published_at", ""));
                    JSONArray srcAssets = data.optJSONArray("assets");
                    JSONArray dstAssets = new JSONArray();
                    if (srcAssets != null) {
                        for (int i = 0; i < srcAssets.length(); i++) {
                            JSONObject a = srcAssets.optJSONObject(i);
                            if (a != null) {
                                JSONObject item = new JSONObject();
                                item.put("name", a.optString("name", ""));
                                item.put("size", a.optLong("size", 0));
                                item.put("downloadUrl", a.optString("browser_download_url", ""));
                                dstAssets.put(item);
                            }
                        }
                    }
                    out.put("assets", dstAssets);
                } else {
                    // 2. Fallback to rate-limit-free github.com web JSON endpoint
                    JSONObject webData = httpGetJson(
                            "https://github.com/Apollo465/orbit-stars/releases/latest",
                            "application/json"
                    );
                    if (webData != null && !webData.optString("tag_name", "").isEmpty()) {
                        String tag = webData.optString("tag_name", "");
                        out.put("ok", true);
                        out.put("tagName", tag);
                        out.put("name", "铸星 · Orbit " + tag);
                        out.put("body", "");
                        out.put("htmlUrl", "https://github.com/Apollo465/orbit-stars/releases/tag/" + tag);
                        out.put("publishedAt", "");
                        JSONArray dstAssets = new JSONArray();
                        JSONObject apkAsset = new JSONObject();
                        apkAsset.put("name", "Orbit-" + tag + ".apk");
                        apkAsset.put("size", 0);
                        apkAsset.put("downloadUrl", "https://github.com/Apollo465/orbit-stars/releases/download/" + tag + "/Orbit-" + tag + ".apk");
                        dstAssets.put(apkAsset);
                        JSONObject winAsset = new JSONObject();
                        winAsset.put("name", "Orbit-" + tag + "-Windows-Setup.exe");
                        winAsset.put("size", 0);
                        winAsset.put("downloadUrl", "https://github.com/Apollo465/orbit-stars/releases/download/" + tag + "/Orbit-" + tag + "-Windows-Setup.exe");
                        dstAssets.put(winAsset);
                        out.put("assets", dstAssets);
                    } else {
                        out.put("ok", false);
                        out.put("error", "Unable to fetch latest release");
                    }
                }
            } catch (Exception e) {
                try {
                    out.put("ok", false);
                    out.put("error", e.getMessage() == null ? "Network error" : e.getMessage());
                } catch (Exception ignored) {
                }
            }
            final String jsonPayload = JSONObject.quote(out.toString());
            runOnUiThread(() -> {
                if (webView != null) {
                    webView.evaluateJavascript("window.orbitNativeUpdateResult && window.orbitNativeUpdateResult(" + jsonPayload + ")", null);
                }
            });
        }).start();
    }

    private void openExternalUrl(String rawUrl) {
        try {
            if (rawUrl == null || !(rawUrl.startsWith("https://") || rawUrl.startsWith("http://"))) {
                return;
            }
            Intent intent = new Intent(Intent.ACTION_VIEW, Uri.parse(rawUrl));
            intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            startActivity(intent);
        } catch (Exception error) {
            Toast.makeText(this, "无法打开浏览器下载链接", Toast.LENGTH_SHORT).show();
        }
    }

    private final class OrbitNativeBridge {
        @JavascriptInterface
        public String getPlatform() {
            return "android";
        }

        @JavascriptInterface
        public void saveFile(String filename, String mimeType, String content) {
            runOnUiThread(() -> requestSaveFile(filename, mimeType, content));
        }

        @JavascriptInterface
        public void setSystemBarStyle(boolean lightBackground) {
            runOnUiThread(() -> applySystemBarAppearance(lightBackground));
        }

        @JavascriptInterface
        public void checkForUpdates() {
            fetchLatestReleaseForWeb();
        }

        @JavascriptInterface
        public void openExternal(String url) {
            runOnUiThread(() -> openExternalUrl(url));
        }
    }

    @Override
    @SuppressWarnings("deprecation")
    public void onBackPressed() {
        if (webView == null) {
            super.onBackPressed();
            return;
        }
        webView.evaluateJavascript(
                "(function(){const d=document.querySelector('dialog[open]');if(d){d.close();return 'dialog';}if(document.body.dataset.page==='record'||document.body.dataset.page==='cosmos'){const b=document.getElementById('navHomeBtn');if(b)b.click();return 'home';}return 'exit';})()",
                result -> {
                    if ("\"exit\"".equals(result)) {
                        finish();
                    }
                });
    }

    @Override
    protected void onDestroy() {
        if (fileCallback != null) {
            fileCallback.onReceiveValue(null);
            fileCallback = null;
        }
        if (webView != null) {
            webView.removeJavascriptInterface("OrbitNative");
            webView.destroy();
            webView = null;
        }
        super.onDestroy();
    }
}
