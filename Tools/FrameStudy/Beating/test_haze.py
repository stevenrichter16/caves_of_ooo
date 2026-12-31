"""Run with python3 -B -m unittest discover -s Tools/FrameStudy/Beating."""
import unittest

from timings import verify_fog


class TestHaze(unittest.TestCase):
    states = [('coast','1','18','36000','0'), ('coast','2','18','36000','0')]
    first = '[CompareHaze] coast-walk 1 bytes=3072000 image=' + 'a'*32
    second = '[CompareHaze] coast-walk 2 bytes=3072000 image=' + 'b'*32

    def test_valid(self):
        self.assertEqual((2,6144000,2),
                         verify_fog('record',self.first+'\n'+self.second,self.states,True))

    def test_missing_or_damaged_evidence(self):
        a,b=self.first,self.second
        for rows in [[], [a], [b,a], [a,a], [a,b,b], [a,b[:-1]], [a,b+'0'],
                     [a,b.replace('3072000','15')], [a,b.replace('coast','path')]]:
            with self.subTest(rows=rows), self.assertRaises(SystemExit):
                verify_fog('record','\n'.join(rows),self.states)

    def test_revealed_mask_does_not_verify_changing_sight(self):
        same=self.first+'\n'+self.first.replace('walk 1','walk 2')
        self.assertEqual((2,6144000,1),verify_fog('record',same,self.states))
        with self.assertRaises(SystemExit):
            verify_fog('record',same,self.states,True)


    def test_constant_route_cannot_hide_in_a_moving_batch(self):
        still=self.first+'\n'+self.first.replace('walk 1','walk 2')
        log=still+'\n'+(self.first+'\n'+self.second).replace('coast','dune')
        states=self.states+[('dune',*s[1:]) for s in self.states]
        with self.assertRaisesRegex(SystemExit,'coast'):
            verify_fog('record',log,states,True)
