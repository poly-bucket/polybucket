import * as THREE from "three";

export interface BuildVolume {
  x: number;
  y: number;
}

export const DEFAULT_BUILD_VOLUME: BuildVolume = { x: 256, y: 256 };

const PLATE_MARGIN_MM = 10;
const LAYOUT_SIZE_LIMIT = 1.5;
const CAMERA_DIRECTION = new THREE.Vector3(0.7, 0.55, 0.7).normalize();

export interface PlateSize {
  width: number;
  depth: number;
  center: THREE.Vector3;
}

export interface PlatePlacement {
  wrapper: THREE.Group;
  plate: PlateSize;
  boundingBox: THREE.Box3;
}

export interface PlaceOnPlateOptions {
  upright: boolean;
  preserveLayout?: boolean;
  buildVolume?: BuildVolume;
}

export interface CameraFit {
  position: [number, number, number];
  target: [number, number, number];
  minDistance: number;
  maxDistance: number;
  near: number;
  far: number;
}

function isFiniteBox(box: THREE.Box3): boolean {
  return (
    Number.isFinite(box.min.x) &&
    Number.isFinite(box.min.y) &&
    Number.isFinite(box.min.z) &&
    Number.isFinite(box.max.x) &&
    Number.isFinite(box.max.y) &&
    Number.isFinite(box.max.z)
  );
}

function defaultPlate(bed: BuildVolume): PlateSize {
  return {
    width: bed.x,
    depth: bed.y,
    center: new THREE.Vector3(bed.x / 2, 0, bed.y / 2),
  };
}

export function placeOnPlate(
  object: THREE.Object3D,
  options: PlaceOnPlateOptions
): PlatePlacement {
  const bed = options.buildVolume ?? DEFAULT_BUILD_VOLUME;
  const wrapper = new THREE.Group();
  const orient = new THREE.Group();
  wrapper.add(orient);
  orient.add(object);

  if (options.upright) {
    object.rotation.x = -Math.PI / 2;
    orient.scale.z = -1;
  }

  wrapper.updateMatrixWorld(true);
  const oriented = new THREE.Box3().setFromObject(wrapper);
  if (!isFiniteBox(oriented)) {
    return {
      wrapper,
      plate: defaultPlate(bed),
      boundingBox: oriented,
    };
  }

  wrapper.position.y = -oriented.min.y;

  const footprintWidth = oriented.max.x - oriented.min.x;
  const footprintDepth = oriented.max.z - oriented.min.z;
  const centerX = (oriented.min.x + oriented.max.x) / 2;
  const centerZ = (oriented.min.z + oriented.max.z) / 2;
  const overlapsBed =
    oriented.min.x < bed.x &&
    oriented.max.x > 0 &&
    oriented.min.z < bed.y &&
    oriented.max.z > 0;
  const withinBedScale =
    footprintWidth <= bed.x * LAYOUT_SIZE_LIMIT &&
    footprintDepth <= bed.y * LAYOUT_SIZE_LIMIT;
  const keepLayout = Boolean(options.preserveLayout) && overlapsBed && withinBedScale;

  let plateWidth = bed.x;
  let plateDepth = bed.y;
  if (!keepLayout) {
    if (footprintWidth > bed.x) plateWidth = footprintWidth + PLATE_MARGIN_MM;
    if (footprintDepth > bed.y) plateDepth = footprintDepth + PLATE_MARGIN_MM;
    wrapper.position.x = plateWidth / 2 - centerX;
    wrapper.position.z = plateDepth / 2 - centerZ;
  }

  wrapper.updateMatrixWorld(true);
  return {
    wrapper,
    plate: {
      width: plateWidth,
      depth: plateDepth,
      center: new THREE.Vector3(plateWidth / 2, 0, plateDepth / 2),
    },
    boundingBox: new THREE.Box3().setFromObject(wrapper),
  };
}

export function fitCameraToBox(
  box: THREE.Box3,
  aspect: number,
  verticalFovDegrees: number
): CameraFit {
  const center = box.getCenter(new THREE.Vector3());
  const size = box.getSize(new THREE.Vector3());
  const safeAspect = Math.max(aspect, 1e-6);
  const forward = CAMERA_DIRECTION.clone().negate();
  const right = new THREE.Vector3().crossVectors(forward, new THREE.Vector3(0, 1, 0)).normalize();
  const screenUp = new THREE.Vector3().crossVectors(right, forward).normalize();
  const half = size.clone().multiplyScalar(0.5);
  let halfWidth = 0;
  let halfHeight = 0;
  let halfDepth = 0;
  for (const x of [-half.x, half.x]) {
    for (const y of [-half.y, half.y]) {
      for (const z of [-half.z, half.z]) {
        const corner = new THREE.Vector3(x, y, z);
        halfWidth = Math.max(halfWidth, Math.abs(corner.dot(right)));
        halfHeight = Math.max(halfHeight, Math.abs(corner.dot(screenUp)));
        halfDepth = Math.max(halfDepth, Math.abs(corner.dot(forward)));
      }
    }
  }

  const verticalFov = THREE.MathUtils.degToRad(verticalFovDegrees);
  const horizontalFov = 2 * Math.atan(Math.tan(verticalFov / 2) * safeAspect);
  const distance = Math.max(
    Math.max(
      halfHeight / Math.tan(verticalFov / 2),
      halfWidth / Math.tan(horizontalFov / 2)
    ) + halfDepth,
    0.001
  );
  const position = center.clone().addScaledVector(CAMERA_DIRECTION, distance);

  return {
    position: [position.x, position.y, position.z],
    target: [center.x, center.y, center.z],
    minDistance: Math.max(distance * 0.05, 0.05),
    maxDistance: Math.max(distance * 8, 100),
    near: Math.max(distance / 1000, 0.01),
    far: Math.max(distance * 20, 1000),
  };
}
