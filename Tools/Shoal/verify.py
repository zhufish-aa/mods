"""Check sound and effect timing on fixed-distance CloudStage takes."""
import argparse
import json
from pathlib import Path

# Times in game ticks. These belong to the capture world's stationary target.
contacts = {
    7: ('AstralBurst', [10,14,36,40,62,66]),
    10: ('Barb', [10,31,52,73]),
    58: ('HotChip', [4,18,32,46]),
    64: ('Dew', [11,21,47,57,83,93]),
    80: ('Brine', [15,63,111]),
}
hits = {fx for fx, _ in contacts.values()}


def repeat(interval, count, *events):
    return [(t*interval+d, fx) for t in range(count) for d, fx in events]


attacks = {
    7: repeat(26, 3, (0,'Twinfall'),(7,'Starwake')),
    10: repeat(21, 4, (0,'Longspur'),(5,'Pinion')),
    58: repeat(14, 4, (0,'Redline'),(2,'Slug')),
    64: repeat(36, 4, (0,'Needlewing')),
    80: repeat(48, 4, (0,'Porpoise')),
}
casts = {
    7: repeat(26, 3, (0,'Polarize'),(5,'Leader'),(12,'Backstroke')),
    10: repeat(21, 4, (0,'Yewdraw'),(5,'Fletching')),
    58: repeat(14, 4, (0,'Ratchet'),(2,'Carbine'),(8,'Brassfall')),
    64: [(0,'Nectar')] + repeat(36, 4, (7,'Flit'),(19,'Flit'))[:-1],
    80: [(0,'Orcacall')] + repeat(48, 3, (11,'Upswell')),
}
idle = {64: repeat(32, 4, (0,'Hover')), 80: repeat(32, 5, (0,'Sounding'))}


def verify(folder, miss):
    for key, (name, ticks) in contacts.items():
        frames = json.loads((folder / f'w{key}.json').read_text())['frames']
        expected = [] if miss else [(t, name) for t in ticks]
        resting = miss and key in idle
        launch = casts[key][:1] if resting else casts[key]
        motion = idle[key] if resting else attacks[key]
        visuals, sounds, swings, played = [], [], [], []
        for t, frame in enumerate(frames):
            for _, kind, *args in frame:
                if kind == 'play':
                    fx = args[0].removeprefix('Shoal/')
                    (visuals if fx in hits else played).append((t, fx))
                if kind == 'sound':
                    (sounds if args[0] in hits else swings).append((t, args[0]))
        for actual, wanted in [(visuals,expected),(sounds,expected),(swings,launch),(played,motion)]:
            if actual != wanted:
                raise ValueError(f'w{key} expected {wanted}, got {actual}')
        print(f'w{key}  {len(sounds)} contacts  {len(swings)} cast sounds  {len(played)} attacks')


def verify_motion(folder):
    """CloudStage w7 with the player stepping back 5 px/tick during each cast."""
    frames = json.loads((folder / 'w7.json').read_text())['frames']
    for tick, name in attacks[7]:
        actor, = [a for a, op, *args in frames[tick] if op == 'play' and args[0] == 'Shoal/' + name]
        end = 12 if name == 'Twinfall' else 19
        path = [next(args[0] for a, op, *args in frame if a == actor and op == 'position')
                for frame in frames[tick:tick + end]]
        release = 5 if name == 'Twinfall' else 12
        expected = [path[0] - min(t, release)*5 for t in range(end)]
        if path != expected:
            raise ValueError(f'{name} expected {expected}, got {path}')
    print('w7  three detached bolts and three attached casts verified')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--moving', action='store_true', help='Check the w7 step-back take')
    parser.add_argument('--miss', action='store_true', help='Expect no hits in a reverse-aim recording')
    parser.add_argument('folder', nargs='?', type=Path,
                        default=Path(__file__).resolve().parents[2] / 'Aftertides-Studio/build/fx')
    args = parser.parse_args()
    if args.moving:
        verify_motion(args.folder)
    else:
        verify(args.folder, args.miss)
