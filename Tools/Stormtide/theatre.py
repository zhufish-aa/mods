"""Build a local, mobile-friendly review folder straight from reviewed takes.
No video is embedded in, or referenced by, the shipping mod.
"""
import argparse
import base64
import csv
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
from tempfile import TemporaryDirectory
from zipfile import ZIP_STORED, ZipFile

from review import gallery

here = Path(__file__).resolve().parent
repo = here.parents[1]
# Each index is the actual StormFight.MoveIndex, in declaration order.
actions = [
    "扣地 扑击 掷晶 合钳 追步", "苇心灯 掠水 露雨 垂灯",
    "振翅 钉羽 俯冲 掠击", "窑狮 釉针 震地 双狮",
    "吐息 撕咬 熔弹 铲地 追击", "冲锋 后踢 踏地 冰棱 腾跃 跪地 回身",
    "鱼叉 重炮 水雷 撞击", "花苞 重拳 树脂 砸地",
    "落光 挑角 熔珠 投日", "背风 甩尾 水炮 横扫",
    "照井 俯冲 齐射 倒悬井 晶瞳折光 双界月蚀 逐浪井 横断镜光", "投灯 重拳 落炭 炉火 托日 天火坠落 传火 双拳砸地",
    "尾刺 冲刺 逆鳞 围猎 残时 三折逆流 凝鳞 停时突刺", "风炮 交替齐射 铜钳 排管 对奏 终场合奏 轮奏 错拍夹击",
]


def copy_take(movie, media, file, count, view):
    metadata = subprocess.check_output([
        "ffprobe", "-v", "error", "-show_entries",
        "stream=codec_type,width,height,codec_name,r_frame_rate,nb_frames,duration", "-of", "json", movie])
    streams = json.loads(metadata)["streams"]
    video, sound = streams
    if (video["codec_name"] != "h264" or video["r_frame_rate"] != "60/1"
            or int(video["nb_frames"]) != count or sound["codec_name"] != "aac"
            or abs(float(sound["duration"]) - count / 60) >= .035
            or [video["width"], video["height"]] != view):
        raise ValueError(f"{movie} does not match its trace")
    dest = media / file
    try:
        os.link(movie, dest)
    except OSError:
        shutil.copyfile(movie, dest)
    return "media/" + file


