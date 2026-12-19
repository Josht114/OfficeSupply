"""Turns models from Quaternius' free packs (CC0) into the small files in Assets/Resources/Models, which ModelShapes reads.

    python bake.py <folder the packs were unzipped into> <output folder>

Each model is turned to face +Z, sized and placed for the game, and its surfaces are given the names of the game's own
materials. The wheels of cars are made separate so they can turn. The packs: "Car Pack", "Ultimate Gun Pack - July 2019",
"Nature pack vol.3" and "Furniture Pack by @Quaternius", from opengameart.org.
"""
import glob, math, os, struct, sys, zlib
from concurrent.futures import ProcessPoolExecutor

# ------------------------------------------------------------------ vectors
def sub(a, b): return (a[0]-b[0], a[1]-b[1], a[2]-b[2])
def add(a, b): return (a[0]+b[0], a[1]+b[1], a[2]+b[2])
def mul(a, k): return (a[0]*k, a[1]*k, a[2]*k)
def dot(a, b): return a[0]*b[0] + a[1]*b[1] + a[2]*b[2]
def cross(a, b): return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])
def unit(a):
    l = math.sqrt(dot(a, a))
    return mul(a, 1/l) if l > 1e-12 else (0.0, 0.0, 0.0)
def box(points): return [min(p[i] for p in points) for i in range(3)], [max(p[i] for p in points) for i in range(3)]

# ------------------------------------------------------------------ reading
def load(path):
    """[(corner positions, material, object, middle of its texture coordinates)]"""
    v, vt, faces, mat, obj = [], [], [], '', ''
    for line in open(path, encoding='utf-8', errors='replace'):
        p = line.split()
        if not p: continue
        if p[0] == 'v': v.append(tuple(float(x) for x in p[1:4]))
        elif p[0] == 'vt': vt.append(tuple(float(x) for x in p[1:3]))
        elif p[0] == 'usemtl': mat = ' '.join(p[1:])
        elif p[0] == 'o': obj = ' '.join(p[1:])
        elif p[0] == 'f':
            c = [q.split('/') for q in p[1:]]
            uv = None
            if len(c[0]) > 1 and c[0][1]:
                t = [vt[int(q[1]) - 1] for q in c]
                uv = (sum(a for a, _ in t) / len(t), sum(b for _, b in t) / len(t))
            faces.append(([v[int(q[0]) - 1] for q in c], mat, obj, uv))
    return faces

def picture(path):
    """A small RGBA PNG, as a function from texture coordinates to a colour."""
    d = open(path, 'rb').read()
    w, h = struct.unpack('>II', d[16:24])
    i, z = 8, b''
    while i < len(d):
        n = struct.unpack('>I', d[i:i+4])[0]
        if d[i+4:i+8] == b'IDAT': z += d[i+8:i+8+n]
        i += 12 + n
    r, size, rows, prev = zlib.decompress(z), w * 4, [], bytearray(w * 4)
    for y in range(h):
        f, row = r[y*(size+1)], bytearray(r[y*(size+1)+1:(y+1)*(size+1)])
        for x in range(size):
            a, b, c = row[x-4] if x > 3 else 0, prev[x], prev[x-4] if x > 3 else 0
            if f == 1: row[x] = row[x] + a & 255
            elif f == 2: row[x] = row[x] + b & 255
            elif f == 3: row[x] = row[x] + (a + b) // 2 & 255
            elif f == 4:
                q = a + b - c
                pa, pb, pc = abs(q-a), abs(q-b), abs(q-c)
                row[x] = row[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c) & 255
        rows.append(row)
        prev = row
    return lambda u, v: tuple(rows[min(h-1, int((1 - v % 1) * h))][4 * min(w-1, int(u % 1 * w)):][:3])

# ------------------------------------------------------------------ shapes
def newell(poly):
    n = (0.0, 0.0, 0.0)
    for a, b in zip(poly, poly[1:] + poly[:1]): n = add(n, cross(a, b))
    return unit(n)

