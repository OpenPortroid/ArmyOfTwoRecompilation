"""Convert the native renderer's frame capture (capture/index.txt + *.raw,
written with --ao2_native_gpu_capture_frame=N) to PNG files.

Usage: python capture_to_png.py [capture_dir]
       python capture_to_png.py [capture_dir] --hdr-stats [--region X Y WIDTH HEIGHT]
Float formats are shown as-is clamped to [0, 1] and additionally tone-mapped
(x / (1 + x)) into *_tm.png; depth is normalized to its min..max range.
"""
import argparse
import os
import re

import numpy as np
from PIL import Image

# DXGI_FORMAT values -> (numpy dtype, channels, kind)
FORMATS = {
    2: (np.float32, 4, "float"),   # R32G32B32A32_FLOAT
    10: (np.float16, 4, "float"),  # R16G16B16A16_FLOAT
    11: (np.uint16, 4, "unorm"),   # R16G16B16A16_UNORM
    13: (np.int16, 4, "snorm"),    # R16G16B16A16_SNORM
    16: (np.float32, 2, "float"),  # R32G32_FLOAT
    24: (None, 4, "r10g10b10a2"),  # R10G10B10A2_UNORM
    28: (np.uint8, 4, "unorm"),    # R8G8B8A8_UNORM
    29: (np.uint8, 4, "unorm"),    # R8G8B8A8_UNORM_SRGB
    34: (np.float16, 2, "float"),  # R16G16_FLOAT
    35: (np.uint16, 2, "unorm"),   # R16G16_UNORM
    41: (np.float32, 1, "depth"),  # R32_FLOAT
    49: (np.uint8, 2, "unorm"),    # R8G8_UNORM
    54: (np.float16, 1, "float"),  # R16_FLOAT
    56: (np.uint16, 1, "unorm"),   # R16_UNORM
    61: (np.uint8, 1, "unorm"),    # R8_UNORM
    62: (np.uint8, 1, "stencil"),  # R8_UINT: stencil plane (0 black, others 0.3..1)
}


def to_rgb(img):
    if img.shape[2] == 1:
        img = np.repeat(img, 3, axis=2)
    elif img.shape[2] == 2:
        img = np.concatenate([img, np.zeros_like(img[:, :, :1])], axis=2)
    return img[:, :, :3]


def read_index(root):
    with open(os.path.join(root, "index.txt"), encoding="ascii") as index:
        for line_number, line in enumerate(index, 1):
            parts = line.split()
            if not parts:
                continue
            if len(parts) < 5:
                raise ValueError(f"Malformed capture index at line {line_number}")
            name = parts[0]
            width, height, pitch, fmt = map(int, parts[1:5])
            # Guest ARGB resolves can swap red and blue.
            swapped = len(parts) > 5 and parts[5] == "1"
            yield name, width, height, pitch, fmt, swapped


def read_rows(root, name, width, height, pitch, bytes_per_pixel):
    if width <= 0 or height <= 0 or pitch < width * bytes_per_pixel:
        raise ValueError(f"{name}: invalid capture dimensions or row pitch")
    raw = np.fromfile(os.path.join(root, name + ".raw"), dtype=np.uint8, count=pitch * height)
    if raw.size != pitch * height:
        raise ValueError(f"{name}: incomplete raw capture")
    return raw.reshape(height, pitch)


def read_hdr_image(root, entry, region):
    name, width, height, pitch, fmt, swapped = entry
    if fmt != 10:
        raise ValueError(f"{name}: expected FP16 scRGB, found DXGI format {fmt}")
    x, y, w, h = region or (0, 0, width, height)
    if min(x, y) < 0 or min(w, h) <= 0 or x + w > width or y + h > height:
        raise ValueError(f"Region must fit inside the {width}×{height} capture")
    rows = read_rows(root, name, width, height, pitch, 8)
    rgb = rows[y:y + h, x * 8:(x + w) * 8].copy().view("<f2").reshape(h, w, 4)[:, :, :3].astype(np.float32)
    if not np.isfinite(rgb).all():
        raise ValueError(f"{name}: non-finite RGB values in the selected region")
    return rgb[:, :, ::-1] if swapped else rgb


