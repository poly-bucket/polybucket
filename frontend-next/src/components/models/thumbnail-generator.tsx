"use client";

import React, { useState, useRef, useCallback, useEffect, Suspense } from "react";
import { Canvas, useThree } from "@react-three/fiber";
import { OrbitControls, Stage } from "@react-three/drei";
import * as THREE from "three";
import { STLLoader } from "three/examples/jsm/loaders/STLLoader.js";
import { GLTFLoader } from "three/examples/jsm/loaders/GLTFLoader.js";
import { OBJLoader } from "three/examples/jsm/loaders/OBJLoader.js";
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Button } from "@/components/primitives/button";
import { Card, CardContent } from "@/components/primitives/card";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Switch } from "@/components/primitives/switch";
import { ImageIcon } from "lucide-react";
import {
  Thumbnail3mfModel,
  type ThumbnailLoadStatus,
} from "./thumbnail-3mf";

interface ThumbnailGeneratorProps {
  modelFile: File;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onThumbnailGenerated: (thumbnailBlob: Blob, fileName: string) => void;
}

interface RenderSettings {
  backgroundColor: string;
  modelColor: string;
  metalness: number;
  roughness: number;
  autoRotate: boolean;
  cameraDistance: number;
  lightIntensity: number;
  lightColor: string;
  viewMode: "solid" | "wireframe" | "points";
}

function fileExtension(name: string) {
  return name.toLowerCase().substring(name.lastIndexOf("."));
}

function ThumbnailModel({
  file,
  settings,
  onStatus,
}: {
  file: File;
  settings: RenderSettings;
  onStatus?: (status: ThumbnailLoadStatus, message?: string) => void;
}) {
  if (fileExtension(file.name) === ".3mf") {
    return <Thumbnail3mfModel file={file} settings={settings} onStatus={onStatus} />;
  }
  return <ThumbnailGeometryModel file={file} settings={settings} onStatus={onStatus} />;
}

function ThumbnailGeometryModel({
  file,
  settings,
  onStatus,
}: {
  file: File;
  settings: RenderSettings;
  onStatus?: (status: ThumbnailLoadStatus, message?: string) => void;
}) {
  const [centeredGeometry, setCenteredGeometry] = useState<THREE.BufferGeometry | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;

    const loadModel = async () => {
      setIsLoading(true);
      setCenteredGeometry(null);
      onStatus?.("loading");
      try {
        const ext = fileExtension(file.name);
        let loadedGeometry: THREE.BufferGeometry | null = null;
        if (ext === ".stl") {
          const loader = new STLLoader();
          loadedGeometry = loader.parse(await file.arrayBuffer());
        } else if (ext === ".gltf" || ext === ".glb") {
          const loader = new GLTFLoader();
          const arrayBuffer = await file.arrayBuffer();
          const gltf = await new Promise<{ scene: THREE.Group }>((resolve, reject) => {
            loader.parse(arrayBuffer, "", resolve, reject);
          });
          const box = new THREE.Box3().setFromObject(gltf.scene);
          const size = box.getSize(new THREE.Vector3());
          loadedGeometry = new THREE.BoxGeometry(size.x, size.y, size.z);
        } else if (ext === ".obj") {
          const loader = new OBJLoader();
          const object = loader.parse(new TextDecoder().decode(await file.arrayBuffer()));
          const box = new THREE.Box3().setFromObject(object);
          const size = box.getSize(new THREE.Vector3());
          loadedGeometry = new THREE.BoxGeometry(size.x, size.y, size.z);
        } else if (ext === ".step" || ext === ".stp") {
          loadedGeometry = new THREE.BoxGeometry(1, 1, 1);
        }

        if (!loadedGeometry || cancelled) {
          if (!cancelled) onStatus?.("error", "Preview is not available for this file.");
          return;
        }

        loadedGeometry.computeBoundingBox();
        const boundingBox = loadedGeometry.boundingBox!;
        const center = boundingBox.getCenter(new THREE.Vector3());
        const centered = loadedGeometry.clone();
        centered.translate(-center.x, -center.y, -center.z);
        const size = boundingBox.getSize(new THREE.Vector3());
        const maxDim = Math.max(size.x, size.y, size.z);
        const scale = maxDim > 0 ? 1 / maxDim : 1;
        centered.scale(scale, scale, scale);
        setCenteredGeometry(centered);
        if (!cancelled) onStatus?.("ready");
      } catch {
        if (!cancelled) onStatus?.("error", "Unable to preview this model.");
      } finally {
        if (!cancelled) {
          setIsLoading(false);
        }
      }
    };

    loadModel();
    return () => {
      cancelled = true;
    };
  }, [file, onStatus]);

  if (isLoading || !centeredGeometry) return null;
  if (settings.viewMode === "points") {
    return (
      <group>
        <points geometry={centeredGeometry}>
          <pointsMaterial size={0.5} color={settings.modelColor} sizeAttenuation />
        </points>
      </group>
    );
  }

  return (
    <group>
      <mesh geometry={centeredGeometry}>
        <meshStandardMaterial
          color={settings.modelColor}
          metalness={settings.metalness}
          roughness={settings.roughness}
          wireframe={settings.viewMode === "wireframe"}
          side={THREE.DoubleSide}
        />
      </mesh>
    </group>
  );
}

