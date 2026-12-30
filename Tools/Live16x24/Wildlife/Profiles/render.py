"""Rebuild the wildlife profiles at native resolution. Requires Pillow.

Run with python3 -B render.py --check from this directory to verify all assets.
The Peat Works body uses its existing regional ink table in PeatWorksFigures.cs.
"""
import argparse
import re
import sys
from pathlib import Path
from PIL import Image
import aviary
import amphibians
import coils
import fangs
import maw
import nocturne
import pincers
import talons
import teeth
import throat
import waders

ROOT = Path(__file__).resolve().parents[4]
OUT = ROOT / 'Assets/Resources/Sprites/Live16x24/WildlifeProfiles'
REGION = ROOT / 'Assets/Scripts/Presentation/Rendering/PeatWorksFigures.cs'
BODIES = {
    'sky_sari': aviary.draw('sky_sari'),
    'brocchinia_sentinel': aviary.draw('brocchinia_sentinel'),
    'summit_singer': amphibians.body('SummitSinger'),
    'maw_toad': amphibians.body('MawToad'),
    'maw_toad_marsh': amphibians.body('MawToad-Marsh'),
    'glasspane_frog': amphibians.body('GlasspaneFrog'),
}


def centered(body):
    frame = Image.new('RGBA', (32, 32))
    frame.paste(body, (8, 16 - body.height // 2))
    return frame


def encounters(take=None):
    # Only the contact drawings turn to face the target. The source bodies
    # and all their field gestures retain their existing viewpoints.
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
    try:
        from wings import lantern_body
    finally:
        sys.path.pop(0)

    def wild(name):
        return Image.open(OUT.parent / 'Wildlife/Bodies' / ('wild_' + name + '.png')).convert('RGBA')

    common = OUT.parent.parent / 'Environment/grove_lantern_moth.png'
    lineup = (
        ('BrittleHound', teeth, wild('brittle_hound'), 0),
        ('SimaSteward', teeth, wild('sima_steward'), 2),
        ('GroveLanternMoth', nocturne, Image.open(common).convert('RGBA'), 0),
        ('CaveBat', nocturne, wild('cave_bat'), 0),
        ('GiantSpider', fangs, wild('giant_spider'), 2),
        ('GroveLanternMoth-Grove', nocturne, lantern_body(), 0),
    )
    output = Image.new('RGBA', (448, len(lineup) * 32))
    for row, (name, artist, body, choice) in enumerate(lineup):
        sequence = artist.frames(name, centered(body), choice if take is None else take)
        assert len(sequence) == (14 if artist is teeth else 10)
        for i, cel in enumerate(sequence):
            assert cel.mode == 'RGBA' and cel.size == (32, 32)
            assert set(cel.getchannel('A').tobytes()) == {0, 255}
            output.paste(cel, (i * 32, row * 32))
    return output


def ripostes(take=None):
    """Use the same ten resting cells as the field generator, including dusk."""
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
    try:
        from build import resident_bodies
        sources = dict(resident_bodies())
    finally:
        sys.path.pop(0)
    # Order matches WildlifeStrikeArt.Viper through NightReed. The short
    # reaches have their own angles, including when no damage was dealt.
    lineup = (
        ('Viper', coils, 0),
        ('Viper-Field', coils, 0),
        ('Viper-Field-Night', coils, 0),
        ('SariSnake', coils, 0),
        ('SariSnake-Field', coils, 0),
        ('Scorpion', pincers, 0),
        ('Magpie', waders, 0),
        ('Reedfrog', waders, 0),
        ('Reedfrog-Marsh', waders, 0),
        ('Reedfrog-Marsh-Night', waders, 0),
    )
    output = Image.new('RGBA', (20 * 32, len(lineup) * 32))
    for row, (name, artist, choice) in enumerate(lineup):
        native = sources[name]
        assert native.size == (16, 24)
        sequence = artist.frames(name, centered(native), choice if take is None else take)
        assert len(sequence) == 20
        for i, cel in enumerate(sequence):
            assert cel.size == (32, 32) and cel.mode == 'RGBA'
            assert set(cel.getchannel('A').tobytes()) == {0, 255}
            x, y, right, bottom = cel.getbbox()
            assert x > 0 and y > 0 and right < 32 and bottom < 32, (name, i)
            output.paste(cel, (i * 32, row * 32))
    return output


def strikes(choice=None):
    # The three takes are preserved as editable drawings. Ship one row per
    # owner and one for the separate airborne Stoop action.
    output = Image.new('RGBA', (320, 224))
    for row, (name, body) in enumerate(BODIES.items()):
        draw = (talons if row < 2 else maw if row in (3, 4) else throat).frames
        # The glass frog reaches with both hands, keeping the heart in view.
        take = choice if choice is not None else int(name == 'glasspane_frog')
        sequence = draw(name, centered(body), take)
        assert len(sequence) == 10
        for i, cel in enumerate(sequence):
            assert cel.size == (32,32) and cel.mode == 'RGBA'
            output.paste(cel, (32*i,32*row))
    flight = talons.flight()
    assert len(flight) == 6
    for i, cel in enumerate(flight):
        output.paste(cel, (32*i,192))
    return output


def region(check):
    original = REGION.read_text()
    ink, rows = amphibians.BODIES['MawToad-Marsh']
    for symbol, color in ink.items():
        assert f"'{symbol}' => 0x{color}" in original
    assert all(set(row) == {'.'} for row in (*rows[:8], rows[23]))
    block = ',\n'.join(f'            "{line}"' for line in rows[8:23])
    expected, count = re.subn(r'(private static readonly string\[\] Maw =\n        \{\n).*?(\n        \};)',
                              lambda match: match[1] + block + match[2], original, flags=re.S)
    assert count == 1
    if check:
        assert expected == original, 'Regional maw differs'
    elif expected != original:
        REGION.write_text(expected)


def write(target, image, check):
    assert image.mode == 'RGBA' and set(image.getchannel('A').tobytes()) == {0, 255}
    if check:
        with Image.open(target) as actual:
            assert actual.mode == image.mode and actual.size == image.size
            assert actual.tobytes() == image.tobytes(), target.name
    else:
        image.save(target)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check', action='store_true')
    parser.add_argument('--bodies-only', action='store_true')
    args = parser.parse_args()
    region(args.check)
    for name, body in BODIES.items():
        expected = 16 if name in ('sky_sari', 'brocchinia_sentinel', 'summit_singer') else 24
        assert body.size == (16, expected)
        if name != 'maw_toad_marsh':
            write(OUT / ('profile_' + name + '.png'), body, args.check)
    print('Five native bodies and the Peat Works relief')
    if not args.bodies_only:
        write(OUT / 'wildlife_strikes.png', strikes(), args.check)
        write(OUT / 'wildlife_contacts.png', encounters(), args.check)
        write(OUT / 'wildlife_riposte.png', ripostes(), args.check)


if __name__ == '__main__':
    main()
