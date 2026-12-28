import type { Object3D } from "three";
import {
  BackSide,
  Box3,
  BufferAttribute,
  Color,
  DataTexture,
  FramebufferTexture,
  Group,
  LinearFilter,
  LinearMipmapLinearFilter,
  Mesh,
  MeshBasicMaterial,
  MeshLambertMaterial,
  MeshPhysicalMaterial,
  MeshStandardMaterial,
  NeutralToneMapping,
  NoBlending,
  OrthographicCamera,
  PCFShadowMap,
  PerspectiveCamera,
  PlaneGeometry,
  PMREMGenerator,
  Scene,
  ShaderMaterial,
  SphereGeometry,
  SpotLight,
  SRGBColorSpace,
  Vector2,
  Vector3,
  WebGLRenderer,
} from "three";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";

import modelUrl from "~/assets/models/mx-master-4.glb?url";
import type { ControlId } from "~/utils/controlMap";
import { DRAWING, HAPTIC_SPOT } from "~/utils/controlMap";

/** Fitted to the outline of MouseDrawing. The control spots depend on it: move them if this changes. */
const VIEW = {
  fov: 16.9247,
  position: [-0.173034, 0.150718, -0.169455],
  quaternion: [-0.0641195, -0.8951758, -0.2526007, 0.3615824],
} as const;

/**
 * How far the canvas reaches past each side of its host, as a part of the host's size. The mouse fills
 * the host from edge to edge, so its shadow falls outside, and the beam comes in from the top left.
 */
export const BLEED = { left: 0.5, top: 0.9, right: 0.42, bottom: 0.3 };
const SPREAD = { x: 1 + BLEED.left + BLEED.right, y: 1 + BLEED.top + BLEED.bottom };

/**
 * The studio light, at the top left of the picture. The nose points to -z and the thumb rest to -x, so
 * the camera sees +x and -z on its left. One lamp casts a hard shadow, so `lamps` of them share a disc,
 * as a softbox does. `angle` is half the cone, and `penumbra` the part of it that fades out.
 */
const KEY_LIGHT = {
  position: [0.225, 0.34, -0.1],
  target: [0.008, 0.015, -0.004],
  color: "#fffaf4",
  radius: 0.022,
  lamps: 8,
  intensity: 0.42,
  angle: 0.19,
  penumbra: 0.5,
} as const;

/** `y` is the underside of the feet. `light` is how bright the lit floor is, `shade` how dark the shadow. */
const FLOOR = { y: -0.0006, size: 1, light: 0.2, shade: 0.5 };

/** The haze that the light shows up in, on its way to the mouse. */
const BEAM = { strength: 0.21, steps: 24 };

/** Softboxes around the mouse: where they are, their size, and how bright they are. They all face it. */
const SOFTBOXES = [
  // The reflection of the key light, so it has to stay in the same direction.
  { position: [4, 6, -1.8], size: [4, 4], intensity: 7 },
  { position: [6, 2.5, -3], size: [2, 6], intensity: 2.4 },
  { position: [-2, 5, 4], size: [2, 4], intensity: 5 },
  { position: [-6, 1.5, -3], size: [6, 4], intensity: 1.3 },
] as const;

const FINISHES: Record<string, { color: string; roughness?: number; normalScale?: number }> = {
  "Shell - Sandblasted Off White": { color: "#c3c5c7", normalScale: 0.5 },
  "Shell base - Matte Off White": { color: "#b4b6b9" },
  "Rubber - Bumpy Off White": { color: "#b0b2b5" },
  "Rubber - Smooth Off White": { color: "#a9abae" },
  "Buttons - Smooth Matte Off White": { color: "#b4b6b9", roughness: 0.5 },
  "Buttons - Milky Translucent Off White": { color: "#cbcdcf", roughness: 0.36 },
  // The carrier shows only through the gaps around the wheels and the buttons.
  "Other parts - Off White": { color: "#6c6e71", roughness: 0.6 },
  "Wheels - Brushed Silver": { color: "#c6c8cb", roughness: 0.3 },
};