def triangles(poly):
    """Cuts up a face, which may have notches in it (wheel arches)."""
    if len(poly) == 3: return [tuple(poly)]
    n = newell(poly)
    left, out = list(poly), []
    while len(left) > 3:
        best = None
        for i in range(len(left)):
            a, b, c = left[i-1], left[i], left[(i+1) % len(left)]
            k = cross(sub(b, a), sub(c, b))
            if dot(k, n) <= 1e-12: continue
            inside = False
            for p in left:
                if p in (a, b, c): continue
                if all(dot(cross(sub(t, s), sub(p, s)), n) >= -1e-12 for s, t in ((a, b), (b, c), (c, a))): inside = True; break
            if inside: continue
            sides = [math.dist(a, b), math.dist(b, c), math.dist(c, a)]
            score = math.sqrt(dot(k, k)) / max(sides) ** 2
            if best is None or score > best[0]: best = (score, i)
        i = best[1] if best else next((i for i in range(len(left)) if dot(cross(sub(left[i], left[i-1]), sub(left[(i+1) % len(left)], left[i])), n) > -1e-9), 0)
        out.append((left[i-1], left[i], left[(i+1) % len(left)]))
        del left[i]
    out.append(tuple(left))
    return [t for t in out if math.sqrt(dot(*(2 * (cross(sub(t[1], t[0]), sub(t[2], t[0])),)))) > 1e-9]

