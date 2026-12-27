"""Draws the program icon (a small pixel baseball) and writes it as src/app.ico."""
import os, struct

N = 32
def pixel(x, y):
    dx, dy = x - 15.5, y - 15.5; r = (dx * dx + dy * dy) ** .5
    if r > 15.2: return (0, 0, 0, 0)
    if r > 13.9: return (24, 32, 72, 255)
    for side in (-1, 1):                                   # two seams, curving away from each other
        d = ((x - 15.5 - side * 19.5) ** 2 + dy * dy) ** .5 - 13.0
        if abs(d) < .75: return (200, 32, 40, 255)
        if abs(d) < 2.3 and int(y) % 3 == 0: return (200, 32, 40, 255)
    return (206, 210, 224, 255) if dx + dy > 13 else (250, 250, 250, 255)

def image(size):
    k = size / N; rows = []
    for y in range(size - 1, -1, -1):
        rows.append(b"".join(struct.pack("4B", p[2], p[1], p[0], p[3]) for p in (pixel(int(x / k), int(y / k)) for x in range(size))))
    mask = b"\0" * (((size + 31) // 32 * 4) * size)
    return struct.pack("<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0, 0, 0, 0, 0, 0) + b"".join(rows) + mask

sizes = [16, 32, 48, 64, 128]; data = [image(s) for s in sizes]; at = 6 + 16 * len(sizes)
out = struct.pack("<HHH", 0, 1, len(sizes))
for s, d in zip(sizes, data): out += struct.pack("<BBBBHHII", s, s, 0, 0, 1, 32, len(d), at); at += len(d)
open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "src", "app.ico"), "wb").write(out + b"".join(data))