/** The ripples of the haptic pad, which start at the ring of dots near its front corner. */
const PAD = { size: 1024, center: [0.27, 0.2], ripples: 21, dots: 8, ring: 0.034, dot: 0.0062 };

export type MousePart = Exclude<ControlId, "thumbwheel"> | "left" | "right";
export type MouseWheel = "main" | "thumb";

/**
 * How each part moves when it's pressed, in meters, and for the click plates the angle they tip by. Deeper
 * than on the real mouse, or nothing would show at this size.
 */
const PRESSES: Record<
  Exclude<MousePart, "haptic">,
  { node: string; travel?: [number, number, number]; tip?: number }
> = {
  left: { node: "Primary click - left", tip: 0.022 },
  right: { node: "Primary click - right", tip: 0.022 },
  middle: { node: "Main scroll wheel", travel: [0, -0.0014, 0] },
  smartshift: { node: "Buttons - Smooth Matte Off White", travel: [0, -0.0009, 0] },
  back: { node: "Side button rear", travel: [0.0013, -0.0006, 0] },
  forward: { node: "Side button center", travel: [0.0013, -0.0006, 0] },
  gesture: { node: "Side button front", travel: [0.0013, -0.0006, 0] },
};

/**
 * The haptic pad senses force and doesn't move, so a press on it sends a ripple over the picture instead.
 * Lengths are in units of `DRAWING`.
 */
const RIPPLE = { ms: 750, reach: 170, wavelength: 20, shift: 3.2, shine: 0.16 };

/** The axes were measured from the geometry. Positive turns scroll down, and right. */
const WHEELS: Record<MouseWheel, { node: string; axis: [number, number, number] }> = {
  main: { node: "Main scroll wheel", axis: [1, 0, 0] },
  thumb: { node: "Thumb wheel", axis: [0, -0.3423, -0.9396] },
};

/** How fast parts close in on where they belong, per second: a press lands in about 80 ms. */
const PRESS_RATE = 45;
const TURN_RATE = 22;
/** A tap can end before a frame has shown it, so a press lasts at least this long. */
const MIN_PRESS_MS = 90;

export interface MouseModel {
  canvas: HTMLCanvasElement;
  /** Draws a frame for a host of this size. */
  draw: (width: number, height: number, pixelRatio: number) => void;
  /** Shows exactly these parts as held down. */
  press: (parts: ReadonlySet<MousePart>) => void;
  /** Turns a wheel by an angle in radians, on top of any turn still running. */
  turn: (wheel: MouseWheel, angle: number) => void;
}

function createStudio() {
  const studio = new Scene();
  studio.add(
    new Mesh(
      new SphereGeometry(12),
      new MeshBasicMaterial({ color: new Color(0.3, 0.303, 0.31), side: BackSide }),
    ),
  );
  for (const { position, size, intensity } of SOFTBOXES) {
    const box = new Mesh(
      new PlaneGeometry(...size),
      new MeshBasicMaterial({ color: new Color().setScalar(intensity) }),
    );
    box.position.set(position[0], position[1], position[2]);
    box.lookAt(0, 0, 0);
    studio.add(box);
  }
  return studio;
}

function disposeStudio(studio: Scene) {
  studio.traverse((object) => {
    if (!(object instanceof Mesh)) return;
    object.geometry.dispose();
    object.material.dispose();
  });
}

