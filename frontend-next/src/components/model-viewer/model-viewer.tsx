"use client";

import React, {
  useRef,
  useState,
  useEffect,
  useMemo,
  useCallback,
  startTransition,
  type ComponentProps,
} from "react";
import { Canvas, useThree } from "@react-three/fiber";
import { OrbitControls } from "@react-three/drei";
import * as THREE from "three";
import { STLLoader } from "three/examples/jsm/loaders/STLLoader.js";
import { GLTFLoader } from "three/examples/jsm/loaders/GLTFLoader.js";
import { ThreeMFLoader } from "three/examples/jsm/loaders/3MFLoader.js";
import { PreviewPanelSkeleton } from "@/components/ui/skeletons";
import {
  disposeThreeObject,
  hasDrawableGeometry,
  parse3MFProject,
  type Parsed3MFProject,
  type ThreeMFPlateInfo,
} from "./parse-3mf-project";
import {
  DEFAULT_BUILD_VOLUME,
  fitCameraToBox,
  placeOnPlate,
  type BuildVolume,
  type PlatePlacement,
} from "./place-on-plate";

const VIEWER_VERTICAL_FOV = 50;

interface ModelViewerProps {
  file: File;
  fileName: string;
  autoRotate?: boolean;
  buildVolume?: BuildVolume;
  onResetCamera?: () => void;
}

interface ViewerPlate {
  width: number;
  depth: number;
  center: [number, number, number];
}

type ViewerMode = "solid" | "wireframe";

const STLModel = React.memo(
  ({
    fileData,
    renderSettings,
    buildVolume,
    onPlaced,
  }: {
    fileData: ArrayBuffer | Blob;
    renderSettings: {
      viewMode: ViewerMode;
      color: string;
      metalness: number;
      roughness: number;
    };
    buildVolume: BuildVolume;
    onPlaced?: (placement: PlatePlacement) => void;
  }) => {
    const [model, setModel] = useState<THREE.Group | null>(null);
    const invalidate = useThree((s) => s.invalidate);

    const material = useMemo(
      () =>
        new THREE.MeshStandardMaterial({
          color: renderSettings.color,
          metalness: renderSettings.metalness,
          roughness: renderSettings.roughness,
          wireframe: renderSettings.viewMode === "wireframe",
        }),
      [
        renderSettings.viewMode,
        renderSettings.color,
        renderSettings.metalness,
        renderSettings.roughness,
      ]
    );
    const materialRef = useRef(material);
    materialRef.current = material;

    useEffect(() => {
      let cancelled = false;
      let placement: PlatePlacement | null = null;
      const loadSTL = async () => {
        try {
          const loader = new STLLoader();
          const arrayBuffer =
            fileData instanceof Blob ? await fileData.arrayBuffer() : fileData;
          const geom = loader.parse(arrayBuffer);
          const mesh = new THREE.Mesh(geom, materialRef.current);
          placement = placeOnPlate(mesh, {
            upright: true,
            preserveLayout: false,
            buildVolume,
          });
          if (cancelled) {
            geom.dispose();
            return;
          }
          startTransition(() => {
            setModel(placement!.wrapper);
            onPlaced?.(placement!);
          });
        } catch (error) {
          console.error("Error loading STL:", error);
        }
      };
      loadSTL();
      return () => {
        cancelled = true;
        if (placement) {
          placement.wrapper.traverse((obj) => {
            if (obj instanceof THREE.Mesh) obj.geometry?.dispose();
          });
        }
      };
    }, [fileData, buildVolume, onPlaced]);

    useEffect(() => {
      if (!model) return;
      model.traverse((obj) => {
        if (obj instanceof THREE.Mesh) obj.material = material;
      });
      invalidate();
    }, [model, material, invalidate]);

    useEffect(() => {
      return () => material.dispose();
    }, [material]);

    if (!model) return null;
    return <primitive object={model} />;
  }
);

