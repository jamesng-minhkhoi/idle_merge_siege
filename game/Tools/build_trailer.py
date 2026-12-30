"""Cut the first 20–28 seconds or join selected parts of a gameplay reel. Ignore source audio."""
import argparse
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory

AUDIO = Path(__file__).resolve().parents[1] / "Assets/Resources/Audio"


def duration(path):
    return float(subprocess.check_output([
        "ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries",
        "stream=duration", "-of", "csv=p=0", path], text=True).strip())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("film_mp4", type=Path)
    parser.add_argument("out_dir", type=Path)
    parser.add_argument("--parts", help="START-END,START-END in seconds, totaling 20 to 30 seconds")
    args = parser.parse_args()
    source_length = duration(args.film_mp4)
    length = min(source_length, 28)
    cuts = ""
    if args.parts is not None:
        clips = []
        length = 0
        for part in args.parts.split(","):
            try:
                start, end = map(float, part.split("-"))
            except ValueError:
                parser.error("Expected START-END in seconds for each part")
            if not 0 <= start < end <= source_length:
                parser.error(f"Invalid range for this film: {part}")
            label = f"[clip{len(clips)}]"
            cuts += f"[0:v:0]trim=start={start}:end={end},setpts=PTS-STARTPTS{label};"
            clips.append(label)
            length += end - start
        length = round(length, 9)
        if not 20 <= length <= 30:
            parser.error("Parts must total 20 to 30 seconds")
        cuts += "".join(clips) + f"concat=n={len(clips)}:v=1:a=0[cut]"
    if length < 20:
        parser.error("Need at least 20 seconds of real gameplay")
    args.out_dir.mkdir(parents=True, exist_ok=True)
    music = ("[1:a]atrim=duration=12.5[field];[field][2:a]acrossfade=d=1,"
             f"atrim=duration={length},afade=t=out:st={length-1}:d=1[a]")
    with TemporaryDirectory(dir=args.out_dir) as tmp:
        for name, size in (("play", "1920:1080"), ("web", "1080:1920")):
            output = args.out_dir / (name + ".mp4")
            if output.resolve() == args.film_mp4.resolve():
                parser.error("Output would overwrite source film")
            video = (f"scale={size}:force_original_aspect_ratio=decrease:force_divisible_by=2,"
                     f"pad={size}:(ow-iw)/2:(oh-ih)/2:color=0x08282c,setsar=1,"
                     f"fade=t=out:st={length-.4}:d=0.4")
            filters = ["-filter_complex", music, "-map", "0:v:0", "-vf", video]
            if cuts:
                filters = ["-filter_complex", f"{music};{cuts};[cut]{video}[v]", "-map", "[v]"]
            path = Path(tmp) / output.name
            subprocess.run([
                "ffmpeg", "-v", "error", "-xerror", "-i", args.film_mp4,
                "-i", AUDIO / "M02_field.wav", "-i", AUDIO / "M03_siege.wav",
                *filters, "-map", "[a]", "-t", str(length), "-c:v", "libx264", "-preset", "fast",
                "-crf", "17", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k",
                "-movflags", "+faststart", path], check=True)
            if abs(duration(path) - length) > .1:
                raise ValueError(f"Incomplete video: {name}")
        for path in Path(tmp).iterdir():
            path.replace(args.out_dir / path.name)


if __name__ == "__main__":
    main()
