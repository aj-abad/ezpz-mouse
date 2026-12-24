// Renders the Icon Composer icon, icons/AppIcon.icon, into the flat icons that aren't drawn from it: app-icon.png and
// icon.ico for Windows, and icon.icns for macOS before 26. The results are committed, so Windows builds need no Mac.
// Run it with `pnpm icons` after changing the icon. It needs Xcode 26's Icon Composer, so it only runs on a Mac.
import { execFileSync } from "node:child_process";
import {
  copyFileSync,
  existsSync,
  mkdirSync,
  mkdtempSync,
  readFileSync,
  rmSync,
  writeFileSync,
} from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

if (process.platform !== "darwin")
  throw new Error("Rendering AppIcon.icon needs Icon Composer, which only runs on a Mac.");

const desktop = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const icons = join(desktop, "icons");
const developer = execFileSync("xcode-select", ["-p"], { encoding: "utf8" }).trim();
const ictool = resolve(
  developer,
  "..",
  "Applications",
  "Icon Composer.app",
  "Contents",
  "Executables",
  "ictool",
);
if (!existsSync(ictool))
  throw new Error(`No ictool at ${ictool}. Icon Composer comes with Xcode 26 or later.`);

const srgb = "/System/Library/ColorSync/Profiles/sRGB Profile.icc";
const work = mkdtempSync(join(tmpdir(), "ezpz-icons-"));

// ICO and ICNS can't follow the system appearance, so they carry the light rendition. Icon Composer renders in
// Display P3, and the icon tools drop the profile, so convert it or the colors shift.
function render(size, file) {
  const output = join(work, file);
  execFileSync(
    ictool,
    [
      join(icons, "AppIcon.icon"),
      "--export-image",
      "--output-file",
      output,
      "--platform",
      "macOS",
      "--rendition",
      "Default",
      "--width",
      String(size),
      "--height",
      String(size),
      "--scale",
      "1",
    ],
    { stdio: "ignore" },
  );
  execFileSync("sips", ["--matchTo", srgb, output], { stdio: "ignore" });
  return output;
}

function resized(source, size, file) {
  const output = join(work, file);
  execFileSync(
    "sips",
    ["--resampleHeightWidth", String(size), String(size), source, "--out", output],
    { stdio: "ignore" },
  );
  return output;
}

/** An ICO that holds each size as a PNG, which Windows reads since Vista. */
function ico(pngs) {
  const header = Buffer.alloc(6 + 16 * pngs.length);
  header.writeUInt16LE(1, 2); // type: icon
  header.writeUInt16LE(pngs.length, 4);
  let offset = header.length;
  pngs.forEach(({ size, data }, i) => {
    const entry = 6 + 16 * i;
    // 0 stands for 256.
    header.writeUInt8(size >= 256 ? 0 : size, entry);
    header.writeUInt8(size >= 256 ? 0 : size, entry + 1);
    header.writeUInt16LE(1, entry + 4); // color planes
    header.writeUInt16LE(32, entry + 6); // bits per pixel
    header.writeUInt32LE(data.length, entry + 8);
    header.writeUInt32LE(offset, entry + 12);
    offset += data.length;
  });
  return Buffer.concat([header, ...pngs.map(({ data }) => data)]);
}

try {
  // Windows draws its icons as they are, so the artwork fills the whole image.
  const full = render(1024, "app-icon.png");
  copyFileSync(full, join(icons, "app-icon.png"));
  const sizes = [16, 24, 32, 48, 64, 128, 256];
  const pngs = sizes.map((size) => ({
    size,
    data: readFileSync(resized(full, size, `ico-${size}.png`)),
  }));
  writeFileSync(join(icons, "icon.ico"), ico(pngs));

  // macOS before 26 draws icon.icns as it is too, but expects 824 px of artwork on a 1024 px canvas.
  const inset = render(824, "inset.png");
  execFileSync("sips", ["--padToHeightWidth", "1024", "1024", inset], { stdio: "ignore" });
  const iconset = join(work, "icon.iconset");
  mkdirSync(iconset);
  for (const size of [16, 32, 128, 256, 512]) {
    resized(inset, size, `icon.iconset/icon_${size}x${size}.png`);
    resized(inset, size * 2, `icon.iconset/icon_${size}x${size}@2x.png`);
  }
  execFileSync("iconutil", ["--convert", "icns", iconset, "--output", join(icons, "icon.icns")]);

  console.log(`Rendered the flat icons into ${icons}`);
} finally {
  rmSync(work, { recursive: true, force: true });
}
