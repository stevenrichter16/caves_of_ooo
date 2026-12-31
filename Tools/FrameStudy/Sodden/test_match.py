"""Run python3 -B Tools/FrameStudy/Sodden/test_match.py before comparing films."""
from pathlib import Path
from tempfile import TemporaryDirectory
import subprocess
import unittest

from match import difference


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


if __name__ == '__main__':
    unittest.main()
