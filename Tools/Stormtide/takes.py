"""Rehearse the individual counterattacks and regular-speed encounters.

Use routes.py for the six no-hit flight paths and the final-phase cannon.
"""
import argparse
import csv
import json
import os
from pathlib import Path
import shutil
import subprocess


# Actor, length, input routine in Checks/Original.cs, starting phase.
# SHIFT changes health during a take. BREAK targets live escort hitboxes.
TAKES = {
    "01": (1, 845, 9, 0, dict(SHIFT=471)),
    "02": (2, 869, 1, 0, dict(SHIFT=469)),
    "03": (3, 1073, 10, 0, dict(SHIFT=556)),
    "04a": (4, 1059, 6, 0, dict(SHIFT=518, BREAK=1, WHEN=57)),
    "04b": (4, 828, 1, 1, {}),
    "05a": (5, 798, 12, 0, {}),
    "05b": (5, 415, 12, 1, dict(SIDE=-1, CHOICE=106)),
    "06a": (6, 693, 13, 0, dict(CHOICE=50)),
    "06b": (6, 727, 13, 1, dict(SIDE=-1, CHOICE=28)),
    "07a": (7, 819, 14, 0, dict(BREAK=1, HARPOON=1)),
    "07b": (7, 844, 14, 1, dict(SIDE=-1)),
    "08a": (8, 756, 15, 0, dict(CHOICE=-1, WHEN=59)),
    "08b": (8, 723, 15, 1, dict(SIDE=-1, CHOICE=3, WHEN=103)),
    "09": (9, 712, 16, 0, dict(CHOICE=1, WHEN=35)),
    "10": (10, 691, 17, 0, dict(CHOICE=1, WHEN=-2)),
    "11": (11, 665, 18, 0, dict(CHOICE=1, WHEN=12)),
    "12": (12, 940, 19, 2, dict(SIDE=-1, CHOICE=1, BAT=2, DELAY=3)),
    "13": (13, 838, 21, 0, dict(CHOICE=1, WHEN=-10, JUMP=11, WAIT=12)),
    "14a": (14, 286, 24, 1, dict(DIFFICULTY=2, CHOICE=1, WHEN=-16, JUMP=23)),
    "14b": (14, 882, 2, 0, dict(WIDE=1)),
}


def inspect(folder, name, ref=None):
    actor, ticks, _, phase, _ = TAKES[name]
    prefix = f"w{actor}"
    rows = list(csv.DictReader((folder / f"{prefix}.csv").read_text().splitlines()))
    hits = json.loads((folder / f"{prefix}.hurt").read_text())
    boxes = json.loads((folder / f"{prefix}.boxes").read_text())
    if (len(rows) != ticks or len(boxes) != ticks or int(rows[-1]["phase"]) < phase
            or any(i != int(r["tick"]) or int(r["health"]) <= 0 for i, r in enumerate(rows))
            or any(not frame or frame[0][0] != 0 for frame in boxes)):
        raise ValueError(f"Incomplete encounter in {folder}")
    if ref:
        # Repeat the production test with the same random seed. Comparing
        # the whole files catches shifted knockback and health changes too.
        for ext in ("csv", "hurt", "boxes"):
            item = f"{prefix}.{ext}"
            if (folder/item).read_bytes() != (ref/name/item).read_bytes():
                raise ValueError(f"Changed encounter {name}/{item}")
    print(name, ticks, "ticks, hit times", [row[0] for row in hits], flush=True)


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("profile", type=Path, help="New folder for the selected takes")
    task = cli.add_mutually_exclusive_group()
    task.add_argument("--capture", choices=TAKES, help="Film a single take with a separate trace build")
    task.add_argument("--match", type=Path, help="Compare against a previous production Tracks directory")
    cli.add_argument("--world", type=Path, help="Folder with the Jetty-Dawn test world pair")
    cli.add_argument("--only", choices=TAKES, action="append", help="Limit production checks to these takes")
    args = cli.parse_args()
    if args.only and args.capture:
        cli.error("Use --capture with one take or --only for production checks")
    root = Path(__file__).resolve().parent
    output = args.profile.resolve()
    output.mkdir(parents=True, exist_ok=False)
    base = {k: v for k, v in os.environ.items() if not k.startswith("STORM_")
            or k in {"STORM_PORT", "STORM_GAME", "STORM_ASSETS", "STORM_TIMEOUT"}}
    base.pop("REUSE_TRACE", None)
    compiled = {}
    for name in ([args.capture] if args.capture else args.only or TAKES):
        actor, ticks, steps, phase, extra = TAKES[name]
        profile = output / name
        profile.mkdir()
        (profile / "storm.profile").touch()
        save = profile / "build/save"
        if args.world:
            (save/"Worlds").mkdir(parents=True)
            for ext in ("wld", "twld"):
                file = f"Jetty-Dawn.{ext}"
                shutil.copyfile(args.world/file, save/"Worlds"/file)
        options = dict(TEST=profile, LIST=actor, LENGTH=ticks, PHASE=phase, STEPS=steps,
                       CAMERA=1, ROLL=7214, DIFFICULTY=0)
        options.update(extra)
        wide = options.get("WIDE", 0)
        checker = save/"Mods/HarbourCheck.tmod"
        if wide in compiled:
            checker.parent.mkdir(parents=True)
            shutil.copyfile(compiled[wide], checker)
        env = dict(base, REUSE_CHECK=str(int(wide in compiled)))
        env.update({"STORM_" + k: str(v) for k, v in options.items()})
        cmd = ["bash", root/"capture.sh", "film"] if args.capture else ["bash", root/"check.sh", "track"]
        subprocess.run(cmd, check=True, env=env)
        compiled[wide] = checker
        inspect(profile/"build/fx", name, args.match)


if __name__ == "__main__":
    main()
