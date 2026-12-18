#!/usr/bin/env python3
"""
Blender 5.3.1 Headless 3D-to-2D Stylized Asset Generator for Midnight Scratch.
Run via: blender -b --python tools/blender_assets.py
Generates crisp, studio-lit stylized sprites with transparent backgrounds:
  - 6 Coin Tiers (Copper, Silver, Gold, Platinum, Diamond, Laser)
  - Tabletop Auto-Scratcher Machine
  - Magnetic Ticket Vacuum
  - Sal's Glass Tip Jar
  - Lucky Bobble-Coyote (3 Evolution Stages)
  - 3D Neon Route 66 Title Sign Hero Render (for Trailer & Marketing Site)
"""
import math
import os
import bpy
from mathutils import Vector

ART_DIR = "/Users/nearby/.t3/projects/scratch/MidnightScratch/Assets/Resources/Art"
DOCS_ASSET_DIR = "/Users/nearby/.t3/projects/scratch/docs/assets"
os.makedirs(ART_DIR, exist_ok=True)
os.makedirs(DOCS_ASSET_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def setup_render(res_x=512, res_y=512, transparent=True, samples=24):
    scene = bpy.context.scene
    # Use Cycles CPU or EEVEE Next; Cycles CPU is 100% reliable headless on macOS arm64
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = False
    scene.render.resolution_x = res_x
    scene.render.resolution_y = res_y
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = transparent
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA" if transparent else "RGB"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"

    # Soft studio world
    world = bpy.data.worlds.new("StudioWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.04, 0.06, 0.10, 1.0)
        bg.inputs[1].default_value = 0.65 if transparent else 0.25


def add_studio_lights():
    # Key light
    bpy.ops.object.light_add(type="AREA", location=(3.2, -3.5, 4.2))
    key = bpy.context.active_object
    key.data.energy = 380
    key.data.size = 3.5
    key.data.color = (1.0, 0.96, 0.90)
    key.rotation_euler = (math.radians(48), 0, math.radians(38))

    # Neon cyan rim light
    bpy.ops.object.light_add(type="AREA", location=(-3.5, 2.5, 2.5))
    rim = bpy.context.active_object
    rim.data.energy = 260
    rim.data.size = 2.5
    rim.data.color = (0.35, 0.95, 1.0)
    rim.rotation_euler = (math.radians(65), 0, math.radians(-135))

    # Warm magenta fill
    bpy.ops.object.light_add(type="AREA", location=(2.8, 2.2, 1.8))
    fill = bpy.context.active_object
    fill.data.energy = 160
    fill.data.size = 2.2
    fill.data.color = (1.0, 0.45, 0.85)
    fill.rotation_euler = (math.radians(70), 0, math.radians(135))


def setup_camera(location, target=(0, 0, 0), ortho=False, ortho_scale=3.0, lens=50):
    bpy.ops.object.camera_add(location=location)
    cam = bpy.context.active_object
    bpy.context.scene.camera = cam
    if ortho:
        cam.data.type = "ORTHO"
        cam.data.ortho_scale = ortho_scale
    else:
        cam.data.lens = lens
    direction = Vector(target) - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    return cam


def make_mat(name, color, metallic=0.2, roughness=0.35, emission=None, emission_strength=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission is not None and emission_strength > 0:
        if "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
            bsdf.inputs["Emission Strength"].default_value = emission_strength
        elif "Emission" in bsdf.inputs:
            bsdf.inputs["Emission"].default_value = (*emission, 1.0)
    return mat


def assign(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)


def render_to(filepath):
    bpy.context.scene.render.filepath = filepath
    bpy.ops.render.render(write_still=True)
    print("RENDERED:", filepath)


def render_coins():
    specs = [
        ("coin_copper",   (0.82, 0.42, 0.20), (0.98, 0.68, 0.35), 0.90, 0.28, None, 0.0),
        ("coin_silver",   (0.84, 0.88, 0.94), (0.98, 0.99, 1.00), 0.95, 0.18, None, 0.0),
        ("coin_gold",     (1.00, 0.76, 0.12), (1.00, 0.92, 0.40), 0.95, 0.16, (1.0, 0.8, 0.2), 0.25),
        ("coin_platinum", (0.55, 0.94, 1.00), (0.92, 0.98, 1.00), 0.96, 0.12, (0.3, 0.95, 1.0), 0.6),
        ("coin_diamond",  (0.88, 0.45, 1.00), (0.98, 0.82, 1.00), 0.85, 0.06, (0.9, 0.35, 1.0), 1.2),
        ("coin_laser",    (0.18, 1.00, 0.52), (0.65, 1.00, 0.85), 0.80, 0.10, (0.2, 1.0, 0.55), 2.5),
    ]
    for name, base_c, rim_c, met, rough, em_c, em_s in specs:
        clear_scene()
        setup_render(256, 256, transparent=True, samples=20)
        add_studio_lights()

        m_body = make_mat("Body", base_c, met, rough, em_c, em_s * 0.4)
        m_rim = make_mat("Rim", rim_c, met, rough * 0.7, em_c, em_s)

        # Coin disc tilted nicely at 3/4 view
        bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=1.0, depth=0.22, location=(0, 0, 0))
        disc = bpy.context.active_object
        disc.rotation_euler = (math.radians(64), 0, math.radians(-18))
        assign(disc, m_body)

        # Beveled outer torus rim
        bpy.ops.mesh.primitive_torus_add(
            major_radius=0.96, minor_radius=0.11, major_segments=48, minor_segments=16, location=(0, 0, 0)
        )
        rim = bpy.context.active_object
        rim.rotation_euler = disc.rotation_euler
        assign(rim, m_rim)

        # Embossed center emblem (6-point starburst / star badge)
        for k in range(3):
            bpy.ops.mesh.primitive_cube_add(size=0.55, location=(0, 0, 0))
            st = bpy.context.active_object
            st.scale = (1.1, 0.32, 0.28)
            st.rotation_euler = (0, 0, math.radians(k * 60))
            # Transform into coin plane
            st.parent = disc
            st.location = (0, 0, 0.10)
            assign(st, m_rim)

        setup_camera((0, -3.4, 0.65), (0, 0, 0), ortho=True, ortho_scale=2.65)
        render_to(os.path.join(ART_DIR, f"{name}.png"))


def render_auto_scratcher():
    clear_scene()
    setup_render(384, 384, transparent=True, samples=24)
    add_studio_lights()

    m_teal = make_mat("TealCase", (0.08, 0.68, 0.54), 0.25, 0.30)
    m_orange = make_mat("OrangeTrim", (0.98, 0.45, 0.14), 0.2, 0.35)
    m_chrome = make_mat("Chrome", (0.85, 0.88, 0.92), 0.95, 0.15)
    m_screen = make_mat("Screen", (0.12, 0.95, 0.82), 0.1, 0.1, (0.15, 1.0, 0.85), 2.2)
    m_dark = make_mat("DarkSlot", (0.05, 0.06, 0.08), 0.1, 0.6)

    # Chunky retro CRT/hopper body
    bpy.ops.mesh.primitive_cube_add(size=1.8, location=(0, 0, 0.65))
    body = bpy.context.active_object
    body.scale = (1.05, 0.82, 0.72)
    bpy.ops.object.modifier_add(type="BEVEL")
    body.modifiers["Bevel"].width = 0.18
    body.modifiers["Bevel"].segments = 4
    assign(body, m_teal)

    # Top orange ticket hopper funnel
    bpy.ops.mesh.primitive_cube_add(size=1.2, location=(0, 0, 1.38))
    top = bpy.context.active_object
    top.scale = (1.1, 0.65, 0.28)
    assign(top, m_orange)

    # Dark ticket feed slot
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 1.54))
    slot = bpy.context.active_object
    slot.scale = (1.05, 0.16, 0.06)
    assign(slot, m_dark)

    # Front glowing cyan LED display
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, -0.76, 0.75))
    scr = bpy.context.active_object
    scr.scale = (1.25, 0.08, 0.55)
    assign(scr, m_screen)

    # Chrome twin spinning scratch rollers protruding slightly at front bottom
    bpy.ops.mesh.primitive_cylinder_add(radius=0.14, depth=1.35, location=(0, -0.75, 0.24), rotation=(0, math.radians(90), 0))
    assign(bpy.context.active_object, m_chrome)

    # Side crank handle
    bpy.ops.mesh.primitive_cylinder_add(radius=0.12, depth=0.35, location=(1.1, 0, 0.65), rotation=(0, math.radians(90), 0))
    assign(bpy.context.active_object, m_chrome)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.18, location=(1.28, 0, 0.65))
    assign(bpy.context.active_object, m_orange)

    setup_camera((2.4, -3.6, 2.3), (0, 0, 0.75), ortho=True, ortho_scale=3.2)
    render_to(os.path.join(ART_DIR, "prop_auto_scratcher.png"))