def outward(faces):
    """Turns each connected surface so its outside is the side that can be seen from further off."""
    key = lambda p: (round(p[0], 4), round(p[1], 4), round(p[2], 4))
    edges = {}
    for i, f in enumerate(faces):
        ks = [key(p) for p in f[0]]
        for a, b in zip(ks, ks[1:] + ks[:1]): edges.setdefault((min(a, b), max(a, b)), []).append((i, a < b))
    near = [[] for _ in faces]
    for pair in edges.values():
        if len(pair) == 2 and pair[0][0] != pair[1][0]:
            (i, a), (j, b) = pair
            near[i].append((j, a == b)); near[j].append((i, a == b))
    tris = [t for f in faces for t in triangles(f[0])]
    pre = [(t[0], sub(t[1], t[0]), sub(t[2], t[0])) for t in tris]
    def blocked(o, d):
        for a, e, g in pre:
            h = (d[1]*g[2]-d[2]*g[1], d[2]*g[0]-d[0]*g[2], d[0]*g[1]-d[1]*g[0])
            det = e[0]*h[0] + e[1]*h[1] + e[2]*h[2]
            if -1e-12 < det < 1e-12: continue
            s = (o[0]-a[0], o[1]-a[1], o[2]-a[2])
            u = (s[0]*h[0] + s[1]*h[1] + s[2]*h[2]) / det
            if u < 0 or u > 1: continue
            q = (s[1]*e[2]-s[2]*e[1], s[2]*e[0]-s[0]*e[2], s[0]*e[1]-s[1]*e[0])
            v = (d[0]*q[0] + d[1]*q[1] + d[2]*q[2]) / det
            if v < 0 or u + v > 1: continue
            if (g[0]*q[0] + g[1]*q[1] + g[2]*q[2]) / det > 1e-5: return True
        return False
    ways = [unit((math.cos(i * 2.4) * math.sqrt(1 - z * z), z, math.sin(i * 2.4) * math.sqrt(1 - z * z))) for i in range(14) for z in [1 - (i + .5) / 7]]
    turn, seen, out = [False] * len(faces), [False] * len(faces), []
    for start in range(len(faces)):
        if seen[start]: continue
        seen[start] = True
        group, at = [start], 0
        while at < len(group):
            i = group[at]; at += 1
            for j, flip in near[i]:
                if not seen[j]: seen[j] = True; turn[j] = turn[i] != flip; group.append(j)
        votes = 0.0
        step = max(1, len(group) // 60)
        for i in group[::step]:
            t = triangles(faces[i][0])
            if not t: continue
            t = max(t, key=lambda t: dot(*(2 * (cross(sub(t[1], t[0]), sub(t[2], t[0])),))))
            n, area = newell(faces[i][0]), math.sqrt(dot(*(2 * (cross(sub(t[1], t[0]), sub(t[2], t[0])),))))
            if turn[i]: n = mul(n, -1)
            m = mul(add(add(t[0], t[1]), t[2]), 1/3)
            for d in ways:
                k = dot(d, n)
                if abs(k) > .1 and not blocked(add(m, mul(d, 1e-4)), d): votes += area if k > 0 else -area
        for i in group:
            if votes < 0: turn[i] = not turn[i]
    for f, t in zip(faces, turn): out.append((f[0][::-1] if t else f[0],) + f[1:])
    return out

def part(name, faces, crease=38):
    """faces: [(corners, material)] as seen from outside anticlockwise, right-handed with -X to the right."""
    tris = [(t, m) for poly, m in faces for t in triangles(poly)]
    normals = [unit(cross(sub(t[1], t[0]), sub(t[2], t[0]))) for t, _ in tris]
    areas = [math.sqrt(dot(*(2 * (cross(sub(t[1], t[0]), sub(t[2], t[0])),)))) for t, _ in tris]
    key = lambda p: (round(p[0], 4), round(p[1], 4), round(p[2], 4))
    around = {}
    for i, (t, _) in enumerate(tris):
        for p in t: around.setdefault(key(p), []).append(i)
    limit = math.cos(math.radians(crease))
    verts, index, subs = [], {}, {}
    for i, (t, m) in enumerate(tris):
        for p in reversed(t):                               # mirrored below, so the other way round
            n = (0.0, 0.0, 0.0)
            for j in around[key(p)]:
                if dot(normals[i], normals[j]) >= limit: n = add(n, mul(normals[j], areas[j]))
            n = unit(n)
            v = (-p[0], p[1], p[2], -n[0], n[1], n[2])
            k = tuple(round(x, 4) for x in v[:3]) + tuple(round(x, 2) for x in v[3:]) + (m,)
            if k not in index: index[k] = len(verts); verts.append(v)
            subs.setdefault(m, []).append(index[k])
    assert len(verts) < 65536
    return name, verts, subs

def save(path, parts):
    text = lambda s: bytes([len(s)]) + s.encode()
    out = [b'OSM1', bytes([len(parts)])]
    for name, verts, subs in parts:
        out.append(text(name) + struct.pack('<H', len(verts)))
        for v in verts: out.append(struct.pack('<3f3b', *v[:3], *(max(-127, min(127, round(x * 127))) for x in v[3:])))
        out.append(bytes([len(subs)]))
        for m, ix in subs.items(): out.append(text(m) + struct.pack(f'<I{len(ix)}H', len(ix), *ix))
    open(path, 'wb').write(b''.join(out))

# ------------------------------------------------------------------ cars: the colour in the picture says what a surface is
PAINT, WHITE, BLACK, GLASS, CHROME, LAMPS = 'Paint', 'White', 'Black', 'Glass', 'Chrome', 'Lamps'
CARS = {
    'Saloon': ('BasicCar', 'Car', {(94,160,242): PAINT, (255,255,255): PAINT, (117,112,143): BLACK, (90,235,235): GLASS, (243,230,65): LAMPS}),
    'Hatchback': ('SimpleCarShort', 'Car', {(94,160,242): PAINT, (255,255,255): PAINT, (117,112,143): BLACK, (90,235,235): GLASS}),
    'Taxi': ('Taxi', 'Taxi', {(232,223,115): 'TaxiYellow', (41,41,29): BLACK, (223,223,217): CHROME, (90,235,235): GLASS, (255,255,255): LAMPS}),
    'Police': ('CopCar', 'Cop', {(255,255,255): WHITE, (37,30,45): BLACK, (210,210,210): CHROME, (90,235,235): GLASS, (238,45,54): 'RedLamp', (94,160,242): 'BlueLamp'}),
    'Racer': ('RaceCar', 'RaceCar', {(254,241,243): PAINT, (222,44,70): WHITE, (27,27,33): BLACK, (195,195,195): CHROME, (243,230,65): LAMPS, (90,235,235): GLASS}),
}
AXLE, HALF_WIDTH, WHEEL = 1.35, 0.95, 0.33                  # where the game expects a car's wheels

def car(name, packs):
    file, pic, looks = CARS[name]
    base = packs + '/cars/x/Car Pack/'
    colour = picture(base + 'Blends/' + pic + 'Texture.png')
    faces = load(base + 'OBJ/' + file + '.obj')
    wheels = {o for _, _, o, _ in faces if 'Wheels' in o}
    body = [f for f in faces if f[2] not in wheels]
    ends = {}
    for o in wheels:
        lo, hi = box([p for f in faces if f[2] == o for p in f[0]])
        ends[o] = ((lo[2] + hi[2]) / 2, (lo[1] + hi[1]) / 2, (hi[1] - lo[1]) / 2)
    back, front = sorted(ends.values())
    k = AXLE * 2 / (front[0] - back[0])
    wide = HALF_WIDTH / max(abs(p[0]) for f in body for p in f[0])
    ground, radius = min(y - r for _, y, r in ends.values()), front[2]
    place = lambda p: (p[0] * wide, (p[1] - ground) * k, (p[2] - (front[0] + back[0]) / 2) * k)
    look = lambda uv: min(looks.items(), key=lambda c: sum((a - b) ** 2 for a, b in zip(c[0], colour(*uv))))[1]
    shell = []
    for poly, _, _, uv in outward(body):
        poly = [place(p) for p in poly]
        m = look(uv)
        if m == LAMPS: m = 'Headlight' if sum(p[2] for p in poly) > 0 else 'Taillight'
        shell.append((poly, m))
    have = {m for _, m in shell}
    shell += [l for l in lamps(shell) if l[1] not in have]
    parts = [part('Body', shell)]
    # One wheel does for all four: the front one on the left, with its outside towards the left of the car
    o = next(o for o in wheels if ends[o] == front)
    rim = [f for f in faces if f[2] == o and sum(p[0] for p in f[0]) > 0]
    lo, hi = box([p for f in rim for p in f[0]])
    mid, r = [(a + b) / 2 for a, b in zip(lo, hi)], (hi[1] - lo[1]) / 2
    tyre = []
    for poly, _, _, uv in outward(rim):
        q = [((p[0] - mid[0]) * wide, (p[1] - mid[1]) * k, (p[2] - mid[2]) * k) for p in poly]
        out = math.hypot(sum(p[1] for p in q), sum(p[2] for p in q)) / len(q)
        tyre.append((q, 'Hub' if max(math.hypot(p[1], p[2]) for p in q) < r * k * .72 else 'Tyre'))
    parts.append(part('Tyre', tyre, 50))
    lo, hi = box([p for q, _ in shell for p in q])
    wx = (mid[0]) * wide
    return parts, f'{name}: {lo[0]:.2f}..{hi[0]:.2f} wide, {lo[1]:.2f}..{hi[1]:.2f} high, {lo[2]:.2f}..{hi[2]:.2f} long; wheels at x {wx:.3f}, radius {r*k:.3f}'

def lamps(shell):
    """Lights for a car that has none: flat boxes standing just proud of its nose and tail."""
    out = []
    tris = [t for q, _ in shell for t in triangles(q)]
    for way, name, y0, y1 in ((1, 'Headlight', .48, .60), (-1, 'Taillight', .58, .72)):
        for side in (-1, 1):
            x0, x1 = sorted((side * .48, side * .80))
            def reach(x, y):
                best = None
                for a, b, c in tris:
                    d = (b[0]-a[0])*(c[1]-a[1]) - (b[1]-a[1])*(c[0]-a[0])
                    if abs(d) < 1e-9: continue
                    u = ((x-a[0])*(c[1]-a[1]) - (y-a[1])*(c[0]-a[0])) / d
                    v = ((b[0]-a[0])*(y-a[1]) - (b[1]-a[1])*(x-a[0])) / d
                    if u < 0 or v < 0 or u + v > 1: continue
                    z = a[2] + u*(b[2]-a[2]) + v*(c[2]-a[2])
                    if best is None or z * way > best * way: best = z
                return (best if best is not None else 2.0 * way) + .012 * way
            z = max((reach(x0 + (x1 - x0) * i / 4, y0 + (y1 - y0) * j / 4) for i in range(5) for j in range(5)), key=lambda z: z * way)
            p = [(x, y, z) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
            out.append((p if way > 0 else p[::-1], name))
    return out

# ------------------------------------------------------------------ guns: held at `grip`, which goes where the hand is
GUNS = {    # file, scale, grip (along, up), hand (up, along), muzzle, where the other hand goes
    'Pistol': ('Pistol_1', .12, (-.06, 0), (-.04, -.005), (1.48, .585), None),
    'Revolver': ('Revolver_1', .14, (-.05, -.09), (-.04, -.005), (1.74, .45), None),
    'SMG': ('SubmachineGun_2', .155, (-.05, -.08), (-.04, -.005), (2.25, .56), (1.55, .36)),
    'AssaultRifle': ('AssaultRifle_2', .165, (.02, 0), (-.04, -.005), (3.82, .57), (1.99, .38)),
    'Shotgun': ('Shotgun_3', .165, (.04, -.03), (-.015, -.01), (4.31, .22), (2.1, -.12)),
    'SniperRifle': ('SniperRifle_1', .155, (-.1, -.15), (-.015, -.01), (5.25, .27), (1.7, -.02)),
}
def gun(name, packs):
    file, k, grip, hand, muzzle, other = GUNS[name]
    faces = load(glob.glob(packs + '/guns/x/*/OBJ/' + file + '.obj')[0])
    # along +X and up +Y there; along +Z here, with -X to the right until it's mirrored
    put = lambda p: (-p[2] * k, (p[1] - grip[1]) * k + hand[0], (p[0] - grip[0]) * k + hand[1])
    shape = part('Gun', [([put(p) for p in q], 'Gun' + m) for q, m, _, _ in faces], 30)
    say = f'{name}: muzzle {tuple(round(x, 3) for x in put((*muzzle, 0)))}'
    if other: say += f' other hand {tuple(round(x, 3) for x in put((*other, 0)))}'
    return [shape], say

# ------------------------------------------------------------------ trees: standing on the origin with a plain trunk below them
TREES = {'Tree1': .95, 'Tree2': .95, 'Tree3': .85, 'Tree4': .95}     # how high up the trunk forks
def tree(name, packs):
    faces = load(glob.glob(packs + '/nature/x/*/OBJ/' + name + '.obj')[0])
    heights = {}
    for q, m, _, _ in faces: heights.setdefault(m, []).extend(p[1] for p in q)
    leaf = max(heights, key=lambda m: sum(heights[m]) / len(heights[m]))
    lo, hi = box([p for q, _, _, _ in faces for p in q])
    k = 4.9 / (hi[1] - lo[1])
    fl, fh = box([p for q, m, _, _ in faces if m != leaf for p in q if p[1] < lo[1] + .12 * (hi[1] - lo[1])])
    cx, cz = (fl[0] + fh[0]) / 2, (fl[2] + fh[2]) / 2
    wide = min(k, 2.1 / max(math.hypot(p[0] - cx, p[2] - cz) for q, _, _, _ in faces for p in q))      # not into the buildings beside it
    put = lambda p: ((p[0] - cx) * wide, (p[1] - lo[1]) * k, (p[2] - cz) * wide)
    made = sorted((([put(p) for p in q], 'Leaves' if m == leaf else 'Bark') for q, m, _, _ in faces), key=lambda f: f[1] != 'Leaves')
    low = lambda f: f[1] == 'Bark' and sum(p[1] for p in f[0]) / len(f[0]) < TREES[name]
    trunk = part('Trunk', [f for f in made if low(f)], 20)
    lo, hi = box(trunk[1])
    return [trunk, part('Canopy', [f for f in made if not low(f)], 20)], f'{name}: trunk {[round(x, 2) for x in lo[:3]]} to {[round(x, 2) for x in hi[:3]]}'

# ------------------------------------------------------------------ furniture: standing on the floor, facing +Z
FURNITURE = {   # file, quarter turns, size wanted (wide, high, deep)
    'Chair': ('Chair', 1, (.46, .96, .46)), 'CushionedChair': ('ChairCushioned', 1, (.48, 1.0, .48)),
    'Sofa': ('SofaDouble', 1, (2.0, .84, .95)), 'CoffeeTable': ('CoffeeTable', 1, (1.2, .42, .65)),
    'Table': ('Table', 0, (.95, .76, .95)), 'Bookcase': ('BookCaseLargeBooks', 1, (1.8, 2.2, .42)),
}
def furniture(name, packs):
    file, turns, size = FURNITURE[name]
    faces = outward(load(glob.glob(packs + '/furniture/x/*/OBJ/' + file + '.obj')[0]))
    def spin(p):
        for _ in range(turns): p = (-p[2], p[1], p[0])       # +X to +Z
        return p
    faces = [([spin(p) for p in q], m.split('.')[0]) for q, m, _, _ in faces]
    lo, hi = box([p for q, _ in faces for p in q])
    k = [s / (b - a) for s, a, b in zip(size, lo, hi)]
    put = lambda p: ((p[0] - (lo[0] + hi[0]) / 2) * k[0], (p[1] - lo[1]) * k[1], (p[2] - (lo[2] + hi[2]) / 2) * k[2])
    return [part(name, [([put(p) for p in q], m) for q, m in faces], 30)], None

def bake(job):
    kind, name, packs, out = job
    parts, say = {'car': car, 'gun': gun, 'tree': tree, 'furniture': furniture}[kind](name, packs)
    save(os.path.join(out, name + '.bytes'), parts)
    return (say + '\n   ' if say else '') + name + ' ' + '; '.join(f'{n} {len(v)} corners ' + ', '.join(f'{m} {len(i) // 3}' for m, i in s.items()) for n, v, s in parts)

if __name__ == '__main__':
    packs, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    jobs = [(kind, n, packs, out) for kind, names in (('car', CARS), ('gun', GUNS), ('tree', TREES), ('furniture', FURNITURE)) for n in names]
    with ProcessPoolExecutor(6) as pool:
        for line in pool.map(bake, jobs): print(line)
