import JSZip from "jszip";
import * as THREE from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";

export interface ThreeMFPlateInfo {
  id: number;
  name: string;
}

export interface Parsed3MFProject {
  group: THREE.Group;
  plates: ThreeMFPlateInfo[];
  hasBuildLayout: boolean;
  buildGroup: (selectedPlateId: number | null) => THREE.Group;
}

interface MeshData {
  vertices: number[];
  triangles: number[];
  extruder: number;
}

interface ObjectData {
  id: string;
  meshes: MeshData[];
  defaultExtruder: number;
  plateId: number | null;
}

interface BuildItem {
  objectId: string;
  transform: THREE.Matrix4;
  plateId: number | null;
}

const PRODUCTION_NS = "http://schemas.microsoft.com/3dmanufacturing/production/2015/06";
const DEFAULT_FILAMENT_COLOR = "#888888";
const YIELD_EVERY = 20000;
const HEX_COLOR_PATTERN = /^#([0-9a-fA-F]{6})(?:[0-9a-fA-F]{2})?$/;

function yieldToMain(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, 0));
}

function normalizeHexColor(value: unknown): string | null {
  if (typeof value !== "string") return null;
  const match = value.trim().match(HEX_COLOR_PATTERN);
  if (!match) return null;
  return `#${match[1]}`;
}

function findZipEntry(zip: JSZip, targetPath: string): JSZip.JSZipObject | null {
  const normalized = targetPath.replace(/^\/+/, "");
  if (zip.files[normalized]) {
    return zip.files[normalized];
  }
  const lower = normalized.toLowerCase();
  const matchedKey = Object.keys(zip.files).find((key) => key.toLowerCase() === lower);
  return matchedKey ? zip.files[matchedKey] : null;
}

function parseTransform3MF(transformStr: string | null): THREE.Matrix4 {
  const matrix = new THREE.Matrix4();
  if (!transformStr) return matrix;
  const values = transformStr
    .trim()
    .split(/\s+/)
    .map((token) => Number.parseFloat(token));
  if (values.length >= 12 && values.slice(0, 12).every((v) => Number.isFinite(v))) {
    matrix.set(
      values[0],
      values[3],
      values[6],
      values[9],
      values[1],
      values[4],
      values[7],
      values[10],
      values[2],
      values[5],
      values[8],
      values[11],
      0,
      0,
      0,
      1
    );
  }
  return matrix;
}

function parsePlateIdFromAttributes(element: Element): number | null {
  const attr = Array.from(element.attributes).find((item) => {
    const name = item.name.toLowerCase();
    return (
      name === "plate_id" ||
      name === "plater_id" ||
      name === "plateid" ||
      name === "platerid" ||
      name.endsWith(":plate_id") ||
      name.endsWith(":plater_id")
    );
  });
  if (!attr?.value) return null;
  const parsed = Number.parseInt(attr.value, 10);
  return Number.isFinite(parsed) ? parsed : null;
}

function parseExtruderIndex(rawValue: string | null): number | null {
  if (!rawValue) return null;
  const parsed = Number.parseInt(rawValue, 10);
  if (!Number.isFinite(parsed)) return null;
  return Math.max(0, parsed - 1);
}

function directChildrenByTag(parent: Element, tagName: string): Element[] {
  const lower = tagName.toLowerCase();
  return Array.from(parent.children).filter(
    (child) => child.localName.toLowerCase() === lower || child.tagName.toLowerCase() === lower
  );
}

function transformMeshData(mesh: MeshData, matrix: THREE.Matrix4): MeshData {
  const vertices = new Array<number>(mesh.vertices.length);
  const point = new THREE.Vector3();
  for (let i = 0; i < mesh.vertices.length; i += 3) {
    point.set(mesh.vertices[i], mesh.vertices[i + 1], mesh.vertices[i + 2]);
    point.applyMatrix4(matrix);
    vertices[i] = point.x;
    vertices[i + 1] = point.y;
    vertices[i + 2] = point.z;
  }

  let triangles = mesh.triangles;
  if (matrix.determinant() < 0) {
    triangles = new Array<number>(mesh.triangles.length);
    for (let i = 0; i < mesh.triangles.length; i += 3) {
      triangles[i] = mesh.triangles[i];
      triangles[i + 1] = mesh.triangles[i + 2];
      triangles[i + 2] = mesh.triangles[i + 1];
    }
  }

  return {
    vertices,
    triangles,
    extruder: mesh.extruder,
  };
}