def report_hdr_stats(root, region):
    entries = list(read_index(root))
    presented = next((entry for entry in reversed(entries) if entry[0].endswith("_presented")), None)
    if presented is None:
        raise ValueError("No presented frame in the capture index")
    rgb = read_hdr_image(root, presented, region) * 80.0
    channels = rgb.max(axis=2)
    luminance = rgb @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)
    y, x = np.unravel_index(channels.argmax(), channels.shape)
    origin_x, origin_y = region[:2] if region else (0, 0)
    print(f"Peak channel: {channels[y, x]:.2f} nits at ({x + origin_x}, {y + origin_y})")
    p50, p95, p99 = np.percentile(luminance, [50, 95, 99])
    print(f"Scene luminance (nits): median {p50:.2f}, p95 {p95:.2f}, p99 {p99:.2f}, max {luminance.max():.2f}")

    trace_path = os.path.join(os.path.dirname(os.path.abspath(root)), "frame_trace.txt")
    if os.path.isfile(trace_path):
        with open(trace_path, encoding="ascii", errors="replace") as trace:
            trace_text = trace.read()
        settings = re.search(
            r"^HDR presentation: game ([\d.]+) nits peak ([\d.]+) nits strength ([\d.]+) grading (\w+)$",
            trace_text, re.MULTILINE,
        )
        if settings:
            white, peak, strength, grading = settings.groups()
            print(f"Trace settings: game brightness {white} nits, peak {peak} nits, strength {strength}, grading {grading}")
            for label, value in (("game brightness", white), ("peak setting", peak)):
                threshold = float(value)
                above = np.count_nonzero(channels > threshold + max(0.1, threshold / 1024))
                print(f"Pixels above {label}: {above:,} of {channels.size:,} ({100 * above / channels.size:.2f}%)")
            adaptation = re.search(
                r"^ +HDR eye adaptation: luminance (\S+) gain (\S+) scene scale (\S+) resolve bias (-?\d+)$",
                trace_text, re.MULTILINE,
            )
            if grading == "active" and adaptation:
                luminance, gain, scene_scale, bias = adaptation.groups()
                print(f"Game eye adaptation: luminance {luminance}, exposure gain {gain}, "
                      f"HDR scene scale {scene_scale} (resolve bias {bias})")

    reference = next((entry for entry in reversed(entries) if entry[0].endswith("_hdr_reference")), None)
    if reference is not None:
        if reference[1:3] != presented[1:3]:
            raise ValueError("Presented frame and HDR reference dimensions differ")
        base = read_hdr_image(root, reference, region) * 80.0
        gain = np.maximum((rgb - base).max(axis=2), 0.0)
        boosted = np.count_nonzero(gain > 1.0)
        print(f"Highlight gain over 1 nit: {boosted:,} of {gain.size:,} pixels ({100 * boosted / gain.size:.2f}%)")
        print(f"Greatest highlight gain: {gain.max():.2f} nits")


def write_pngs(root):
    for name, w, h, pitch, fmt, swapped in read_index(root):
        if fmt not in FORMATS:
            print(f"{name}: unsupported format {fmt}")
            continue
        dtype, channels, kind = FORMATS[fmt]
        bpp = 4 if kind == "r10g10b10a2" else np.dtype(dtype).itemsize * channels
        rows = read_rows(root, name, w, h, pitch, bpp)
        if kind == "r10g10b10a2":
            v = rows[:, : w * 4].copy().view(np.uint32).reshape(h, w)
            img = np.stack([(v >> s) & 0x3FF for s in (0, 10, 20)], axis=2).astype(np.float32) / 1023.0
        else:
            img = rows[:, : w * bpp].copy().view(dtype).reshape(h, w, channels).astype(np.float32)
            if kind == "unorm":
                img /= float(np.iinfo(dtype).max)
            elif kind == "stencil":
                img = np.where(img == 0, 0.0, 0.3 + 0.7 * img / 255.0)
            elif kind == "snorm":
                img /= 32767.0
        stats = f"min {img.min():.4g} max {img.max():.4g} mean {img.mean():.4g}"
        if kind == "depth":
            lo, hi = float(img.min()), float(img.max())
            img = (img - lo) / max(hi - lo, 1e-9)
        rgb = to_rgb(img)
        if swapped:
            rgb = rgb[:, :, ::-1]
        Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)).save(os.path.join(root, name + ".png"))
        if kind in ("float", "snorm"):
            tm = np.clip(rgb, 0, None)
            tm = tm / (1 + tm)
            Image.fromarray((tm * 255).astype(np.uint8)).save(os.path.join(root, name + "_tm.png"))
        print(f"{name}: {w}x{h} fmt {fmt} {stats}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture_dir", nargs="?", default="capture")
    parser.add_argument("--hdr-stats", action="store_true", help="report scRGB output in nits")
    parser.add_argument("--region", nargs=4, type=int, metavar=("X", "Y", "WIDTH", "HEIGHT"))
    args = parser.parse_args()
    if args.region and not args.hdr_stats:
        parser.error("--region is only used with --hdr-stats")
    try:
        if args.hdr_stats:
            report_hdr_stats(args.capture_dir, args.region)
        else:
            write_pngs(args.capture_dir)
    except (OSError, ValueError) as exc:
        parser.exit(1, f"{exc}\n")


if __name__ == "__main__":
    main()
