"""
Grow — auto-generate cartoony starter meshes for Unity.
Run from project root or via: Grow > Generate Blender Art (Unity menu)
"""
import bpy
import bmesh
import math
import os
import random

OUTPUT_DIR = os.path.join(
    os.path.dirname(os.path.abspath(__file__)),
    "..", "..", "Resources", "GrowArt",
)
OUTPUT_DIR = os.path.normpath(OUTPUT_DIR)

TEXTURE_DIR = os.path.join(
    os.path.dirname(os.path.abspath(__file__)),
    "..", "..", "Resources", "GrowTextures",
)
TEXTURE_DIR = os.path.normpath(TEXTURE_DIR)

GROUND_SEED = 4242


def ensure_output_dir():
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    os.makedirs(TEXTURE_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh)


def export_selected_fbx(filename):
    path = os.path.join(OUTPUT_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        apply_scale_options="FBX_SCALE_ALL",
        global_scale=1.0,
        apply_unit_scale=True,
        object_types={"MESH"},
        axis_forward="-Z",
        axis_up="Y",
    )
    print(f"[Grow] Exported {path}")


def shade_smooth(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.shade_smooth()


def create_leaf():
    bpy.ops.mesh.primitive_grid_add(
        x_subdivisions=4,
        y_subdivisions=6,
        size=1.0,
        location=(0, 0, 0),
    )
    obj = bpy.context.active_object
    obj.name = "Leaf"
    obj.rotation_euler = (math.radians(90), 0, 0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)

    mesh = obj.data
    length = 0.55
    width = 0.28
    for vert in mesh.vertices:
        x = vert.co.x * width
        z = vert.co.y * length
        taper = 1.0 - (z / length) * 0.88
        taper = max(taper, 0.08)
        x *= taper
        arch = math.sin((z / length) * math.pi) * 0.06
        vert.co = (x, arch, z - length * 0.08)

    mesh.update()
    shade_smooth(obj)
    return obj


def create_root_segment():
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=12,
        radius=0.14,
        depth=0.5,
        location=(0, 0, 0),
    )
    obj = bpy.context.active_object
    obj.name = "RootSegment"
    # Unity grows roots along +Y; Blender cylinders default to Z.
    obj.rotation_euler = (1.57079632679, 0.0, 0.0)
    bpy.ops.object.transform_apply(rotation=True, scale=True)

    # Taper one end slightly
    mesh = obj.data
    for vert in mesh.vertices:
        if vert.co.y < -0.05:
            taper = 0.72
            vert.co.x *= taper
            vert.co.z *= taper

    mesh.update()
    shade_smooth(obj)
    return obj


def create_seed():
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=16,
        ring_count=10,
        radius=0.12,
        location=(0, 0, 0),
    )
    obj = bpy.context.active_object
    obj.name = "Seed"
    obj.scale = (0.85, 1.0, 1.15)
    bpy.ops.object.transform_apply(scale=True)
    shade_smooth(obj)
    return obj


def _hash_noise(x, y, seed=0):
    h = (int(x * 374761393) + int(y * 668265263) + seed * 982451653) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    return (h & 0xFFFF) / 65535.0


def _lerp(a, b, t):
    return a + (b - a) * t


def _lerp_color(c1, c2, t):
    return tuple(_lerp(c1[i], c2[i], t) for i in range(3))


def _tile_noise(u, v, frequency, seed=0):
    x = u * frequency
    y = v * frequency
    ix = int(math.floor(x))
    iy = int(math.floor(y))
    fx = x - ix
    fy = y - iy
    ux = fx * fx * (3.0 - 2.0 * fx)
    uy = fy * fy * (3.0 - 2.0 * fy)
    a = _hash_noise(ix, iy, seed)
    b = _hash_noise(ix + 1, iy, seed)
    c = _hash_noise(ix, iy + 1, seed)
    d = _hash_noise(ix + 1, iy + 1, seed)
    return _lerp(_lerp(a, b, ux), _lerp(c, d, ux), uy)