function createPadTextures() {
  const { size, center, ripples, dots, ring, dot } = PAD;
  const [centerX = 0, centerY = 0] = center;
  const colors = new Uint8Array(size * size * 4);
  const normals = new Uint8Array(size * size * 4);
  for (let row = 0; row < size; row++) {
    for (let column = 0; column < size; column++) {
      const x = column / size - centerX;
      const y = row / size - centerY;
      const distance = Math.hypot(x, y);
      const step = (Math.PI * 2) / dots;
      const angle = Math.round(Math.atan2(y, x) / step) * step;
      const toDot = Math.hypot(x - Math.cos(angle) * ring, y - Math.sin(angle) * ring);
      const ink = Math.min(Math.max((dot - toDot) * size + 0.5, 0), 1);

      const fadeIn = Math.min(Math.max((distance - ring * 1.6) / 0.06, 0), 1);
      const slope =
        0.26 * fadeIn * Math.exp(-distance * 1.8) * Math.sin(distance * ripples * Math.PI * 2);
      const length = Math.hypot(slope, 1);
      const index = (row * size + column) * 4;
      colors.fill(255 - 90 * ink, index, index + 3);
      colors[index + 3] = 255;
      normals[index] = 127.5 + (127.5 * slope * (x / (distance || 1))) / length;
      normals[index + 1] = 127.5 + (127.5 * slope * (y / (distance || 1))) / length;
      normals[index + 2] = 127.5 + 127.5 / length;
      normals[index + 3] = 255;
    }
  }
  const [map, normalMap] = [colors, normals].map((pixels) => {
    const texture = new DataTexture(pixels, size, size);
    texture.magFilter = LinearFilter;
    texture.minFilter = LinearMipmapLinearFilter;
    texture.generateMipmaps = true;
    texture.anisotropy = 8;
    texture.needsUpdate = true;
    return texture;
  });
  if (map) map.colorSpace = SRGBColorSpace;
  return { map, normalMap };
}

/** Lays the pad's textures flat over its face, as its own UVs repeat every 6 mm. */
function finishPad(pad: Mesh) {
  const geometry = pad.geometry.clone();
  geometry.computeBoundingBox();
  const { min, max } = geometry.boundingBox!;
  const position = geometry.getAttribute("position");
  const span = Math.max(max.z - min.z, max.y - min.y);
  const uv = new Float32Array(position.count * 2);
  for (let i = 0; i < position.count; i++) {
    uv[i * 2] = (position.getZ(i) - min.z) / span;
    uv[i * 2 + 1] = (position.getY(i) - min.y) / span;
  }
  geometry.setAttribute("uv", new BufferAttribute(uv, 2));
  pad.geometry = geometry;
  pad.material = new MeshStandardMaterial({
    ...createPadTextures(),
    color: "#b0b2b5",
    roughness: 0.5,
    vertexColors: true,
  });
}

function createStudioLight() {
  const { color, radius, lamps, intensity, angle, penumbra } = KEY_LIGHT;
  const position = new Vector3(...KEY_LIGHT.position);
  const target = new Vector3(...KEY_LIGHT.target);
  const softbox = new Group();
  softbox.position.copy(position);
  softbox.lookAt(target);
  for (let i = 0; i < lamps; i++) {
    const lamp = new SpotLight(color, intensity / lamps, 0, angle, penumbra);
    const turn = i * Math.PI * (3 - Math.sqrt(5));
    const reach = radius * Math.sqrt((i + 0.5) / lamps);
    lamp.position.set(Math.cos(turn) * reach, Math.sin(turn) * reach, 0);
    // The target has to move with the group, or each lamp aims at the group's own center.
    lamp.target.position.set(0, 0, position.distanceTo(target));
    lamp.castShadow = true;
    lamp.shadow.mapSize.setScalar(1024);
    lamp.shadow.radius = 5;
    lamp.shadow.normalBias = 0.0004;
    lamp.shadow.camera.near = 0.2;
    lamp.shadow.camera.far = 0.8;
    softbox.add(lamp, lamp.target);
  }
  return softbox;
}

/** The key light as the floor and the beam see it: one cone, without the mouse in its way. */
const createConeUniforms = () => {
  const { color, angle, penumbra } = KEY_LIGHT;
  const position = new Vector3(...KEY_LIGHT.position);
  const target = new Vector3(...KEY_LIGHT.target);
  return {
    lightPosition: { value: position },
    lightAxis: { value: target.clone().sub(position).normalize() },
    lightDistance: { value: position.distanceTo(target) },
    lightCone: { value: new Vector2(Math.cos(angle), Math.cos(angle * (1 - penumbra))) },
    lightColor: { value: new Color(color).convertLinearToSRGB() },
  };
};