def render_magnet():
    clear_scene()
    setup_render(384, 384, transparent=True, samples=24)
    add_studio_lights()

    m_red = make_mat("MagRed", (0.92, 0.14, 0.22), 0.35, 0.25)
    m_tip = make_mat("MagTip", (0.88, 0.91, 0.96), 0.95, 0.15)
    m_glow = make_mat("MagArc", (0.20, 0.90, 1.0), 0.1, 0.1, (0.25, 0.95, 1.0), 3.2)

    # U-shaped horseshoe magnet: top arch + two vertical arms + silver tips
    bpy.ops.mesh.primitive_torus_add(major_radius=0.68, minor_radius=0.22, location=(0, 0, 0.75), rotation=(math.radians(90), 0, 0))
    arch = bpy.context.active_object
    assign(arch, m_red)

    for sx in (-0.68, 0.68):
        bpy.ops.mesh.primitive_cylinder_add(radius=0.22, depth=0.95, location=(sx, 0, 0.25))
        assign(bpy.context.active_object, m_red)
        bpy.ops.mesh.primitive_cylinder_add(radius=0.23, depth=0.32, location=(sx, 0, -0.35))
        assign(bpy.context.active_object, m_tip)

    # Electric cyan field ring between poles
    bpy.ops.mesh.primitive_torus_add(major_radius=0.45, minor_radius=0.045, location=(0, 0, -0.35))
    assign(bpy.context.active_object, m_glow)

    setup_camera((2.2, -3.6, 1.6), (0, 0, 0.42), ortho=True, ortho_scale=2.75)
    render_to(os.path.join(ART_DIR, "prop_magnet.png"))


