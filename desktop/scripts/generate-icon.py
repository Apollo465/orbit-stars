"""
Generate studio-grade app icons for 铸星 · Orbit (Windows ICO/PNG + Android Launcher PNGs).
Uses analytical SDF & physically inspired 3D sphere/orbit lighting via NumPy + Pillow.
"""

import math
import os
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DESKTOP_BUILD = os.path.join(ROOT, "desktop", "build")
ANDROID_RES = os.path.join(ROOT, "app", "src", "main", "res")


def smoothstep(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def sdf_rounded_box(x, y, half_size, radius):
    qx = np.abs(x) - (half_size - radius)
    qy = np.abs(y) - (half_size - radius)
    outside = np.sqrt(np.maximum(qx, 0.0) ** 2 + np.maximum(qy, 0.0) ** 2)
    inside = np.minimum(np.maximum(qx, qy), 0.0)
    return outside + inside - radius


def render_orbit_icon(size=1024, full_bleed=False):
    """
    Render the master 铸星 · Orbit icon at `size x size`.
    - full_bleed=False: architectural Apple/Win11 continuous squircle with delicate sapphire-gold bezel.
    - full_bleed=True: full-bleed square for Android adaptive/launcher masks.
    """
    lin = np.linspace(-1.0, 1.0, size, dtype=np.float32)
    xx, yy = np.meshgrid(lin, lin)

    # 1. Architectural continuous squircle (blended superellipse n=5.6 + rounded rect feel)
    if full_bleed:
        mask = np.ones((size, size), dtype=np.float32)
        border_ring = np.zeros((size, size), dtype=np.float32)
    else:
        inset = 0.908
        # Blend rounded-box SDF with superellipse for genuine continuous-curvature squircle
        sdf_box = sdf_rounded_box(xx, yy, inset, radius=inset * 0.44)
        n = 5.4
        sdf_se = ((np.abs(xx) / inset) ** n + (np.abs(yy) / inset) ** n) ** (1.0 / n) - 1.0
        sdf_sq = 0.55 * sdf_box + 0.45 * (sdf_se * inset)
        aa = 2.0 / size
        mask = 1.0 - smoothstep(-aa, aa, sdf_sq)
        # Hairline glass bevel right inside edge
        inner_rim = smoothstep(-0.016, -0.004, sdf_sq) * (1.0 - smoothstep(-0.004, 0.002, sdf_sq))
        diag = (-xx - yy) * 0.5
        border_ring = inner_rim * np.clip(0.28 + 0.72 * np.clip(diag * 0.85 + 0.35, 0.0, 1.0), 0.0, 1.0)

    # 2. Deep cosmic observatory sky — rich obsidian sapphire with subtle golden-teal nebula
    r_ul = np.sqrt((xx + 0.24) ** 2 + (yy + 0.28) ** 2)
    r_lr = np.sqrt((xx - 0.48) ** 2 + (yy - 0.44) ** 2)
    r_core = np.sqrt(xx ** 2 + yy ** 2)

    bg_r = 0.022 + 0.052 * np.exp(-r_ul ** 2 * 1.4) + 0.012 * np.exp(-r_lr ** 2 * 1.9)
    bg_g = 0.033 + 0.078 * np.exp(-r_ul ** 2 * 1.3) + 0.044 * np.exp(-r_lr ** 2 * 1.8)
    bg_b = 0.078 + 0.168 * np.exp(-r_ul ** 2 * 1.2) + 0.078 * np.exp(-r_lr ** 2 * 1.6)

    # Subtle warm solar-dust glow radiating behind the central forged planet
    warm_halo = np.exp(-r_core ** 2 * 4.2)
    bg_r += 0.16 * warm_halo
    bg_g += 0.095 * warm_halo
    bg_b += 0.028 * warm_halo

    # Subtle diagonal Milky Way stardust veil along the orbital axis
    theta_veil = math.radians(-25.0)
    vx = xx * math.cos(theta_veil) + yy * math.sin(theta_veil)
    vy = -xx * math.sin(theta_veil) + yy * math.cos(theta_veil)
    veil = np.exp(-(vy / 0.34) ** 2) * np.exp(-(vx / 0.95) ** 2) * 0.055
    bg_r += veil * 0.92
    bg_g += veil * 0.78
    bg_b += veil * 0.52

    vignette = 1.0 - 0.32 * smoothstep(0.58, 1.18, r_core)
    rgb = np.stack([bg_r * vignette, bg_g * vignette, bg_b * vignette], axis=-1)

    # 3. Pinpoint-crisp jewel background stars (delicate & razor sharp, never blurry blobs)
    stars = [
        (-0.56, -0.50, 0.0085, 0.92, (1.00, 0.96, 0.88), True),
        (-0.28, -0.60, 0.0050, 0.55, (0.78, 0.90, 1.00), False),
        (0.56, 0.50, 0.0078, 0.78, (0.64, 0.94, 0.96), True),
        (-0.54, 0.46, 0.0055, 0.52, (0.98, 0.88, 0.72), False),
        (0.10, -0.62, 0.0045, 0.44, (0.92, 0.95, 1.00), False),
        (0.64, 0.12, 0.0048, 0.40, (1.00, 0.90, 0.72), False),
    ]
    for sx_p, sy_p, sr, sb, scol, has_cross in stars:
        dx = xx - sx_p
        dy = yy - sy_p
        d = np.sqrt(dx ** 2 + dy ** 2)
        core = np.exp(-(d / sr) ** 2)
        halo = 0.22 * np.exp(-(d / (sr * 3.4)) ** 2)
        val = (core + halo) * sb
        if has_cross:
            # Whisper-fine diamond cross glint
            cross_h = np.exp(-(np.abs(dy) / (sr * 0.42)) ** 2) * np.exp(-(np.abs(dx) / (sr * 4.2)) ** 2)
            cross_v = np.exp(-(np.abs(dx) / (sr * 0.42)) ** 2) * np.exp(-(np.abs(dy) / (sr * 4.2)) ** 2)
            val += (cross_h + cross_v) * sb * 0.55
        for c in range(3):
            rgb[..., c] += val * scol[c]

    # 4. Sweeping 3D Tilted Orbital Ring (-26 deg)
    theta = math.radians(-26.0)
    ct, st = math.cos(theta), math.sin(theta)
    ox = xx * ct + yy * st
    oy = -xx * st + yy * ct

    rx = 0.65 if not full_bleed else 0.555
    ry = 0.232 if not full_bleed else 0.198
    ex = ox / rx
    ey = oy / ry
    e_val = np.sqrt(ex ** 2 + ey ** 2) - 1.0
    grad = np.sqrt((ex / rx) ** 2 + (ey / ry) ** 2) + 1e-6
    d_ellipse = np.abs(e_val) / grad

    # Perspective thickness taper: sleek in back, confident & sculptural in front
    front_factor = smoothstep(-ry * 0.92, ry * 0.92, oy)
    ring_half_w = 0.0115 + 0.0130 * front_factor
    aa_ring = 2.4 / size

    ring_core = 1.0 - smoothstep(ring_half_w * 0.52 - aa_ring, ring_half_w + aa_ring, d_ellipse)
    ring_inner_gleam = 1.0 - smoothstep(0.0, ring_half_w * 0.42, d_ellipse)
    ring_glow = np.exp(-(d_ellipse / (ring_half_w * 3.2)) ** 2)

    # Whisper-fine outer astronomical astrolabe hair-ring
    rx2, ry2 = rx * 1.125, ry * 1.155
    ex2, ey2 = ox / rx2, oy / ry2
    d_e2 = np.abs(np.sqrt(ex2 ** 2 + ey2 ** 2) - 1.0) / (np.sqrt((ex2 / rx2) ** 2 + (ey2 / ry2) ** 2) + 1e-6)
    ring2_alpha = (1.0 - smoothstep(0.0015, 0.0052, d_e2)) * (0.13 + 0.15 * front_factor)

    # Metallic champagne-gold gradient along orbit (luminous toward upper-right star & front sweep)
    ring_shine = 0.35 + 0.65 * smoothstep(-rx * 0.85, rx * 0.88, ox)
    ring_r = 0.78 + 0.22 * ring_shine + 0.10 * ring_inner_gleam
    ring_g = 0.56 + 0.31 * ring_shine + 0.14 * ring_inner_gleam
    ring_b = 0.24 + 0.30 * ring_shine + 0.22 * ring_inner_gleam

    is_back = 1.0 - smoothstep(-0.012, 0.012, oy)
    is_front = 1.0 - is_back

    # Back astrolabe hairline
    rgb[..., 0] = rgb[..., 0] * (1.0 - ring2_alpha * is_back) + 0.92 * ring2_alpha * is_back
    rgb[..., 1] = rgb[..., 1] * (1.0 - ring2_alpha * is_back) + 0.78 * ring2_alpha * is_back
    rgb[..., 2] = rgb[..., 2] * (1.0 - ring2_alpha * is_back) + 0.54 * ring2_alpha * is_back

    # Back orbital glow & metallic arc
    back_glow_a = ring_glow * is_back * 0.18
    rgb[..., 0] += back_glow_a * 0.92
    rgb[..., 1] += back_glow_a * 0.68
    rgb[..., 2] += back_glow_a * 0.32

    back_a = ring_core * is_back * 0.68
    rgb[..., 0] = rgb[..., 0] * (1.0 - back_a) + (ring_r * 0.78) * back_a
    rgb[..., 1] = rgb[..., 1] * (1.0 - back_a) + (ring_g * 0.76) * back_a
    rgb[..., 2] = rgb[..., 2] * (1.0 - back_a) + (ring_b * 0.82) * back_a

    # 5. Central Sculpted Satin-Gold Forged Celestial Sphere
    R = 0.335 if not full_bleed else 0.286
    dist_p = np.sqrt(xx ** 2 + yy ** 2)
    aa_p = 2.2 / size
    planet_mask = 1.0 - smoothstep(R - aa_p, R + aa_p, dist_p)

    # Subtle outer golden-amber corona hugging planet edge
    corona = np.exp(-((np.maximum(dist_p - R * 0.94, 0.0)) / (R * 0.32)) ** 2) * 0.34
    rgb[..., 0] += corona * 0.96
    rgb[..., 1] += corona * 0.70
    rgb[..., 2] += corona * 0.30

    # Sphere normals
    nx = np.clip(xx / R, -1.0, 1.0)
    ny = np.clip(yy / R, -1.0, 1.0)
    nz = np.sqrt(np.maximum(0.0, 1.0 - nx ** 2 - ny ** 2))

    # Warm directional key light (upper-left)
    lx, ly, lz = -0.56, -0.52, 0.64
    l_len = math.sqrt(lx * lx + ly * ly + lz * lz)
    lx, ly, lz = lx / l_len, ly / l_len, lz / l_len
    ndotl = np.clip(nx * lx + ny * ly + nz * lz, 0.0, 1.0)

    # Refined satin-gold specular (NO blown-out pure white blob — warm champagne velvet sheen!)
    hx, hy, hz = lx, ly, lz + 1.0
    h_len = math.sqrt(hx * hx + hy * hy + hz * hz)
    hx, hy, hz = hx / h_len, hy / h_len, hz / h_len
    ndoth = np.clip(nx * hx + ny * hy + nz * hz, 0.0, 1.0)
    spec_satin = (ndoth ** 7.5) * 0.24
    spec_crisp = (ndoth ** 28.0) * 0.22

    # Gentle celestial latitude sheen
    band = 0.5 + 0.5 * np.sin((ny * 3.2 - nx * 1.6) * 2.4)
    band_mod = 0.965 + 0.055 * band

    # Rich forged-gold color ramp: midnight-plum umbra -> antique copper -> molten gold -> warm champagne
    lit = smoothstep(0.0, 1.0, ndotl ** 0.82)
    p_r = (0.095 + 0.68 * smoothstep(0.02, 0.66, lit) + 0.20 * smoothstep(0.45, 1.0, lit)) * band_mod
    p_g = (0.072 + 0.39 * smoothstep(0.08, 0.74, lit) + 0.35 * smoothstep(0.42, 1.0, lit)) * band_mod
    p_b = (0.155 + 0.07 * smoothstep(0.18, 0.78, lit) + 0.34 * smoothstep(0.56, 1.0, lit)) * band_mod

    # Molten amber subsurface glow along the twilight terminator
    terminator = np.exp(-((ndotl - 0.16) / 0.16) ** 2) * 0.26
    p_r += terminator * 0.96
    p_g += terminator * 0.38
    p_b += terminator * 0.06

    # Warm champagne specular highlights (carefully capped below clipping)
    p_r += spec_satin * 1.00 + spec_crisp * 1.00
    p_g += spec_satin * 0.86 + spec_crisp * 0.93
    p_b += spec_satin * 0.55 + spec_crisp * 0.74

    # Crisp celestial cyan-sapphire Fresnel atmospheric rim light on the lower-right dark crescent
    fresnel = (1.0 - nz) ** 2.7
    rim_dir = smoothstep(-0.10, 0.82, nx * 0.72 + ny * 0.70)
    rim_glow = fresnel * rim_dir * 0.88
    p_r += rim_glow * 0.34
    p_g += rim_glow * 0.86
    p_b += rim_glow * 0.94

    # Subtle warm upper-left rim highlight for dimensional silhouette separation
    ul_rim = ((1.0 - nz) ** 3.2) * smoothstep(0.10, 0.90, -nx * 0.72 - ny * 0.70) * 0.32
    p_r += ul_rim * 1.00
    p_g += ul_rim * 0.90
    p_b += ul_rim * 0.68

    # Soft cast shadow from the front orbital ring onto the planet surface
    ring_shadow_d = np.abs(e_val + 0.062) / grad
    ring_shadow = (1.0 - smoothstep(0.0, 0.044, ring_shadow_d)) * is_front * 0.44
    p_r *= (1.0 - ring_shadow)
    p_g *= (1.0 - ring_shadow)
    p_b *= (1.0 - ring_shadow * 0.70)

    # Composite planet
    rgb[..., 0] = rgb[..., 0] * (1.0 - planet_mask) + np.clip(p_r, 0.0, 1.0) * planet_mask
    rgb[..., 1] = rgb[..., 1] * (1.0 - planet_mask) + np.clip(p_g, 0.0, 1.0) * planet_mask
    rgb[..., 2] = rgb[..., 2] * (1.0 - planet_mask) + np.clip(p_b, 0.0, 1.0) * planet_mask

    # 6. Front orbital arc & luminous sweep across planet
    rgb[..., 0] = rgb[..., 0] * (1.0 - ring2_alpha * is_front) + 0.96 * ring2_alpha * is_front
    rgb[..., 1] = rgb[..., 1] * (1.0 - ring2_alpha * is_front) + 0.84 * ring2_alpha * is_front
    rgb[..., 2] = rgb[..., 2] * (1.0 - ring2_alpha * is_front) + 0.58 * ring2_alpha * is_front

    front_glow_a = ring_glow * is_front * 0.32
    rgb[..., 0] += front_glow_a * 1.00
    rgb[..., 1] += front_glow_a * 0.78
    rgb[..., 2] += front_glow_a * 0.38

    front_a = ring_core * is_front * 0.98
    rgb[..., 0] = rgb[..., 0] * (1.0 - front_a) + np.clip(ring_r, 0.0, 1.0) * front_a
    rgb[..., 1] = rgb[..., 1] * (1.0 - front_a) + np.clip(ring_g, 0.0, 1.0) * front_a
    rgb[..., 2] = rgb[..., 2] * (1.0 - front_a) + np.clip(ring_b, 0.0, 1.0) * front_a

    # 7. Razor-crisp Jewel 4-Point Forged Star nestled on the upper-right orbital crest
    phi = math.radians(-22.0)
    sox = rx * math.cos(phi)
    soy = ry * math.sin(phi)
    star_x = sox * ct - soy * st
    star_y = sox * st + soy * ct

    dx_s = xx - star_x
    dy_s = yy - star_y
    r_s = np.sqrt(dx_s ** 2 + dy_s ** 2)

    # Golden halo around the forged star
    s_bloom = np.exp(-(r_s / 0.135) ** 2) * 0.58 + np.exp(-(r_s / 0.042) ** 2) * 0.82
    rgb[..., 0] += s_bloom * 1.00
    rgb[..., 1] += s_bloom * 0.85
    rgb[..., 2] += s_bloom * 0.48

    # Haute-horlogerie razor-faceted concave 4-point diamond star (exponent 0.39)
    star_size = 0.155 if not full_bleed else 0.135
    ax = np.abs(dx_s) / (star_size * 0.92)
    ay = np.abs(dy_s) / (star_size * 1.08)  # subtle vertical elegance
    astroid = (ax ** 0.39 + ay ** 0.39) ** (1.0 / 0.39)
    star_shape = 1.0 - smoothstep(0.86, 1.03, astroid)
    star_core = 1.0 - smoothstep(0.0, 0.48, astroid)

    # Subtle golden-ivory shading on star facets
    rgb[..., 0] = rgb[..., 0] * (1.0 - star_shape) + 1.00 * star_shape
    rgb[..., 1] = rgb[..., 1] * (1.0 - star_shape) + (0.93 + 0.07 * star_core) * star_shape
    rgb[..., 2] = rgb[..., 2] * (1.0 - star_shape) + (0.74 + 0.26 * star_core) * star_shape

    # 8. Delicate glass squircle rim bevel highlight
    if not full_bleed:
        diag = (-xx - yy) * 0.5
        rim_c_r = 0.96 * np.clip(diag + 0.5, 0.0, 1.0) + 0.40 * np.clip(-diag + 0.5, 0.0, 1.0)
        rim_c_g = 0.86 * np.clip(diag + 0.5, 0.0, 1.0) + 0.82 * np.clip(-diag + 0.5, 0.0, 1.0)
        rim_c_b = 0.64 * np.clip(diag + 0.5, 0.0, 1.0) + 0.92 * np.clip(-diag + 0.5, 0.0, 1.0)
        rgb[..., 0] = np.clip(rgb[..., 0] + border_ring * rim_c_r * 0.55, 0.0, 1.0)
        rgb[..., 1] = np.clip(rgb[..., 1] + border_ring * rim_c_g * 0.55, 0.0, 1.0)
        rgb[..., 2] = np.clip(rgb[..., 2] + border_ring * rim_c_b * 0.55, 0.0, 1.0)

    rgb = np.clip(rgb, 0.0, 1.0)
    rgba = np.zeros((size, size, 4), dtype=np.uint8)
    rgba[..., 0] = np.round(rgb[..., 0] * 255.0).astype(np.uint8)
    rgba[..., 1] = np.round(rgb[..., 1] * 255.0).astype(np.uint8)
    rgba[..., 2] = np.round(rgb[..., 2] * 255.0).astype(np.uint8)
    rgba[..., 3] = np.round(np.clip(mask, 0.0, 1.0) * 255.0).astype(np.uint8)
    return Image.fromarray(rgba, mode="RGBA")


def main():
    os.makedirs(DESKTOP_BUILD, exist_ok=True)
    print("Rendering refined 1024x1024 master desktop icon...")
    master = render_orbit_icon(1024, full_bleed=False)

    png512 = master.resize((512, 512), Image.Resampling.LANCZOS)
    png_path = os.path.join(DESKTOP_BUILD, "icon.png")
    png512.save(png_path, "PNG")

    ico_path = os.path.join(DESKTOP_BUILD, "icon.ico")
    png512.save(
        ico_path,
        format="ICO",
        sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (24, 24), (16, 16)],
    )
    print(f"Saved: {png_path} ({os.path.getsize(png_path)} bytes)")
    print(f"Saved: {ico_path} ({os.path.getsize(ico_path)} bytes)")

    print("Rendering Android mipmap icons...")
    master_android = render_orbit_icon(1024, full_bleed=True)
    densities = {
        "mipmap-mdpi": 48,
        "mipmap-hdpi": 72,
        "mipmap-xhdpi": 96,
        "mipmap-xxhdpi": 144,
        "mipmap-xxxhdpi": 192,
    }
    for folder, px in densities.items():
        d_dir = os.path.join(ANDROID_RES, folder)
        os.makedirs(d_dir, exist_ok=True)
        out_p = os.path.join(d_dir, "ic_orbit_launcher.png")
        master_android.resize((px, px), Image.Resampling.LANCZOS).save(out_p, "PNG")
    drawable_dir = os.path.join(ANDROID_RES, "drawable-nodpi")
    os.makedirs(drawable_dir, exist_ok=True)
    master_android.resize((432, 432), Image.Resampling.LANCZOS).save(
        os.path.join(drawable_dir, "ic_orbit_artwork.png"), "PNG"
    )
    print("Done.")


if __name__ == "__main__":
    main()
