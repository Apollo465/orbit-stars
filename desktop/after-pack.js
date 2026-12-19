const path = require("path");
const { rcedit } = require("rcedit");

exports.default = async function afterPack(context) {
  if (context.electronPlatformName !== "win32") return;

  const pkg = context.packager.appInfo;
  const exePath = path.join(context.appOutDir, `${pkg.productFilename}.exe`);
  const iconPath = path.resolve(__dirname, "build", "icon.ico");

  await rcedit(exePath, {
    icon: iconPath,
    "file-version": pkg.version,
    "product-version": pkg.version,
    "version-string": {
      CompanyName: "Orbit",
      FileDescription: "铸星 · Orbit — 深空星体自律观测台",
      ProductName: pkg.productName,
      OriginalFilename: `${pkg.productFilename}.exe`,
      InternalName: "orbit-stars",
      LegalCopyright: "Copyright © 2026 Orbit"
    }
  });
};