def save_ground_texture(filename="ground_cartoon.png", size=512):
    """Tileable cartoony soil/grass albedo with pebbles and twig flecks."""
    dirt = (0.58, 0.40, 0.24)
    dirt_dark = (0.44, 0.30, 0.17)
    grass = (0.50, 0.74, 0.34)
    grass_light = (0.62, 0.84, 0.42)
    pebble = (0.52, 0.48, 0.42)
    stick = (0.38, 0.28, 0.16)

    pixels = []
    for y in range(size):
        for x in range(size):
            u = x / float(size)
            v = y / float(size)
            patch = _tile_noise(u, v, 5.0, GROUND_SEED)
            speck = _tile_noise(u, v, 17.0, GROUND_SEED + 3)
            clump = _tile_noise(u + 0.31, v + 0.17, 3.0, GROUND_SEED + 7)
            grain = _tile_noise(u, v, 41.0, GROUND_SEED + 11)

            if patch > 0.52:
                t = min(1.0, max(0.0, (patch - 0.52) * 2.4))
                color = _lerp_color(grass, grass_light, t)
            else:
                t = min(1.0, max(0.0, patch * 1.8))
                color = _lerp_color(dirt_dark, dirt, t)

            if speck > 0.86:
                color = _lerp_color(color, dirt_dark, 0.42)
            elif speck < 0.12 and patch > 0.45:
                color = _lerp_color(color, grass_light, 0.28)

            if clump < 0.18:
                color = _lerp_color(color, dirt_dark, 0.18)

            # Small stones
            stone = _tile_noise(u + 0.07, v + 0.19, 29.0, GROUND_SEED + 19)
            if stone > 0.93:
                color = _lerp_color(color, pebble, 0.72)
            elif stone > 0.90:
                color = _lerp_color(color, pebble, 0.38)

            # Broken stick flecks
            twig = _tile_noise(u + 0.53, v + 0.41, 23.0, GROUND_SEED + 23)
            if twig > 0.945:
                color = _lerp_color(color, stick, 0.65)
            elif twig > 0.92:
                color = _lerp_color(color, stick, 0.28)

            # Fine grain to kill flat specular shimmer
            color = _lerp_color(color, dirt_dark if grain > 0.5 else grass_light, 0.06)
            pixels.extend([color[0], color[1], color[2], 1.0])

    image_name = "GrowGroundAlbedo"
    if image_name in bpy.data.images:
        bpy.data.images.remove(bpy.data.images[image_name])

    image = bpy.data.images.new(image_name, size, size, alpha=True)
    image.pixels = pixels
    image.filepath_raw = os.path.join(TEXTURE_DIR, filename)
    image.file_format = "PNG"
    image.save()
    print(f"[Grow] Exported {image.filepath_raw}")


def _random_on_plane(rng, half_extent=4.8):
    return (
        rng.uniform(-half_extent, half_extent),
        rng.uniform(-half_extent, half_extent),
    )


def _add_pebble(rng, collection, half_extent=4.8):
    x, y = _random_on_plane(rng, half_extent)
    radius = rng.uniform(0.03, 0.09)
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=8,
        ring_count=4,
        radius=radius,
        location=(x, y, radius * 0.55),
    )
    pebble = bpy.context.active_object
    pebble.name = "Pebble"
    pebble.scale = (
        rng.uniform(0.85, 1.2),
        rng.uniform(0.85, 1.2),
        rng.uniform(0.35, 0.55),
    )
    pebble.rotation_euler = (
        rng.uniform(0, math.pi * 2),
        rng.uniform(0, math.pi * 2),
        rng.uniform(0, math.pi * 2),
    )
    bpy.ops.object.transform_apply(rotation=True, scale=True)
    collection.append(pebble)
    return pebble


def _add_stick(rng, collection, half_extent=4.8):
    x, y = _random_on_plane(rng, half_extent)
    length = rng.uniform(0.18, 0.55)
    radius = rng.uniform(0.008, 0.018)
    angle = rng.uniform(0, math.pi * 2)
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=6,
        radius=radius,
        depth=length,
        location=(x, y, radius * 1.2),
    )
    stick = bpy.context.active_object
    stick.name = "Stick"
    stick.rotation_euler = (
        math.radians(rng.uniform(78, 92)),
        0.0,
        angle,
    )
    bpy.ops.object.transform_apply(rotation=True, scale=True)
    collection.append(stick)
    return stick