const CONE_SHADER = `
  uniform vec3 lightPosition;
  uniform vec3 lightAxis;
  uniform float lightDistance;
  uniform vec2 lightCone;
  uniform vec3 lightColor;
  // 1 at the target. "core" is the cosine of the angle within which the light is full.
  float coneLight(vec3 point, float core) {
    vec3 ray = point - lightPosition;
    float reach = length(ray);
    float spot = smoothstep(lightCone.x, core, dot(ray / reach, lightAxis));
    return spot * lightDistance * lightDistance / (reach * reach);
  }
  // Fades out before the canvas ends.
  float edgeFade(vec2 clip) {
    vec2 inside = smoothstep(0.0, 0.35, 1.0 - abs(clip));
    return inside.x * inside.y;
  }
  // Such dark gradients show bands in 8 bits without noise.
  float dither(vec2 pixel) {
    return (fract(52.9829189 * fract(dot(pixel, vec2(0.06711056, 0.00583715)))) - 0.5) / 255.0;
  }`;

/** A floor that shows only the light on it and the shadow, so the page stays its color elsewhere. */
function createFloor() {
  const material = new MeshLambertMaterial({ transparent: true, depthWrite: false });
  material.onBeforeCompile = (shader) => {
    Object.assign(shader.uniforms, createConeUniforms(), {
      fullLight: { value: KEY_LIGHT.intensity / Math.PI },
      floorLight: { value: FLOOR.light },
      floorShade: { value: FLOOR.shade },
    });
    shader.vertexShader = shader.vertexShader
      .replace("#include <common>", "#include <common>\nvarying vec4 vClip;\nvarying vec3 vFloor;")
      .replace(
        "#include <project_vertex>",
        `#include <project_vertex>
        vClip = gl_Position;
        vFloor = (modelMatrix * vec4(transformed, 1.0)).xyz;`,
      );
    shader.fragmentShader = shader.fragmentShader
      .replace(
        "#include <common>",
        `#include <common>
        varying vec4 vClip;
        varying vec3 vFloor;
        uniform float fullLight;
        uniform float floorLight;
        uniform float floorShade;
        ${CONE_SHADER}`,
      )
      .replace(
        "#include <colorspace_fragment>",
        `float pool = coneLight(vFloor, lightCone.y);
        float slant = normalize(lightPosition - vFloor).y;
        float open = pool * slant * fullLight / (lightDistance * lightDistance);
        // The red of the light is 1, so it stands for all of it.
        float visible = clamp(reflectedLight.directDiffuse.r / max(open, 0.0001), 0.0, 1.0);
        float fade = edgeFade(vClip.xy / vClip.w);
        float light = max(floorLight * pool * visible * fade + dither(gl_FragCoord.xy), 0.0);
        float shadow = floorShade * (1.0 - visible) * smoothstep(0.0, 0.5, pool) * fade;
        float alpha = light + shadow;
        gl_FragColor = vec4(lightColor * light / max(alpha, 0.0001), alpha);`,
      );
  };
  const floor = new Mesh(new PlaneGeometry(FLOOR.size, FLOOR.size), material);
  floor.rotation.x = -Math.PI / 2;
  floor.position.y = FLOOR.y;
  floor.receiveShadow = true;
  return floor;
}

