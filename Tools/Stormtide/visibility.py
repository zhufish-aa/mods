"""Locate possible occlusions in a rendered Stormtide take.

Checks the decoded video at confirmed projectile locations. This is a
review aid, not a brightness requirement or a substitute for playback.
"""
import argparse
import csv
import json
from pathlib import Path
import re
import subprocess

import numpy as np


# Moving StormRound and TimeGrain materials. Do not treat a column, a
# melee joint or the stationary, safe state of a scale as a bullet.
MATERIALS = {"Stormtide/" + word for word in (
    "Breakwater Seed Gilt Draft Frit Fireclay Coal Harrow Rime Knuckle "
    "Grape HotShell Pollen Fleck Needlefish Undertow Nacre Stalactite "
    "Clinker Match Kindle Fry Reed Ruby Quartz Scaleglass Recede").split()}


def points(playing, frame, actions, w, h):
    positions = {}
    for handle, action, *args in actions:
        if action == "play":
            playing.pop(handle, None)
            if args[0] in MATERIALS:
                playing[handle] = (args[0].split("/")[-1], frame)
        if handle not in playing:
            continue
        if action == "position":
            # Trace coordinates are relative to the optical centre, Y up.
            positions[handle] = (w * .5 + args[0], h * .5 - args[1])
        elif action == "stop":
            playing.pop(handle)
            positions.pop(handle, None)
    return positions


def pairs(positions, frame):
    boxes = np.asarray([r for r in frame if r[0] == 3])
    if not positions or not len(boxes):
        return
    ids = list(positions)
    xy = np.asarray([positions[k] for k in ids])
    centres = boxes[:, 1:3] + .5 * boxes[:, 3:]
    # Integer sampling of a projectile's top left can truncate <1 pixel
    # on each axis. Ignore unarmed particle heads, e.g. during a warning.
    dist = np.abs(xy[:, None, :] - centres[None, :, :]).max(axis=2)
    used, taken = set(), set()
    for d, i, j in sorted((dist[i, j], i, j) for i, j in zip(*np.where(dist < 1.01))):
        if i in used or j in taken:
            continue
        used.add(i)
        taken.add(j)
        yield ids[i], boxes[j], d


def measurements(movie):
    movie = movie.resolve(strict=True)
    if not re.fullmatch(r"w\d+\.mp4", movie.name) or movie.parents[1].name != "review":
        raise ValueError("Use a take in PROFILE/review/MODE/wN.mp4")
    trace = movie.parents[2] / "build/fx"
    data = json.loads((trace/(movie.stem + ".json")).read_text())
    frames = json.loads((trace/(movie.stem + ".boxes")).read_text())
    w, h = data["width"], data["height"]
    size = w * h * 3 // 2
    playing = {}
    # Read the original 8-bit Y plane. One corresponds to one decoded
    # presentation frame, with no scaling, overlays or seek rounding.
    command = ["ffmpeg", "-nostdin", "-v", "error", "-threads", "1", "-i", str(movie),
               "-an", "-fps_mode", "passthrough", "-pix_fmt", "yuv420p", "-threads", "1",
               "-f", "rawvideo", "-"]
    with subprocess.Popen(command, stdout=subprocess.PIPE) as decoder:
        for t, (events, frame) in enumerate(zip(data["frames"], frames, strict=True)):
            chunk = decoder.stdout.read(size)
            if len(chunk) != size:
                raise ValueError(f"Incomplete video at tick {t}")
            y_plane = np.frombuffer(chunk, dtype=np.uint8, count=w*h).reshape((h, w))
            xy = points(playing, t, events, w, h)
            for handle, shot, distance in pairs(xy, frame):
                x, y = map(round, xy[handle])
                if min(x, y, w-x-1, h-y-1) < 14:
                    continue
                effect, start = playing[handle]
                r = min(13, max(6, int(shot[3]*.5) + 2))
                box = y_plane[y-r:y+r+1, x-r:x+r+1]
                # A single bright pixel can be a compression artefact.
                level = int(np.partition(box.ravel(), -9)[-9:].mean())
                covered = any(a <= x < a+dx and b <= y < b+dy
                              for k, a, b, dx, dy in frame if k in (0, 1, 2))
                yield (effect, t, x, y, handle, t-start, round(float(distance), 4),
                       level, level - int(np.median(box)), int(covered))
        if decoder.stdout.read(1) or decoder.wait():
            raise ValueError("Video length or decode error")


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("movie", type=Path)
    cli.add_argument("--csv", type=Path, help="Save all interior samples")
    cli.add_argument("--limit", type=int, default=108, help="List dim frames to examine manually")
    args = cli.parse_args()
    rows = list(measurements(args.movie))
    if args.csv:
        with args.csv.open("x", newline="") as stream:
            writer = csv.writer(stream)
            writer.writerow(("material", "tick", "x", "y", "handle", "age", "offset",
                             "top9", "localDifference", "actorOverlap"))
            writer.writerows(rows)
    for key in sorted({r[0] for r in rows}):
        subset = [r for r in rows if r[0] == key]
        weak = [r[1] for r in subset if r[7] < args.limit and not r[-1]]
        print(key, len(subset), "samples,", len(weak), "to inspect", sorted(set(weak))[:20])
    if not rows:
        print("No moving projectile samples in the interior of this take.")


if __name__ == "__main__":
    main()