const GLTFModel = React.memo(
  ({
    fileData,
    buildVolume,
    onPlaced,
  }: {
    fileData: ArrayBuffer | Blob;
    buildVolume: BuildVolume;
    onPlaced?: (placement: PlatePlacement) => void;
  }) => {
    const [scene, setScene] = useState<THREE.Group | null>(null);
    const invalidate = useThree((s) => s.invalidate);

    useEffect(() => {
      let cancelled = false;
      const loadGLTF = async () => {
        try {
          const loader = new GLTFLoader();
          const arrayBuffer =
            fileData instanceof Blob ? await fileData.arrayBuffer() : fileData;
          const gltf = await new Promise<{ scene: THREE.Group }>((resolve, reject) => {
            loader.parse(arrayBuffer, "", resolve, reject);
          });
          if (cancelled) {
            disposeThreeObject(gltf.scene);
            return;
          }
          const placement = placeOnPlate(gltf.scene, {
            upright: false,
            preserveLayout: false,
            buildVolume,
          });
          startTransition(() => {
            setScene(placement.wrapper);
            onPlaced?.(placement);
          });
        } catch (error) {
          console.error("Error loading GLTF:", error);
        }
      };
      loadGLTF();
      return () => {
        cancelled = true;
      };
    }, [fileData, buildVolume, onPlaced]);

    useEffect(() => {
      if (scene) invalidate();
    }, [scene, invalidate]);

    useEffect(() => {
      return () => {
        if (scene) disposeThreeObject(scene);
      };
    }, [scene]);

    if (!scene) return null;
    return <primitive object={scene} />;
  }
);

function restoreOriginalMaterials(root: THREE.Object3D): void {
  root.traverse((obj) => {
    if (obj instanceof THREE.Mesh && obj.userData.__originalMaterial) {
      obj.material = obj.userData.__originalMaterial;
      delete obj.userData.__originalMaterial;
    }
  });
}

