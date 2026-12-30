"""Build the KCLV YF-20 family smoke emitters. Python 3, standard library only.

Usage: python plume_particles.py <KIU_Chinese_Launch_Vehicle_pack/FX>
All values below use Unity's XYZ coordinates, metres, seconds and straight RGBA.
Only particle data is written. These MU files contain no rocket mesh or collider.
"""
from math import floor, hypot
from pathlib import Path
import random
from struct import pack
import sys
import zlib


def noise_field(size, rng):
    """Smoothstep-interpolated lattice noise sampled within a unit square."""
    grid = [[rng.random() for _ in range(size+1)] for _ in range(size+1)]

    def fade(v):
        return v*v*(3-2*v)

    def sample(u, v):
        u, v = u*size, v*size
        x, y = floor(u), floor(v)
        a, b = fade(u-x), fade(v-y)
        lo = grid[y][x]*(1-a) + grid[y][x+1]*a
        hi = grid[y+1][x]*(1-a) + grid[y+1][x+1]*a
        return lo*(1-b) + hi*b

    return sample


def sprite(size=256):
    """A fully tapered, irregular billow with white RGB to avoid dark mip edges."""
    rng = random.Random(20250424)
    octaves = [noise_field(n, rng) for n in (4, 9, 18, 37, 73)]
    weights = (.4, .27, .17, .11, .05)
    rows = bytearray()
    for y in range(size):
        rows.append(0)
        for x in range(size):
            u, v = (x+.5)/size, (y+.5)/size
            r = 2*hypot(u-.5, v-.5)
            n = sum(w*f(u, v) for f,w in zip(octaves, weights))
            edge = min(1., max(0., (1.-r)*1.82))
            a = edge*edge*(3-2*edge)*min(1., max(0., 2.1*n-.31*r-.28))
            rows.extend((255, 255, 255, round(255*a)))

    return png(size, rows)


def billow(size=256, slices=23):
    """Project a turbulent puff with internal shadows for the slow pad exhaust.

    March from the front of the puff towards the back. Accumulate the optical
    depth along a second, oblique ray for the incident light. Random rotation in
    the emitter breaks up the outline without needing a flipbook or extra draws.
    """
    from math import exp, sqrt
    rng = random.Random(20250425)
    layers = [(noise_field(n, rng), w, rng.uniform(-.18, .18), rng.uniform(-.18, .18))
              for n, w in [(6, .48), (13, .255), (25, .15), (48, .078), (96, .037)]]
    dim = size * size
    trans = [1.] * dim
    tint = [0.] * dim
    shadow = [1.] * dim
    step = max(1, round(size * .65 / slices))
    for i in range(slices):
        z = 2. * (i + .5) / slices - 1.
        previous = shadow
        shadow = [1.] * dim
        for y in range(size):
            v = (y + .5) / size
            dist2 = (2.*v - 1.)**2 + z*z
            if dist2 > 1.:
                continue
            for x in range(size):
                u = (x + .5) / size
                d2 = (2.*u - 1.)**2 + dist2
                if d2 >= 1.:
                    continue
                j = y*size + x
                light = previous[j - step*size + step] if y >= step and x + step < size else 1.
                turb = sum(w * f(.5 + .65*(u-.5) + dx*z*.8,
                                 .5 + .65*(v-.5) + dy*z*.8) for f,w,dx,dy in layers)
                r = sqrt(d2)
                strength = min(1., max(0., (.68 - r + 1.67*(turb - .5)) * 4.8))
                strength *= min(1., (1.-r)*11.)
                a = 1. - exp(-.222 * strength)
                shadow[j] = light * exp(-.515 * strength)
                tint[j] += trans[j] * a * (.486 + .514 * light)
                trans[j] *= 1. - a
    rows = bytearray()
    for j in range(dim):
        if j % size == 0:
            rows.append(0)
        a = 1. - trans[j]
        val = 255 if a < .0001 else min(255, round(255 * (tint[j] / a)**1.142))
        rows.extend((val, val, val, round(255 * a)))
    return png(size, rows)


def png(size, rows):
    def chunk(tag, body):
        return pack('>I', len(body)) + tag + body + pack('>I', zlib.crc32(tag+body))

    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', pack('>IIBBBBB', size, size, 8, 6, 0, 0, 0))
            + chunk(b'IDAT', zlib.compress(rows, 9)) + chunk(b'IEND', b''))


