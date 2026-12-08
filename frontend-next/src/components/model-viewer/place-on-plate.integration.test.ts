import JSZip from "jszip";
import * as THREE from "three";
import { STLLoader } from "three/examples/jsm/loaders/STLLoader.js";
import { describe, expect, it } from "vitest";
import { getDefaultSettings } from "@/lib/services/userSettingsService";
import { parse3MFProject } from "./parse-3mf-project";
import { placeOnPlate } from "./place-on-plate";

const CORE_NS = "http://schemas.microsoft.com/3dmanufacturing/core/2015/02";

async function buildZipBuffer(entries: Record<string, string>): Promise<ArrayBuffer> {
  const zip = new JSZip();
  for (const [path, content] of Object.entries(entries)) {
    zip.file(path, content);
  }
  return zip.generateAsync({ type: "arraybuffer" });
}

function modelXml(body: string): string {
  return `<?xml version="1.0" encoding="UTF-8"?>
<model unit="millimeter" xmlns="${CORE_NS}">
  <resources>
    <object id="1" type="model">
      <mesh>
        ${body}
      </mesh>
    </object>
  </resources>
  <build>
    <item objectid="1" transform="1 0 0 0 1 0 0 0 1 0 0 0" />
  </build>
</model>`;
}

function worldBox(root: THREE.Object3D): THREE.Box3 {
  root.updateMatrixWorld(true);
  return new THREE.Box3().setFromObject(root);
}

describe("placeOnPlate integration", () => {
  it("seats and centers an ASCII STL on the bed", () => {
    // Arrange
    const stl = `solid offset-part
  facet normal 0 0 1
    outer loop
      vertex 100 40 0
      vertex 110 40 0
      vertex 100 50 10
    endloop
  endfacet
endsolid offset-part
`;
    const bytes = new TextEncoder().encode(stl);
    const buffer = bytes.buffer.slice(bytes.byteOffset, bytes.byteOffset + bytes.byteLength);
    const geometry = new STLLoader().parse(buffer);
    const mesh = new THREE.Mesh(geometry);

    // Act
    const placement = placeOnPlate(mesh, { upright: true, preserveLayout: false });
    const box = worldBox(placement.wrapper);
    const center = box.getCenter(new THREE.Vector3());

    // Assert
    expect(box.min.y).toBeCloseTo(0);
    expect(box.max.y).toBeCloseTo(10);
    expect(center.x).toBeCloseTo(128);
    expect(center.z).toBeCloseTo(128);
    expect(box.max.x - box.min.x).toBeCloseTo(10);
    expect(box.max.z - box.min.z).toBeCloseTo(10);
  });

  it("keeps a 3MF build that already lies on the bed", async () => {
    // Arrange
    const xml = modelXml(`<vertices>
          <vertex x="10" y="20" z="0" />
          <vertex x="14" y="20" z="0" />
          <vertex x="10" y="24" z="6" />
        </vertices>
        <triangles>
          <triangle v1="0" v2="1" v3="2" />
        </triangles>`);
    const buffer = await buildZipBuffer({ "3D/3dmodel.model": xml });
    const parsed = await parse3MFProject(buffer);

    // Act
    const placement = placeOnPlate(parsed.group, {
      upright: true,
      preserveLayout: parsed.hasBuildLayout,
    });
    const box = worldBox(placement.wrapper);

    // Assert
    expect(parsed.hasBuildLayout).toBe(true);
    expect(box.min.y).toBeCloseTo(0);
    expect(box.max.y).toBeCloseTo(6);
    expect(box.min.x).toBeCloseTo(10);
    expect(box.max.x).toBeCloseTo(14);
    expect(box.min.z).toBeCloseTo(20);
    expect(box.max.z).toBeCloseTo(24);
  });

  it("centers a 3MF build that sits far outside the bed", async () => {
    // Arrange
    const xml = `<?xml version="1.0" encoding="UTF-8"?>
<model unit="millimeter" xmlns="${CORE_NS}">
  <resources>
    <object id="1" type="model">
      <mesh>
        <vertices>
          <vertex x="0" y="0" z="0" />
          <vertex x="4" y="0" z="0" />
          <vertex x="0" y="4" z="0" />
        </vertices>
        <triangles>
          <triangle v1="0" v2="1" v3="2" />
        </triangles>
      </mesh>
    </object>
  </resources>
  <build>
    <item objectid="1" transform="1 0 0 0 1 0 0 0 1 5000 0 0" />
  </build>
</model>`;
    const buffer = await buildZipBuffer({ "3D/3dmodel.model": xml });
    const parsed = await parse3MFProject(buffer);

    // Act
    const placement = placeOnPlate(parsed.group, {
      upright: true,
      preserveLayout: parsed.hasBuildLayout,
    });
    const box = worldBox(placement.wrapper);
    const center = box.getCenter(new THREE.Vector3());

    // Assert
    expect(parsed.hasBuildLayout).toBe(true);
    expect(box.min.y).toBeCloseTo(0);
    expect(center.x).toBeCloseTo(128);
    expect(center.z).toBeCloseTo(128);
    expect(box.max.x - box.min.x).toBeCloseTo(4);
    expect(box.max.z - box.min.z).toBeCloseTo(4);
  });

  it("leaves auto-rotate off when settings are missing", () => {
    // Arrange
    const settings = getDefaultSettings();

    // Act
    const autoRotate = settings.autoRotateModels;

    // Assert
    expect(autoRotate).toBe(false);
  });
});