const ThreeMFModel = React.memo(function ThreeMFModel({
    fileData,
    renderSettings,
    hasCustomColor,
    selectedPlateId,
    buildVolume,
    onPlaced,
    onPlatesChange,
    onError,
  }: {
    fileData: ArrayBuffer | Blob;
    renderSettings: {
      viewMode: ViewerMode;
      color: string;
      metalness: number;
      roughness: number;
    };
    hasCustomColor: boolean;
    selectedPlateId: number | null;
    buildVolume: BuildVolume;
    onPlaced?: (placement: PlatePlacement) => void;
    onPlatesChange?: (plates: ThreeMFPlateInfo[]) => void;
    onError?: (error: string | null) => void;
  }) {
    const [scene, setScene] = useState<THREE.Group | null>(null);
    const projectRef = useRef<Parsed3MFProject | null>(null);
    const appliedPlateIdRef = useRef<number | null>(null);
    const overrideMaterialRef = useRef<THREE.MeshStandardMaterial | null>(null);
    const invalidate = useThree((s) => s.invalidate);

    useEffect(() => {
      let cancelled = false;
      const load3MF = async () => {
        let blobUrl: string | null = null;
        try {
          onError?.(null);
          const arrayBuffer =
            fileData instanceof Blob ? await fileData.arrayBuffer() : fileData;
          if (cancelled) return;

          let coreGroup: THREE.Group | null = null;
          try {
            const loader = new ThreeMFLoader();
            let parsed: THREE.Group;
            try {
              parsed = loader.parse(arrayBuffer);
            } catch {
              const blob = new Blob([arrayBuffer], { type: "model/3mf" });
              blobUrl = URL.createObjectURL(blob);
              parsed = await loader.loadAsync(blobUrl);
            }
            if (parsed instanceof THREE.Group && hasDrawableGeometry(parsed)) {
              coreGroup = parsed;
            } else if (parsed instanceof THREE.Group) {
              disposeThreeObject(parsed);
            }
          } catch {
            coreGroup = null;
          } finally {
            if (blobUrl) {
              URL.revokeObjectURL(blobUrl);
              blobUrl = null;
            }
          }

          if (cancelled) {
            if (coreGroup) disposeThreeObject(coreGroup);
            return;
          }

          if (coreGroup) {
            projectRef.current = null;
            appliedPlateIdRef.current = null;
            const placement = placeOnPlate(coreGroup, {
              upright: true,
              preserveLayout: false,
              buildVolume,
            });
            onPlatesChange?.([]);
            startTransition(() => {
              setScene(placement.wrapper);
              onPlaced?.(placement);
            });
            return;
          }

          const project = await parse3MFProject(arrayBuffer);
          if (cancelled) {
            disposeThreeObject(project.group);
            return;
          }

          projectRef.current = project;
          appliedPlateIdRef.current = null;
          const placement = placeOnPlate(project.group, {
            upright: true,
            preserveLayout: project.hasBuildLayout,
            buildVolume,
          });
          onPlatesChange?.(project.plates);
          startTransition(() => {
            setScene(placement.wrapper);
            onPlaced?.(placement);
          });
        } catch (error) {
          if (cancelled) return;
          projectRef.current = null;
          appliedPlateIdRef.current = null;
          onPlatesChange?.([]);
          setScene(null);
          const message =
            error instanceof Error && error.message
              ? error.message
              : "Failed to load 3MF model.";
          onError?.(message);
        } finally {
          if (blobUrl) URL.revokeObjectURL(blobUrl);
        }
      };
      load3MF();
      return () => {
        cancelled = true;
      };
    }, [fileData, buildVolume, onPlaced, onPlatesChange, onError]);

    useEffect(() => {
      const project = projectRef.current;
      if (!project) return;
      if (appliedPlateIdRef.current === selectedPlateId) return;

      appliedPlateIdRef.current = selectedPlateId;
      const plateGroup = project.buildGroup(selectedPlateId);
      const placement = placeOnPlate(plateGroup, {
        upright: true,
        preserveLayout: project.hasBuildLayout,
        buildVolume,
      });
      startTransition(() => {
        setScene(placement.wrapper);
        onPlaced?.(placement);
      });
    }, [selectedPlateId, buildVolume, onPlaced]);

    useEffect(() => {
      return () => {
        if (scene) {
          restoreOriginalMaterials(scene);
          disposeThreeObject(scene);
        }
      };
    }, [scene]);

    useEffect(() => {
      return () => {
        overrideMaterialRef.current?.dispose();
        overrideMaterialRef.current = null;
      };
    }, []);

    useEffect(() => {
      if (!scene) return;
      const isWireframe = renderSettings.viewMode === "wireframe";

      if (hasCustomColor) {
        if (!overrideMaterialRef.current) {
          overrideMaterialRef.current = new THREE.MeshStandardMaterial();
        }
        const overrideMat = overrideMaterialRef.current;
        overrideMat.color.set(renderSettings.color);
        overrideMat.metalness = renderSettings.metalness;
        overrideMat.roughness = renderSettings.roughness;
        overrideMat.wireframe = isWireframe;
        overrideMat.needsUpdate = true;

        scene.traverse((obj) => {
          if (obj instanceof THREE.Mesh) {
            if (!obj.userData.__originalMaterial) {
              obj.userData.__originalMaterial = obj.material;
            }
            obj.material = overrideMat;
          }
        });
      } else {
        scene.traverse((obj) => {
          if (obj instanceof THREE.Mesh) {
            if (obj.userData.__originalMaterial) {
              obj.material = obj.userData.__originalMaterial;
            }
            const materials = Array.isArray(obj.material) ? obj.material : [obj.material];
            for (const mat of materials) {
              if (mat && "wireframe" in mat) {
                (mat as THREE.MeshStandardMaterial).wireframe = isWireframe;
              }
            }
          }
        });
      }

      invalidate();
    }, [
      scene,
      hasCustomColor,
      renderSettings.viewMode,
      renderSettings.color,
      renderSettings.metalness,
      renderSettings.roughness,
      invalidate,
    ]);

    if (!scene) return null;
    return <primitive object={scene} />;
  }
);

