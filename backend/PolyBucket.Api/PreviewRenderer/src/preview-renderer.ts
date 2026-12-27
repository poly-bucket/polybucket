import * as THREE from "three";
import { STLLoader } from "three/examples/jsm/loaders/STLLoader.js";
import { GLTFLoader } from "three/examples/jsm/loaders/GLTFLoader.js";
import { OBJLoader } from "three/examples/jsm/loaders/OBJLoader.js";
import { ThreeMFLoader } from "three/examples/jsm/loaders/3MFLoader.js";

export type PreviewRendererConfig = {
  modelUrl: string;
  fileExtension: string;
  width: number;
  height: number;
  backgroundColor: string;
  modelColor: string;
  metalness: number;
  roughness: number;
  autoRotate: boolean;
  cameraDistance: number;
  lightIntensity: number;
  lightColor: string;
  viewMode: "solid" | "wireframe" | "points";
};

declare global {
  interface Window {
    __POLYBUCKET_PREVIEW__?: PreviewRendererConfig;
    modelLoaded: boolean;
    modelLoadError?: string;
  }
}

function normalizeExtension(ext: string): string {
  const lower = ext.toLowerCase();
  return lower.startsWith(".") ? lower : `.${lower}`;
}

function centerModel(object: THREE.Object3D): void {
  object.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(object);
  if (box.isEmpty()) {
    return;
  }
  const center = box.getCenter(new THREE.Vector3());
  const size = box.getSize(new THREE.Vector3());
  const maxDim = Math.max(size.x, size.y, size.z);
  const scale = maxDim > 0 ? 1 / maxDim : 1;
  object.scale.multiplyScalar(scale);
  object.position.copy(center).multiplyScalar(-scale);
  object.updateMatrixWorld(true);
}

function applyMaterial(
  object: THREE.Object3D,
  config: PreviewRendererConfig
): void {
  const wireframe = config.viewMode === "wireframe";
  object.traverse((child) => {
    if (!(child instanceof THREE.Mesh)) {
      return;
    }
    child.material = new THREE.MeshStandardMaterial({
      color: config.modelColor,
      metalness: config.metalness,
      roughness: config.roughness,
      wireframe,
      side: THREE.DoubleSide,
    });
  });
}

async function loadModel(config: PreviewRendererConfig): Promise<THREE.Object3D> {
  const ext = normalizeExtension(config.fileExtension);

  if (ext === ".stl") {
    const loader = new STLLoader();
    const geometry = await loader.loadAsync(config.modelUrl);
    const material = new THREE.MeshStandardMaterial({
      color: config.modelColor,
      metalness: config.metalness,
      roughness: config.roughness,
      wireframe: config.viewMode === "wireframe",
    });
    return new THREE.Mesh(geometry, material);
  }

  if (ext === ".gltf" || ext === ".glb") {
    const loader = new GLTFLoader();
    const gltf = await loader.loadAsync(config.modelUrl);
    applyMaterial(gltf.scene, config);
    return gltf.scene;
  }

  if (ext === ".3mf") {
    const response = await fetch(config.modelUrl);
    if (!response.ok) {
      throw new Error(`Failed to fetch 3MF (${response.status})`);
    }
    const buffer = await response.arrayBuffer();
    const loader = new ThreeMFLoader();
    let group: THREE.Group | null = null;
    try {
      group = loader.parse(buffer.slice(0));
    } catch {
      const blob = new Blob([buffer], { type: "model/3mf" });
      const objectUrl = URL.createObjectURL(blob);
      try {
        group = await loader.loadAsync(objectUrl);
      } finally {
        URL.revokeObjectURL(objectUrl);
      }
    }
    if (!group) {
      throw new Error("Unable to parse 3MF");
    }
    group.rotation.x = -Math.PI / 2;
    group.updateMatrixWorld(true);
    applyMaterial(group, config);
    return group;
  }

  if (ext === ".obj") {
    const loader = new OBJLoader();
    const object = await loader.loadAsync(config.modelUrl);
    applyMaterial(object, config);
    return object;
  }

  throw new Error(`Unsupported preview extension: ${ext}`);
}

function runPreview(config: PreviewRendererConfig): void {
  window.modelLoaded = false;
  window.modelLoadError = undefined;

  const container = document.getElementById("model-container");
  if (!container) {
    window.modelLoadError = "Missing #model-container";
    return;
  }

  const scene = new THREE.Scene();
  scene.background = new THREE.Color(config.backgroundColor);

  const camera = new THREE.PerspectiveCamera(
    45,
    config.width / config.height,
    0.1,
    1000
  );
  camera.position.set(0, 0, config.cameraDistance);

  const renderer = new THREE.WebGLRenderer({ antialias: true });
  renderer.setSize(config.width, config.height);
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;
  container.appendChild(renderer.domElement);

  const ambient = new THREE.AmbientLight(config.lightColor, 0.4);
  scene.add(ambient);
  const directional = new THREE.DirectionalLight(config.lightColor, config.lightIntensity);
  directional.position.set(10, 10, 5);
  directional.castShadow = true;
  scene.add(directional);

  let model: THREE.Object3D | null = null;

  void loadModel(config)
    .then((loaded) => {
      model = loaded;
      scene.add(model);
      centerModel(model);
      window.modelLoaded = true;
    })
    .catch((err: unknown) => {
      window.modelLoadError =
        err instanceof Error ? err.message : "Model load failed";
    });

  function animate(): void {
    if (config.autoRotate && model) {
      model.rotation.y += 0.01;
    }
    renderer.render(scene, camera);
    requestAnimationFrame(animate);
  }

  animate();
}

const config = window.__POLYBUCKET_PREVIEW__;
if (config) {
  runPreview(config);
} else {
  window.modelLoadError = "Missing __POLYBUCKET_PREVIEW__ config";
}