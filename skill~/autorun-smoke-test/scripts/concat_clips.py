"""Assemble silent Unity Autorun Game View clips in the given order."""

import argparse
from pathlib import Path
import shutil
import subprocess


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", required=True, type=Path, help="New MP4 to create")
    parser.add_argument("clips", nargs="+", type=Path, help="Source clips in case order")
    args = parser.parse_args()

    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        parser.exit(1, "FFmpeg is unavailable. The individual clips are available.\n")

    output = args.output.resolve()
    clips = [clip.resolve() for clip in args.clips]
    if output.suffix.lower() != ".mp4" or output.exists():
        parser.error("--output must be a new .mp4 file")
    for clip in clips:
        if not clip.is_file():
            parser.error(f"Missing input clip: {clip}")

    command = [ffmpeg, "-hide_banner", "-loglevel", "error", "-nostdin", "-n"]
    filters = []
    for index, clip in enumerate(clips):
        command.extend(("-i", str(clip)))
        filters.append(
            f"[{index}:v:0]scale=1280:720:force_original_aspect_ratio=decrease:"
            f"force_divisible_by=2,pad=1280:720:(ow-iw)/2:(oh-ih)/2,"
            f"setsar=1,fps=30,format=yuv420p,setpts=PTS-STARTPTS[clip{index}]"
        )
    inputs = "".join(f"[clip{index}]" for index in range(len(clips)))
    filters.append(f"{inputs}concat=n={len(clips)}:v=1:a=0[video]")
    command.extend((
        "-filter_complex", ";".join(filters), "-map", "[video]", "-an",
        "-c:v", "libx264", "-crf", "18", "-movflags", "+faststart", str(output),
    ))
    result = subprocess.run(command, check=False)
    if result.returncode:
        parser.exit(result.returncode, "FFmpeg could not stitch the clips. Check its diagnostic above.\n")
    print(output)


if __name__ == "__main__":
    main()
