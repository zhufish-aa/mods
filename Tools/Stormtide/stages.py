"""Play the long, two-transition fights using only player controls and two HP cuts."""
import argparse
import json
import os
import subprocess
from pathlib import Path

HERE = Path(__file__).resolve().parent
# Serial, second cut, duration, ticks per input, keyboard sequence (CourseNotes.cs).
# Keep the final hit in 14. This is the sequence actually filmed, not a no-hit test.
ROUTES = [
    (11, 712, 1492, 28, ".lLLlRQqqplP.lRR.lP.rrLLRllR.lLPrplLLLr.lPlPlllqrLR.qLpqLr"),
    (12, 819, 1656, 31, "r.qqrllLrlLlLrpQRrLrlrlrllLLQrqRlRrl.Lql.R.llLrLPqlLqRP"),
    (13, 814, 1639, 31, "lLllRqlRqlqqLRrllqrlRLll.rqRRrrLRlrrl.RPr.rlpRLl.lL.rlrRR"),
    (14, 915, 2115, 31, ".RlLQ.RrrrqPll.P.qLPrPqrqQLrlLLLrlLqr.rRlLPrpqRqqrlqRqL.lqPRLlLRRLQP"),
]


def check_crossing(path):
    """Check the actual Effekseer passes where the projectiles cross a well."""
    layers = {}
    for frame in json.loads(path.read_bytes())["frames"]:
        for event in frame:
            if event[1] == 'play':
                layers.setdefault(event[2], set()).add(event[3])
    # BehindProjectiles contains the water. FrontProjectiles is still
    # below the character, so a shot can never paint over their sprite.
    for project, expected in (('Plumb', 2), ('Nacre', 3), ('Stalactite', 3)):
        actual = layers.get('Stormtide/' + project)
        if actual != {expected}:
            raise RuntimeError(f'{path}: {project} drew in {actual}, expected pass {expected}')


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('profile', type=Path, help='Disposable capture or playback directory')
    cli.add_argument('--compare', type=Path, help='Compare STORM_GAME with an existing recorded profile')
    args = cli.parse_args()
    dst = args.profile.resolve()
    if args.compare and args.compare.resolve() == dst:
        cli.error('Use another directory for the production replay')
    for i, (boss, finale, length, block, keys) in enumerate(ROUTES):
        capture = not args.compare
        env = {k: v for k, v in os.environ.items() if not k.startswith('STORM_')
               or k in ('STORM_GAME', 'STORM_PORT', 'STORM_ASSETS', 'STORM_TIMEOUT')}
        env.update(STORM_TEST=str(dst), STORM_LIST=str(boss), STORM_SHIFT='91',
                   STORM_FINALE=str(finale), STORM_LENGTH=str(length), STORM_BLOCK=str(block),
                   STORM_KEYS=keys, STORM_ROLL='7214', STORM_STEPS='23', STORM_WHEN='136',
                   STORM_CHOICE='1', STORM_DIFFICULTY='0', STORM_WIDE='1',
                   REUSE_TRACE=str(int(i > 0)), REUSE_CHECK=str(int(i > 0)))
        cmd = ['bash', HERE/'capture.sh', 'film'] if capture else ['bash', HERE/'check.sh', 'track']
        subprocess.run(cmd, env=env, check=True)
        if capture and boss == 11:
            check_crossing(dst / 'build/fx/w11.json')
        if not capture:
            for ext in ('csv', 'hurt', 'boxes'):
                path = Path('build/fx') / f'w{boss}.{ext}'
                if (args.compare/path).read_bytes() != (dst/path).read_bytes():
                    raise RuntimeError(f'Playback diverged at {path}')
            print(f'Matched {length} ticks for {boss}', flush=True)


if __name__ == '__main__':
    main()