def _add_twig_chip(rng, collection, half_extent=4.8):
    x, y = _random_on_plane(rng, half_extent)
    size = rng.uniform(0.04, 0.11)
    bpy.ops.mesh.primitive_cube_add(
        size=1.0,
        location=(x, y, size * 0.18),
    )
    chip = bpy.context.active_object
    chip.name = "TwigChip"
    chip.scale = (size * rng.uniform(1.2, 2.0), size * 0.35, size * 0.25)
    chip.rotation_euler = (
        math.radians(rng.uniform(84, 96)),
        rng.uniform(0, math.pi * 2),
        rng.uniform(0, math.pi * 2),
    )
    bpy.ops.object.transform_apply(rotation=True, scale=True)
    collection.append(chip)
    return chip


def create_ground():
    rng = random.Random(GROUND_SEED)

    # 10x10 tile — Unity Ground uses 4x scale for a 40m patch.
    bpy.ops.mesh.primitive_plane_add(size=10.0, location=(0, 0, 0))
    ground = bpy.context.active_object
    ground.name = "Ground"

    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.subdivide(number_cuts=18)
    bpy.ops.object.mode_set(mode="OBJECT")

    mesh = ground.data
    for vert in mesh.vertices:
        nx = _tile_noise(vert.co.x * 0.11 + 0.2, vert.co.y * 0.11, 2.4, GROUND_SEED + 1)
        ny = _tile_noise(vert.co.x * 0.11, vert.co.y * 0.11 + 0.4, 2.4, GROUND_SEED + 2)
        bump = (nx + ny) * 0.5
        vert.co.z += (bump - 0.5) * 0.045
        # Gentle rolling hills
        vert.co.z += math.sin(vert.co.x * 0.55) * math.cos(vert.co.y * 0.48) * 0.018

    mesh.update()

    detail_objects = []
    pebble_count = rng.randint(95, 120)
    stick_count = rng.randint(38, 52)
    chip_count = rng.randint(22, 34)

    for _ in range(pebble_count):
        _add_pebble(rng, detail_objects)

    for _ in range(stick_count):
        _add_stick(rng, detail_objects)

    for _ in range(chip_count):
        _add_twig_chip(rng, detail_objects)

    bpy.ops.object.select_all(action="DESELECT")
    ground.select_set(True)
    for obj in detail_objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = ground
    bpy.ops.object.join()

    ground = bpy.context.active_object
    ground.name = "Ground"
    # Unity ground lies on XZ; Blender planes default to XY.
    ground.rotation_euler = (-1.57079632679, 0.0, 0.0)
    bpy.ops.object.transform_apply(rotation=True, scale=True)
    bpy.ops.object.shade_flat()
    return ground


def create_nutrient():
    bpy.ops.mesh.primitive_ico_sphere_add(
        subdivisions=3,
        radius=0.2,
        location=(0, 0, 0),
    )
    obj = bpy.context.active_object
    obj.name = "Nutrient"
    obj.scale = (1.05, 1.2, 1.05)
    bpy.ops.object.transform_apply(scale=True)

    mesh = obj.data
    for vert in mesh.vertices:
        if vert.co.y > 0.02:
            bulge = 1.0 + vert.co.y * 0.35
            vert.co.x *= bulge
            vert.co.z *= bulge

    mesh.update()
    shade_smooth(obj)
    return obj


def _add_rounded_box(name, location, scale, bevel=0.06):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(scale=True)

    bpy.ops.object.modifier_add(type="BEVEL")
    obj.modifiers["Bevel"].width = bevel
    obj.modifiers["Bevel"].segments = 2
    bpy.ops.object.modifier_apply(modifier="Bevel")
    shade_smooth(obj)
    return obj


