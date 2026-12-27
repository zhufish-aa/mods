"""Replay Master evasion routes through a disposable tModLoader profile.
One symbol per input block. See Checks/CourseNotes.cs for controls.
"""
import argparse
import csv
import json
import os
from pathlib import Path
import shutil
import subprocess

ROOT = Path(__file__).resolve().parent
# First four are the four full-length films (first tick is 0).
TAKES = (
    (11, "QAApf.uAlQ.UPrpluuuL", 799),
    (12, "QsAApfArsPqlRfpRDAsr.qLsL", 956),
    (13, "PsqDQspUrDPPpRQsDspsflRff", 954),
    (14, "PAsRpUqRffQsRQrrfPrrfsLU..fffU", 1150),
)
MIRRORS = ((11, "UlfRQpQQfqDffPU.lDLr"), (12, "uRu.lDALlpuqrp..APupRUuDQ"))
# Late Hardmode. The phase-specific checker requires the aerial variants
# of the shaft, the tail volley and the downpour to actually trigger.
WINGS = (
    (9, "A.sU.APP.PRP..lDrqDDfplp", 781),
    (10, "LAprPEqERElllE.ApEALl", 689),
)
BLOCK = "..EqAqRQAfLDAsqqRRAqlRpDrqfAUrRQQfrD"
# Layout, actor, ticks per key, delay, inputs, final tick (inclusive).
ARENAS = (
    (1, 11, 30, 117, ".pEARfDsqqRqErrffs...Rl", 799),
    (1, 12, 30, 117, "srsLrrUDLflffQf..qQ.UsEflqPp", 944),
    (1, 13, 30, 117, "fRPAlsqqEEpqpUAfrr.U.frprfD", 925),
    (1, 14, 30, 117, "qAqRQRlfPslpqDfrfUfEqlrfEllpqAsDfrq", 1143),
    (2, 11, 32, 38, "rAPf.ADfUssqRRsqfL.r.UspE", 808),
    (2, 12, 32, 38, "ffUsUrfsQqrLEErrEsqffpE.qqqfD", 953),
    (2, 13, 32, 38, "UlfqsLQrLfllLLfRfUsUsllAsssP", 929),
    (2, 14, 32, 38, "PAsRpr.R.qPrrlLqALssq.P.psfQprfrLlE", 1142),
)


def wings(capture, source):
    for boss, keys, frames in WINGS:
        opts = dict(PROGRESSION=1, PHASE=1, BLOCK=28, WHEN=118)
        if capture:
            if capture != boss:
                continue
            opts.update(CAMERA=1, LENGTH=frames, STEPS=23, WIDE=1)
        if source:
            opts["MATCH"] = source.resolve(strict=True)
        yield boss, keys, opts


