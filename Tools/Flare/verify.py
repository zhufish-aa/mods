"""Check sound and effect timing on fixed-distance CloudStage takes."""
import argparse
import json
from pathlib import Path

# Times in game ticks. These belong to the capture world's stationary target.
contacts = {
    73: ('Nick', [9, 13, 30, 34, 51, 55, 79, 81]),
    26: ('Wildfire', [6, 25, 44]),
    71: ('Sunburst', [5, 9, 13, 23, 27, 31, 41, 45, 49]),
    16: ('Jadebreak', [16, 52, 88]),
    56: ('Ampere', [11, 25, 54, 68, 97, 111]),
}
hits = {fx for fx, _ in contacts.values()}
casts = {
    73: {'Silkdraw', 'Shear', 'Foambreak', 'Lever', 'Downstroke'},
    26: {'Breechlock', 'Muzzle'},
    71: {'Canticle', 'Sunray', 'Dayfire'},
    16: {'Lioncall', 'Lioncoil', 'Lionfall'},
    56: {'Surgecall', 'Livewire'},
}


def verify(folder, miss):
    for key, (name, ticks) in contacts.items():
        frames = json.loads((folder / f'w{key}.json').read_text())['frames']
        expected = [] if miss else [(t, name) for t in ticks]
        visuals, sounds, swings = [], [], []
        for t, frame in enumerate(frames):
            for _, kind, *args in frame:
                if kind == 'play' and args[0].startswith('Flare/') and args[0].split('/')[-1] in hits:
                    visuals.append((t, args[0].split('/')[-1]))
                if kind == 'sound':
                    sound = args[0]
                    if sound in hits:
                        sounds.append((t, sound))
                    else:
                        swings.append(sound)
        # The paw first touches the outside of this dummy. Centering the
        # particles on the NPC loses that contact even if the tick is correct.
        if key == 16 and not miss:
            for t in ticks:
                events = frames[t]
                positions = {i: args for i, kind, *args in events if kind == 'position'}
                actors = {args[0]: i for frame in frames[:t + 1] for i, kind, *args in frame
                          if kind == 'play'}
                px, py = positions[actors['Flare/Pounce']]
                x, y = positions[actors['Flare/Jadebreak']]
                if not (-16 < x - px < -11 and 39 < y - py < 43):
                    raise ValueError(f'Jade shards detached from the paw at tick {t}')
        calls = {16: {'Lioncall'}, 56: {'Surgecall'}} if miss else {}
        if visuals != expected or sounds != expected or set(swings) != calls.get(key, casts[key]):
            raise ValueError(f'w{key} expected {expected}, got {visuals}, {sounds}, {swings}')
        print(f'w{key}  {len(sounds)} contacts  {len(swings)} cast sounds')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--miss', action='store_true', help='Expect no hits in a reverse-aim recording')
    parser.add_argument('folder', nargs='?', type=Path,
                        default=Path(__file__).resolve().parents[2] / 'Aftertides-Studio/build/fx')
    args = parser.parse_args()
    verify(args.folder, args.miss)
