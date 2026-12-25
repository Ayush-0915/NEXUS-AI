"""Stream Microsoft Edge Neural TTS as 24 kHz mono s16le PCM to stdout.

Reads UTF-8 text from stdin so English, Hindi Devanagari, Hinglish, and quotes
pass safely without shell escaping. Requires `edge-tts` and `ffmpeg`.
"""

import argparse
import asyncio
import shutil
import subprocess
import sys


async def synthesize(voice: str, rate: str, text: str) -> int:
    import edge_tts

    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        sys.stderr.write("ffmpeg not found on PATH\n")
        return 2

    proc = subprocess.Popen(
        [
            ffmpeg,
            "-loglevel",
            "error",
            "-i",
            "pipe:0",
            "-f",
            "s16le",
            "-ac",
            "1",
            "-ar",
            "24000",
            "pipe:1",
        ],
        stdin=subprocess.PIPE,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
    )

    out_chunks = []

    def pump_stdout() -> None:
        assert proc.stdout is not None
        while True:
            chunk = proc.stdout.read(8192)
            if not chunk:
                break
            sys.stdout.buffer.write(chunk)
            sys.stdout.buffer.flush()
            out_chunks.append(len(chunk))

    import threading

    reader = threading.Thread(target=pump_stdout, daemon=True)
    reader.start()

    try:
        comm = edge_tts.Communicate(text, voice, rate=rate)
        assert proc.stdin is not None
        async for msg in comm.stream():
            if msg["type"] == "audio":
                proc.stdin.write(msg["data"])
                proc.stdin.flush()
        proc.stdin.close()
    except Exception as exc:
        try:
            proc.kill()
        except OSError:
            pass
        sys.stderr.write(f"edge_tts error: {exc}\n")
        return 1

    reader.join(timeout=15)
    err = proc.stderr.read().decode("utf-8", errors="replace").strip() if proc.stderr else ""
    code = proc.wait(timeout=15)
    if code != 0 or not out_chunks:
        sys.stderr.write(f"ffmpeg failed ({code}): {err}\n")
        return 1
    return 0


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--voice", default="en-IN-PrabhatNeural")
    parser.add_argument("--rate", default="+0%")
    args = parser.parse_args()

    text = sys.stdin.buffer.read().decode("utf-8", errors="replace").strip()
    if not text:
        return 0
    return asyncio.run(synthesize(args.voice, args.rate, text))


if __name__ == "__main__":
    raise SystemExit(main())
