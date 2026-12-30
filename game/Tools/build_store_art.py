"""Build T26 store PNGs from native portrait captures."""
import argparse
import json
from pathlib import Path
from tempfile import TemporaryDirectory

from fontTools.ttLib import TTFont
from PIL import Image, ImageDraw, ImageFont

DATA = json.loads(Path(__file__).with_name("store_art.json").read_text(encoding="utf8"))
CJK = {"ja": ("Japanese", "ヒラギノ角ゴシック W6.ttc", 0),
       "ko": ("Korean", "AppleSDGothicNeo.ttc", 6),
       "zh-Hans": ("ChineseSimplified", "STHeiti Medium.ttc", 1),
       "zh-Hant": ("ChineseTraditional", "STHeiti Medium.ttc", 0)}
INK = "#08282c"


def typeface(folder, lang, lines):
    needed = set("".join(lines)) - {"\n"}
    name, fallback, index = CJK.get(lang, ("Title", None, 0))
    choices = [(folder / (lang + ".ttf"), 0), (folder / (name + ".ttf"), 0)]
    if fallback:
        choices.append((Path("/System/Library/Fonts") / fallback, index))
    for path, face in choices:
        if path.is_file():
            with TTFont(path, fontNumber=face, lazy=True) as font:
                if set(map(ord, needed)).issubset(font.getBestCmap()):
                    return str(path), face
    raise ValueError(f"Provide a font covering all headlines at {folder}/{lang}.ttf")


def linen(image, area, title, face, scale):
    x, y, w, h = area
    draw = ImageDraw.Draw(image)
    draw.rectangle((x, y, x+w-1, y+h-1), "#f6e5bf")
    for row in range(y, y+h, 5):
        draw.line((x, row, x+w-1, row), "#efddb6")
    for edge in (y+6, y+h-7):
        draw.line((x, edge, x+w-1, edge), "#ac733e", 5)
    options = [title]
    if "\n" not in title:
        options += [title[:i]+"\n"+title[i+1:] for i, c in enumerate(title) if c == " "]
    for size in range(int(scale*.136), int(scale*.075), -2):
        font = ImageFont.truetype(face[0], size, index=face[1])
        style = dict(font=font, align="center", spacing=size//8)
        for line in options:
            a, b, r, bottom = draw.multiline_textbbox((0, 0), line, **style)
            if r-a <= w*.91 and bottom-b <= h*.82:
                draw.multiline_text((x+(w-r-a)//2, y+(h-bottom-b)//2), line, INK, **style)
                return
    raise ValueError(f"Headline overflows {area}: {title!r}")


def original(path, size):
    with Image.open(path) as source:
        if source.format != "PNG" or source.size != size or source.convert("RGBA").getchannel("A").getextrema()[0] < 255:
            raise ValueError(f"Expected opaque {size} PNG: {path}")
        return source.convert("RGB")


def feature(args):
    banner = original(args.capture_dir / "feature.png", (1024, 500))
    draw = ImageDraw.Draw(banner)
    title = "Idle Merge Siege"
    font = ImageFont.truetype(str(args.font_dir / "Title.ttf"), 104)
    a, b, r, bottom = draw.textbbox((0, 0), title, font=font, stroke_width=6)
    if r-a > 818 or bottom-b > 125:
        raise ValueError("Feature title overflows")
    draw.text(((1024-r-a)//2, 52-b), title, "#ffedb9", font=font, stroke_width=6, stroke_fill=INK)
    return banner


def build(args, lang, folder):
    titles = DATA["headlines"][lang]
    if len(titles) != 6 or len(set(DATA["screens"])) != 6 or not all(t.strip() for t in titles):
        raise ValueError(f"Expected six screens and headlines for {lang}")
    face = typeface(args.font_dir, lang, titles)
    sheet = Image.new("RGB", (1200, 1560), INK)
    expected = {}

    def save(pic, name):
        expected[name] = pic.size
        pic.save(folder / name, compress_level=2)

    for row, spec in enumerate(DATA["slots"]):
        slot, w, h, band = (spec[k] for k in ("name", "width", "height", "band"))
        for col, (screen, title) in enumerate(zip(DATA["screens"], titles)):
            path = args.capture_dir / f"{screen}_{lang}_{w}x{h-band}.png"
            capture = original(path, (w, h-band))
            pic = Image.new("RGB", (w, h))
            pic.paste(capture, (0, band))
            linen(pic, (0, 0, w, band), title, face, w)
            save(pic, f"{slot}_{col+1:02}_{screen}.png")
            pic.thumbnail((192, 420))
            sheet.paste(pic, (col*200+4, (5, 435, 790)[row]))
    banner = feature(args)
    save(banner, "feature.png")
    sheet.paste(banner, (88, 1055))
    save(sheet, "contact.png")
    if len(expected) != 20 or {p.name for p in folder.iterdir()} != set(expected):
        raise ValueError(f"Wrong output count for {lang}")
    for name, size in expected.items():
        with Image.open(folder / name) as pic:
            if pic.size != size or pic.mode != "RGB" or "transparency" in pic.info:
                raise ValueError(f"Invalid export: {name}")
            pic.verify()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for key in ("capture_dir", "font_dir", "out_dir"):
        parser.add_argument(key, type=Path)
    parser.add_argument("--lang", choices=DATA["headlines"])
    args = parser.parse_args()
    args.out_dir.mkdir(parents=True, exist_ok=True)
    for lang in [args.lang] if args.lang else DATA["headlines"]:
        dest = args.out_dir / lang
        try:
            with TemporaryDirectory(dir=args.out_dir) as tmp:
                build(args, lang, Path(tmp))
                dest.mkdir(exist_ok=True)
                if any(not (Path(tmp) / p.name).is_file() for p in dest.glob("*.png")):
                    parser.error(f"Unexpected PNGs in {dest}, use a clean output directory")
                for path in Path(tmp).iterdir():
                    path.replace(dest / path.name)
        except (ValueError, OSError) as error:
            parser.error(f"{lang}: {error}")


if __name__ == "__main__":
    main()
