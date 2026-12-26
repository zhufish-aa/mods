"""Check sound and effect timing on fixed-distance CloudStage takes."""
import argparse
import json
from pathlib import Path

# Times in game ticks. These belong to the capture world's stationary target.
contacts = {
    41: ('Bloodsteel', [5, 26, 49, 76]),
    29: ('Splinter', [6, 13, 32, 39, 58, 65, 84, 91]),
    47: ('ArcBurn', [5, 27, 49, 84]),
    78: ('Spall', [12, 17, 26, 31, 40, 45, 82, 87]),
    14: ('Rimebreak', [7, 28, 49]),
}
hits = {fx for fx, _ in contacts.values()}


def verify(folder, miss):
    for key, (name, ticks) in contacts.items():
        frames = json.loads((folder / f'w{key}.json').read_text())['frames']
        expected = [] if miss else [(t, name) for t in ticks]
        visuals, sounds, swings = [], [], []
        for t, frame in enumerate(frames):
            for _, kind, *args in frame:
                if kind == 'play' and args[0].startswith('Rush/') and args[0][5:] in hits:
                    visuals.append((t, args[0][5:]))
                if kind == 'sound':
                    sound = args[0]
                    if sound in hits or sound == 'Sunder':
                        sounds.append((t, sound))
                    else:
                        swings.append(sound)
        audio = [(t, 'Sunder' if key == 41 and t == 49 else fx) for t, fx in expected]
        if visuals != expected or sounds != audio or not swings:
            raise ValueError(f'w{key} expected {expected}, got {visuals}, {sounds}, {swings}')
        print(f'w{key}  {len(sounds)} contacts  {len(swings)} cast sounds')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--miss', action='store_true', help='Expect no hits in a reverse-aim recording')
    parser.add_argument('folder', nargs='?', type=Path,
                        default=Path(__file__).resolve().parents[2] / 'Aftertides-Studio/build/fx')
    args = parser.parse_args()
    verify(args.folder, args.miss)