/** The beam of the key light, behind the mouse. */
function createBeam() {
  const material = new ShaderMaterial({
    uniforms: { ...createConeUniforms(), strength: { value: BEAM.strength } },
    defines: { STEPS: BEAM.steps, FLOOR_Y: FLOOR.y.toFixed(5) },
    vertexShader: `
      varying vec2 vClip;
      varying vec3 vRay;
      void main() {
        vClip = position.xy;
        vec4 far = inverse(projectionMatrix) * vec4(position.xy, 1.0, 1.0);
        vRay = (inverse(viewMatrix) * vec4(far.xyz / far.w, 0.0)).xyz;
        gl_Position = vec4(position.xy, 1.0, 1.0);
      }`,
    fragmentShader: `
      varying vec2 vClip;
      varying vec3 vRay;
      uniform float strength;
      ${CONE_SHADER}
      void main() {
        vec3 ray = normalize(vRay);
        float end = 0.7;
        if (ray.y < 0.0) end = min(end, (FLOOR_Y - cameraPosition.y) / ray.y);
        float haze = 0.0;
        for (int i = 0; i < STEPS; i++) {
          // Brightest along its axis, or a beam this wide would look like fog.
          float glare = coneLight(cameraPosition + ray * end * (float(i) + 0.5) / float(STEPS), 1.0);
          haze += glare * glare;
        }
        // Relative to a path as long as the beam is wide.
        haze *= end / float(STEPS) / 0.2;
        // It comes in through the top, where a tall window shows the end of the canvas, so it fades slowly.
        float fade = edgeFade(vec2(vClip.x, min(vClip.y, 0.0))) * smoothstep(0.0, 0.5, 1.0 - vClip.y);
        float light = max(strength * haze * fade + dither(gl_FragCoord.xy), 0.0);
        gl_FragColor = vec4(lightColor * light, light);
      }`,
    transparent: true,
    premultipliedAlpha: true,
    depthWrite: false,
  });
  const beam = new Mesh(new PlaneGeometry(2, 2), material);
  beam.frustumCulled = false;
  beam.renderOrder = -1;
  return beam;
}

function finishMouse(mouse: Object3D) {
  mouse.traverse((object) => {
    if (!(object instanceof Mesh)) return;
    object.castShadow = true;
    object.receiveShadow = true;
    const material: unknown = object.material;
    if (!(material instanceof MeshStandardMaterial)) return;
    if (material.name === "Rubber - Bumpy Off White" && object.parent?.name.startsWith("Thumb")) {
      finishPad(object);
      return;
    }
    const finish = FINISHES[material.name];
    if (!finish) return;
    material.color.set(finish.color);
    if (finish.roughness !== undefined) material.roughness = finish.roughness;
    if (finish.normalScale !== undefined) material.normalScale.setScalar(finish.normalScale);
    if (material.name.startsWith("Wheels")) {
      // The brushed textures change around the wheels, so the metal would flicker as they turn.
      material.normalMap = material.roughnessMap = material.metalnessMap = null;
      if (material instanceof MeshPhysicalMaterial) material.anisotropy = 0;
    } else {
      material.metalness = 0;
    }
    // Real plates are opaque. See-through ones show the carrier below and cost a second pass.
    if (material instanceof MeshPhysicalMaterial) material.transmission = 0;
  });
}

