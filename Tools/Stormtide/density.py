"""Summarise Stormtide's fixed-scale player viewport with no video tracking.

Each row is one world tick after the 73-tick lead-in. Count a projectile
once by its centre, including moving ground rounds. A column, boss, jaw or
waiting/reversing grain with no active hitbox does not count. "Opposed" means
at least one 96 px band contains armed shots on BOTH sides of the player.
"""
import argparse
import collections
import re
from pathlib import Path

import numpy as np

COLUMNS = "elapsed,action,shots,rows,left,right,opposed,extent,close,new,spawnHits"
CURRENT = COLUMNS + ",warned,newMuzzleHits"


def read_sheet(path):
    with path.open() as stream:
        header = stream.readline().strip()
        if header not in (COLUMNS, CURRENT):
            raise ValueError(f"Unrecognised airspace log {path}")
        data = np.loadtxt(stream, dtype=np.int32, delimiter=",", ndmin=2)
    if data.shape[1] != len(header.split(",")) or not len(data):
        raise ValueError(f"Missing measurements in {path}")
    if (data[0, 0] != 73 or np.any(np.diff(data[:, 0]) != 1)
            or np.any(data < 0) or np.any(data[:, 2] != data[:, 4] + data[:, 5])
            or np.any(data[:, 6] > data[:, 3]) or np.any(data[:, 3] > 9)
            or np.any(data[:, 3] > data[:, 2]) or np.any(data[:, 8] > data[:, 2])
            or np.any(data[:, 10] > data[:, 9])):
        raise ValueError(f"Invalid frame order or projectile counts in {path}")
    if header == CURRENT:
        shots, overlaps, warned, fresh = data[:, 9:13].T
        if (np.any(warned > shots) or np.any(fresh > overlaps)
                or np.any(overlaps - fresh > warned) or np.any(fresh > shots - warned)):
            raise ValueError(f"Invalid muzzle counts in {path}")
    return data


def detail(frame):
    shots = frame[:, 2]
    def pct(mask):
        return 100 * np.mean(mask)
    fields = (f"{np.mean(shots):5.1f} /{int(np.quantile(shots, .9)):3} /{np.max(shots):3}   "
              f"{pct(frame[:, 3] >= 5):5.1f}% {pct(frame[:, 3] == 9):4.1f}%    "
              f"{pct(frame[:, 6] > 0):5.1f}%    {pct(frame[:, 8] > 0):5.1f}%    "
              f"{np.sum(frame[:, 9]):6} / {np.sum(frame[:, 10]):3}")
    if frame.shape[1] == 13:
        fields += f" / {np.sum(frame[:, 12]):3}"
    return fields


def check_safety(folder, by, logs):
    """Require the launch policy on the whole fixture.

    An empty sky can't exercise the ground fronts. Check that the platform
    fixture actually observed their inert and live segments on every route.
    The C# probe verifies CanDamage at each segment before viewport culling.
    """
    for (boss, phase), group in by.items():
        for (side, route), sheet in group.items():
            if sheet.shape[1] != 13:
                raise ValueError("Missing launch telemetry. Capture again with STORM_FIELD=1.")
            bad = np.flatnonzero(sheet[:, 12])
            if len(bad):
                raise ValueError(f"Unannounced contact in {folder.name} {boss}-{phase}-{side}-{route}"
                                 f" at tick {sheet[bad[0], 0]}")
    if (12, 0) not in by or not any(line.startswith("Arena 1 ") for line in logs):
        return
    expected = {(phase, side, route)
                for phase in range(3) for side in (1, -1) for route in range(8)}
    for line in logs:
        m = re.match(r"AirRoute 12 p(\d+) s(-?\d+) r(\d+) .* oil (\d+)/(\d+)/(\d+) ", line)
        if not m:
            continue
        phase, side, route, first, second, third = map(int, m.groups())
        key = (phase, side, route)
        if key not in expected or not first >= second >= third > 0:
            raise ValueError(f"Missing or inconsistent oil sample for {key} in {folder.name}")
        expected.remove(key)
    if expected:
        raise ValueError(f"Missing oil timing checks for {len(expected)} routes in {folder.name}")


def describe(folder, require_full=False, safety=False, suite="moon"):
    directory = folder / "build" / "airspace"
    by = collections.defaultdict(dict)
    for path in sorted(directory.glob("*.csv")):
        boss, phase, side, route = path.stem.split("-")
        sheet = by[int(boss), int(phase)]
        key = (side, int(route))
        if side not in ("L", "R") or key in sheet:
            raise ValueError(f"Bad flight route in {path}")
        sheet[key] = read_sheet(path)
    if not by:
        raise ValueError(f"No flight logs found in {directory}. Set STORM_FIELD=1.")
    if require_full or safety:
        # The first two groups use only gear attainable at that point.
        # No broom (route 4) in the finite-wing comparison.
        actors, phases, routes, ticks, prefix = {
            "pier": (range(1, 11), 2, range(4, 9), 1400, "Run "),
            "wings": (range(6, 11), 2, (0, 1, 2, 3, 5, 6, 7), 2160, "AirRoute "),
            "moon": (range(11, 15), 3, range(8), 2160, "AirRoute "),
        }[suite]
        files = {(i, p) for i in actors for p in range(phases)}
        required = {(side, r) for side in ("L", "R") for r in routes}
        if set(by) != files or any(set(group) != required for group in by.values()):
            raise ValueError(f"Incomplete {suite} test {folder}")
        logs = (folder / "build" / "record.log").read_text().strip().splitlines()
        runs = len(files) * len(required)
        if not logs or logs[-1] != "Finished" or sum(line.startswith(prefix) for line in logs) != runs:
            raise ValueError(f"Test did not finish {folder}")
        if any(len(rows) != ticks-73 for group in by.values() for rows in group.values()):
            raise ValueError(f"Expected {ticks} ticks, including the 73-tick lead-in")
        if safety:
            check_safety(folder, by, logs)
    print(folder.name, "  1536 x 864, 9 bands")
    print("file sets   avg /p90 /max   5+ rows   all   opposed  <120 px   launches / overlap / unwarned")
    for (actor, phase), group in sorted(by.items()):
        data = np.vstack(list(group.values()))
        print(f"{actor:02} p{phase} {len(group):2}  " + detail(data))
        if actor >= 11 and phase > 0:
            for i in sorted(set(data[:, 1].astype(int)) - {0}):
                subset = data[data[:, 1] == i]
                if len(subset):
                    print(f"    act {i} " + detail(subset))


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--complete", action="store_true", help="Require every actor, phase, side and route")
    cli.add_argument("--suite", choices=("moon", "pier", "wings"), default="moon",
                     help="Expected test matrix for --complete and --safety")
    cli.add_argument("--safety", action="store_true",
                     help="Also reject unannounced launch contacts and missing five-platform oil checks")
    cli.add_argument("profile", type=Path, nargs="+")
    args = cli.parse_args()
    for profile in args.profile:
        describe(profile, args.complete, args.safety, args.suite)