def render_tip_jar():
    clear_scene()
    setup_render(384, 384, transparent=True, samples=24)
    add_studio_lights()

    m_glass = make_mat("GlassJar", (0.72, 0.94, 1.0), 0.05, 0.10, (0.4, 0.85, 0.95), 0.18)
    m_lid = make_mat("BrassLid", (0.88, 0.66, 0.22), 0.90, 0.25)
    m_bill = make_mat("DollarGreen", (0.20, 0.72, 0.34), 0.05, 0.55)
    m_coin = make_mat("GoldCoin", (1.0, 0.78, 0.18), 0.95, 0.18)

    # Jar body
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.72, depth=1.45, location=(0, 0, 0.72))
    assign(bpy.context.active_object, m_glass)
    # Jar brass rim
    bpy.ops.mesh.primitive_torus_add(major_radius=0.60, minor_radius=0.10, location=(0, 0, 1.48))
    assign(bpy.context.active_object, m_lid)

    # Crumpled green dollar bills sticking out the top
    for i, ang in enumerate((-22, 8, 28)):
        bpy.ops.mesh.primitive_cube_add(size=0.55, location=(-0.18 + i * 0.18, 0, 1.65))
        b = bpy.context.active_object
        b.scale = (0.55, 0.08, 0.95)
        b.rotation_euler = (math.radians(10), math.radians(ang), math.radians(i * 25))
        assign(b, m_bill)

    # Pile of gleaming coins at base & front
    for cx, cy, cz in ((-0.32, -0.58, 0.12), (0.25, -0.62, 0.12), (0.0, -0.70, 0.22), (-0.15, -0.30, 0.35), (0.22, -0.25, 0.42)):
        bpy.ops.mesh.primitive_cylinder_add(radius=0.20, depth=0.07, location=(cx, cy, cz))
        assign(bpy.context.active_object, m_coin)

    setup_camera((1.8, -3.6, 1.7), (0, 0, 0.85), ortho=True, ortho_scale=2.75)
    render_to(os.path.join(ART_DIR, "prop_tip_jar.png"))