def _unity_to_blender_pos(unity_pos):
    """Unity (X, Y-up, Z-forward) -> Blender Z-up (X, Y-forward, Z-up)."""
    return (unity_pos[0], unity_pos[2], unity_pos[1])


def _unity_to_blender_half_scale(unity_half_scale):
    """Unity half-extents (X, Y-height, Z-depth) -> Blender (X, Y-depth, Z-height)."""
    return (unity_half_scale[0], unity_half_scale[2], unity_half_scale[1])


def _add_rounded_box_unity(name, unity_pos, unity_half_scale, bevel=0.06):
    return _add_rounded_box(
        name,
        _unity_to_blender_pos(unity_pos),
        _unity_to_blender_half_scale(unity_half_scale),
        bevel,
    )


def _add_soft_sphere(name, location, scale):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=12,
        ring_count=8,
        radius=0.5,
        location=location,
    )
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    shade_smooth(obj)
    return obj


def _add_soft_sphere_unity(name, unity_pos, unity_scale):
    return _add_soft_sphere(
        name,
        _unity_to_blender_pos(unity_pos),
        _unity_to_blender_half_scale(unity_scale),
    )


def _join_objects(parts, name):
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = name
    return obj


def _set_origin_ground_center(obj):
    """Put origin at ground-level center so Unity can place props on the floor."""
    from mathutils import Vector

    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    world_corners = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    min_z = min(corner.z for corner in world_corners)
    center_x = sum(corner.x for corner in world_corners) / 8.0
    center_y = sum(corner.y for corner in world_corners) / 8.0
    bpy.context.scene.cursor.location = (center_x, center_y, min_z)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")


def create_neighbor_house():
    """Cozy cottage with bay window, porch, and chimney — Animal Crossing proportions."""
    parts = []

    parts.append(_add_rounded_box_unity(
        "Foundation", (0, 0.14, 0), (2.5, 0.14, 2.1), bevel=0.04))
    parts.append(_add_rounded_box_unity(
        "HouseBody", (0, 1.22, 0), (2.3, 1.175, 1.925), bevel=0.08))
    parts.append(_add_rounded_box_unity(
        "HouseRoof", (0, 2.72, 0), (2.65, 0.29, 2.275), bevel=0.06))
    parts.append(_add_rounded_box_unity(
        "RoofPeak", (0, 3.28, 0), (1.925, 0.26, 1.975), bevel=0.05))

    garden_z = 1.92
    parts.append(_add_rounded_box_unity(
        "GardenEave", (0, 2.38, garden_z + 0.18), (1.7, 0.06, 0.21), bevel=0.02))

    parts.append(_add_rounded_box_unity(
        "Chimney", (1.45, 3.42, -1.05), (0.31, 0.61, 0.31), bevel=0.03))
    parts.append(_add_rounded_box_unity(
        "ChimneyCap", (1.45, 4.02, -1.05), (0.37, 0.09, 0.37), bevel=0.02))

    side_x = -2.18
    parts.append(_add_rounded_box_unity(
        "SidePorch", (side_x - 0.42, 0.3, 0.15), (0.575, 0.1, 1.05), bevel=0.03))
    parts.append(_add_rounded_box_unity(
        "PorchSteps", (side_x - 0.72, 0.12, 0.15), (0.275, 0.06, 0.725), bevel=0.02))
    parts.append(_add_rounded_box_unity(
        "Door", (side_x, 0.72, 0.15), (0.05, 0.67, 0.41), bevel=0.015))
    parts.append(_add_rounded_box_unity(
        "DoorFrame", (side_x - 0.02, 0.92, 0.15), (0.06, 0.79, 0.51), bevel=0.02))

    parts.append(_add_soft_sphere_unity(
        "PorchLight", (side_x - 0.18, 1.55, 0.72), (0.08, 0.08, 0.08)))

    # Bay window cluster
    bay_y = 1.38
    parts.append(_add_rounded_box_unity(
        "BayFrame", (0, bay_y, garden_z), (0.775, 0.59, 0.08), bevel=0.03))
    parts.append(_add_rounded_box_unity(
        "BayBox", (0, bay_y - 0.08, garden_z + 0.18), (0.64, 0.36, 0.17), bevel=0.04))
    parts.append(_add_rounded_box_unity(
        "BayGlass", (0, bay_y + 0.02, garden_z + 0.1), (0.59, 0.46, 0.21), bevel=0.02))
    parts.append(_add_rounded_box_unity(
        "BayHeader", (0, bay_y + 0.72, garden_z + 0.08), (0.86, 0.07, 0.11), bevel=0.02))
    parts.append(_add_rounded_box_unity(
        "BaySill", (0, bay_y - 0.62, garden_z + 0.12), (0.84, 0.06, 0.14), bevel=0.02))
    parts.append(_add_rounded_box_unity(
        "BayAwning", (0, bay_y + 0.86, garden_z + 0.28), (0.91, 0.04, 0.24), bevel=0.015))

    for x_off in (-0.86, 0.86):
        parts.append(_add_rounded_box_unity(
            "BayShutter", (x_off, bay_y, garden_z + 0.04), (0.09, 0.51, 0.17), bevel=0.015))

    for x_off in (-1.25, 1.25):
        parts.append(_add_rounded_box_unity(
            "GardenWindow", (x_off, 1.48, garden_z), (0.34, 0.34, 0.05), bevel=0.02))

    for x_off, wide in ((-1.25, False), (1.25, False), (0, True)):
        span = 0.675 if wide else 0.31
        parts.append(_add_rounded_box_unity(
            "FlowerBox",
            (x_off, 0.96 if x_off else 0.82, garden_z + 0.09),
            (span, 0.08, 0.12 if wide else 0.11),
            bevel=0.015))

    parts.append(_add_rounded_box_unity(
        "RailPostL", (side_x - 0.48, 0.52, -0.57), (0.04, 0.22, 0.04), bevel=0.01))
    parts.append(_add_rounded_box_unity(
        "RailPostR", (side_x - 0.48, 0.52, 0.87), (0.04, 0.22, 0.04), bevel=0.01))
    parts.append(_add_rounded_box_unity(
        "RailTop", (side_x - 0.48, 0.74, 0.15), (0.04, 0.04, 0.775), bevel=0.01))

    obj = _join_objects(parts, "NeighborHouse")
    _set_origin_ground_center(obj)
    return obj


