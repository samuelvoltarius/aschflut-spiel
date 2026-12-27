"""Fetch only referenced CC0 single notes from VSCO 2 CE. No audio or user data leaves this computer."""
from concurrent.futures import ThreadPoolExecutor
from hashlib import sha1
from pathlib import Path
from urllib.request import urlopen
from urllib.parse import quote
import json
import time

ROOT = Path(__file__).resolve().parent
CACHE = ROOT / ".samples"
REV = "440300901dfe9275fd84e0b7763af1f8443ae62e"
INDEX = json.loads((ROOT / "samples.json").read_text(encoding="utf-8"))
BASE = "https://raw.githubusercontent.com/sgossner/VSCO-2-CE/" + REV + "/"

def check(audio, entry):
    if len(audio) != entry["size"] or not audio.startswith(b"RIFF"):
        return False
    return sha1(b"blob %d\0" % len(audio) + audio).hexdigest() == entry["sha"]

def acquire(name):
    target = CACHE / (name + ".wav")
    entry = INDEX[name]
    if target.exists() and check(target.read_bytes(), entry):
        return
    for attempt in range(4):
        try:
            with urlopen(BASE + quote(entry["path"]), timeout=25) as fp:
                data = fp.read(entry["size"] + 1)
            if not check(data, entry):
                raise ValueError(f"{name} failed its upstream blob checksum")
            target.write_bytes(data)
            return
        except OSError:
            if attempt == 3:
                raise
            time.sleep(2**attempt)

if __name__ == "__main__":
    CACHE.mkdir(exist_ok=True)
    with ThreadPoolExecutor(max_workers=4) as pool:
        list(pool.map(acquire, INDEX))
    print(len(INDEX), "CC0 individual instrument recordings verified")