function ThumbnailCameraController({
  settings,
  onRendererReady,
}: {
  settings: RenderSettings;
  onRendererReady: () => void;
}) {
  const { camera, gl } = useThree();
  const readyNotified = useRef(false);

  useEffect(() => {
    camera.position.set(0, 0, settings.cameraDistance);
    camera.lookAt(0, 0, 0);
    camera.updateMatrixWorld();
  }, [camera, settings.cameraDistance]);

  useEffect(() => {
    if (readyNotified.current) return;
    readyNotified.current = true;
    onRendererReady();
  }, [gl, onRendererReady]);

  return null;
}

function ThumbnailSceneBackground({ color }: { color: string }) {
  const { gl, invalidate } = useThree();

  useEffect(() => {
    gl.setClearColor(color);
    gl.setClearAlpha(1);
    invalidate();
  }, [color, gl, invalidate]);

  return null;
}

function useScreenshot() {
  const { gl, scene, camera } = useThree();
  return useCallback((): Promise<Blob> => {
    return new Promise((resolve, reject) => {
      try {
        const capture = () => {
          gl.render(scene, camera);
          gl.domElement.toBlob(
            (blob) => {
              if (blob && blob.size > 0) resolve(blob);
              else reject(new Error("Failed to capture screenshot"));
            },
            "image/png",
            1
          );
        };
        requestAnimationFrame(capture);
      } catch (error) {
        reject(error);
      }
    });
  }, [gl, scene, camera]);
}

function ScreenshotProvider({
  onReadyRef,
}: {
  onReadyRef: React.MutableRefObject<((fn: () => Promise<Blob>) => void) | null>;
}) {
  const takeScreenshot = useScreenshot();
  useEffect(() => {
    onReadyRef.current?.(takeScreenshot);
  }, [takeScreenshot, onReadyRef]);
  return null;
}

function WebGLMonitor({ onContextLost }: { onContextLost: () => void }) {
  const { gl } = useThree();
  useEffect(() => {
    const handler = (event: Event) => {
      event.preventDefault();
      onContextLost();
    };
    gl.domElement.addEventListener("webglcontextlost", handler);
    return () => gl.domElement.removeEventListener("webglcontextlost", handler);
  }, [gl, onContextLost]);
  return null;
}

const VIEW_MODES = [
  { value: "solid" as const, label: "Solid" },
  { value: "wireframe" as const, label: "Wireframe" },
  { value: "points" as const, label: "Points" },
];