def runs(capture, source, intercept=False, match_block=None, arenas=False):
    if arenas:
        for layout, actor, span, delay, keys, _ in ARENAS:
            yield actor, keys, dict(ARENA=layout, BLOCK=span, WHEN=delay)
        return
    if intercept:
        # Same 375 ticks, kit, camera and phase as the opening of take 14.
        # Only the input blocks differ. Keep through the last possible
        # reply even though a successful block starts the next move early.
        yield 14, BLOCK, dict(CAMERA=1, LENGTH=375, STEPS=23, WIDE=1, BLOCK=26, WHEN=167)
        return
    if match_block:
        check_interception(match_block)
        yield 14, BLOCK, dict(BOTH=1, MATCH=match_block.resolve(strict=True), MATCH_TICKS=375, BLOCK=26, WHEN=167)
        return
    for boss, keys, frames in TAKES:
        if capture:
            if boss == capture:
                yield boss, keys, dict(CAMERA=1, LENGTH=frames, STEPS=23, WIDE=1)
        else:
            options = dict(BOTH=int(boss >= 13))
            if source:
                options["MATCH"] = source.resolve(strict=True)
            yield boss, keys, options
    if not capture:
        for boss, keys in MIRRORS:
            yield boss, keys, dict(SIDE=-1)
        yield 14, BLOCK, dict(BOTH=1, SLIP=1, BLOCK=26, WHEN=167)


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("profile", type=Path, help="A new folder for this run")
    task = cli.add_mutually_exclusive_group()
    task.add_argument("--match", type=Path, help="Directory with w11..14 .csv .boxes .hurt")
    task.add_argument("--capture", type=int, choices=range(11, 15), help="Record a new take")
    task.add_argument("--intercept", action="store_true", help="Record the alternative floating-pipe interception for 14")
    task.add_argument("--match-block", type=Path, help="Verify the recorded interception, then finish both loops")
    task.add_argument("--arenas", action="store_true", help="Run the five-platform and open-sky Master routes")
    task.add_argument("--wings", action="store_true", help="Run 9 and 10 on finite flight, second phase")
    task.add_argument("--capture-wing", type=int, choices=(9, 10), help="Record one finite-flight route")
    task.add_argument("--match-wings", type=Path, help="Directory with w9 and w10 .csv .boxes .hurt")
    cli.add_argument("--world", type=Path, help="Copy an existing Jetty-Dawn test world pair from here")
    args = cli.parse_args()
    profile = args.profile.resolve()
    profile.mkdir(parents=True, exist_ok=False)
    (profile / "storm.profile").touch()
    if args.world:
        worlds = profile / "build/save/Worlds"
        worlds.mkdir(parents=True)
        for ext in ("wld", "twld"):
            file = "Jetty-Dawn." + ext
            shutil.copyfile(args.world / file, worlds / file)
    # A single actor per invocation prevents leftovers from a previous
    # attempt from changing a dash or target acquisition. Reuse only
    # the checker compiled on the first pass of this specific run.
    env = {key: value for key, value in os.environ.items() if not key.startswith("STORM_")
           or key in {"STORM_PORT", "STORM_GAME", "STORM_ASSETS", "STORM_TIMEOUT"}}
    env.update(STORM_TEST=str(profile), STORM_DIFFICULTY="2", STORM_PHASE="2",
               STORM_PILOT="2", STORM_KIT="1", STORM_REPLAY="1", STORM_BLOCK="34", STORM_WHEN="136")
    recording = args.capture or args.intercept or args.capture_wing
    progression = args.wings or args.match_wings or args.capture_wing
    if progression:
        trials = wings(args.capture_wing, args.match_wings)
    else:
        trials = runs(args.capture, args.match, args.intercept, args.match_block, args.arenas)
    for idx, (boss, keys, options) in enumerate(trials):
        settings = dict(env, STORM_LIST=str(boss), STORM_KEYS=keys, REUSE_CHECK=str(int(idx != 0)))
        settings.update({"STORM_" + k: str(v) for k, v in options.items()})
        command = ["bash", ROOT/"check.sh", "flight"]
        if recording:
            command = ["bash", ROOT/"capture.sh", "film"]
        subprocess.run(command, check=True, env=settings)
        log = profile / "build/record.log"
        rows = log.read_text().splitlines()
        save = profile / f"run-{idx + 1:02}-{boss}.log"
        shutil.copyfile(log, save)
        if recording:
            if not any(line.startswith(f"Recorded {boss} HP ") and line.endswith(", 0 injuries.") for line in rows):
                raise ValueError(f"Clean take failed for {boss}")
            if args.intercept:
                check_interception(profile / "build/fx")
        else:
            reruns = [line.split() for line in rows if line.startswith("Rerun ")]
            cases = (2 if options.get("BOTH") else 1) * (2 * options.get("SLIP", 0) + 1)
            if len(reruns) != cases or not all(row[5] == "True" for row in reruns):
                raise ValueError(f"Lost a route or timing variant: {save}")
            if args.arenas:
                layout, _, _, _, _, end_tick = ARENAS[idx]
                if not any(line.startswith(f"Arena {layout} ") for line in rows):
                    raise ValueError(f"Wrong terrain for {boss}: {save}")
                if int(reruns[0][6]) != end_tick:
                    raise ValueError(f"Attack timing changed for {boss}: {save}")
            if progression and int(reruns[0][6]) != WINGS[idx][2] - 1:
                raise ValueError(f"Finite-flight timing changed for {boss}: {save}")
            if "MATCH" in options and not any(line.startswith(f"Match {boss} ") for line in rows):
                raise ValueError(f"Reference comparison missing for {boss}")


def check_interception(folder):
    with (folder / "w14.csv").open() as f:
        rows = list(csv.DictReader(f))
    frames = json.loads((folder / "w14.json").read_text())["frames"]
    boxes = json.loads((folder / "w14.boxes").read_text())
    if len(rows) != 375 or len(frames) != len(rows):
        raise ValueError("Incomplete opening comparison")
    if json.loads((folder / "w14.hurt").read_text()) or len(boxes) != len(rows):
        raise ValueError("Expected a complete, unhurt interception")
    active = [i for i, group in enumerate(boxes[:325]) if any(r[0] == 3 for r in group)]
    if active != list(range(256, 260)) or any(int(r["shots"]) for r in rows[263:325]):
        raise ValueError("Unexpected attack or reply after a successful interception")
    split = [(i, event[2]) for i, frame in enumerate(frames) for event in frame
             if event[1] == "sound" and event[2] in (
                 "Stormtide/BoltLock", "Stormtide/FireValve", "Stormtide/SplitPipe",
                 "Stormtide/SpitValve", "Stormtide/SpitHorn")]
    if split != [(235, "Stormtide/BoltLock"), (256, "Stormtide/FireValve"), (258, "Stormtide/SplitPipe")]:
        raise ValueError(f"Wrong cannon response: {split}")
    if not (rows[256]["phase"] == "2" and rows[324]["move"] == "1" and rows[325]["move"] == "2"):
        raise ValueError("Expected the shortened recovery in the last phase")


if __name__ == "__main__":
    main()