/** Moves the parts of the mouse; `step` advances them and says whether anything still moves. */
function createMotion(mouse: Object3D) {
  const find = (name: string) => {
    let found: Object3D | undefined;
    mouse.traverse((object) => {
      const material = object instanceof Mesh ? (object.material as { name: string }).name : "";
      if (object.userData.name === name) found = object;
      // The top button is a piece of the shell, told apart by its material.
      else if (material === name && object.parent?.userData.name?.startsWith("Shell"))
        found = object;
    });
    if (!found) throw new Error(`The mouse model has no "${name}".`);
    return found;
  };

  const parts = (Object.keys(PRESSES) as (keyof typeof PRESSES)[]).map((id) => {
    const { node, travel = [0, 0, 0], tip = 0 } = PRESSES[id];
    const object = find(node);
    const rest = object.position.clone();
    // The plates hinge at their rear edge.
    const hinge = new Box3().setFromObject(object).max.z - rest.z;
    return { id, object, rest, travel: new Vector3(...travel), tip, hinge, depth: 0, until: 0 };
  });
  const wheels = (Object.keys(WHEELS) as MouseWheel[]).map((id) => ({
    id,
    object: find(WHEELS[id].node),
    axis: new Vector3(...WHEELS[id].axis).normalize(),
    left: 0,
  }));
  let held: ReadonlySet<MousePart> = new Set();

  return {
    press(next: ReadonlySet<MousePart>) {
      for (const part of parts)
        if (next.has(part.id) && !held.has(part.id)) part.until = performance.now() + MIN_PRESS_MS;
      held = new Set(next);
    },
    turn(id: MouseWheel, angle: number) {
      for (const wheel of wheels) if (wheel.id === id) wheel.left += angle;
    },
    step(seconds: number) {
      let moving = false;
      for (const part of parts) {
        const waiting = performance.now() < part.until;
        const target = held.has(part.id) || waiting ? 1 : 0;
        if (part.depth === target) {
          moving ||= waiting;
          continue;
        }
        moving = true;
        part.depth += (target - part.depth) * (1 - Math.exp(-seconds * PRESS_RATE));
        if (Math.abs(target - part.depth) < 0.005) part.depth = target;
        const angle = -part.tip * part.depth;
        part.object.position.copy(part.rest).addScaledVector(part.travel, part.depth);
        if (!part.tip) continue;
        part.object.rotation.x = angle;
        part.object.position.y += part.hinge * Math.sin(angle);
        part.object.position.z += part.hinge * (1 - Math.cos(angle));
      }
      for (const wheel of wheels) {
        if (!wheel.left) continue;
        moving = true;
        const turned =
          Math.abs(wheel.left) < 0.002
            ? wheel.left
            : wheel.left * (1 - Math.exp(-seconds * TURN_RATE));
        wheel.left -= turned;
        wheel.object.rotateOnAxis(wheel.axis, turned);
      }
      return moving;
    },
  };
}

/** Bends the finished picture on the canvas; `play` starts a ripple, `paint` draws it over the last render. */
function createRipple(renderer: WebGLRenderer) {
  const material = new ShaderMaterial({
    uniforms: {
      picture: { value: null as FramebufferTexture | null },
      progress: { value: 0 },
    },
    defines: {
      SIZE: `vec2(${(DRAWING.width * SPREAD.x).toFixed(2)}, ${(DRAWING.height * SPREAD.y).toFixed(2)})`,
      CENTER: `vec2(${(HAPTIC_SPOT.x + DRAWING.width * BLEED.left).toFixed(2)}, ${(DRAWING.height * (1 + BLEED.bottom) - HAPTIC_SPOT.y).toFixed(2)})`,
      REACH: RIPPLE.reach.toFixed(2),
      WAVELENGTH: RIPPLE.wavelength.toFixed(2),
      SHIFT: RIPPLE.shift.toFixed(2),
      SHINE: RIPPLE.shine.toFixed(2),
    },
    vertexShader: `
      varying vec2 vUv;
      void main() {
        vUv = uv;
        gl_Position = vec4(position.xy, 0.0, 1.0);
      }`,
    fragmentShader: `
      uniform sampler2D picture;
      uniform float progress;
      varying vec2 vUv;
      void main() {
        vec2 away = vUv * SIZE - CENTER;
        float distance = length(away);
        float behind = (distance - REACH * progress) / WAVELENGTH;
        float wave = sin(behind * 6.2832) * exp(-behind * behind) * (1.0 - progress);
        vec2 shift = away / max(distance, 0.001) * wave * SHIFT * smoothstep(0.0, 6.0, distance);
        vec4 color = texture2D(picture, vUv - shift / SIZE);
        gl_FragColor = vec4(clamp(color.rgb + color.a * wave * SHINE, 0.0, color.a), color.a);
      }`,
    blending: NoBlending,
    depthTest: false,
    depthWrite: false,
  });
  const quad = new Mesh(new PlaneGeometry(2, 2), material);
  quad.frustumCulled = false;
  const camera = new OrthographicCamera();
  const size = new Vector2();
  let started: number | null = null;

  return {
    play() {
      if (!matchMedia("(prefers-reduced-motion: reduce)").matches) started = performance.now();
    },
    /** Returns whether the ripple still runs. */
    paint() {
      if (started === null) return false;
      const time = (performance.now() - started) / RIPPLE.ms;
      if (time >= 1) {
        started = null;
        return false;
      }
      renderer.getDrawingBufferSize(size);
      let { value: picture } = material.uniforms.picture!;
      if (picture?.image.width !== size.x || picture?.image.height !== size.y) {
        picture?.dispose();
        picture = material.uniforms.picture!.value = new FramebufferTexture(size.x, size.y);
        picture.magFilter = picture.minFilter = LinearFilter;
      }
      renderer.copyFramebufferToTexture(picture);
      material.uniforms.progress!.value = 1 - (1 - time) ** 2;
      renderer.autoClear = false;
      renderer.render(quad, camera);
      renderer.autoClear = true;
      return true;
    },
  };
}

