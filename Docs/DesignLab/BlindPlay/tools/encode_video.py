"""Encode time-stamped live Unity Game-view frames to a verified silent H.264 MP4."""
import argparse
from fractions import Fraction
import hashlib
import json
import os
from pathlib import Path
import shutil
import struct
import subprocess
import sys


def executable(name):
    candidates = [os.environ.get("BLIND_VIDEO_" + name.upper()), shutil.which(name),
                  "/opt/homebrew/bin/" + name, "/usr/local/bin/" + name, "/usr/bin/" + name]
    for path in candidates:
        if path and Path(path).is_file():
            return path
    raise FileNotFoundError(name + " is required")


def element(tag, value):
    """One length-delimited Matroska element."""
    length = len(value)
    width = max(1, (length.bit_length() + 6) // 7)
    if length >= (1 << (7 * width)) - 1:
        width += 1
    size = (length | (1 << (7 * width))).to_bytes(width, "big")
    return bytes.fromhex(tag) + size + value


def uint(tag, value):
    return element(tag, value.to_bytes(max(1, (value.bit_length() + 7) // 8), "big"))


def matroska_start(width, height, fps):
    header = (uint("4286", 1) + uint("42f7", 1) + uint("42f2", 4) + uint("42f3", 8)
              + element("4282", b"matroska") + uint("4287", 4) + uint("4285", 2))
    info = uint("2ad7b1", 1000000) + element("4d80", b"Unity Game view") + element("5741", b"Unity Game view")
    video = uint("b0", width) + uint("ba", height)
    track = (uint("d7", 1) + uint("73c5", 1) + uint("83", 1) + uint("9c", 0)
             + uint("23e383", 1000000000 // fps) + element("86", b"V_MJPEG") + element("e0", video))
    return element("1a45dfa3", header) + bytes.fromhex("18538067ff") + element("1549a966", info) + element("1654ae6b", element("ae", track))


def sample(timestamp, duration, jpeg):
    block = element("a1", bytes.fromhex("81000000") + jpeg)
    return element("1f43b675", uint("e7", timestamp) + element("a0", block + uint("9b", duration)))


def encode(source, keep_source=False):
    base = source.with_suffix("")
    mp4 = base.with_suffix(".mp4")
    receipt = base.with_suffix(".json")
    if not source.is_file() and mp4.exists() and receipt.exists():
        return
    if mp4.exists() and receipt.exists():
        raise FileExistsError("This segment already has a published receipt.")
    if source.suffix != ".frames":
        raise ValueError("Use a finalized .frames segment.")
    temporary = base.with_suffix(".partial.mp4")
    diag = base.with_suffix(".ffmpeg.log")
    timestamps = []
    with source.open("rb") as frames:
        if frames.read(8) != b"BGVF0001":
            raise ValueError("Unknown frame stream.")
        width, height, fps = struct.unpack("<iii", frames.read(12))
        if min(width, height) < 2 or max(width, height) > 16384 or not 8 <= fps <= 30:
            raise ValueError("Invalid capture dimensions or target rate.")
        cmd = [executable("ffmpeg"), "-nostdin", "-hide_banner", "-loglevel", "error", "-y", "-f", "matroska", "-i", "pipe:0",
               "-map", "0:v:0", "-an", "-vf", "scale=trunc(min(1440\\,iw)/2)*2:-2:out_range=tv", "-color_range", "tv", "-c:v", "libx264", "-preset", "veryfast",
               "-crf", "21", "-maxrate", "4M", "-bufsize", "6M", "-bf", "0", "-pix_fmt", "yuv420p",
               "-fps_mode", "passthrough", "-enc_time_base", "1:1000", "-video_track_timescale", "1000",
               "-movflags", "+faststart", str(temporary)]
        pending = None
        with diag.open("wb") as errors, subprocess.Popen(cmd, stdin=subprocess.PIPE, stderr=errors) as encoder:
            try:
                encoder.stdin.write(matroska_start(width, height, fps))
                while True:
                    stamp, size = struct.unpack("<qi", frames.read(12))
                    if stamp < 0 or not 0 <= size < 24 * 1024 * 1024:
                        raise ValueError("Invalid capture record.")
                    if pending is not None:
                        if stamp <= timestamps[-1]:
                            raise ValueError("Frame timestamps are not increasing.")
                        encoder.stdin.write(sample(timestamps[-1] - timestamps[0], stamp - timestamps[-1], pending))
                    if size == 0:
                        if not timestamps or frames.read(1):
                            raise ValueError("Invalid end of recording.")
                        end = stamp
                        break
                    pending = frames.read(size)
                    if len(pending) != size or not pending.startswith(b"\xff\xd8") or not pending.endswith(b"\xff\xd9"):
                        raise ValueError("Incomplete Game view JPEG frame.")
                    timestamps.append(stamp)
            finally:
                encoder.stdin.close()
            if encoder.wait():
                raise RuntimeError("Encoding failed; inspect " + str(diag))

    probe = subprocess.run([executable("ffprobe"), "-v", "error", "-select_streams", "v:0", "-show_streams", "-show_frames",
                            "-show_entries", "stream=codec_name,pix_fmt,time_base,duration,width,height:frame=pts",
                            "-of", "json", str(temporary)], check=True, capture_output=True, text=True)
    metadata = json.loads(probe.stdout)
    stream, = metadata["streams"]
    scale = Fraction(stream["time_base"])
    actual = [round(int(frame["pts"]) * scale * 1000) for frame in metadata["frames"]]
    expected = [ts - timestamps[0] for ts in timestamps]
    target_duration = end - timestamps[0]
    duration = round(float(stream["duration"]) * 1000)
    if (stream["codec_name"] != "h264" or stream["pix_fmt"] != "yuv420p" or actual != expected
        or temporary.stat().st_size > 32 * 1024 * 1024 or abs(duration - target_duration) > max(2, round(1000 / fps))):
        raise ValueError(f"MP4 verification failed: frames={len(actual)}/{len(expected)} duration={duration}/{target_duration} ms.")
    record = {"source": "Unity completed Game view", "codec": "h264", "audio": False, "source_size": [width, height],
              "encoded_size": [stream["width"], stream["height"]], "target_fps": fps, "frames": len(timestamps),
              "session_frame_ms": timestamps, "session_end_ms": end, "encoded_duration_ms": duration,
              "all_ffprobe_pts_match": True, "bytes": temporary.stat().st_size,
              "sha256": hashlib.sha256(temporary.read_bytes()).hexdigest()}
    tmp_json = base.with_suffix(".partial.json")
    tmp_json.write_text(json.dumps(record, indent=2) + "\n")
    temporary.replace(mp4)
    tmp_json.replace(receipt)
    if not keep_source:
        source.unlink()
    if diag.stat().st_size == 0:
        diag.unlink()
    base.with_suffix(".error.txt").unlink(missing_ok=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("frames", type=Path)
    parser.add_argument("--keep-source", action="store_true")
    args = parser.parse_args()
    try:
        encode(args.frames, args.keep_source)
    except Exception as error:
        args.frames.with_suffix(".error.txt").write_text(str(error) + "\n")
        sys.exit(str(error))
