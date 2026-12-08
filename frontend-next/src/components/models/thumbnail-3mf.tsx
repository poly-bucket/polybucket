"use client";

import { useEffect, useRef, useState } from "react";
import { useThree } from "@react-three/fiber";
import * as THREE from "three";
import { ThreeMFLoader } from "three/examples/jsm/loaders/3MFLoader.js";
import {
  disposeThreeObject,
  hasDrawableGeometry,
  parse3MFProject,
} from "@/components/model-viewer/parse-3mf-project";

export type ThumbnailViewMode = "solid" | "wireframe" | "points";

export type ThumbnailAppearance = {
  modelColor: string;
  metalness: number;
  roughness: number;
  viewMode: ThumbnailViewMode;
};

export type ThumbnailLoadStatus = "loading" | "ready" | "error";

const DEFAULT_COLOR = "#888888";
const DEFAULT_METALNESS = 0.5;
const DEFAULT_ROUGHNESS = 0.5;

function fitToOrigin(object: THREE.Object3D) {
  object.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(object);
  if (box.isEmpty()) return;
  const center = box.getCenter(new THREE.Vector3());
  const size = box.getSize(new THREE.Vector3());
  const maxDim = Math.max(size.x, size.y, size.z);
  const scale = maxDim > 0 ? 1 / maxDim : 1;
  object.scale.multiplyScalar(scale);
  object.position.copy(center).multiplyScalar(-scale);
  object.updateMatrixWorld(true);
}

function frameThumbnailObject(object: THREE.Object3D): THREE.Group {
  object.rotation.x = -Math.PI / 2;
  const orient = new THREE.Group();
  orient.scale.z = -1;
  orient.add(object);

  const fitted = new THREE.Group();
  fitted.add(orient);
  fitToOrigin(fitted);

  const tilt = new THREE.Group();
  tilt.rotation.x = 0.6;
  tilt.add(fitted);
  fitToOrigin(tilt);
  return tilt;
}

async function loadWithThreeMfLoader(bytes: ArrayBuffer): Promise<THREE.Group | null> {
  try {
    const loader = new ThreeMFLoader();
    let parsed: THREE.Group | null = null;
    try {
      parsed = loader.parse(bytes.slice(0));
    } catch {
      const blob = new Blob([bytes], { type: "model/3mf" });
      const url = URL.createObjectURL(blob);
      try {
        parsed = await loader.loadAsync(url);
      } finally {
        URL.revokeObjectURL(url);
      }
    }
    if (parsed && hasDrawableGeometry(parsed)) return parsed;
    if (parsed) disposeThreeObject(parsed);
    return null;
  } catch {
    return null;
  }
}

async function loadWithProjectParser(bytes: ArrayBuffer): Promise<THREE.Group | null> {
  try {
    const project = await parse3MFProject(bytes.slice(0));
    if (hasDrawableGeometry(project.group)) return project.group;
    disposeThreeObject(project.group);
    return null;
  } catch {
    return null;
  }
}

async function load3mfGroup(arrayBuffer: ArrayBuffer): Promise<THREE.Group | null> {
  const bytes = arrayBuffer.slice(0);
  return (await loadWithThreeMfLoader(bytes)) ?? (await loadWithProjectParser(bytes));
}

function appearanceIsCustom(settings: ThumbnailAppearance) {
  return (
    settings.modelColor.toLowerCase() !== DEFAULT_COLOR ||
    settings.metalness !== DEFAULT_METALNESS ||
    settings.roughness !== DEFAULT_ROUGHNESS
  );
}

