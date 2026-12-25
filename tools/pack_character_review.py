"""Pack the completed Unity review capture into local, seekable WebP sheets."""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Logs/CharacterReview"
OUTPUT = ROOT / "docs/review/media"
COLUMNS = 9
VIEWS = 3
SIZE = 512


def pack(name, count):
    frames = []
    bounds = []
    for view in range(VIEWS):
        for number in range(count):
            path = SOURCE / f"{name}-{number}-{view}.png"
            with Image.open(path) as image:
                box = image.getbbox()
                if image.size != (SIZE, SIZE) or not box or min(*box[:2], SIZE-box[2], SIZE-box[3]) < 3:
                    raise ValueError(f"Missing model or clipped frame: {path.name} {box}")
                bounds.append(box)
                frames.append(image.copy())

    # A single crop for the entire clip preserves the vertical travel of a jump.
    x, y = min(b[0] for b in bounds) - 2, min(b[1] for b in bounds) - 2
    w, h = max(b[2] for b in bounds) + 2 - x, max(b[3] for b in bounds) + 2 - y
    rows = (len(frames) + COLUMNS - 1) // COLUMNS
    atlas = Image.new("RGBA", (COLUMNS * w, rows * h))
    for i, frame in enumerate(frames):
        atlas.paste(frame.crop((x, y, x+w, y+h)), (i % COLUMNS * w, i // COLUMNS * h))
    atlas.save(OUTPUT / f"{name}.webp", quality=88)
    return dict(count=count, x=x, y=y, w=w, h=h)


def main():
    lines = (SOURCE / "frames.txt").read_text().splitlines()
    if not lines or lines.pop() != "complete":
        raise ValueError("Unity export incomplete")
    OUTPUT.mkdir(exist_ok=True, parents=True)
    clips = {}
    previews = Image.new("RGBA", (5 * SIZE, 2 * SIZE))
    for line in lines:
        name, count = line.split()
        clip = clips[name] = pack(name, int(count))
        settings = SOURCE / f"{name}.json"
        if settings.exists():
            enemy = json.loads(settings.read_text())
            keys = ("kind", "health", "contactDamage", "speed", "sightDistance", "blind",
                    "hearing", "attackWindup", "attackRecovery")
            clip.update({k: round(enemy[k], 3) if isinstance(enemy[k], float) else enemy[k] for k in keys})
            i = enemy["kind"]
            with Image.open(SOURCE / f"{name}-0-0.png") as idle:
                previews.paste(idle, (i % 5 * SIZE, i // 5 * SIZE))
        print(name, count, flush=True)
    previews.save(OUTPUT / "lineup.webp", quality=90)
    data = dict(columns=COLUMNS, size=SIZE, clips=clips)
    (OUTPUT / "frames.js").write_text("const film = " + json.dumps(data, indent=2) + ";\n", encoding="utf-8")


if __name__ == "__main__":
    main()