def render_bobble_coyotes():
    """3 evolution stages of the Lucky Bobble-Coyote counter mascot!"""
    stages = [
        ("bobble_stage1", (0.76, 0.50, 0.28), (0.94, 0.82, 0.64), None, False, False),
        ("bobble_stage2", (0.85, 0.58, 0.24), (1.00, 0.85, 0.30), (1.0, 0.80, 0.15), True, False),
        ("bobble_stage3", (0.25, 0.95, 0.85), (0.92, 0.35, 1.00), (0.25, 1.0, 0.85), True, True),
    ]
    for name, fur_c, belly_c, glow_c, has_shades_chain, has_halo in stages:
        clear_scene()
        setup_render(384, 384, transparent=True, samples=24)
        add_studio_lights()

        m_fur = make_mat("Fur", fur_c, 0.15 if not has_halo else 0.55, 0.38, glow_c, 0.35 if has_halo else 0.0)
        m_belly = make_mat("Belly", belly_c, 0.2, 0.4)
        m_base = make_mat("Base", (0.14, 0.16, 0.20), 0.4, 0.35)
        m_eye = make_mat("Eye", (0.05, 0.05, 0.07), 0.1, 0.1, (0.2, 1.0, 0.9) if has_halo else None, 3.0 if has_halo else 0.0)
        m_gold = make_mat("Gold", (1.0, 0.78, 0.14), 0.95, 0.15, (1.0, 0.8, 0.2), 0.4)
        m_halo = make_mat("Halo", (0.25, 1.0, 0.90), 0.1, 0.1, (0.30, 1.0, 0.92), 3.5)

        # Dashboard pedestal base
        bpy.ops.mesh.primitive_cylinder_add(radius=0.68, depth=0.22, location=(0, 0, 0.11))
        assign(bpy.context.active_object, m_base)

        # Sitting coyote torso
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.48, location=(0, 0, 0.62))
        torso = bpy.context.active_object
        torso.scale = (0.85, 0.78, 1.08)
        assign(torso, m_fur)

        # Belly patch
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.34, location=(0, -0.22, 0.60))
        belly = bpy.context.active_object
        belly.scale = (0.72, 0.55, 0.92)
        assign(belly, m_belly)

        # Big stylized bobble head!
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.58, location=(0, -0.02, 1.48))
        head = bpy.context.active_object
        head.scale = (1.05, 0.95, 0.92)
        assign(head, m_fur)

        # Snout
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.28, location=(0, -0.52, 1.38))
        snout = bpy.context.active_object
        snout.scale = (0.95, 1.15, 0.72)
        assign(snout, m_belly)

        # Cute dark nose
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.10, location=(0, -0.80, 1.44))
        assign(bpy.context.active_object, m_base)

        # Pointy coyote ears
        for sx in (-0.34, 0.34):
            bpy.ops.mesh.primitive_cone_add(radius1=0.20, depth=0.58, location=(sx, 0.02, 2.08))
            ear = bpy.context.active_object
            ear.rotation_euler = (0, math.radians(-sx * 32), 0)
            assign(ear, m_fur)

        # Eyes
        for sx in (-0.22, 0.22):
            bpy.ops.mesh.primitive_uv_sphere_add(radius=0.11, location=(sx, -0.49, 1.62))
            assign(bpy.context.active_object, m_eye)

        # Stage 2+: Gold Chain + Cool Sunglasses!
        if has_shades_chain:
            bpy.ops.mesh.primitive_torus_add(major_radius=0.38, minor_radius=0.06, location=(0, -0.08, 1.02), rotation=(math.radians(15), 0, 0))
            assign(bpy.context.active_object, m_gold)
            for sx in (-0.24, 0.24):
                bpy.ops.mesh.primitive_cube_add(size=0.26, location=(sx, -0.56, 1.62))
                lens = bpy.context.active_object
                lens.scale = (1.15, 0.25, 0.72)
                assign(lens, m_base)
            bpy.ops.mesh.primitive_cube_add(size=0.18, location=(0, -0.57, 1.65))
            bridge = bpy.context.active_object
            bridge.scale = (1.2, 0.2, 0.25)
            assign(bridge, m_gold)

        # Stage 3: Cosmic Neon Halo + Floating Star Crown!
        if has_halo:
            bpy.ops.mesh.primitive_torus_add(major_radius=0.65, minor_radius=0.055, location=(0, 0, 2.38))
            assign(bpy.context.active_object, m_halo)

        setup_camera((1.4, -3.8, 1.55), (0, 0, 1.18), ortho=True, ortho_scale=3.0)
        render_to(os.path.join(ART_DIR, f"{name}.png"))


