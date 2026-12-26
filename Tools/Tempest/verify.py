"""Check sound and effect timing on fixed-distance CloudStage takes."""
import argparse
import json
from pathlib import Path

# Times in game ticks. These belong to the capture world's stationary target.
contacts = {
    33: ('Scoria', [16, 36, 62]),
    48: ('Riposte', [8, 25, 50, 67, 92, 109]),
    32: ('Venom', [11, 47, 83]),
    39: ('Gust', [5, 14, 28, 37, 51, 60]),
    23: ('Splinterice', [7, 13, 19, 30, 36, 42, 53, 59, 65]),
}
hits = {fx for fx, _ in contacts.values()}


def verify_range(folder):
    """Check the 60 Hz two-target take and the step back during the first wave."""
    frames = json.loads((folder / 'w33.json').read_text())['frames']
    waves = {'Sunrise': 8, 'Brand': 29, 'Landslide': 54}
    ids, starts, origins = {}, {}, {}
    sound, impact = [], []
    for t, frame in enumerate(frames):
        for actor, kind, *args in frame:
            if kind == 'play':
                name = args[0].split('/')[-1]
                ids[actor] = name
                if name in waves:
                    starts[name] = t
                elif name == 'Scoria':
                    impact.append(t)
            elif kind == 'sound' and args[0] == 'Scoria':
                sound.append(t)
            elif kind == 'position' and t >= 8 and actor in ids:
                origins.setdefault(ids[actor], set()).add(tuple(args))
    if starts != waves or sound != impact or impact != [7, 27, 29, 45, 54, 74]:
        raise ValueError(f'Wave timing changed {starts} {sound} {impact}')
    if len(origins['Dragcut']) < 2 or any(len(origins[name]) != 1 for name in waves):
        raise ValueError('Expected a moving hand and three world-space launch points')
    print(f'w33  10 and 68 tiles  {len(impact)} contacts  detached waves')


def verify(folder, miss):
    for key, (name, ticks) in contacts.items():
        frames = json.loads((folder / f'w{key}.json').read_text())['frames']
        expected = [] if miss else [(t, name) for t in ticks]
        visuals, sounds, swings = [], [], []
        for t, frame in enumerate(frames):
            for _, kind, *args in frame:
                if kind == 'play' and args[0].startswith('Tempest/') and args[0].split('/')[-1] in hits:
                    visuals.append((t, args[0].split('/')[-1]))
                if kind == 'sound':
                    sound = args[0]
                    if sound in hits:
                        sounds.append((t, sound))
                    else:
                        swings.append(sound)
        if visuals != expected or sounds != expected or not swings:
            raise ValueError(f'w{key} expected {expected}, got {visuals}, {sounds}, {swings}')
        print(f'w{key}  {len(sounds)} contacts  {len(swings)} cast sounds')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument('--range', action='store_true', help='Check w33 detail mode with two targets')
    modes.add_argument('--miss', action='store_true', help='Expect no hits in a reverse-aim recording')
    parser.add_argument('folder', nargs='?', type=Path,
                        default=Path(__file__).resolve().parents[2] / 'Aftertides-Studio/build/fx')
    args = parser.parse_args()
    if args.range:
        verify_range(args.folder)
    else:
        verify(args.folder, args.miss)
