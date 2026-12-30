"""Build KCLV launch emitter data with the same .mu writer and sprites as CZ-2/3.

Usage: python KIU/docs/LaunchParticles/emitters.py KIU/KIU_Chinese_Launch_Vehicle_pack/FX
No rocket meshes, colliders, plugins or external texture files are created here.
"""
from pathlib import Path
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'CZ23'))
from plume_particles import emitter


def build(out):
    for sprite in ('KIU-CZ23-Wisp.png', 'KIU-CZ23-Billow.png'):
        if not (out / sprite).is_file():
            raise FileNotFoundError(out / sprite)

    # Keep short-lived particles nozzle-local. World-space Unity systems can jump
    # in front of the engine on a KSP floating-origin shift during early ascent.
    def write(key, **parameters):
        name = 'KIU-Lift-' + key
        (out / (name + '.mu')).write_bytes(emitter(name, world=False, **parameters))

    # Neutral grey steam during startup. The red hypergolic ignition gas stays on YF-20.
    write('Steam', size=(1.2, 2.2), life=(1.18, 1.95), rate=(12, 16),
          velocity=10.0, spread=(4.7, 4.7, 4.1), radius=.025, growth=.55,
          texture='Billow',
          colors=[(.98, .93, .85, .025), (.93, .92, .90, .26),
                  (.81, .83, .85, .31), (.84, .86, .88, .14), (.94, .96, .99, 0)])

    # Each nozzle contributes one short wake. Stagger peak opacity downstream.
    write('Kerosene', size=(1.6, 2.7), life=(.84, 1.35), rate=(24, 30),
          velocity=31, spread=(3.7, 3.7, 5.9), radius=.008, growth=2.1,
          colors=[(1, .85, .63, 0), (.82, .76, .69, .098),
                  (.65, .65, .67, .145), (.7, .73, .75, .074), (.8, .81, .82, 0)])

    # Lower opacity for the light condensation around methane exhaust, including the
    # nine-nozzle case. Keep the Waterfall flame visible through overlapping trails.
    write('Methane', size=(1.4, 2.15), life=(.62, 1.05), rate=(19, 24),
          velocity=29, spread=(3.6, 3.6, 6.2), radius=.008, growth=2.2,
          colors=[(.94, .96, 1, 0), (.87, .89, .93, .052),
                  (.80, .84, .88, .081), (.8, .84, .88, .04), (.93, .95, .99, 0)])

    # Waterfall fallback for the large solid motors when RealPlume does not own smoke.
    write('Solid', size=(2.45, 3.55), life=(1.55, 2.5), rate=(28, 38),
          velocity=42, spread=(3.1, 3.1, 8.7), radius=.01, growth=.48,
          texture='Billow',
          colors=[(1, .80, .54, 0), (.94, .88, .78, .23),
                  (.86, .84, .80, .52), (.79, .79, .78, .32), (.76, .78, .8, 0)])


if __name__ == '__main__':
    if len(sys.argv) != 2 or not Path(sys.argv[1]).is_dir():
        raise SystemExit('Usage: python emitters.py <existing KCLV FX directory>')
    build(Path(sys.argv[1]))
