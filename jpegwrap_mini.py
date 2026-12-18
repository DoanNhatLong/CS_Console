import os, struct

SOI, APP15, MAGIC = b"\xff\xd8", 0xEF, b"JWRAP1\x00"

def segments(b):
    """đi qua các segment của 1 file JPEG, yield (marker, payload)"""
    i = 2
    while i + 4 <= len(b):
        if b[i] != 0xFF:
            i += 1; continue
        m = b[i + 1]
        if m in (0xD8, 0xD9) or 0xD0 <= m <= 0xD7:
            yield m, b""; i += 2
            if m == 0xD9: return
            continue
        ln = struct.unpack(">H", b[i + 2:i + 4])[0]
        yield m, b[i + 4:i + 2 + ln]
        i += 2 + ln
        if m == 0xDA:                      # sau SOS là entropy data -> nhảy tới marker
            while i + 1 < len(b) and not (b[i] == 0xFF and b[i+1] != 0 and not 0xD0 <= b[i+1] <= 0xD7):
                i += 1

def pack(video, outdir="jpg_out", chunk=3 << 20, cover="cover.jpg", prefix="IMG"):
    data = open(video, "rb").read()
    cv = open(cover, "rb").read()
    os.makedirs(outdir, exist_ok=True)
    parts = [data[i:i + chunk] for i in range(0, len(data), chunk)] or [b""]
    for n, part in enumerate(parts, 1):
        raw = MAGIC + f"{n}|{len(parts)}|{len(data)}\n".encode() + part
        segs = b"" .join(b"\xff\xef" + struct.pack(">H", len(s) + 2) + s
                         for s in (raw[i:i + 65533] for i in range(0, len(raw), 65533)))
        open(os.path.join(outdir, f"{prefix}_{n:04d}.jpg"), "wb").write(SOI + segs + cv[2:])
    print(f"{len(data)} bytes -> {len(parts)} file .jpg")

def unpack(folder, out="rebuilt.mp4"):
    files = sorted(f for f in os.listdir(folder) if f.lower().endswith((".jpg", ".jpeg")))
    chunks = []
    for f in files:
        segs, on = [], False
        for m, p in segments(open(os.path.join(folder, f), "rb").read()):
            if m == APP15:
                if not on and p.startswith(MAGIC): on = True
                if on: segs.append(p)
            elif on: break
        body = b"".join(segs)
        chunks.append(body[body.index(b"\n") + 1:])
    data = b"".join(chunks)
    open(out, "wb").write(data)
    print(f"ghép {len(files)} file -> {out} ({len(data)} bytes)")

if __name__ == "__main__":
    import sys
    if sys.argv[1] == "pack":
        pack(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else "jpg_out")
    else:
        unpack(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else "rebuilt.mp4")
