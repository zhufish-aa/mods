"""Check sound and effect timing on fixed-distance CloudStage takes."""
import argparse
import json
from pathlib import Path

# Times in game ticks. These belong to the capture world's stationary target.
contacts = {
    45: ('Clang', [9, 14, 33, 38, 57, 62]),
    68: ('Talon', [9, 23, 44, 58, 79, 93]),
    57: ('Drain', [5, 25, 43, 71]),
    65: ('Rayburst', [7, 22, 44]),
    55: ('Stardrop', [8, 26, 44]),
}
hits = {fx for fx, _ in contacts.values()}


def verify(folder, miss):
    for key, (name, ticks) in contacts.items():
        frames = json.loads((folder / f'w{key}.json').read_text())['frames']
        expected = [] if miss else [(t, name) for t in ticks]
        visuals, sounds, swings = [], [], []
        for t, frame in enumerate(frames):
            for _, kind, *args in frame:
                if kind == 'play' and args[0].startswith('Breakers/') and args[0][9:] in hits:
                    visuals.append((t, args[0][9:]))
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
    parser.add_argument('--miss', action='store_true', help='Expect no hits in a reverse-aim recording')
    parser.add_argument('folder', nargs='?', type=Path,
                        default=Path(__file__).resolve().parents[2] / 'Aftertides-Studio/build/fx')
    args = parser.parse_args()
    verify(args.folder, args.miss)