function OrbitControlsWithInvalidate(
  props: ComponentProps<typeof OrbitControls>
) {
  const ref = useRef<any>(null);
  const invalidate = useThree((s) => s.invalidate);
  useEffect(() => {
    const controls = ref.current;
    if (!controls) return;
    controls.addEventListener("change", invalidate);
    return () => controls.removeEventListener("change", invalidate);
  }, [invalidate]);
  return <OrbitControls ref={ref} {...props} />;
}

function CameraController({
  cameraSettings,
  fitVersion,
}: {
  cameraSettings: {
    position: [number, number, number];
    minDistance: number;
    maxDistance: number;
    target: [number, number, number];
    near: number;
    far: number;
  };
  fitVersion: number;
}) {
  const { camera, controls, invalidate } = useThree();
  const appliedVersionRef = useRef(-1);

  useEffect(() => {
    if (appliedVersionRef.current === fitVersion) return;
    camera.position.set(...cameraSettings.position);
    camera.near = cameraSettings.near;
    camera.far = cameraSettings.far;
    camera.updateProjectionMatrix();
    camera.lookAt(...cameraSettings.target);
    camera.updateMatrixWorld();
    const orbit = controls as { target?: THREE.Vector3; update?: () => void } | null;
    if (orbit?.target) {
      orbit.target.set(...cameraSettings.target);
      orbit.update?.();
    }
    appliedVersionRef.current = fitVersion;
    invalidate();
  }, [camera, controls, cameraSettings, fitVersion, invalidate]);

  return null;
}

function ViewportAspect({ onAspect }: { onAspect: (aspect: number) => void }) {
  const width = useThree((s) => s.size.width);
  const height = useThree((s) => s.size.height);
  useEffect(() => {
    onAspect(width / Math.max(height, 1));
  }, [width, height, onAspect]);
  return null;
}

function BuildPlate({ plate }: { plate: ViewerPlate }) {
  const gridSize = Math.max(plate.width, plate.depth);
  const divisions = Math.max(2, Math.round(gridSize / 16));
  return (
    <group position={[plate.center[0], -0.5, plate.center[2]]}>
      <mesh rotation={[-Math.PI / 2, 0, 0]}>
        <planeGeometry args={[plate.width, plate.depth]} />
        <meshBasicMaterial color="#c5c8ce" transparent opacity={0.28} side={THREE.DoubleSide} />
      </mesh>
      <gridHelper args={[gridSize, divisions, "#8b909a", "#5c616a"]} position={[0, 0.02, 0]} />
    </group>
  );
}

function getFileExtension(fileName: string): string {
  const lastDot = fileName.lastIndexOf(".");
  if (lastDot === -1) return "";
  return fileName.substring(lastDot + 1).toLowerCase();
}