def render_marketing_hero_3d():
    """Renders a flashy 3D Neon Route 66 Highway Sign + Giant Golden Coin for trailer & GitHub Pages!"""
    clear_scene()
    setup_render(1280, 720, transparent=False, samples=32)

    scene = bpy.context.scene
    bg = scene.world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.02, 0.03, 0.08, 1.0)
    bg.inputs[1].default_value = 0.35

    add_studio_lights()

    m_dark_metal = make_mat("DarkSteel", (0.08, 0.10, 0.14), 0.85, 0.32)
    m_neon_pink = make_mat("NeonPink", (1.0, 0.15, 0.65), 0.1, 0.1, (1.0, 0.18, 0.68), 6.0)
    m_neon_cyan = make_mat("NeonCyan", (0.12, 0.95, 1.0), 0.1, 0.1, (0.15, 0.95, 1.0), 6.0)
    m_neon_gold = make_mat("NeonGold", (1.0, 0.82, 0.15), 0.95, 0.15, (1.0, 0.80, 0.18), 3.0)
    m_asphalt = make_mat("Asphalt", (0.04, 0.05, 0.08), 0.1, 0.65)

    # Wet desert night asphalt floor
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, -1.6))
    assign(bpy.context.active_object, m_asphalt)

    # Retro highway marquee frame
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0.4, 0.4))
    board = bpy.context.active_object
    board.scale = (6.8, 0.35, 2.5)
    assign(board, m_dark_metal)

    # Neon border tubes
    for z_off in (-0.85, 1.65):
        bpy.ops.mesh.primitive_cylinder_add(radius=0.06, depth=6.9, location=(0, 0.18, z_off), rotation=(0, math.radians(90), 0))
        assign(bpy.context.active_object, m_neon_cyan)
    for x_off in (-3.42, 3.42):
        bpy.ops.mesh.primitive_cylinder_add(radius=0.06, depth=2.55, location=(x_off, 0.18, 0.4))
        assign(bpy.context.active_object, m_neon_pink)

    # 3D Extruded Text: "MIDNIGHT" + "SCRATCH"
    bpy.ops.object.text_add(location=(-2.85, 0.12, 0.58), rotation=(math.radians(90), 0, 0))
    t1 = bpy.context.active_object
    t1.data.body = "MIDNIGHT"
    t1.data.size = 1.02
    t1.data.extrude = 0.12
    t1.data.bevel_depth = 0.02
    assign(t1, m_neon_pink)

    bpy.ops.object.text_add(location=(-2.55, 0.12, -0.52), rotation=(math.radians(90), 0, 0))
    t2 = bpy.context.active_object
    t2.data.body = "SCRATCH"
    t2.data.size = 1.05
    t2.data.extrude = 0.12
    t2.data.bevel_depth = 0.02
    assign(t2, m_neon_gold)

    # Flanking floating giant gold coins
    for sx, rot_y in ((-4.3, 25), (4.3, -25)):
        bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.95, depth=0.18, location=(sx, -0.4, 0.35))
        c = bpy.context.active_object
        c.rotation_euler = (math.radians(78), math.radians(rot_y), 0)
        assign(c, m_neon_gold)

    setup_camera((0, -10.8, 0.7), (0, 0.2, 0.3), ortho=False, lens=38)
    render_to(os.path.join(DOCS_ASSET_DIR, "hero_3d_sign.png"))


def main():
    render_coins()
    render_auto_scratcher()
    render_magnet()
    render_tip_jar()
    render_bobble_coyotes()
    render_marketing_hero_3d()
    print("ALL BLENDER ASSETS RENDERED SUCCESSFULLY!")


if __name__ == "__main__":
    main()