def collect(cast, media, label, movie, keep_layers):
    movie = movie.resolve(strict=True)
    key = movie.stem
    if (movie.suffix != ".mp4" or not re.fullmatch("w[0-9]+", key)
            or not movie.parent.name.endswith("full") or movie.parents[1].name != "review"):
        raise ValueError(f"Expected PROFILE/review/*full/wN.mp4. Received {movie}")
    index = int(key[1:])
    if not 1 <= index <= len(gallery):
        raise ValueError(f"Not a Stormtide boss: {index}")
    name, icon, _ = gallery[index - 1]
    slot = cast.setdefault(index, {"id": index, "name": name, "takes": []})
    if "image" not in slot:
        head = repo / f"Aftertides/Assets/Boss/{icon}_Head_Boss.png"
        slot["image"] = "data:image/png;base64," + base64.b64encode(head.read_bytes()).decode()
    if label in {row["label"] for row in slot["takes"]}:
        raise ValueError(f"Repeated take name {label} for {index}")
    scratch = movie.parents[2]
    frames = scratch / "build/fx"
    record = (scratch/"build/record.log").read_text()
    if not record.strip().endswith("Finished"):
        raise ValueError(f"Capture unfinished: {scratch}")
    trace = json.loads((frames / (key + ".json")).read_text())
    count = len(trace["frames"])
    view = [trace["width"], trace["height"]]
    with (frames / (key + ".csv")).open() as f:
        rows = list(csv.DictReader(f))
    if len(rows) != count or any(i != int(row["tick"]) for i, row in enumerate(rows)):
        raise ValueError(f"Wrong move record: {frames}")
    hits = json.loads((frames / (key + ".hurt")).read_text())
    if any(hit[0] >= count or hit[0] < 0 or hit[2] <= 0 for hit in hits):
        raise ValueError("Invalid injury frames")
    if label in ("大师末段", "大师空战"):
        phase = "1" if label == "大师空战" else "2"
        if (hits or "Test mode 2" not in record or rows[-1]["phase"] != phase
                or not {"1", "2", "3", "4"} <= {r["move"] for r in rows}):
            raise ValueError("Need the complete unhurt master loop")
    cues, index_of, turns = [], {}, []
    previous = 0
    for i, row in enumerate(rows):
        move, phase = int(row["move"]), int(row["phase"])
        if move == previous:
            continue
        previous = move
        # A long take has separate navigation for the two combat loops.
        # Ignore the very short, interrupted first attack before the cut.
        staged = label == '阶段实战'
        key = (phase, move) if staged else move
        if move and key not in index_of and (not staged or phase) and int(row["frame"]) == 0 and i < count - 24:
            index_of[key] = len(cues)
            cues.append([actions[index-1].split()[move-1], i, phase])
        # The shortcut goes to the first windup. Highlight all repeats
        # of that move, and clear the highlight during a phase break.
        turns.append([i, index_of.get(key, -1)])
    if not cues:
        raise ValueError("No attack recorded")
    active = [i for i, row in enumerate(rows) if row["move"] != "0"]
    # Prefer a real release frame. A windup which got cut off at a
    # transition is still a cue, but it makes a poor cover image.
    preferred = {1: 123, 2: 173, 3: 378, 4: 170, 5: 207, 6: 148, 7: 182,
                 8: 201, 9: 193, 10: 416, 11: 176, 12: 307, 13: 164, 14: 219}
    cover = preferred[index]
    if label in ("大师末段", "大师空战"):
        cover = max(active, key=lambda i: int(rows[i]["shots"]))
    if not 0 <= cover < count:
        cover = cues[0][1]
    clips = {}
    number = len(slot["takes"]) + 1
    tag = movie.parent.name[:-4]
    for part in (["full", "body", "bare"] if keep_layers else ["full"]):
        src = movie.parents[1] / (tag + part) / movie.name
        if part != "full" and not src.is_file():
            continue
        clips[part] = copy_take(src, media, f"{index:02}-{number}-{part}.mp4", count, view)
    slot["takes"].append(dict(label=label, size=view, frames=count, poster=cover,
                              urls=clips, cues=cues, turns=turns, hits=hits))


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("directory", type=Path)
    cli.add_argument("--take", nargs=2, action="append", metavar=("LABEL", "MOVIE"), required=True)
    cli.add_argument("--layers", action="store_true", help="Include available matching bare/body passes")
    cli.add_argument("--archive", type=Path, help="Create a self-contained zip")
    args = cli.parse_args()
    target = args.directory.resolve()
    if target.exists() or (args.archive and args.archive.exists()):
        cli.error("Choose a new output path")
    cast = {}
    target.parent.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=target.parent) as folder:
        product = Path(folder) / "playback"
        media = product / "media"
        media.mkdir(parents=True)
        for label, file in args.take:
            collect(cast, media, label, Path(file), args.layers)
        data = json.dumps([cast[i] for i in sorted(cast)], ensure_ascii=False, separators=(",", ":"))
        conch = repo / "Aftertides/Assets/Harbour/WatchConch.png"
        icon = "data:image/png;base64," + base64.b64encode(conch.read_bytes()).decode()
        source = (here / "screen.html").read_text().replace("__ICON__", icon)
        assert source.count("__STORM_CAST__") == 1
        (product / "index.html").write_text(source.replace("__STORM_CAST__", data.replace("<", "\\u003c")))
        product.rename(target)
    print(len(cast), "bosses,", len(args.take), "takes,", len(list((target / "media").glob("*.mp4"))), "movies")
    if args.archive:
        with ZipFile(args.archive, "x", compression=ZIP_STORED) as out:
            for file in sorted(target.rglob("*")):
                if file.is_file():
                    out.write(file, file.relative_to(target).as_posix())
        with ZipFile(args.archive) as out:
            if out.testzip() is not None:
                raise ValueError("Archive corrupted")
        print(args.archive)


if __name__ == "__main__":
    main()
