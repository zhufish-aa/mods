"""Check sound and effect timing on fixed-distance CloudStage takes."""
import argparse
import json
from pathlib import Path

# Times in game ticks. These belong to the capture world's stationary target.
contacts = {
    49: ('Tinsel', [7,26,51,128,137]),
    74: ('Ionspall', [6,19,32,45,58,71]),
    8: ('Cinderpop', [14,51,88]),
    28: ('Clangor', [11,49,87]),
    40: ('Splume', [15,57,99]),
}
hits = {fx for fx, _ in contacts.values()}


def repeat(interval, count, *events):
    return [(t*interval+d, fx) for t in range(count) for d, fx in events]


attacks = {
    49: [(0,'Drawsteel'),(21,'Passado'),(42,'Hammerfall'),(51,'Riftwave'),
         (69,'Resolve'),(117,'Poise'),(127,'Chronocut')],
    74: repeat(13, 6, (0,'Arcbolt'),(2,'Railshot')),
    8: repeat(37, 4, (0,'Honeyspark')),
    28: repeat(38, 4, (0,'Pilejack')),
    40: repeat(42, 4, (0,'Medusa')),
}
casts = {
    49: [(0,'Hilt'),(4,'Flour'),(21,'Hilt'),(25,'Impale'),(42,'Hilt'),(48,'Felling'),
         (52,'Scald'),(69,'Drawtime'),(117,'Latch'),(127,'Hilt'),(128,'Severance'),(137,'Snapback')],
    74: repeat(13, 6, (0,'Magnetize'),(2,'Coilgun'),(6,'Blowoff')),
    8: [(0,'Kindlewing')] + repeat(37, 3, (10,'Pollen')),
    28: [(0,'Ratchetup')] + repeat(38, 3, (9,'Piston')),
    40: [(0,'Seaglass')] + repeat(42, 3, (12,'Siphon')),
}
idle = {8: repeat(32, 4, (0,'Firefly')),28: repeat(32, 4, (0,'Scuttle')),40: repeat(32, 5, (0,'Float'))}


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
                    fx = args[0].removeprefix('Swell/')
                    (visuals if fx in hits else played).append((t, fx))
                if kind == 'sound':
                    (sounds if args[0] in hits else swings).append((t, args[0]))
        for actual, wanted in [(visuals,expected),(sounds,expected),(swings,launch),(played,motion)]:
            if actual != wanted:
                raise ValueError(f'w{key} expected {wanted}, got {actual}')
        print(f'w{key}  {len(sounds)} contacts  {len(swings)} cast sounds  {len(played)} attacks')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--miss', action='store_true', help='Expect no hits in a reverse-aim recording')
    parser.add_argument('folder', nargs='?', type=Path,
                        default=Path(__file__).resolve().parents[2] / 'Aftertides-Studio/build/fx')
    args = parser.parse_args()
    verify(args.folder, args.miss)