async function parseMeshElement(meshEl: Element, extruder: number): Promise<MeshData | null> {
  const vertices: number[] = [];
  const triangles: number[] = [];

  const vertexElements = meshEl.getElementsByTagName("vertex");
  for (let i = 0; i < vertexElements.length; i++) {
    const v = vertexElements[i];
    vertices.push(
      Number.parseFloat(v.getAttribute("x") || "0"),
      Number.parseFloat(v.getAttribute("y") || "0"),
      Number.parseFloat(v.getAttribute("z") || "0")
    );
    if (i > 0 && i % YIELD_EVERY === 0) {
      await yieldToMain();
    }
  }

  const triangleElements = meshEl.getElementsByTagName("triangle");
  for (let i = 0; i < triangleElements.length; i++) {
    const t = triangleElements[i];
    triangles.push(
      Number.parseInt(t.getAttribute("v1") || "0", 10),
      Number.parseInt(t.getAttribute("v2") || "0", 10),
      Number.parseInt(t.getAttribute("v3") || "0", 10)
    );
    if (i > 0 && i % YIELD_EVERY === 0) {
      await yieldToMain();
    }
  }

  if (vertices.length < 9 || triangles.length < 3) {
    return null;
  }

  return { vertices, triangles, extruder };
}

async function parseMeshesFromContainer(
  container: Document | Element,
  extruder: number
): Promise<MeshData[]> {
  const meshes: MeshData[] = [];
  const meshElements = container.getElementsByTagName("mesh");
  for (let i = 0; i < meshElements.length; i++) {
    const parsed = await parseMeshElement(meshElements[i], extruder);
    if (parsed) {
      meshes.push(parsed);
    }
  }
  return meshes;
}

function createBufferGeometry(mesh: MeshData): THREE.BufferGeometry {
  const geometry = new THREE.BufferGeometry();
  geometry.setAttribute("position", new THREE.BufferAttribute(new Float32Array(mesh.vertices), 3));
  geometry.setIndex(new THREE.BufferAttribute(new Uint32Array(mesh.triangles), 1));
  geometry.computeVertexNormals();
  return geometry;
}

function buildGroupFromParsed(
  objects: Map<string, ObjectData>,
  buildItems: BuildItem[],
  hasBuildSection: boolean,
  filamentColors: (string | null)[],
  selectedPlateId: number | null
): THREE.Group {
  const group = new THREE.Group();
  const geometriesByExtruder = new Map<number, THREE.BufferGeometry[]>();

  const pushGeometry = (extruder: number, geometry: THREE.BufferGeometry) => {
    const list = geometriesByExtruder.get(extruder);
    if (list) {
      list.push(geometry);
    } else {
      geometriesByExtruder.set(extruder, [geometry]);
    }
  };

  if (hasBuildSection) {
    const activeItems =
      selectedPlateId === null
        ? buildItems
        : buildItems.filter((item) => item.plateId === selectedPlateId);

    for (const item of activeItems) {
      const objectData = objects.get(item.objectId);
      if (!objectData) continue;

      for (const meshData of objectData.meshes) {
        const transformed = transformMeshData(meshData, item.transform);
        pushGeometry(transformed.extruder, createBufferGeometry(transformed));
      }
    }
  } else {
    for (const objectData of objects.values()) {
      if (selectedPlateId !== null && objectData.plateId !== selectedPlateId) {
        continue;
      }
      for (const meshData of objectData.meshes) {
        pushGeometry(meshData.extruder, createBufferGeometry(meshData));
      }
    }
  }

  for (const [extruder, geometries] of geometriesByExtruder) {
    if (geometries.length === 0) continue;

    const mergedGeometry =
      geometries.length === 1 ? geometries[0] : mergeGeometries(geometries, false);

    if (geometries.length > 1) {
      for (const geom of geometries) {
        geom.dispose();
      }
    }

    if (!mergedGeometry) continue;

    const hexColor = filamentColors[extruder] ?? DEFAULT_FILAMENT_COLOR;
    const material = new THREE.MeshStandardMaterial({
      color: new THREE.Color(hexColor),
      roughness: 0.62,
      metalness: 0,
    });
    const mesh = new THREE.Mesh(mergedGeometry, material);
    mesh.userData.extruder = extruder;
    mesh.userData.filamentColor = hexColor;
    group.add(mesh);
  }

  return group;
}

export function hasDrawableGeometry(root: THREE.Object3D): boolean {
  let hasTriangles = false;
  root.traverse((obj) => {
    if (hasTriangles) return;
    if (obj instanceof THREE.Mesh && obj.geometry instanceof THREE.BufferGeometry) {
      const index = obj.geometry.getIndex();
      if (index && index.count >= 3) {
        hasTriangles = true;
        return;
      }
      const position = obj.geometry.getAttribute("position");
      if (position && position.count >= 3) {
        hasTriangles = true;
      }
    }
  });
  return hasTriangles;
}

