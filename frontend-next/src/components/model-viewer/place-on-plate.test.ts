import * as THREE from "three";
import { describe, expect, it } from "vitest";
import { fitCameraToBox, placeOnPlate } from "./place-on-plate";

function offsetMesh(
  size: [number, number, number],
  translate: [number, number, number]
): THREE.Mesh {
  const geometry = new THREE.BoxGeometry(size[0], size[1], size[2]);
  geometry.translate(translate[0], translate[1], translate[2]);
  return new THREE.Mesh(geometry);
}

function worldBox(root: THREE.Object3D): THREE.Box3 {
  root.updateMatrixWorld(true);
  return new THREE.Box3().setFromObject(root);
}

function findMesh(root: THREE.Object3D): THREE.Mesh {
  let mesh: THREE.Mesh | undefined;
  root.traverse((obj) => {
    if (obj instanceof THREE.Mesh) mesh = obj;
  });
  if (!mesh) throw new Error("Expected a mesh");
  return mesh;
}

describe("placeOnPlate", () => {
  it("stands an offset STL upright and centers it on the bed", () => {
    // Arrange
    const mesh = offsetMesh([10, 20, 4], [100, 50, 10]);

    // Act
    const placement = placeOnPlate(mesh, { upright: true, preserveLayout: false });
    const box = worldBox(placement.wrapper);
    const center = box.getCenter(new THREE.Vector3());

    // Assert
    expect(findMesh(placement.wrapper).rotation.x).toBeCloseTo(-Math.PI / 2);
    expect(box.min.y).toBeCloseTo(0);
    expect(center.x).toBeCloseTo(placement.plate.center.x);
    expect(center.z).toBeCloseTo(placement.plate.center.z);
    expect(placement.plate.width).toBe(256);
    expect(placement.plate.depth).toBe(256);
    expect(box.max.y - box.min.y).toBeCloseTo(4);
  });

  it("leaves a glTF mesh unrotated and centers its footprint", () => {
    // Arrange
    const mesh = offsetMesh([10, 4, 20], [100, 30, 50]);

    // Act
    const placement = placeOnPlate(mesh, { upright: false, preserveLayout: false });
    const box = worldBox(placement.wrapper);
    const size = box.getSize(new THREE.Vector3());
    const center = box.getCenter(new THREE.Vector3());

    // Assert
    expect(findMesh(placement.wrapper).rotation.x).toBe(0);
    expect(box.min.y).toBeCloseTo(0);
    expect(size.y).toBeCloseTo(4);
    expect(size.z).toBeCloseTo(20);
    expect(center.x).toBeCloseTo(128);
    expect(center.z).toBeCloseTo(128);
  });

  it("keeps a build layout that already sits on the bed", () => {
    // Arrange
    const mesh = offsetMesh([4, 4, 5], [12, 22, 2.5]);

    // Act
    const placement = placeOnPlate(mesh, { upright: true, preserveLayout: true });
    const box = worldBox(placement.wrapper);

    // Assert
    expect(box.min.y).toBeCloseTo(0);
    expect(box.min.x).toBeCloseTo(10);
    expect(box.max.x).toBeCloseTo(14);
    expect(box.min.z).toBeCloseTo(20);
    expect(box.max.z).toBeCloseTo(24);
    expect(placement.wrapper.position.x).toBeCloseTo(0);
    expect(placement.wrapper.position.z).toBeCloseTo(0);
    expect(placement.plate.width).toBe(256);
    expect(placement.plate.depth).toBe(256);
  });

  it("centers a build layout that misses the bed", () => {
    // Arrange
    const mesh = offsetMesh([4, 4, 5], [2002, 2002, 2.5]);

    // Act
    const placement = placeOnPlate(mesh, { upright: true, preserveLayout: true });
    const box = worldBox(placement.wrapper);
    const center = box.getCenter(new THREE.Vector3());

    // Assert
    expect(box.min.y).toBeCloseTo(0);
    expect(center.x).toBeCloseTo(128);
    expect(center.z).toBeCloseTo(128);
    expect(box.max.x - box.min.x).toBeCloseTo(4);
    expect(box.max.z - box.min.z).toBeCloseTo(4);
  });

  it("grows the plate so a part larger than the bed stays on it", () => {
    // Arrange
    const mesh = offsetMesh([300, 40, 20], [0, 0, 10]);

    // Act
    const placement = placeOnPlate(mesh, { upright: true, preserveLayout: false });
    const box = worldBox(placement.wrapper);

    // Assert
    expect(placement.plate.width).toBeCloseTo(310);
    expect(placement.plate.depth).toBe(256);
    expect(box.min.y).toBeCloseTo(0);
    expect(box.min.x).toBeGreaterThanOrEqual(-1e-4);
    expect(box.max.x).toBeLessThanOrEqual(placement.plate.width + 1e-4);
    expect(box.min.z).toBeGreaterThanOrEqual(-1e-4);
    expect(box.max.z).toBeLessThanOrEqual(placement.plate.depth + 1e-4);
    expect(placement.plate.center.x).toBeCloseTo(placement.plate.width / 2);
    expect(placement.plate.center.z).toBeCloseTo(placement.plate.depth / 2);
  });
});

describe("fitCameraToBox", () => {
  it("aims at the box center from far enough to fit the aspect", () => {
    // Arrange
    const box = new THREE.Box3(new THREE.Vector3(0, 0, 0), new THREE.Vector3(10, 20, 30));
    const aspect = 1.5;
    const fov = 50;

    // Act
    const fit = fitCameraToBox(box, aspect, fov);

    // Assert
    expect(fit.target).toEqual([5, 10, 15]);
    const offset = new THREE.Vector3(...fit.position).sub(new THREE.Vector3(...fit.target));
    const direction = new THREE.Vector3(0.7, 0.55, 0.7).normalize();
    expect(offset.normalize().dot(direction)).toBeCloseTo(1);

    const camera = new THREE.PerspectiveCamera(fov, aspect, fit.near, fit.far);
    camera.position.set(...fit.position);
    camera.lookAt(...fit.target);
    camera.updateProjectionMatrix();
    camera.updateMatrixWorld();
    const min = box.min;
    const max = box.max;
    const corners = [
      [min.x, min.y, min.z],
      [min.x, min.y, max.z],
      [min.x, max.y, min.z],
      [min.x, max.y, max.z],
      [max.x, min.y, min.z],
      [max.x, min.y, max.z],
      [max.x, max.y, min.z],
      [max.x, max.y, max.z],
    ];
    for (const [x, y, z] of corners) {
      const ndc = new THREE.Vector3(x, y, z).project(camera);
      expect(Math.abs(ndc.x)).toBeLessThanOrEqual(1 + 1e-4);
      expect(Math.abs(ndc.y)).toBeLessThanOrEqual(1 + 1e-4);
    }
  });
});
