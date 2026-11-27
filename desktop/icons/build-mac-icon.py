#!/usr/bin/env python3
"""Compile an Icon Composer project (.icon) into macOS app icon assets.

Uses Xcode's `actool`, so it only runs on a Mac with Xcode 26 or newer.

    python3 desktop/icons/build-mac-icon.py                       # AppIcon.icon
    python3 desktop/icons/build-mac-icon.py AppIcon-Fluent.icon   # any .icon project

Writes to desktop/icons/build/mac/<name>/ (git-ignored):
    Assets.car       - Liquid Glass icon for macOS 26+
    <name>.icns      - flat fallback for older macOS
    partial.plist    - CFBundleIconName / CFBundleIconFile keys to merge into Info.plist
    <name>.iconset   - PNGs extracted from the .icns, for previews
(<name> is the .icon project's file name, e.g. AppIcon.)
"""
import argparse
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent


def main() -> int:
    if sys.platform != "darwin":
        print("build-mac-icon: building the macOS icon requires a Mac client "
              "(Xcode's actool compiles Icon Composer projects).\n"
              "Run this script on a Mac, or use build-fluent-svg.py for the Windows icon.",
              file=sys.stderr)
        return 1

    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("icon", nargs="?", default="AppIcon.icon",
                        help="Icon Composer project, relative to desktop/icons (default: AppIcon.icon)")
    parser.add_argument("--out", type=Path, help="output directory (default: build/mac/<name>)")
    parser.add_argument("--min-macos", default="11.0", help="minimum deployment target (default: 11.0)")
    args = parser.parse_args()

    icon = Path(args.icon)
    if not icon.is_absolute():
        icon = (HERE / icon) if (HERE / icon).exists() else icon.resolve()
    if not (icon / "icon.json").is_file():
        print(f"build-mac-icon: {icon} is not an Icon Composer project (no icon.json)", file=sys.stderr)
        return 1

    if shutil.which("xcrun") is None or subprocess.run(
            ["xcrun", "--find", "actool"], capture_output=True).returncode != 0:
        print("build-mac-icon: actool not found. Install Xcode 26+ and run "
              "`sudo xcode-select -s /Applications/Xcode.app`.", file=sys.stderr)
        return 1

    out = (args.out or HERE / "build" / "mac" / icon.stem).resolve()
    if out.exists():
        shutil.rmtree(out)
    out.mkdir(parents=True)

    # actool names the app icon after the .icon file's stem.
    app_icon = icon.stem
    result = subprocess.run([
        "xcrun", "actool", str(icon),
        "--compile", str(out),
        "--output-format", "human-readable-text",
        "--errors", "--warnings", "--notices",
        "--output-partial-info-plist", str(out / "partial.plist"),
        "--app-icon", app_icon,
        "--include-all-app-icons",
        "--enable-on-demand-resources", "NO",
        "--development-region", "en",
        "--target-device", "mac",
        "--platform", "macosx",
        "--minimum-deployment-target", args.min_macos,
    ], capture_output=True, text=True)
    if result.returncode != 0 or not (out / "Assets.car").exists():
        print(result.stdout + result.stderr, file=sys.stderr)
        print("build-mac-icon: actool failed", file=sys.stderr)
        return 1

    # partial.plist names this .icns and the Assets.car icon, so keep actool's naming.
    icns = out / f"{app_icon}.icns"
    if icns.exists():
        subprocess.run(["iconutil", "-c", "iconset", str(icns), "-o", str(out / f"{app_icon}.iconset")],
                       check=False, capture_output=True)

    for f in sorted(out.iterdir()):
        print("wrote", f)
    return 0


if __name__ == "__main__":
    sys.exit(main())