class ThumbnailSceneErrorBoundary extends React.Component<
  { children: React.ReactNode; onError: (error: Error) => void },
  { error: Error | null }
> {
  state: { error: Error | null } = { error: null };

  static getDerivedStateFromError(error: Error) {
    return { error };
  }

  componentDidCatch(error: Error) {
    this.props.onError(error);
  }

  render() {
    if (this.state.error) return null;
    return this.props.children;
  }
}

export default function ThumbnailGenerator({
  modelFile,
  open,
  onOpenChange,
  onThumbnailGenerated,
}: ThumbnailGeneratorProps) {
  const [prefersReducedMotion, setPrefersReducedMotion] = useState(() => {
    if (typeof window === "undefined") return false;
    return window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  });
  const [renderSettings, setRenderSettings] = useState<RenderSettings>({
    backgroundColor: "#1a1a1a",
    modelColor: "#888888",
    metalness: 0.5,
    roughness: 0.5,
    autoRotate: false,
    cameraDistance: 2.5,
    lightIntensity: 1,
    lightColor: "#ffffff",
    viewMode: "solid",
  });
  const [isGenerating, setIsGenerating] = useState(false);
  const [cameraReady, setCameraReady] = useState(false);
  const [webglError, setWebglError] = useState<string | null>(null);
  const [sceneResetKey, setSceneResetKey] = useState(0);
  const [webglSupportError, setWebglSupportError] = useState<string | null>(null);
  const [modelStatus, setModelStatus] = useState<ThumbnailLoadStatus>("loading");
  const takeScreenshotRef = useRef<(() => Promise<Blob>) | null>(null);
  const screenshotReadyRef = useRef<((fn: () => Promise<Blob>) => void) | null>((fn) => {
    takeScreenshotRef.current = fn;
  });
  const rendererReadyNotified = useRef(false);

  useEffect(() => {
    screenshotReadyRef.current = (fn) => {
      takeScreenshotRef.current = fn;
    };
  }, []);

  const handleModelStatus = useCallback((status: ThumbnailLoadStatus, message?: string) => {
    setModelStatus(status);
    if (status === "error") {
      setWebglError(message ?? "Unable to preview this model.");
      return;
    }
    if (status === "loading") return;
    setWebglError((current) =>
      current === "WebGL is not supported" || current === "WebGL context was lost" ? current : null
    );
  }, []);

  const handleRendererReady = useCallback(() => {
    if (rendererReadyNotified.current) return;
    rendererReadyNotified.current = true;
    setCameraReady(true);
  }, []);

  const handleContextLost = useCallback(() => {
    setWebglError("WebGL context was lost");
  }, []);

  useEffect(() => {
    if (!open) return;
    setSceneResetKey((key) => key + 1);
    setCameraReady(false);
    setWebglError(null);
    setWebglSupportError(null);
    rendererReadyNotified.current = false;

    const canvas = document.createElement("canvas");
    const gl = canvas.getContext("webgl") ?? canvas.getContext("webgl2");
    setWebglSupportError(gl ? null : "WebGL is not supported");
  }, [open, modelFile.name]);

  useEffect(() => {
    if (typeof window === "undefined") return;
    const mediaQuery = window.matchMedia("(prefers-reduced-motion: reduce)");
    const handler = () => setPrefersReducedMotion(mediaQuery.matches);
    mediaQuery.addEventListener("change", handler);
    return () => mediaQuery.removeEventListener("change", handler);
  }, []);

  const activeError = webglError ?? webglSupportError;

  const handleSettingChange = (key: keyof RenderSettings, value: unknown) => {
    setRenderSettings((prev) => ({ ...prev, [key]: value }));
  };

  const handleGenerate = useCallback(async () => {
    if (!cameraReady || !takeScreenshotRef.current) return;
    setIsGenerating(true);
    try {
      await new Promise((resolve) => setTimeout(resolve, 300));
      const blob = await takeScreenshotRef.current();
      const fileName = `${modelFile.name.replace(/\.[^/.]+$/, "")}-thumbnail.png`;
      onThumbnailGenerated(blob, fileName);
      onOpenChange(false);
    } catch (error) {
      setWebglError(error instanceof Error ? error.message : "Failed to generate thumbnail");
    } finally {
      setIsGenerating(false);
    }
  }, [cameraReady, modelFile.name, onThumbnailGenerated, onOpenChange]);

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent
        variant="glass"
        overlayClassName="bg-black/70 backdrop-blur-md"
        className="w-[98vw] sm:w-[96vw] !max-w-[96vw] sm:!max-w-[96vw] h-[94vh] max-h-[94vh] flex flex-col overflow-hidden"
      >
        <DialogHeader>
          <DialogTitle>Generate Custom Thumbnail</DialogTitle>
          <DialogDescription>
            Preview and capture an image from your 3D model
          </DialogDescription>
        </DialogHeader>

        <div className="grid grid-cols-1 lg:grid-cols-4 gap-6 flex-1 min-h-0 overflow-hidden">
          <div className="lg:col-span-3 min-h-0">
            <Card variant="glass" className="relative border-white/20 overflow-hidden h-full min-h-[28rem]">
              <Canvas
                camera={{ position: [0, 0, renderSettings.cameraDistance], fov: 45 }}
                gl={{ preserveDrawingBuffer: true, alpha: false, antialias: true }}
                style={{ width: "100%", height: "100%" }}
              >
                <ThumbnailSceneBackground color={renderSettings.backgroundColor} />
                <ThumbnailCameraController
                  settings={renderSettings}
                  onRendererReady={handleRendererReady}
                />
                <ScreenshotProvider onReadyRef={screenshotReadyRef} />
                <WebGLMonitor onContextLost={handleContextLost} />
                <ambientLight intensity={0.4} />
                <directionalLight
                  position={[10, 10, 5]}
                  intensity={renderSettings.lightIntensity}
                  color={renderSettings.lightColor}
                />
                <ThumbnailSceneErrorBoundary
                  key={sceneResetKey}
                  onError={(error) => setWebglError(error.message)}
                >
                  <Suspense fallback={null}>
                    <Stage environment={null} intensity={0.6} shadows={false}>
                      <ThumbnailModel
                        file={modelFile}
                        settings={renderSettings}
                        onStatus={handleModelStatus}
                      />
                    </Stage>
                  </Suspense>
                </ThumbnailSceneErrorBoundary>
                <OrbitControls
                  autoRotate={renderSettings.autoRotate}
                  autoRotateSpeed={1}
                  enableZoom
                  enablePan
                  enableRotate
                  maxDistance={10}
                  minDistance={0.5}
                  target={[0, 0, 0]}
                />
              </Canvas>
              {modelStatus === "loading" && (
                <div className="pointer-events-none absolute inset-0 z-10 flex items-center justify-center text-sm text-white/75">
                  Loading model…
                </div>
              )}
            </Card>
          </div>
          <Card variant="glass" className="border-white/20 h-full min-h-0">
            <CardContent className="pt-6 space-y-4 h-full overflow-y-auto">
              <h3 className="text-lg font-semibold text-white">Render Settings</h3>
              <div>
                <label className="block text-sm text-white/80 mb-1">Background</label>
                <input
                  type="color"
                  value={renderSettings.backgroundColor}
                  onChange={(e) => handleSettingChange("backgroundColor", e.target.value)}
                  className="w-full h-10 rounded border border-white/20 bg-white/10 cursor-pointer"
                  aria-label="Background color"
                />
              </div>
              <div>
                <label className="block text-sm text-white/80 mb-1">Model Color</label>
                <input
                  type="color"
                  value={renderSettings.modelColor}
                  onChange={(e) => handleSettingChange("modelColor", e.target.value)}
                  className="w-full h-10 rounded border border-white/20 bg-white/10 cursor-pointer"
                  aria-label="Model color"
                />
              </div>
              <div>
                <label className="block text-sm text-white/80 mb-1">
                  Metalness: {renderSettings.metalness}
                </label>
                <input
                  type="range"
                  min={0}
                  max={1}
                  step={0.1}
                  value={renderSettings.metalness}
                  onChange={(e) => handleSettingChange("metalness", parseFloat(e.target.value))}
                  className="w-full accent-white/80"
                />
              </div>
              <div>
                <label className="block text-sm text-white/80 mb-1">
                  Roughness: {renderSettings.roughness}
                </label>
                <input
                  type="range"
                  min={0}
                  max={1}
                  step={0.1}
                  value={renderSettings.roughness}
                  onChange={(e) => handleSettingChange("roughness", parseFloat(e.target.value))}
                  className="w-full accent-white/80"
                />
              </div>
              <div>
                <label className="block text-sm text-white/80 mb-1">View Mode</label>
                <Select
                  value={renderSettings.viewMode}
                  onValueChange={(value) => handleSettingChange("viewMode", value as RenderSettings["viewMode"])}
                >
                  <SelectTrigger variant="glass" className="w-full">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent variant="glass">
                    {VIEW_MODES.map((mode) => (
                      <SelectItem key={mode.value} value={mode.value}>
                        {mode.label}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
              <div>
                <label className="block text-sm text-white/80 mb-1">
                  Camera Distance: {renderSettings.cameraDistance}
                </label>
                <input
                  type="range"
                  min={1}
                  max={5}
                  step={0.1}
                  value={renderSettings.cameraDistance}
                  onChange={(e) => handleSettingChange("cameraDistance", parseFloat(e.target.value))}
                  className="w-full accent-white/80"
                />
              </div>
              <div>
                <label className="block text-sm text-white/80 mb-1">
                  Light Intensity: {renderSettings.lightIntensity}
                </label>
                <input
                  type="range"
                  min={0}
                  max={2}
                  step={0.1}
                  value={renderSettings.lightIntensity}
                  onChange={(e) => handleSettingChange("lightIntensity", parseFloat(e.target.value))}
                  className="w-full accent-white/80"
                />
              </div>
              <div>
                <label className="block text-sm text-white/80 mb-1">Light Color</label>
                <input
                  type="color"
                  value={renderSettings.lightColor}
                  onChange={(e) => handleSettingChange("lightColor", e.target.value)}
                  className="w-full h-10 rounded border border-white/20 bg-white/10 cursor-pointer"
                  aria-label="Light color"
                />
              </div>
              <div className="flex items-center gap-2">
                <Switch
                  checked={renderSettings.autoRotate}
                  onCheckedChange={(checked) => handleSettingChange("autoRotate", checked)}
                  disabled={prefersReducedMotion}
                  aria-label="Auto rotate 3D preview"
                />
                <span className="text-sm text-white/80">
                  Auto Rotate
                  {prefersReducedMotion && (
                    <span className="block text-xs text-white/50">(disabled for reduced motion preference)</span>
                  )}
                </span>
              </div>

              {activeError && (
                <div className="p-3 rounded-lg border border-red-500/50 bg-red-500/20 text-red-200 text-sm">
                  <strong>Error:</strong> {activeError}
                </div>
              )}
              <div className="space-y-2 pt-2">
                <Button
                  variant="glass"
                  className="w-full"
                  onClick={handleGenerate}
                  disabled={isGenerating || !cameraReady}
                >
                  <ImageIcon className="h-4 w-4 mr-2" />
                  {isGenerating ? "Generating..." : "Generate Image"}
                </Button>
                <Button variant="outline" className="w-full" onClick={() => onOpenChange(false)}>
                  Cancel
                </Button>
              </div>
            </CardContent>
          </Card>
        </div>
      </DialogContent>
    </Dialog>
  );
}
