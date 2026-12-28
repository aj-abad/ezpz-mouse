import {
  ACESFilmicToneMapping,
  DirectionalLight,
  PerspectiveCamera,
  PMREMGenerator,
  Scene,
  WebGLRenderer,
} from "three";
import { RoomEnvironment } from "three/addons/environments/RoomEnvironment.js";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";

import modelUrl from "~/assets/models/mx-master-4.glb?url";
import { DRAWING } from "~/utils/controlMap";

/** Fitted to the outline of MouseDrawing. The control spots depend on it: move them if this changes. */
const VIEW = {
  fov: 16.9247,
  position: [-0.173034, 0.150718, -0.169455],
  quaternion: [-0.0641195, -0.8951758, -0.2526007, 0.3615824],
} as const;

export interface MouseModel {
  canvas: HTMLCanvasElement;
  /** Draws one frame. Nothing moves, so only a new size needs another. */
  draw: (width: number, height: number, pixelRatio: number) => void;
}

async function createMouseModel(): Promise<MouseModel> {
  const { scene: mouse } = await new GLTFLoader().loadAsync(modelUrl);

  const renderer = new WebGLRenderer({ alpha: true, antialias: true });
  renderer.toneMapping = ACESFilmicToneMapping;

  const scene = new Scene();
  scene.environmentIntensity = 0.6;
  const light = new DirectionalLight(0xffffff, 1.5);
  light.position.set(-1, 2, 0.5);
  scene.add(mouse, light);

  const camera = new PerspectiveCamera(VIEW.fov, DRAWING.width / DRAWING.height, 0.05, 1);
  camera.position.set(...VIEW.position);
  camera.quaternion.set(...VIEW.quaternion);

  const lightRoom = () => {
    const generator = new PMREMGenerator(renderer);
    const room = new RoomEnvironment();
    scene.environment = generator.fromScene(room, 0.04).texture;
    room.dispose();
    generator.dispose();
  };
  lightRoom();

  // The environment exists only on the GPU, so a lost context (sleep, a driver update) takes it along.
  renderer.domElement.addEventListener("webglcontextrestored", () => {
    lightRoom();
    renderer.render(scene, camera);
  });

  return {
    canvas: renderer.domElement,
    draw(width, height, pixelRatio) {
      renderer.setPixelRatio(pixelRatio);
      renderer.setSize(width, height, false);
      renderer.render(scene, camera);
    },
  };
}

let model: Promise<MouseModel> | undefined;

/** The one model, kept between visits to the page so it's there at once the next time. */
export const loadMouseModel = () => (model ??= createMouseModel());