export default function ModelViewer({
  file,
  fileName,
  autoRotate = false,
  buildVolume = DEFAULT_BUILD_VOLUME,
  onResetCamera,
}: ModelViewerProps) {
  const [fileData, setFileData] = useState<ArrayBuffer | null>(null);
  const [autoRotateState, setAutoRotateState] = useState(autoRotate);
  useEffect(() => {
    setAutoRotateState(autoRotate);
  }, [autoRotate]);
  const [isToolboxOpen, setIsToolboxOpen] = useState(false);
  const [cameraSettings, setCameraSettings] = useState({
    position: [0, 0, 5] as [number, number, number],
    minDistance: 2,
    maxDistance: 2000,
    target: [0, 0, 0] as [number, number, number],
    near: 0.1,
    far: 5000,
  });
  const [plate, setPlate] = useState<ViewerPlate | null>(null);
  const aspectRef = useRef(1);
  const [lastBoundingBox, setLastBoundingBox] = useState<THREE.Box3 | null>(null);
  const [cameraFitVersion, setCameraFitVersion] = useState(0);
  const [renderSettings, setRenderSettings] = useState({
    viewMode: "solid" as ViewerMode,
    color: "#888888",
    metalness: 0.5,
    roughness: 0.5,
  });
  const [hasCustomColor, setHasCustomColor] = useState(false);
  const [plates, setPlates] = useState<ThreeMFPlateInfo[]>([]);
  const [selectedPlateId, setSelectedPlateId] = useState<number | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [lightSettings, setLightSettings] = useState({
    angle: 27,
    height: 10,
    distance: 11,
  });

  const directionalLightPosition = useMemo(
    () =>
      [
        Math.cos((lightSettings.angle * Math.PI) / 180) * lightSettings.distance,
        lightSettings.height,
        Math.sin((lightSettings.angle * Math.PI) / 180) * lightSettings.distance,
      ] as [number, number, number],
    [lightSettings.angle, lightSettings.height, lightSettings.distance]
  );

  useEffect(() => {
    let cancelled = false;
    setPlates([]);
    setSelectedPlateId(null);
    setPlate(null);
    setLoadError(null);
    setHasCustomColor(false);
    file.arrayBuffer().then((buf) => {
      if (!cancelled) {
        setFileData(buf);
      }
    });
    return () => {
      cancelled = true;
    };
  }, [file]);

  const calculateCameraPosition = useCallback((boundingBox: THREE.Box3) => {
    const fit = fitCameraToBox(boundingBox, aspectRef.current, VIEWER_VERTICAL_FOV);
    setCameraSettings((prev) => {
      if (
        prev.position[0] === fit.position[0] &&
        prev.position[1] === fit.position[1] &&
        prev.position[2] === fit.position[2] &&
        prev.minDistance === fit.minDistance &&
        prev.maxDistance === fit.maxDistance &&
        prev.target[0] === fit.target[0] &&
        prev.target[1] === fit.target[1] &&
        prev.target[2] === fit.target[2] &&
        prev.near === fit.near &&
        prev.far === fit.far
      ) {
        return prev;
      }
      return fit;
    });
  }, []);

  const handleAspect = useCallback((aspect: number) => {
    aspectRef.current = aspect;
  }, []);

  const handlePlaced = useCallback(
    (placement: PlatePlacement) => {
      setPlate({
        width: placement.plate.width,
        depth: placement.plate.depth,
        center: [
          placement.plate.center.x,
          placement.plate.center.y,
          placement.plate.center.z,
        ],
      });
      setLastBoundingBox((prev) => {
        const boundingBox = placement.boundingBox;
        if (prev?.min.equals(boundingBox.min) && prev?.max.equals(boundingBox.max)) {
          return prev;
        }
        return boundingBox.clone();
      });
      startTransition(() => {
        calculateCameraPosition(placement.boundingBox);
        setCameraFitVersion((prev) => prev + 1);
      });
    },
    [calculateCameraPosition]
  );

  const handleResetCamera = useCallback(() => {
    if (lastBoundingBox) {
      calculateCameraPosition(lastBoundingBox);
      setCameraFitVersion((prev) => prev + 1);
    }
    onResetCamera?.();
  }, [lastBoundingBox, calculateCameraPosition, onResetCamera]);

  const handlePlatesChange = useCallback((nextPlates: ThreeMFPlateInfo[]) => {
    setPlates(nextPlates);
    setSelectedPlateId(null);
  }, []);

  const handleLoadError = useCallback((message: string | null) => {
    setLoadError(message);
  }, []);

  const ext = getFileExtension(fileName);
  const isSTL = ext === "stl";
  const isGLTF = ext === "gltf" || ext === "glb";
  const is3MF = ext === "3mf";

  if (!fileData) {
    return (
      <div className="h-full min-h-[384px] w-full">
        <PreviewPanelSkeleton minHeight="min-h-[384px]" />
      </div>
    );
  }

  return (
    <div className="relative h-full w-full min-h-[384px]">
      <button
        type="button"
        onClick={() => setIsToolboxOpen((prev) => !prev)}
        className="absolute top-2 left-2 z-20 rounded bg-white/10 px-3 py-1 text-sm text-white backdrop-blur hover:bg-white/20"
      >
        {isToolboxOpen ? "Hide Toolbox" : "Show Toolbox"}
      </button>

      {isToolboxOpen && (
        <div className="absolute top-12 right-2 z-20 max-h-[calc(100%-3.5rem)] w-72 overflow-y-auto rounded-lg border border-white/20 bg-black/55 p-3 text-white backdrop-blur">
          <div className="space-y-4">
            <div className="space-y-2">
              <p className="text-xs font-semibold uppercase tracking-wide text-white/80">
                View Mode
              </p>
              <select
                value={renderSettings.viewMode}
                onChange={(e) =>
                  setRenderSettings((prev) => ({
                    ...prev,
                    viewMode: e.target.value as ViewerMode,
                  }))
                }
                className="w-full rounded bg-white/10 px-2 py-1 text-sm text-white outline-none ring-1 ring-white/10"
              >
                <option value="solid">Solid</option>
                <option value="wireframe">Wireframe</option>
              </select>
            </div>

            <div className="space-y-2">
              <p className="text-xs font-semibold uppercase tracking-wide text-white/80">
                Material
              </p>
              <label className="block space-y-1">
                <span className="text-xs text-white/70">Color</span>
                <input
                  type="color"
                  value={renderSettings.color}
                  onChange={(e) => {
                    setHasCustomColor(true);
                    setRenderSettings((prev) => ({
                      ...prev,
                      color: e.target.value,
                    }));
                  }}
                  className="h-9 w-full cursor-pointer rounded border border-white/15 bg-white/5 p-1"
                />
              </label>
              <label className="block space-y-1">
                <span className="text-xs text-white/70">
                  Metalness {renderSettings.metalness.toFixed(2)}
                </span>
                <input
                  type="range"
                  min="0"
                  max="1"
                  step="0.05"
                  value={renderSettings.metalness}
                  onChange={(e) =>
                    setRenderSettings((prev) => ({
                      ...prev,
                      metalness: Number(e.target.value),
                    }))
                  }
                  className="w-full"
                />
              </label>
              <label className="block space-y-1">
                <span className="text-xs text-white/70">
                  Roughness {renderSettings.roughness.toFixed(2)}
                </span>
                <input
                  type="range"
                  min="0"
                  max="1"
                  step="0.05"
                  value={renderSettings.roughness}
                  onChange={(e) =>
                    setRenderSettings((prev) => ({
                      ...prev,
                      roughness: Number(e.target.value),
                    }))
                  }
                  className="w-full"
                />
              </label>
            </div>

            <div className="space-y-2">
              <p className="text-xs font-semibold uppercase tracking-wide text-white/80">
                Lighting
              </p>
              <label className="block space-y-1">
                <span className="text-xs text-white/70">
                  Angle {lightSettings.angle}°
                </span>
                <input
                  type="range"
                  min="0"
                  max="360"
                  step="1"
                  value={lightSettings.angle}
                  onChange={(e) =>
                    setLightSettings((prev) => ({
                      ...prev,
                      angle: Number(e.target.value),
                    }))
                  }
                  className="w-full"
                />
              </label>
              <label className="block space-y-1">
                <span className="text-xs text-white/70">
                  Height {lightSettings.height}
                </span>
                <input
                  type="range"
                  min="0"
                  max="20"
                  step="1"
                  value={lightSettings.height}
                  onChange={(e) =>
                    setLightSettings((prev) => ({
                      ...prev,
                      height: Number(e.target.value),
                    }))
                  }
                  className="w-full"
                />
              </label>
            </div>

            <div className="space-y-2">
              <p className="text-xs font-semibold uppercase tracking-wide text-white/80">
                Camera
              </p>
              <button
                type="button"
                onClick={handleResetCamera}
                className="w-full rounded bg-white/10 px-3 py-1 text-sm text-white hover:bg-white/20"
              >
                Reset View
              </button>
            </div>

            <div className="space-y-2">
              <p className="text-xs font-semibold uppercase tracking-wide text-white/80">
                Animation
              </p>
              <button
                type="button"
                onClick={() => setAutoRotateState((prev) => !prev)}
                className="w-full rounded bg-white/10 px-3 py-1 text-sm text-white hover:bg-white/20"
              >
                {autoRotateState ? "Stop Auto Rotate" : "Start Auto Rotate"}
              </button>
            </div>
          </div>
        </div>
      )}

      {is3MF && plates.length > 1 && !loadError && (
        <div
          className="absolute bottom-2 left-2 right-2 z-20 flex flex-wrap items-center gap-1.5"
          role="group"
          aria-label="Build plates"
        >
          <button
            type="button"
            aria-pressed={selectedPlateId === null}
            onClick={() => setSelectedPlateId(null)}
            className={`rounded px-2.5 py-1 text-xs font-medium backdrop-blur transition-colors ${
              selectedPlateId === null
                ? "bg-white text-black"
                : "bg-black/55 text-white/85 ring-1 ring-white/15 hover:bg-white/20"
            }`}
          >
            All
          </button>
          {plates.map((plate) => (
            <button
              key={plate.id}
              type="button"
              aria-pressed={selectedPlateId === plate.id}
              onClick={() => setSelectedPlateId(plate.id)}
              className={`rounded px-2.5 py-1 text-xs font-medium backdrop-blur transition-colors ${
                selectedPlateId === plate.id
                  ? "bg-white text-black"
                  : "bg-black/55 text-white/85 ring-1 ring-white/15 hover:bg-white/20"
              }`}
            >
              {plate.name}
            </button>
          ))}
        </div>
      )}

      {loadError && (
        <div
          role="alert"
          className="absolute inset-0 z-10 flex items-center justify-center p-4"
        >
          <div className="max-w-md rounded-lg border border-white/15 bg-black/70 px-4 py-3 text-center text-sm text-white/90 backdrop-blur">
            <p className="font-medium text-white">Unable to display 3D model</p>
            <p className="mt-1 text-xs text-white/70">{loadError}</p>
          </div>
        </div>
      )}

      <Canvas
        camera={{ position: cameraSettings.position, fov: VIEWER_VERTICAL_FOV }}
        frameloop={autoRotateState ? "always" : "demand"}
        dpr={Math.min(window.devicePixelRatio, 2)}
        gl={{
          antialias: false,
          alpha: true,
          powerPreference: "high-performance",
          stencil: false,
          premultipliedAlpha: false,
        }}
        style={{ background: "transparent" }}
      >
        <ViewportAspect onAspect={handleAspect} />
        <CameraController
          cameraSettings={cameraSettings}
          fitVersion={cameraFitVersion}
        />
        <ambientLight intensity={0.5} />
        <directionalLight position={directionalLightPosition} intensity={1} />
        {plate && <BuildPlate plate={plate} />}
        {isSTL && (
          <STLModel
            fileData={fileData}
            renderSettings={renderSettings}
            buildVolume={buildVolume}
            onPlaced={handlePlaced}
          />
        )}
        {isGLTF && (
          <GLTFModel
            fileData={fileData}
            buildVolume={buildVolume}
            onPlaced={handlePlaced}
          />
        )}
        {is3MF && (
          <ThreeMFModel
            fileData={fileData}
            renderSettings={renderSettings}
            hasCustomColor={hasCustomColor}
            selectedPlateId={selectedPlateId}
            buildVolume={buildVolume}
            onPlaced={handlePlaced}
            onPlatesChange={handlePlatesChange}
            onError={handleLoadError}
          />
        )}
        <OrbitControlsWithInvalidate
          makeDefault
          autoRotate={autoRotateState}
          autoRotateSpeed={1}
          minDistance={cameraSettings.minDistance}
          maxDistance={cameraSettings.maxDistance}
          target={cameraSettings.target}
        />
      </Canvas>
    </div>
  );
}
