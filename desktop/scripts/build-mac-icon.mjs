// Compiles the Icon Composer icon, icons/AppIcon.icon, into the Assets.car that macOS 26 draws the app's layered icon
// from, in build/mac-icon. The app bundle carries it in Contents/Resources, and its Info.plist names it with
// CFBundleIconName = AppIcon; earlier macOS versions use icons/icon.icns. It needs Xcode 26's actool.
import { execFileSync } from "node:child_process";
import { existsSync, mkdirSync, rmSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

if (process.platform !== "darwin")
  throw new Error("Compiling AppIcon.icon needs Xcode's actool, which only runs on a Mac.");

const desktop = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const output = join(desktop, "build", "mac-icon");
rmSync(output, { recursive: true, force: true });
mkdirSync(output, { recursive: true });

try {
  execFileSync(
    "xcrun",
    [
      "actool",
      join(desktop, "icons", "AppIcon.icon"),
      "--compile",
      output,
      "--app-icon",
      "AppIcon",
      "--include-all-app-icons",
      "--platform",
      "macosx",
      "--target-device",
      "mac",
      "--minimum-deployment-target",
      "11.0",
      "--output-partial-info-plist",
      join(output, "partial-info.plist"),
      "--output-format",
      "human-readable-text",
      "--errors",
      "--warnings",
    ],
    { stdio: "inherit" },
  );
} catch (error) {
  console.error(
    "actool couldn't compile AppIcon.icon. Icon Composer icons need Xcode 26 or later.",
  );
  throw error;
}
if (!existsSync(join(output, "Assets.car")))
  throw new Error(`actool wrote no Assets.car to ${output}`);
console.log(`Compiled the app icon: ${join(output, "Assets.car")}`);
