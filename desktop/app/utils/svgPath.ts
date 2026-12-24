/**
 * One path, scaled, from the shapes a Material icon is made of. Its transparent bounding boxes are left out, since
 * the agent fills everything it's given.
 */
export function svgPathData(svg: string, scale: number): string | null {
  const shapes: string[] = [];
  for (const [, tag, attributes = ""] of svg.matchAll(/<(path|circle)\b([^>]*)>/g)) {
    if (/\bfill="none"/.test(attributes)) continue;
    const read = (name: string) => attributes.match(new RegExp(`\\s${name}="([^"]*)"`))?.[1] ?? "";
    if (tag === "path") {
      // A path's leading "m" is absolute, but would turn relative once joined after another.
      shapes.push(
        read("d")
          .replace(/^\s*m\s*([-+]?[\d.]+)[\s,]*([-+]?(?:\d*\.)?\d+)[\s,]*(?=[-+.\d])/, "M$1 $2l")
          .replace(/^\s*m/, "M"),
      );
    } else {
      const [x, y, r] = [Number(read("cx")), Number(read("cy")), Number(read("r"))];
      shapes.push(`M${x - r} ${y}a${r} ${r} 0 1 0 ${2 * r} 0a${r} ${r} 0 1 0 ${-2 * r} 0z`);
    }
  }
  return shapes.length ? scalePath(shapes.join(""), scale) : null;
}

function scalePath(data: string, scale: number): string {
  const tokens = /([a-z])|([-+]?(?:\d+\.?\d*|\.\d+)(?:e[-+]?\d+)?)/gi;
  const separator = /[\s,]*/y;
  let out = "";
  let command = "";
  let argument = 0;
  let index = 0;
  while (index < data.length) {
    separator.lastIndex = index;
    separator.exec(data);
    index = separator.lastIndex;
    if (index >= data.length) break;
    const arc = command === "a" || command === "A";
    // An arc's two flags are single digits that may run into what follows, and are never scaled.
    if (arc && (argument % 7 === 3 || argument % 7 === 4)) {
      out += ` ${data[index]}`;
      index++;
      argument++;
      continue;
    }
    tokens.lastIndex = index;
    const match = tokens.exec(data);
    if (!match) break;
    index = tokens.lastIndex;
    if (match[1]) {
      command = match[1];
      argument = 0;
      out += command;
    } else {
      const rotation = arc && argument % 7 === 2;
      const value = Number(match[2]) * (rotation ? 1 : scale);
      out += `${argument ? " " : ""}${Math.round(value * 100) / 100}`;
      argument++;
    }
  }
  return out;
}