def create_fence_post():
    post = _add_rounded_box_unity("FencePost", (0, 0.5, 0), (0.065, 0.5, 0.058), bevel=0.018)
    cap = _add_rounded_box_unity("PostCap", (0, 1.02, 0), (0.088, 0.09, 0.082), bevel=0.012)
    obj = _join_objects([post, cap], "FencePost")
    _set_origin_ground_center(obj)
    return obj


def create_fence_rail():
    return _add_rounded_box_unity("FenceRail", (0, 0, 0), (0.035, 0.03, 0.5), bevel=0.01)


def create_cartoon_tree():
    parts = []

    parts.append(_add_rounded_box_unity(
        "TrunkLower", (0, 0.45, 0), (0.22, 0.45, 0.22), bevel=0.04))
    parts.append(_add_rounded_box_unity(
        "TrunkUpper", (0, 1.4, 0), (0.15, 0.9, 0.15), bevel=0.035))
    parts.append(_add_rounded_box_unity(
        "TrunkCollar", (0, 2.25, 0), (0.2, 0.11, 0.2), bevel=0.03))

    canopy_y = 2.8
    parts.append(_add_soft_sphere_unity(
        "CanopyMain", (0, canopy_y, 0), (1.28, 0.9, 1.24)))
    parts.append(_add_soft_sphere_unity(
        "CanopyLeft", (-0.74, canopy_y - 0.16, 0.14), (0.64, 0.6, 0.64)))
    parts.append(_add_soft_sphere_unity(
        "CanopyRight", (0.68, canopy_y - 0.11, -0.11), (0.59, 0.55, 0.59)))
    parts.append(_add_soft_sphere_unity(
        "CanopyTop", (0, canopy_y + 0.47, 0.24), (0.19, 0.17, 0.19)))
    parts.append(_add_soft_sphere_unity(
        "CanopyBack", (0, canopy_y - 0.2, -0.43), (0.12, 0.11, 0.12)))

    obj = _join_objects(parts, "CartoonTree")
    _set_origin_ground_center(obj)
    return obj