export function disposeThreeObject(root: THREE.Object3D): void {
  const disposedGeometries = new Set<THREE.BufferGeometry>();
  const disposedMaterials = new Set<THREE.Material>();
  const disposedTextures = new Set<THREE.Texture>();

  const disposeMaterial = (material: THREE.Material) => {
    if (disposedMaterials.has(material)) return;
    disposedMaterials.add(material);
    for (const value of Object.values(material)) {
      if (value instanceof THREE.Texture && !disposedTextures.has(value)) {
        disposedTextures.add(value);
        value.dispose();
      }
    }
    material.dispose();
  };

  root.traverse((obj) => {
    if (obj instanceof THREE.Mesh) {
      if (obj.geometry && !disposedGeometries.has(obj.geometry)) {
        disposedGeometries.add(obj.geometry);
        obj.geometry.dispose();
      }
      if (Array.isArray(obj.material)) {
        for (const material of obj.material) {
          disposeMaterial(material);
        }
      } else if (obj.material) {
        disposeMaterial(obj.material);
      }
    }
  });
}

export async function parse3MFProject(arrayBuffer: ArrayBuffer): Promise<Parsed3MFProject> {
  let zip: JSZip;
  try {
    zip = await JSZip.loadAsync(arrayBuffer);
  } catch {
    throw new Error("Unable to read 3MF archive.");
  }

  const parser = new DOMParser();
  const externalDocCache = new Map<string, Document | null>();

  const loadXmlEntry = async (entryPath: string): Promise<Document | null> => {
    const normalized = entryPath.replace(/^\/+/, "");
    if (externalDocCache.has(normalized)) {
      return externalDocCache.get(normalized) ?? null;
    }
    const entry = findZipEntry(zip, normalized);
    if (!entry) {
      externalDocCache.set(normalized, null);
      return null;
    }
    const content = await entry.async("string");
    const doc = parser.parseFromString(content, "application/xml");
    externalDocCache.set(normalized, doc);
    return doc;
  };

  const filamentColors: (string | null)[] = [];
  const projectSettingsEntry = findZipEntry(zip, "Metadata/project_settings.config");
  if (projectSettingsEntry) {
    try {
      const parsed = JSON.parse(await projectSettingsEntry.async("string")) as {
        filament_colour?: unknown;
      };
      if (Array.isArray(parsed.filament_colour)) {
        for (const item of parsed.filament_colour) {
          filamentColors.push(normalizeHexColor(item));
        }
      }
    } catch {
      filamentColors.length = 0;
    }
  }

  const extruderByObjectId = new Map<string, number>();
  const partExtruderByKey = new Map<string, number>();
  const objectNameById = new Map<string, string>();
  const plateByObjectId = new Map<string, number>();
  const plateByInstanceKey = new Map<string, number>();
  const plateNames = new Map<number, string>();

  const modelSettingsEntry = findZipEntry(zip, "Metadata/model_settings.config");
  if (modelSettingsEntry) {
    try {
      const content = await modelSettingsEntry.async("string");
      const doc = parser.parseFromString(content, "application/xml");

      const objectElements = doc.getElementsByTagName("object");
      for (let i = 0; i < objectElements.length; i++) {
        const objEl = objectElements[i];
        const objectId = objEl.getAttribute("id");
        if (!objectId) continue;

        for (const metaEl of directChildrenByTag(objEl, "metadata")) {
          const key = metaEl.getAttribute("key");
          const value = metaEl.getAttribute("value");
          if (key === "extruder") {
            const extruder = parseExtruderIndex(value);
            if (extruder !== null) {
              extruderByObjectId.set(objectId, extruder);
            }
          } else if (key === "name" && value) {
            objectNameById.set(objectId, value);
          }
        }

        const partElements = objEl.getElementsByTagName("part");
        for (let j = 0; j < partElements.length; j++) {
          const partEl = partElements[j];
          const partId = partEl.getAttribute("id");
          if (!partId) continue;
          for (const metaEl of directChildrenByTag(partEl, "metadata")) {
            if (metaEl.getAttribute("key") === "extruder") {
              const extruder = parseExtruderIndex(metaEl.getAttribute("value"));
              if (extruder !== null) {
                partExtruderByKey.set(`${objectId}:${partId}`, extruder);
              }
            }
          }
        }
      }

      const plateElements = doc.getElementsByTagName("plate");
      for (let i = 0; i < plateElements.length; i++) {
        const plateEl = plateElements[i];
        let plateId: number | null = null;
        let plateName: string | null = null;

        for (const metaEl of directChildrenByTag(plateEl, "metadata")) {
          const key = metaEl.getAttribute("key");
          const value = metaEl.getAttribute("value");
          if ((key === "plater_id" || key === "plate_id") && value) {
            const parsed = Number.parseInt(value, 10);
            if (Number.isFinite(parsed)) {
              plateId = parsed;
            }
          } else if ((key === "plater_name" || key === "name") && value && value.trim()) {
            plateName = value.trim();
          }
        }

        if (plateId === null) continue;
        if (plateName) {
          plateNames.set(plateId, plateName);
        }

        const instances = plateEl.getElementsByTagName("model_instance");
        for (let j = 0; j < instances.length; j++) {
          const instanceEl = instances[j];
          let instanceObjectId: string | null = null;
          let instanceIndex: string | null = null;
          for (const metaEl of instanceEl.getElementsByTagName("metadata")) {
            const key = metaEl.getAttribute("key");
            const value = metaEl.getAttribute("value");
            if (key === "object_id" && value) {
              instanceObjectId = value;
            } else if (key === "instance_id" && value) {
              instanceIndex = value;
            }
          }
          if (instanceObjectId) {
            if (instanceIndex !== null) {
              plateByInstanceKey.set(`${instanceObjectId}:${instanceIndex}`, plateId);
            }
            if (!plateByObjectId.has(instanceObjectId)) {
              plateByObjectId.set(instanceObjectId, plateId);
            }
          }
        }
      }
    } catch {
      plateNames.clear();
    }
  }

  const plateByObjectName = new Map<string, number>();
  for (const name of Object.keys(zip.files)) {
    const match = name.match(/^Metadata\/plate_(\d+)\.json$/i);
    if (!match) continue;
    const plateIndex = Number.parseInt(match[1], 10);
    if (!Number.isFinite(plateIndex)) continue;
    try {
      const payload = JSON.parse(await zip.files[name].async("string")) as {
        bbox_objects?: Array<{ name?: string }>;
      };
      for (const entry of payload.bbox_objects ?? []) {
        if (entry?.name) {
          plateByObjectName.set(entry.name, plateIndex);
        }
      }
    } catch {
      continue;
    }
  }

  const allEntryNames = Object.keys(zip.files);
  const mainModelPath =
    allEntryNames.find((name) => name.toLowerCase() === "3d/3dmodel.model") ??
    allEntryNames.find((name) => name.toLowerCase().endsWith("/3dmodel.model")) ??
    allEntryNames.find((name) => name.toLowerCase().endsWith(".model"));

  if (!mainModelPath) {
    throw new Error("This 3MF file contains no drawable 3D meshes.");
  }

  const mainDoc = await loadXmlEntry(mainModelPath);
  if (!mainDoc) {
    throw new Error("This 3MF file contains no drawable 3D meshes.");
  }

  const mainObjectElements = new Map<string, Element>();
  const objectElementList = mainDoc.getElementsByTagName("object");
  for (let i = 0; i < objectElementList.length; i++) {
    const objEl = objectElementList[i];
    const id = objEl.getAttribute("id");
    if (id) {
      mainObjectElements.set(id, objEl);
    }
  }

  const objects = new Map<string, ObjectData>();

  const parseObjectById = async (
    objectId: string,
    visited: Set<string>
  ): Promise<ObjectData | null> => {
    const existing = objects.get(objectId);
    if (existing) return existing;
    if (visited.has(objectId)) return null;

    const objEl = mainObjectElements.get(objectId);
    if (!objEl) return null;

    visited.add(objectId);

    const objectPlateId =
      parsePlateIdFromAttributes(objEl) ?? plateByObjectId.get(objectId) ?? null;

    const defaultExtruder =
      extruderByObjectId.get(objectId) ??
      parseExtruderIndex(
        objEl.getAttribute("p:extruder") || objEl.getAttributeNS(PRODUCTION_NS, "extruder")
      ) ??
      0;

    const meshes: MeshData[] = [];

    for (const meshEl of directChildrenByTag(objEl, "mesh")) {
      const parsedMesh = await parseMeshElement(meshEl, defaultExtruder);
      if (parsedMesh) {
        meshes.push(parsedMesh);
      }
    }

    const componentElements = objEl.getElementsByTagName("component");
    for (let j = 0; j < componentElements.length; j++) {
      await yieldToMain();
      const compEl = componentElements[j];
      const extPath =
        compEl.getAttribute("p:path") || compEl.getAttributeNS(PRODUCTION_NS, "path");
      const compObjectId = compEl.getAttribute("objectid");
      const partKey = compObjectId ? `${objectId}:${compObjectId}` : null;
      const partExtruder = partKey ? partExtruderByKey.get(partKey) : undefined;
      const compExtruder = partExtruder ?? defaultExtruder;
      const compTransformStr = compEl.getAttribute("transform");
      const compTransform = parseTransform3MF(compTransformStr);

      if (extPath) {
        const extDoc = await loadXmlEntry(extPath);
        if (!extDoc) continue;

        let targetContainer: Document | Element = extDoc;
        if (compObjectId) {
          const extObjects = extDoc.getElementsByTagName("object");
          for (let k = 0; k < extObjects.length; k++) {
            if (extObjects[k].getAttribute("id") === compObjectId) {
              targetContainer = extObjects[k];
              break;
            }
          }
        }

        const extMeshes = await parseMeshesFromContainer(targetContainer, compExtruder);
        for (const extMesh of extMeshes) {
          meshes.push(compTransformStr ? transformMeshData(extMesh, compTransform) : extMesh);
        }
      } else if (compObjectId) {
        const childObj = await parseObjectById(compObjectId, visited);
        if (!childObj) continue;
        for (const childMesh of childObj.meshes) {
          const meshWithExtruder: MeshData =
            partExtruder !== undefined
              ? { ...childMesh, extruder: partExtruder }
              : childMesh;
          meshes.push(
            compTransformStr
              ? transformMeshData(meshWithExtruder, compTransform)
              : meshWithExtruder
          );
        }
      }
    }

    visited.delete(objectId);

    const data: ObjectData = {
      id: objectId,
      meshes,
      defaultExtruder,
      plateId: objectPlateId,
    };
    objects.set(objectId, data);
    return data;
  };

  let objectIndex = 0;
  for (const objectId of mainObjectElements.keys()) {
    if (objectIndex > 0) {
      await yieldToMain();
    }
    await parseObjectById(objectId, new Set<string>());
    objectIndex++;
  }

  const buildItems: BuildItem[] = [];
  const buildElements = mainDoc.getElementsByTagName("build");
  const hasBuildSection = buildElements.length > 0;

  if (hasBuildSection) {
    const itemElements = buildElements[0].getElementsByTagName("item");
    const instanceCounts = new Map<string, number>();

    for (let i = 0; i < itemElements.length; i++) {
      const itemEl = itemElements[i];
      const objectId = itemEl.getAttribute("objectid");
      if (!objectId) continue;

      const instanceIndex = instanceCounts.get(objectId) ?? 0;
      instanceCounts.set(objectId, instanceIndex + 1);

      const printableAttr = itemEl.getAttribute("printable")?.trim().toLowerCase();
      if (printableAttr === "false" || printableAttr === "0") {
        continue;
      }

      const transform = parseTransform3MF(itemEl.getAttribute("transform"));
      const itemPlateId = parsePlateIdFromAttributes(itemEl);
      const instancePlateId = plateByInstanceKey.get(`${objectId}:${instanceIndex}`) ?? null;
      const objectPlateId = objects.get(objectId)?.plateId ?? null;
      const objectName = objectNameById.get(objectId);
      const namePlateId = objectName ? (plateByObjectName.get(objectName) ?? null) : null;

      buildItems.push({
        objectId,
        transform,
        plateId: itemPlateId ?? instancePlateId ?? objectPlateId ?? namePlateId ?? null,
      });
    }
  }

  const plateIdsWithGeometry = new Set<number>();
  if (hasBuildSection) {
    for (const item of buildItems) {
      const obj = objects.get(item.objectId);
      if (obj && obj.meshes.length > 0 && item.plateId !== null) {
        plateIdsWithGeometry.add(item.plateId);
      }
    }
  } else {
    for (const obj of objects.values()) {
      if (obj.meshes.length > 0 && obj.plateId !== null) {
        plateIdsWithGeometry.add(obj.plateId);
      }
    }
  }

  const plates: ThreeMFPlateInfo[] = Array.from(plateIdsWithGeometry)
    .sort((a, b) => a - b)
    .map((id) => ({
      id,
      name: plateNames.get(id) || `Plate ${id}`,
    }));

  const buildGroup = (selectedPlateId: number | null) =>
    buildGroupFromParsed(objects, buildItems, hasBuildSection, filamentColors, selectedPlateId);

  const initialGroup = buildGroup(null);
  if (!hasDrawableGeometry(initialGroup)) {
    disposeThreeObject(initialGroup);
    throw new Error("This 3MF file contains no drawable 3D meshes.");
  }

  return {
    group: initialGroup,
    plates,
    hasBuildLayout: hasBuildSection,
    buildGroup,
  };
}