def emitter(name, *, size, life, rate, velocity, spread, radius, growth, colors, world=True, texture="Wisp"):
    """Little-endian KSP .mu v4, one emitter child and one particle material."""
    data = bytearray()

    def ints(*v):
        data.extend(pack('<%di' % len(v), *v))

    def floats(*v):
        data.extend(pack('<%df' % len(v), *v))

    def label(v):
        raw = v.encode('ascii')
        assert len(raw) < 128
        data.append(len(raw))
        data.extend(raw)

    def transform(v):
        label(v)
        floats(0, 0, 0, 0, 0, 0, 1, 1, 1, 1)
        ints(24)  # Tag and layer
        label('Untagged')
        ints(1)

    ints(76543, 4)
    label(name)
    transform(name)
    ints(0)  # Child
    transform(name + 'FX')
    ints(31)  # KSPParticleEmitter
    data.append(0)  # No autoplay
    ints(0)  # Ellipsoid
    floats(radius, radius, radius*.5, 1, 1, 1)
    floats(1, 1, 1, 1)
    data.append(int(world))
    floats(*size, *life)
    ints(*rate)
    floats(0, 0, 0, 0, 0, velocity, *spread, 0, 0, .52)
    data.extend((1, 1))  # Random rotation, animate color
    assert len(colors) == 5
    for color in colors:
        assert len(color) == 4
        floats(*color)
    floats(0, 0, 0, 0, 0, 0, growth, 0, 0, 0, 0, 0, 0, 1)
    data.extend((0, 0))  # No shadows
    floats(0, 0, .7)
    ints(0, 1, 1, 1, 0)
    ints(1, 10, 1)  # End child, materials
    label(name + 'Mat')
    label('KSP/Particles/Alpha Blended')
    ints(3)
    label('_TintColor')
    ints(0)
    floats(.5, .5, .5, .5)
    label('_MainTex')
    ints(4, 0)
    floats(1, 1, 0, 0)
    label('_InvFade')
    ints(3)
    floats(1.5)
    ints(12, 1)  # Textures
    label('KIU-CZ23-' + texture + '.png')
    ints(0)
    return data


def build(out):
    (out/'KIU-CZ23-Wisp.png').write_bytes(sprite())
    (out/'KIU-CZ23-Billow.png').write_bytes(billow())
    # Fired once by the engine's engage event. The gas drifts away from the pad.
    (out/'KIU-CZ23-Start.mu').write_bytes(emitter(
        'KIU-CZ23-Start', size=(1.94, 3.31), life=(1.8, 3.05), rate=(12, 18),
        velocity=-7.05, spread=(2.02, 2.02, 3.8), radius=.003, growth=.48,
        colors=[(.245,.009,.012,.965), (.614,.031,.008,.921), (1.,.384,.012,.611),
                (1.,.537,.026,.154), (.72,.62,.54,0)]))
    # A short-lived lateral roll of entrained exhaust at ground start, dense air only.
    (out/'KIU-CZ23-Roll.mu').write_bytes(emitter(
        'KIU-CZ23-Roll', size=(3.55, 5.18), life=(7.06, 11.88), rate=(14, 18),
        velocity=4.54, spread=(1.89, 1.96, 3.39), radius=.01, growth=.141, texture="Billow",
        colors=[(.975,.422,.105,.245), (.855,.603,.409,.517), (.799,.681,.572,.568),
                (.925,.844,.761,.285), (1.,.98,.954,0)]))
    # A faint, fast mixing tail downstream, separate from the ignition puff.
    (out/'KIU-CZ23-Trail.mu').write_bytes(emitter(
        'KIU-CZ23-Trail', size=(1.75, 2.95), life=(.54, .86), rate=(23, 29),
        velocity=30., spread=(3.9, 3.9, 6.8), radius=.002, growth=5.,
        colors=[(1.,.55,.36,0), (.98,.405,.248,.051), (.95,.56,.35,.049),
                (.79,.71,.66,.022), (.85,.82,.79,0)]))


if __name__ == '__main__':
    if len(sys.argv) != 2 or not Path(sys.argv[1]).is_dir():
        raise SystemExit('Usage: python plume_particles.py <existing FX directory>')
    build(Path(sys.argv[1]))