def create_mailbox():
    post = _add_rounded_box_unity("MailboxPost", (0, 0.48, 0), (0.055, 0.48, 0.055), bevel=0.015)
    box = _add_rounded_box_unity("MailboxBox", (0, 1.0, 0), (0.22, 0.15, 0.29), bevel=0.04)
    flag = _add_rounded_box_unity("MailboxFlag", (0.14, 1.08, 0.12), (0.02, 0.06, 0.08), bevel=0.005)
    obj = _join_objects([post, box, flag], "Mailbox")
    _set_origin_ground_center(obj)
    return obj


def create_bush_cluster():
    parts = [
        _add_soft_sphere_unity("BushCore", (0, 0.18, 0), (0.45, 0.33, 0.43)),
        _add_soft_sphere_unity("BushLeft", (-0.11, 0.12, 0.03), (0.28, 0.25, 0.28)),
        _add_soft_sphere_unity("BushRight", (0.1, 0.1, -0.03), (0.25, 0.22, 0.25)),
    ]
    obj = _join_objects(parts, "BushCluster")
    _set_origin_ground_center(obj)
    return obj


def create_grass_tuft():
    parts = []
    for i in range(5):
        angle = i * 1.256
        x = math.cos(angle) * 0.04
        z = math.sin(angle) * 0.04
        lean = 12 + i * 3
        blade = _add_rounded_box_unity(
            f"Blade{i}", (x, 0.12, z), (0.025, 0.12, 0.015), bevel=0.004)
        blade.rotation_euler = (math.radians(lean), 0.0, angle)
        bpy.ops.object.select_all(action="DESELECT")
        blade.select_set(True)
        bpy.context.view_layer.objects.active = blade
        bpy.ops.object.transform_apply(rotation=True)
        parts.append(blade)

    obj = _join_objects(parts, "GrassTuft")
    _set_origin_ground_center(obj)
    return obj


def create_weed_sprout():
    stem = _add_rounded_box_unity("WeedStem", (0, 0.09, 0), (0.04, 0.09, 0.04), bevel=0.008)
    parts = [stem]

    for i in range(3):
        yaw = math.radians(i * 120)
        leaf = _add_rounded_box_unity(
            f"WeedLeaf{i}", (0, 0.14 + i * 0.01, 0.03), (0.07, 0.02, 0.14), bevel=0.004)
        leaf.rotation_euler = (0.0, yaw, math.radians(32))
        bpy.ops.object.select_all(action="DESELECT")
        leaf.select_set(True)
        bpy.context.view_layer.objects.active = leaf
        bpy.ops.object.transform_apply(rotation=True)
        parts.append(leaf)

    obj = _join_objects(parts, "WeedSprout")
    _set_origin_ground_center(obj)
    return obj


def create_passive_flower():
    stem = _add_rounded_box_unity("FlowerStem", (0, 0.34, 0), (0.05, 0.34, 0.05), bevel=0.01)
    bloom = _add_soft_sphere_unity("FlowerBloom", (0, 0.72, 0), (0.28, 0.28, 0.28))
    accent = _add_soft_sphere_unity("FlowerAccent", (0, 0.77, 0.04), (0.12, 0.12, 0.12))
    obj = _join_objects([stem, bloom, accent], "PassiveFlower")
    _set_origin_ground_center(obj)
    return obj


def build_and_export(builder):
    clear_scene()
    obj = builder()
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    export_selected_fbx(obj.name + ".fbx")


def main():
    ensure_output_dir()
    save_ground_texture()
    build_and_export(create_ground)
    build_and_export(create_leaf)
    build_and_export(create_root_segment)
    build_and_export(create_seed)
    build_and_export(create_nutrient)
    print("[Grow] Plant assets exported to Resources/GrowArt and GrowTextures")


if __name__ == "__main__":
    main()