"""Check sound and effect timing on fixed-distance CloudStage takes."""
import argparse
import json
from pathlib import Path

# Times in game ticks. These belong to the capture world's stationary target.
contacts = {
    81: ('Cleave', [8,40,51,86]),
    1: ('Grind', [5,31,43,53,62]),
    83: ('Foamshock', [5,10,28,33,51,56]),
    30: ('Splitwood', [7,26,45,64]),
    42: ('Starcrack', [8,23,38,53]),
}
hits = {fx for fx, _ in contacts.values()}
attacks = {
    81: [(0,'Lunge'),(34,'Ripcut'),(68,'Headsman'),(86,'Sunblade')],
    1: [(0,'Skate'),(24,'Castoff'),(30,'Wheelride'),(48,'Scissor')],
    83: [(t,fx) for t in (0,23,46) for fx in ('Estuary','Geyser')],
    30: [(t+d,fx) for t in (0,19,38,57) for d,fx in [(0,'Arbalest'),(4,'Flechette')]],
    42: [(t+d,fx) for t in (0,15,30,45) for d,fx in [(0,'Longdraw'),(5,'Prism')]],
}
casts = {
    81: [(6,'IvoryThrust'),(37,'SteelLift'),(47,'SteelDrop'),(69,'FurnaceDraw'),
         (82,'FurnaceSwing'),(86,'SolarRush')],
    1: [(3,'ReefSlice'),(29,'Wheelspin'),(45,'HiltClack'),(51,'ReefSlice'),(59,'TwinShear')],
    83: [(t+d,fx) for t in (0,23,46) for d,fx in [(0,'DrawWater'),(9,'DeepVent')]],
    30: [(t+d,fx) for t in (0,19,38,57) for d,fx in [(4,'StockKick'),(8,'ShedCase')]],
    42: [(t+d,fx) for t in (0,15,30,45) for d,fx in [(0,'SilkTension'),(5,'PrismSnap')]],
}


def verify(folder, miss):
    for key, (name, ticks) in contacts.items():
        frames = json.loads((folder / f'w{key}.json').read_text())['frames']
        expected = [] if miss else [(t, name) for t in ticks]
        visuals, sounds, swings, played = [], [], [], []
        for t, frame in enumerate(frames):
            for _, kind, *args in frame:
                if kind == 'play':
                    fx = args[0].removeprefix('Breakwater/')
                    (visuals if fx in hits else played).append((t, fx))
                if kind == 'sound':
                    (sounds if args[0] in hits else swings).append((t, args[0]))
        for actual, wanted in [(visuals,expected),(sounds,expected),(swings,casts[key]),(played,attacks[key])]:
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