function applyAppearance(
  object: THREE.Object3D,
  settings: ThumbnailAppearance,
  override: THREE.MeshStandardMaterial
) {
  const wireframe = settings.viewMode === "wireframe";
  const showMesh = settings.viewMode !== "points";

  if (appearanceIsCustom(settings)) {
    override.color.set(settings.modelColor);
    override.metalness = settings.metalness;
    override.roughness = settings.roughness;
    override.wireframe = wireframe;
    override.side = THREE.DoubleSide;
    override.needsUpdate = true;
    object.traverse((obj) => {
      if (!(obj instanceof THREE.Mesh)) return;
      if (!obj.userData.__originalMaterial) {
        obj.userData.__originalMaterial = obj.material;
      }
      obj.material = override;
      obj.visible = showMesh;
    });
    return;
  }

  object.traverse((obj) => {
    if (!(obj instanceof THREE.Mesh)) return;
    if (obj.userData.__originalMaterial) {
      obj.material = obj.userData.__originalMaterial;
    }
    const materials = Array.isArray(obj.material) ? obj.material : [obj.material];
    for (const material of materials) {
      if (material && "wireframe" in material) {
        (material as THREE.Material & { wireframe: boolean }).wireframe = wireframe;
      }
      if (material && "side" in material) {
        (material as THREE.Material & { side: THREE.Side }).side = THREE.DoubleSide;
      }
    }
    obj.visible = showMesh;
  });
}

function ObjectPoints({ object, color }: { object: THREE.Object3D; color: string }) {
  const [points, setPoints] = useState<THREE.Points[]>([]);

  useEffect(() => {
    const created: THREE.Points[] = [];
    object.updateMatrixWorld(true);
    object.traverse((obj) => {
      if (!(obj instanceof THREE.Mesh) || !obj.geometry) return;
      const material = new THREE.PointsMaterial({
        color,
        size: 0.02,
        sizeAttenuation: true,
      });
      const cloud = new THREE.Points(obj.geometry, material);
      cloud.applyMatrix4(obj.matrixWorld);
      created.push(cloud);
    });
    setPoints(created);
    return () => {
      for (const cloud of created) {
        const material = cloud.material;
        if (Array.isArray(material)) material.forEach((entry) => entry.dispose());
        else material.dispose();
      }
    };
  }, [object, color]);

  return (
    <group>
      {points.map((cloud) => (
        <primitive key={cloud.uuid} object={cloud} />
      ))}
    </group>
  );
}

export function Thumbnail3mfModel({
  file,
  settings,
  onStatus,
}: {
  file: File;
  settings: ThumbnailAppearance;
  onStatus?: (status: ThumbnailLoadStatus, message?: string) => void;
}) {
  const [object, setObject] = useState<THREE.Object3D | null>(null);
  const overrideRef = useRef<THREE.MeshStandardMaterial | null>(null);
  const { invalidate } = useThree();

  useEffect(() => {
    const material = new THREE.MeshStandardMaterial({ side: THREE.DoubleSide });
    overrideRef.current = material;
    return () => {
      material.dispose();
      if (overrideRef.current === material) overrideRef.current = null;
    };
  }, []);

  useEffect(() => {
    let cancelled = false;
    let loaded: THREE.Object3D | null = null;
    onStatus?.("loading");
    setObject(null);

    const load = async () => {
      try {
        const buffer = await file.arrayBuffer();
        if (cancelled) return;
        const group = await load3mfGroup(buffer);
        if (cancelled || !group) {
          if (group) disposeThreeObject(group);
          if (!cancelled) onStatus?.("error", "Unable to read this 3MF file.");
          return;
        }
        const framed = frameThumbnailObject(group);
        loaded = framed;
        setObject(framed);
        onStatus?.("ready");
      } catch {
        if (!cancelled) onStatus?.("error", "Unable to read this 3MF file.");
      }
    };

    load();
    return () => {
      cancelled = true;
      if (loaded) {
        disposeThreeObject(loaded);
        loaded = null;
      }
    };
  }, [file, onStatus]);

  useEffect(() => {
    if (!object || !overrideRef.current) return;
    applyAppearance(object, settings, overrideRef.current);
    invalidate();
  }, [object, settings, invalidate]);

  if (!object) return null;

  return (
    <group>
      <primitive object={object} />
      {settings.viewMode === "points" && (
        <ObjectPoints object={object} color={settings.modelColor} />
      )}
    </group>
  );
}
