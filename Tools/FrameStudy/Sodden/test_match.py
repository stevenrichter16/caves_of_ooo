"""Run python3 -B Tools/FrameStudy/Sodden/test_match.py before comparing films."""
from pathlib import Path
from tempfile import TemporaryDirectory
import subprocess
import unittest

from match import difference
from film import at, clock, compare, opening


class PixelCounts(unittest.TestCase):
    def test_sparse_changes_and_boundaries(self):
        with TemporaryDirectory() as root:
            a, b = (Path(root)/name for name in ('before.png', 'after.png'))
            def write(*args):
                subprocess.run(['magick',str(a),*args,'PNG24:'+str(b)],check=True)
            subprocess.run(['magick','-size','1920x1080','xc:#101010',
                            'PNG24:'+str(a)],check=True)
            # Equivalent pixels in a separately encoded image.
            write('-set','comment','same RGB')
            self.assertEqual(difference(a,b),(0,0))
            # A single low red bit in the world, well below 1% of the frame.
            write('-fill','#111010','-draw','point 0,0')
            self.assertEqual(difference(a,b),(1,1))
            write('-fill','#101011','-draw','point 1463,919 point 1463,920',
                  '-fill','#101110','-draw','point 1464,918 point 1,10',
                  '-fill','#111010','-draw','point 0,0 point 1919,1079')
            self.assertEqual(difference(a,b),(6,3))
            # A hot pixel counts once, even when all three channels change.
            write('-fill','#ffffff','-draw','rectangle 0,0 1919,1079')
            self.assertEqual(difference(a,b),(1920*1080,1464*920))


class Films(unittest.TestCase):
    def test_ordinary_sight_can_be_open_but_cannot_use_reveal(self):
        with TemporaryDirectory() as directory:
            folder = Path(directory)
            (folder / 'done').touch()
            spec = ('14.2.0', '53', '6', '9690')

            def mark(visible):
                (folder / 'marks.tsv').write_text(
                    'name\tzone\tx\ty\ttick\tvisible\n'
                    f'dark\tOverworld.14.2.0\t53\t6\t9690\t{visible}\n')

            for count in (1781, 2000):
                mark(count)
                opening(folder, spec, 'dark', True)
                with self.assertRaises(SystemExit):
                    opening(folder, spec, 'dark', False)
            (folder / 'design.txt').touch()
            opening(folder, spec, 'dark', False)
            with self.assertRaises(SystemExit):
                opening(folder, spec, 'dark', True)
            mark(1781)
            with self.assertRaises(SystemExit):
                opening(folder, spec, 'dark', False)

    def test_presentation_order_and_an_unchanged_average(self):
        clock('1/48000', [0, 1600, 800, 2400], 4)
        for points in ([0, 800, 800, 2400], [0, 801, 1599, 2400], [0, 1600, 2400]):
            with self.assertRaises(SystemExit):
                clock('1/48000', points, 4)

    def test_half_intervals_use_the_recorder_clock(self):
        self.assertEqual([at(i) for i in (0, 1, 2, 7, 22, 29)], [0, 3, 5, 18, 55, 73])

    def test_camera_exception_cannot_hide_a_changed_turn(self):
        def sample(i, **updates):
            fields = dict(command='R' if i == 1 else '-', xWorld='41', yWorld='12',
                          x='41', y='12', tick='4350', rain='False', level='0')
            return dict(fields, **updates)

        def clip(change=None, **updates):
            return ('same mark', 0, [sample(i, **updates) if i == change else sample(i)
                                     for i in range(32)])

        a = clip()
        self.assertFalse(compare(a, a, False))
        b = clip(2, xWorld='42')
        with self.assertRaises(SystemExit):
            compare(a, b, False)
        self.assertEqual(compare(a, b, True), [2])
        for altered in (clip(0, xWorld='42'), clip(31, xWorld='42'), clip(25, xWorld='42'),
                        clip(3, yWorld='14'), clip(2, xWorld='42', x='42'),
                        clip(1, command='D'), clip(2, rain='True'), clip(2, tick='4360'),
                        clip(3, level='1'), ('same mark', 1, a[2])):
            with self.assertRaises(SystemExit):
                compare(a, altered, True)


if __name__ == '__main__':
    unittest.main()
