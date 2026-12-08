import JSZip from "jszip";
import * as THREE from "three";
import { describe, it, expect } from "vitest";
import { parse3MFProject } from "./parse-3mf-project";

const CORE_NS = "http://schemas.microsoft.com/3dmanufacturing/core/2015/02";
const PROD_NS = "http://schemas.microsoft.com/3dmanufacturing/production/2015/06";

async function buildZipBuffer(entries: Record<string, string>): Promise<ArrayBuffer> {
  const zip = new JSZip();
  for (const [path, content] of Object.entries(entries)) {
    zip.file(path, content);
  }
  return zip.generateAsync({ type: "arraybuffer" });
}

function getMeshes(group: THREE.Group): THREE.Mesh[] {
  const meshes: THREE.Mesh[] = [];
  group.traverse((obj) => {
    if (obj instanceof THREE.Mesh) {
      meshes.push(obj);
    }
  });
  return meshes;
}

describe("parse3MFProject", () => {
  it("loads external p:path component parts and applies component then build transforms", async () => {
    // Arrange
    const mainModel = `<?xml version="1.0" encoding="UTF-8"?>
<model unit="millimeter" xmlns="${CORE_NS}" xmlns:p="${PROD_NS}">
  <resources>
    <object id="2" type="model">
      <components>
        <component p:path="/3D/Objects/part_1.model" objectid="1" transform="1 0 0 0 1 0 0 0 1 10 0 0" />
      </components>
    </object>
  </resources>
  <build>
    <item objectid="2" transform="1 0 0 0 1 0 0 0 1 0 5 2" />
  </build>
</model>`;

    const externalPart = `<?xml version="1.0" encoding="UTF-8"?>
<model unit="millimeter" xmlns="${CORE_NS}">
  <resources>
    <object id="1" type="model">
      <mesh>
        <vertices>
          <vertex x="0" y="0" z="0" />
          <vertex x="2" y="0" z="0" />
          <vertex x="0" y="3" z="0" />
        </vertices>
        <triangles>
          <triangle v1="0" v2="1" v3="2" />
        </triangles>
      </mesh>
    </object>
  </resources>
</model>`;

    const buffer = await buildZipBuffer({
      "3D/3dmodel.model": mainModel,
      "3D/Objects/part_1.model": externalPart,
    });

    // Act
    const result = await parse3MFProject(buffer);
    const box = new THREE.Box3().setFromObject(result.group);

    // Assert
    expect(result.hasBuildLayout).toBe(true);
    expect(getMeshes(result.group)).toHaveLength(1);
    expect(box.min.x).toBeCloseTo(10);
    expect(box.max.x).toBeCloseTo(12);
    expect(box.min.y).toBeCloseTo(5);
    expect(box.max.y).toBeCloseTo(8);
    expect(box.min.z).toBeCloseTo(2);
    expect(box.max.z).toBeCloseTo(2);
  });

  it("assigns per-extruder materials from model_settings.config and project_settings.config", async () => {
    // Arrange
    const mainModel = `<?xml version="1.0" encoding="UTF-8"?>
<model unit="millimeter" xmlns="${CORE_NS}" xmlns:p="${PROD_NS}">
  <resources>
    <object id="5" type="model">
      <components>
        <component p:path="/3D/Objects/multi.model" objectid="1" />
        <component p:path="/3D/Objects/multi.model" objectid="2" />
      </components>
    </object>
  </resources>
  <build>
    <item objectid="5" />
  </build>
</model>`;

    const externalMulti = `<?xml version="1.0" encoding="UTF-8"?>
<model unit="millimeter" xmlns="${CORE_NS}">
  <resources>
    <object id="1" type="model">
      <mesh>
        <vertices>
          <vertex x="0" y="0" z="0" />
          <vertex x="1" y="0" z="0" />
          <vertex x="0" y="1" z="0" />
        </vertices>
        <triangles>
          <triangle v1="0" v2="1" v3="2" />
        </triangles>
      </mesh>
    </object>
    <object id="2" type="model">
      <mesh>
        <vertices>
          <vertex x="2" y="0" z="0" />
          <vertex x="3" y="0" z="0" />
          <vertex x="2" y="1" z="0" />
        </vertices>
        <triangles>
          <triangle v1="0" v2="1" v3="2" />
        </triangles>
      </mesh>
    </object>
  </resources>
</model>`;

    const modelSettings = `<?xml version="1.0" encoding="UTF-8"?>
<config>
  <object id="5">
    <metadata key="extruder" value="1" />
    <part id="1" subtype="normal_part">
      <metadata key="extruder" value="2" />
    </part>
    <part id="2" subtype="normal_part">
      <metadata key="extruder" value="3" />
    </part>
  </object>
</config>`;

    const projectSettings = JSON.stringify({
      filament_colour: ["#112233", "#ff5500FF"],
    });

    const buffer = await buildZipBuffer({
      "3D/3dmodel.model": mainModel,
      "3D/Objects/multi.model": externalMulti,
      "Metadata/model_settings.config": modelSettings,
      "Metadata/project_settings.config": projectSettings,
    });

    // Act
    const result = await parse3MFProject(buffer);
    const meshes = getMeshes(result.group);
    const meshForExtruder1 = meshes.find((m) => m.userData.extruder === 1);
    const meshForExtruder2 = meshes.find((m) => m.userData.extruder === 2);

    // Assert
    expect(meshes).toHaveLength(2);
    expect(meshForExtruder1).toBeDefined();
    expect(meshForExtruder2).toBeDefined();
    const mat1 = meshForExtruder1!.material as THREE.MeshStandardMaterial;
    const mat2 = meshForExtruder2!.material as THREE.MeshStandardMaterial;
    expect(mat1.color.getHexString()).toBe("ff5500");
    expect(mat1.roughness).toBeCloseTo(0.62);
    expect(mat1.metalness).toBe(0);
    expect(mat2.color.getHexString()).toBe("888888");
  });

  it("extracts multiple plates and rebuilds geometry filtered to a single plate", async () => {
    // Arrange
    const mainModel = `<?xml version="1.0" encoding="UTF-8"?>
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
    <object id="2" type="model">
      <mesh>
        <vertices>
          <vertex x="100" y="0" z="0" />
          <vertex x="104" y="0" z="0" />
          <vertex x="100" y="4" z="0" />
        </vertices>
        <triangles>
          <triangle v1="0" v2="1" v3="2" />
        </triangles>
      </mesh>
    </object>
  </resources>
  <build>
    <item objectid="1" />
    <item objectid="2" />
    <item objectid="2" printable="false" />
  </build>
</model>`;

    const modelSettings = `<?xml version="1.0" encoding="UTF-8"?>
<config>
  <object id="1">
    <metadata key="name" value="Base" />
  </object>
  <object id="2">
    <metadata key="name" value="Lid" />
  </object>
  <plate>
    <metadata key="plater_id" value="1" />
    <metadata key="plater_name" value="Main Plate" />
    <model_instance>
      <metadata key="object_id" value="1" />
    </model_instance>
  </plate>
  <plate>
    <metadata key="plater_id" value="2" />
    <model_instance>
      <metadata key="object_id" value="2" />
    </model_instance>
  </plate>
  <plate>
    <metadata key="plater_id" value="3" />
    <metadata key="plater_name" value="Empty Plate" />
  </plate>
</config>`;

    const buffer = await buildZipBuffer({
      "3D/3dmodel.model": mainModel,
      "Metadata/model_settings.config": modelSettings,
    });

    // Act
    const result = await parse3MFProject(buffer);
    const allBox = new THREE.Box3().setFromObject(result.group);
    const plate1Group = result.buildGroup(1);
    const plate1Box = new THREE.Box3().setFromObject(plate1Group);
    const plate2Group = result.buildGroup(2);
    const plate2Box = new THREE.Box3().setFromObject(plate2Group);

    // Assert
    expect(result.plates).toEqual([
      { id: 1, name: "Main Plate" },
      { id: 2, name: "Plate 2" },
    ]);
    expect(allBox.min.x).toBeCloseTo(0);
    expect(allBox.max.x).toBeCloseTo(104);
    expect(plate1Box.min.x).toBeCloseTo(0);
    expect(plate1Box.max.x).toBeCloseTo(4);
    expect(plate2Box.min.x).toBeCloseTo(100);
    expect(plate2Box.max.x).toBeCloseTo(104);
  });

  it("reports no build layout when the package has no build section", async () => {
    // Arrange
    const model = `<?xml version="1.0" encoding="UTF-8"?>
<model unit="millimeter" xmlns="${CORE_NS}">
  <resources>
    <object id="1" type="model">
      <mesh>
        <vertices>
          <vertex x="0" y="0" z="0" />
          <vertex x="1" y="0" z="0" />
          <vertex x="0" y="1" z="0" />
        </vertices>
        <triangles>
          <triangle v1="0" v2="1" v3="2" />
        </triangles>
      </mesh>
    </object>
  </resources>
</model>`;
    const buffer = await buildZipBuffer({
      "3D/3dmodel.model": model,
    });

    // Act
    const result = await parse3MFProject(buffer);

    // Assert
    expect(result.hasBuildLayout).toBe(false);
    expect(getMeshes(result.group)).toHaveLength(1);
  });

  it("throws a clear error when the package has no drawable mesh", async () => {
    // Arrange
    const emptyModel = `<?xml version="1.0" encoding="UTF-8"?>
<model unit="millimeter" xmlns="${CORE_NS}">
  <resources>
    <object id="1" type="model">
      <mesh>
        <vertices />
        <triangles />
      </mesh>
    </object>
  </resources>
  <build>
    <item objectid="1" />
  </build>
</model>`;

    const buffer = await buildZipBuffer({
      "3D/3dmodel.model": emptyModel,
    });

    // Act & Assert
    await expect(parse3MFProject(buffer)).rejects.toThrow(/no drawable 3d meshes/i);
  });
});
