$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $PSScriptRoot
$WinDir = $PSScriptRoot
$VendorDir = Join-Path $WinDir "vendor\webview2"
$OutDir = Join-Path $Root "dist-win"
$StageDir = Join-Path $OutDir "native-unpacked"
$IconPath = Join-Path $Root "desktop\build\icon.ico"

# 1. Ensure Microsoft.Web.WebView2 SDK DLLs exist (download official NuGet if missing)
$CoreDll = Join-Path $VendorDir "Microsoft.Web.WebView2.Core.dll"
$WinFormsDll = Join-Path $VendorDir "Microsoft.Web.WebView2.WinForms.dll"
$LoaderDll = Join-Path $VendorDir "WebView2Loader.dll"

if (-not ((Test-Path $CoreDll) -and (Test-Path $WinFormsDll) -and (Test-Path $LoaderDll))) {
  Write-Host "Downloading official Microsoft.Web.WebView2 SDK..."
  New-Item -ItemType Directory -Force -Path $VendorDir | Out-Null
  $idx = Invoke-RestMethod "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/index.json"
  $ver = $idx.versions | Where-Object { $_ -notmatch "-" } | Select-Object -Last 1
  $nupkg = Join-Path $env:TEMP "webview2-$ver.nupkg"
  Invoke-WebRequest -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$ver/microsoft.web.webview2.$ver.nupkg" -OutFile $nupkg -UseBasicParsing
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  $zip = [System.IO.Compression.ZipFile]::OpenRead($nupkg)
  try {
    $libPrefix = if ($zip.GetEntry("lib/net462/Microsoft.Web.WebView2.Core.dll")) { "lib/net462" } else { "lib/net45" }
    $map = @{
      "$libPrefix/Microsoft.Web.WebView2.Core.dll" = $CoreDll
      "$libPrefix/Microsoft.Web.WebView2.WinForms.dll" = $WinFormsDll
      "runtimes/win-x64/native/WebView2Loader.dll" = $LoaderDll
    }
    foreach ($k in $map.Keys) {
      $entry = $zip.GetEntry($k)
      [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $map[$k], $true)
    }
  } finally {
    $zip.Dispose()
  }
}

# 2. Prepare staging directory
if (Test-Path $StageDir) { Remove-Item -Recurse -Force $StageDir }
New-Item -ItemType Directory -Force -Path "$StageDir\assets\fonts" | Out-Null

# 3. Compile native C# WinForms + WebView2 executable via built-in .NET Framework 4.8 csc.exe
$Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $Csc)) { throw "csc.exe not found at $Csc" }

$ExeOut = Join-Path $StageDir "铸星 Orbit.exe"
Write-Host "Compiling native Windows WebView2 host -> $ExeOut"

& $Csc `
  /nologo `
  /target:winexe `
  /platform:x64 `
  /optimize+ `
  /win32icon:"$IconPath" `
  /win32manifest:"$(Join-Path $WinDir 'app.manifest')" `
  /reference:System.dll `
  /reference:System.Core.dll `
  /reference:System.Drawing.dll `
  /reference:System.Windows.Forms.dll `
  /reference:System.Web.Extensions.dll `
  /reference:"$CoreDll" `
  /reference:"$WinFormsDll" `
  /out:"$ExeOut" `
  "$(Join-Path $WinDir 'OrbitApp.cs')"

if ($LASTEXITCODE -ne 0) { throw "C# compilation failed with code $LASTEXITCODE" }

# 4. Copy minimal runtime DLLs & app assets
Copy-Item $CoreDll, $WinFormsDll, $LoaderDll -Destination $StageDir -Force
Copy-Item (Join-Path $Root "index.html") -Destination (Join-Path $StageDir "assets\index.html") -Force
Copy-Item (Join-Path $Root "fonts\*") -Destination (Join-Path $StageDir "assets\fonts") -Force

$UnpackedBytes = (Get-ChildItem $StageDir -Recurse -File | Measure-Object -Property Length -Sum).Sum
Write-Host ("Unpacked footprint: {0:N2} MB" -f ($UnpackedBytes / 1MB))

# 5. Build NSIS Setup Installer
$Makensis = @(
  (Get-Command makensis -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue),
  "C:\Program Files (x86)\NSIS\makensis.exe",
  "C:\Program Files\NSIS\makensis.exe"
) + @(Get-ChildItem "$env:LOCALAPPDATA\electron-builder\Cache\nsis" -Recurse -Filter "makensis.exe" -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName) |
  Where-Object { $_ -and (Test-Path $_) } |
  Select-Object -First 1

if (-not $Makensis) {
  throw "makensis.exe not found. Please install NSIS or run electron-builder once."
}

Write-Host "Building NSIS installer using: $Makensis"
& $Makensis /INPUTCHARSET UTF8 "$(Join-Path $WinDir 'installer.nsi')"
if ($LASTEXITCODE -ne 0) { throw "NSIS build failed with code $LASTEXITCODE" }

$SetupExe = Join-Path $OutDir "铸星-Orbit-v1.1.0-Windows-Setup.exe"
$SetupSize = (Get-Item $SetupExe).Length
Write-Host ("Built installer: {0} ({1:N2} MB)" -f $SetupExe, ($SetupSize / 1MB))
