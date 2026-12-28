"""Bakes ambient occlusion into the vertex colors of the mouse model, in place.

A live occlusion pass would cost the page a post-processing chain for a picture that never moves.
Run it again after the geometry changes: blender -b --factory-startup -P scripts/bake-mouse-ao.py
"""

import json
import math
import struct
from pathlib import Path

import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

MODEL = Path(__file__).resolve().parent.parent / "app/assets/models/mx-master-4.glb"
RAYS = 128
# Meters. The reach is short enough to keep the open faces clean, long enough to shade the thumb rest.
REACH = 0.03
OFFSET = 0.00008
# These turn, so they take no shade from the parts around them: it would turn along.
WHEELS = {"Thumb wheel", "Main scroll wheel"}

DTYPES = {5120: "i1", 5121: "u1", 5122: "<i2", 5123: "<u2", 5125: "<u4", 5126: "<f4"}
SIZES = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}

data = MODEL.read_bytes()
json_length = struct.unpack_from("<I", data, 12)[0]
gltf = json.loads(data[20 : 20 + json_length])
binary = bytearray(data[28 + json_length :][: gltf["buffers"][0]["byteLength"]])


def read(index):
    accessor = gltf["accessors"][index]
    view = gltf["bufferViews"][accessor["bufferView"]]
    dtype = np.dtype(DTYPES[accessor["componentType"]])
    size = SIZES[accessor["type"]]
    start = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    values = np.ndarray(
        (accessor["count"], size),
        dtype,
        bytes(binary),
        start,
        (view.get("byteStride", dtype.itemsize * size), dtype.itemsize),
    )
    if accessor.get("normalized"):
        return np.maximum(values / np.iinfo(dtype).max, -1)
    return values.copy()


parts = {}
vertices, triangles, total = [], [], 0
for node in gltf["nodes"]:
    if "mesh" not in node:
        continue
    assert "rotation" not in node and "matrix" not in node, "Only moved and scaled parts are handled"
    for primitive in gltf["meshes"][node["mesh"]]["primitives"]:
        attributes = primitive["attributes"]
        key = (attributes["POSITION"], attributes["NORMAL"])
        position = read(key[0]) * node.get("scale", [1, 1, 1]) + node.get("translation", [0, 0, 0])
        indices = read(primitive["indices"]).reshape(-1, 3).astype(int)
        part = parts.setdefault(key, {"position": position, "used": set(), "faces": [], "primitives": [], "wheel": node["name"] in WHEELS})
        part["used"].update(indices.ravel().tolist())
        part["faces"].append(indices)
        part["primitives"].append(primitive)
        vertices.extend(map(tuple, position))
        triangles.extend(map(tuple, (indices + total).tolist()))
        total += len(position)

def lift_buried(light, buried, position, faces):
    """Gives vertices inside another part the light of their neighbors, or long faces get dark spikes."""
    _, weld = np.unique(np.round(position, 6), axis=0, return_inverse=True)
    weld = weld.ravel()
    neighbors = {}
    for face in weld[np.concatenate(faces)].tolist():
        for corner in face:
            neighbors.setdefault(corner, set()).update(face)
    known = {}
    for i in np.flatnonzero(~buried):
        known[weld[i]] = max(light[i], known.get(weld[i], 0))
    for _ in range(6):
        found = {}
        for corner in neighbors.keys() - known.keys():
            values = [known[other] for other in neighbors[corner] if other in known]
            if values:
                found[corner] = sum(values) / len(values)
        known.update(found)
    for i in np.flatnonzero(buried):
        light[i] = known.get(weld[i], light[i])


tree = BVHTree.FromPolygons(vertices, triangles, all_triangles=True)

golden = math.pi * (3 - math.sqrt(5))
rays = []
for i in range(RAYS):
    radius = math.sqrt((i + 0.5) / RAYS)
    rays.append((radius * math.cos(i * golden), radius * math.sin(i * golden), math.sqrt(1 - radius**2)))
rays = np.array(rays)

for (_, normal_index), part in parts.items():
    normals = read(normal_index).astype(float)
    own_faces = np.concatenate(part["faces"]).tolist()
    blockers = (
        BVHTree.FromPolygons(part["position"].tolist(), own_faces, all_triangles=True) if part["wheel"] else tree
    )
    light = np.ones(len(normals))
    buried = np.zeros(len(normals), bool)
    for i in part["used"]:
        normal = normals[i] / (np.linalg.norm(normals[i]) or 1)
        side = np.cross(normal, (1, 0, 0) if abs(normal[0]) < 0.9 else (0, 1, 0))
        side /= np.linalg.norm(side)
        origin = Vector(part["position"][i] + normal * OFFSET)
        blocked = 0.0
        inside = 0
        for ray in rays @ np.array((side, np.cross(normal, side), normal)):
            direction = Vector(ray)
            _, hit_normal, _, distance = blockers.ray_cast(origin, direction, REACH)
            if distance is not None:
                blocked += 1 - distance / REACH
                inside += hit_normal.dot(direction) > 0
        light[i] = 1 - blocked / RAYS
        buried[i] = inside > RAYS / 2
    lift_buried(light, buried, part["position"], part["faces"])
    colors = np.full((len(normals), 4), 255, np.uint8)
    colors[:, :3] = np.round(255 * light)[:, None]

    colored = part["primitives"][0]["attributes"].get("COLOR_0")
    if colored is not None:
        start = gltf["bufferViews"][gltf["accessors"][colored]["bufferView"]]["byteOffset"]
        binary[start : start + colors.nbytes] = colors.tobytes()
        continue
    binary.extend(b"\0" * (-len(binary) % 4))
    gltf["bufferViews"].append(
        {"buffer": 0, "byteOffset": len(binary), "byteLength": colors.nbytes, "byteStride": 4, "target": 34962}
    )
    binary.extend(colors.tobytes())
    gltf["accessors"].append(
        {
            "bufferView": len(gltf["bufferViews"]) - 1,
            "componentType": 5121,
            "normalized": True,
            "count": len(colors),
            "type": "VEC4",
        }
    )
    for primitive in part["primitives"]:
        primitive["attributes"]["COLOR_0"] = len(gltf["accessors"]) - 1

binary.extend(b"\0" * (-len(binary) % 4))
gltf["buffers"][0]["byteLength"] = len(binary)
text = json.dumps(gltf, separators=(",", ":"), ensure_ascii=False).encode()
text += b" " * (-len(text) % 4)
MODEL.write_bytes(
    struct.pack("<4sII", b"glTF", 2, 28 + len(text) + len(binary))
    + struct.pack("<I4s", len(text), b"JSON")
    + text
    + struct.pack("<I4s", len(binary), b"BIN\0")
    + binary
)
print(f"Baked {sum(len(part['used']) for part in parts.values())} vertices")