async function createMouseModel(): Promise<MouseModel> {
  const { scene: mouse } = await new GLTFLoader().loadAsync(modelUrl);
  finishMouse(mouse);
  const motion = createMotion(mouse);

  const renderer = new WebGLRenderer({ alpha: true, antialias: true });
  renderer.toneMapping = NeutralToneMapping;
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = PCFShadowMap;
  // Only a moving part changes the shadows; a new size doesn't.
  renderer.shadowMap.autoUpdate = false;
  renderer.shadowMap.needsUpdate = true;

  const scene = new Scene();
  scene.environmentIntensity = 0.6;
  scene.add(mouse, createStudioLight(), createBeam(), createFloor());

  const camera = new PerspectiveCamera(VIEW.fov, DRAWING.width / DRAWING.height, 0.05, 1);
  camera.position.set(...VIEW.position);
  camera.quaternion.set(...VIEW.quaternion);

  const lightStudio = () => {
    const generator = new PMREMGenerator(renderer);
    const studio = createStudio();
    scene.environment = generator.fromScene(studio, 0.02).texture;
    disposeStudio(studio);
    generator.dispose();
  };
  lightStudio();

  // The environment exists only on the GPU, so a lost context (sleep, a driver update) takes it along.
  renderer.domElement.addEventListener("webglcontextrestored", () => {
    lightStudio();
    renderer.shadowMap.needsUpdate = true;
    renderer.render(scene, camera);
  });

  // Otherwise the first frame freezes the page while the shaders compile.
  await renderer.compileAsync(scene, camera);

  const ripple = createRipple(renderer);
  const paint = () => {
    renderer.render(scene, camera);
    return ripple.paint();
  };

  let hapticHeld = false;
  let frame = 0;
  let last = 0;
  const animate = (now: number) => {
    // The first frame after a rest, or after a stall, counts as an ordinary one.
    const seconds = last ? Math.min((now - last) / 1000, 0.05) : 1 / 60;
    last = now;
    const moving = motion.step(seconds);
    if (moving) renderer.shadowMap.needsUpdate = true;
    const active = paint() || moving;
    frame = active ? requestAnimationFrame(animate) : 0;
    if (!active) last = 0;
  };
  const wake = () => (frame ||= requestAnimationFrame(animate));

  return {
    canvas: renderer.domElement,
    draw(width, height, pixelRatio) {
      renderer.setPixelRatio(pixelRatio);
      camera.setViewOffset(
        width,
        height,
        -width * BLEED.left,
        -height * BLEED.top,
        width * SPREAD.x,
        height * SPREAD.y,
      );
      renderer.setSize(width * SPREAD.x, height * SPREAD.y, false);
      paint();
    },
    press(parts) {
      if (parts.has("haptic") && !hapticHeld) ripple.play();
      hapticHeld = parts.has("haptic");
      motion.press(parts);
      wake();
    },
    turn(wheel, angle) {
      motion.turn(wheel, angle);
      wake();
    },
  };
}

let model: Promise<MouseModel> | undefined;

/** The one model, kept between visits to the page so it's there at once the next time. */
export const loadMouseModel = () => (model ??= createMouseModel());
