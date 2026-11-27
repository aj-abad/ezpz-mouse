#!/usr/bin/env python3
"""Flatten AppIcon-Fluent.icon (Icon Composer) into standalone SVGs for Windows.

Reads icon.json + Assets/*.svg and reproduces the light-appearance layout on a
1024x1024 canvas, so the Windows icon stays in sync with the macOS one.

    python3 desktop/icons/build-fluent-svg.py

Writes:
    AppIcon-Fluent.svg          - with the rounded background plate
    AppIcon-Fluent-noplate.svg  - artwork only on transparent (Fluent/Windows style)
"""
import json
import re
import xml.etree.ElementTree as ET
from pathlib import Path

HERE = Path(__file__).resolve().parent
ICON = HERE / "AppIcon-Fluent.icon"
CANVAS = 1024
SVG_NS = "{http://www.w3.org/2000/svg}"

# Shadow look per Icon Composer shadow kind (values in 1024px canvas units).
SHADOWS = {
    "layer-color": dict(dy=14, blur=16, color="#3A0599"),
    "neutral": dict(dy=8, blur=12, color="#000000"),
}


def color(spec: str) -> str:
    """'srgb:r,g,b,a' -> '#rrggbb'."""
    r, g, b, _ = (float(v) for v in spec.split(":", 1)[1].split(","))
    return "#{:02X}{:02X}{:02X}".format(*(round(v * 255) for v in (r, g, b)))


def gradient(gid, fill, x0, y0, w, h, user_space):
    stops = fill["linear-gradient"]
    o = fill.get("orientation", {"start": {"x": 0.5, "y": 0}, "stop": {"x": 0.5, "y": 1}})
    if user_space:
        units = 'gradientUnits="userSpaceOnUse"'
        coords = (x0 + o["start"]["x"] * w, y0 + o["start"]["y"] * h,
                  x0 + o["stop"]["x"] * w, y0 + o["stop"]["y"] * h)
    else:
        units = ""
        coords = (o["start"]["x"], o["start"]["y"], o["stop"]["x"], o["stop"]["y"])
    x1, y1, x2, y2 = (f"{v:.4g}" for v in coords)
    return (f'<linearGradient id="{gid}" {units} x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}">'
            f'<stop offset="0" stop-color="{color(stops[0])}"/>'
            f'<stop offset="1" stop-color="{color(stops[-1])}"/></linearGradient>')


def light_value(specs):
    return next(s["value"] for s in specs if "appearance" not in s)


def square_position(specs):
    return next((s["value"] for s in specs if s.get("idiom") == "square"), specs[0]["value"])


def shapes(svg_path: Path, paint: str):
    """Return (viewBox w, h, markup) with every visible shape painted with `paint`."""
    root = ET.parse(svg_path).getroot()
    _, _, w, h = (float(v) for v in root.get("viewBox").split())
    style = "".join(e.text or "" for e in root.iter(f"{SVG_NS}style"))
    stroked = {m.group(1): float(m.group(2)) for m in
               re.finditer(r"\.(\w+)\s*{[^}]*stroke-width:\s*([\d.]+)", style)}
    out = []
    for el in root.iter():
        tag = el.tag.replace(SVG_NS, "")
        if tag not in ("path", "circle", "rect", "ellipse", "polygon") or el.get("opacity") == "0":
            continue
        attrs = {k: v for k, v in el.attrib.items()
                 if k not in ("class", "fill", "fill-opacity", "stroke", "style")}
        cls = el.get("class")
        if cls in stroked:
            attrs.update(fill="none", stroke=paint, **{"stroke-width": f"{stroked[cls]:g}"})
        else:
            attrs["fill"] = paint
        out.append(f"<{tag} " + " ".join(f'{k}="{v}"' for k, v in attrs.items()) + "/>")
    return w, h, "".join(out)


def build(plate: bool) -> str:
    doc = json.loads((ICON / "icon.json").read_text())
    defs, body = [], []

    if plate:
        defs.append(gradient("bg", doc["fill"], 0, 0, CANVAS, CANVAS, False))
        # Rounded square plate (~22% corner, close to the macOS/Windows 11 tile shape).
        body.append(f'<rect width="{CANVAS}" height="{CANVAS}" rx="230" fill="url(#bg)"/>')

    # Icon Composer lists groups top-most first; SVG paints bottom-most first.
    for gi, group in reversed(list(enumerate(doc["groups"]))):
        gpos = square_position(group["position-specializations"])
        gs = gpos["scale"]
        gtx, gty = gpos["translation-in-points"]
        shadow = SHADOWS.get(group.get("shadow", {}).get("kind"))
        group_svg = []
        for li, layer in enumerate(group["layers"]):
            gid = f"g{gi}_{li}"
            w, h, markup = shapes(ICON / "Assets" / layer["image-name"], f"url(#{gid})")
            defs.append(gradient(gid, light_value(layer["fill-specializations"]), 0, 0, w, h, True))
            pos = square_position(layer["position-specializations"])
            s = pos["scale"] * gs
            tx, ty = pos["translation-in-points"]
            cx = CANVAS / 2 + (gtx + tx) * gs
            cy = CANVAS / 2 + (gty + ty) * gs
            group_svg.append(f'<g transform="translate({cx:.2f} {cy:.2f}) scale({s:.4f}) '
                             f'translate({-w / 2:.4f} {-h / 2:.4f})">{markup}</g>')
        attr = ""
        if shadow:
            op = group["shadow"].get("opacity", 0.5)
            defs.append(f'<filter id="s{gi}" x="-20%" y="-20%" width="140%" height="140%">'
                        f'<feDropShadow dx="0" dy="{shadow["dy"]}" stdDeviation="{shadow["blur"]}" '
                        f'flood-color="{shadow["color"]}" flood-opacity="{op}"/></filter>')
            attr = f' filter="url(#s{gi})"'
        body.append(f"<g{attr}>{''.join(group_svg)}</g>")

    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {CANVAS} {CANVAS}" '
            f'width="{CANVAS}" height="{CANVAS}">\n<defs>{"".join(defs)}</defs>\n'
            + "\n".join(body) + "\n</svg>\n")


if __name__ == "__main__":
    for name, plate in (("AppIcon-Fluent.svg", True), ("AppIcon-Fluent-noplate.svg", False)):
        (HERE / name).write_text(build(plate))
        print("wrote", HERE / name)
