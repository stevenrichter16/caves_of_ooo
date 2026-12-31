"""Exercise outcome transitions, including duplicate NUnit names and partial runs."""
from collections import Counter
from contextlib import redirect_stderr, redirect_stdout
from io import StringIO
from pathlib import Path
import tempfile
import unittest
import xml.etree.ElementTree as ET

from cases import changes, main


def outcomes(*results):
    return Counter(('fixture.test', value) for value in results)


class OutcomeTests(unittest.TestCase):
    def test_repairs_and_restored_coverage(self):
        for old, want in [('Failed', 'improvement'), ('Skipped', 'restored'),
                          ('Inconclusive', 'restored')]:
            self.assertEqual([(want, 'fixture.test', old, 'Passed')],
                             list(changes(outcomes(old), outcomes('Passed'))))

    def test_no_coverage_credit_for_unresolved_cases(self):
        for old, new, expected in [('Passed', 'Failed', 'regression'),
                                   ('Failed', 'Inconclusive', 'inconclusive'),
                                   ('Passed', 'Skipped', 'skipped'),
                                   ('Inconclusive', 'Failed', 'regression')]:
            self.assertEqual(expected, next(changes(outcomes(old), outcomes(new)))[0])

    def test_names_and_multiplicity(self):
        self.assertFalse(list(changes(outcomes('Passed', 'Failed'), outcomes('Failed', 'Passed'))))
        self.assertEqual(['missing'], [r[0] for r in changes(outcomes('Passed', 'Passed'), outcomes('Passed'))])
        self.assertEqual(['improvement'], [r[0] for r in changes(outcomes('Passed', 'Failed'),
                                                                outcomes('Passed', 'Passed'))])
        self.assertEqual(['ambiguous', 'missing'], [r[0] for r in changes(outcomes('Failed', 'Skipped'),
                                                                       outcomes('Passed'))])
        delta = list(changes(outcomes('Passed'), Counter({('other', 'Passed'): 1})))
        self.assertEqual(['missing', 'new-pass'], [r[0] for r in delta])

    def test_compare_every_file_to_baseline(self):
        with tempfile.TemporaryDirectory() as tmp:
            def xml(name, *values):
                root = ET.Element('test-run')
                for i, value in enumerate(values):
                    ET.SubElement(root, 'test-case', fullname=f'fixture.{i}', result=value)
                path = Path(tmp)/name
                ET.ElementTree(root).write(path)
                return str(path)

            base = xml('baseline', 'Failed', 'Passed')
            repair = xml('repair', 'Passed', 'Passed', 'Passed')
            with redirect_stdout(StringIO()):
                self.assertEqual(0, main([base, repair, base, repair]))
                for outcome in ['Failed', 'Skipped', 'Inconclusive']:
                    self.assertEqual(1, main([base, xml('extra', 'Passed', 'Passed', outcome)]))
            out = StringIO()
            with redirect_stdout(out), redirect_stderr(StringIO()):
                self.assertEqual(1, main([base, xml('regress', 'Failed', 'Failed'), xml('empty'),
                                          xml('unknown', 'Broken'), xml('partial', 'Passed'), repair]))
            self.assertIn('regression\tfixture.1', out.getvalue())
            self.assertIn('missing\tfixture.1', out.getvalue())
            self.assertIn(f'delta\t{repair}\tok\tunchanged=1\timprovement=1\tnew-pass=1', out.getvalue())


class HeaderTests(unittest.TestCase):
    def test_teardown_is_not_a_repair(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)/"run.xml"
            root.write_text('<test-run total="1" result="Failed(Child)">'
                            '<test-case fullname="fixed" result="Failed"/></test-run>')
            for site, result in (('TearDown', 'Failed'), ('Child', 'Failed'), ('Child', 'Failed(Child)')):
                path = Path(tmp)/"new.xml"
                path.write_text(f'<test-run total="1" result="{result}"><test-suite result="Failed" site="{site}">'
                                '<test-case fullname="fixed" result="Passed"/></test-suite></test-run>')
                with self.subTest(site=site, result=result), redirect_stdout(StringIO()), redirect_stderr(StringIO()):
                    self.assertEqual(1, main([str(root), str(path)]))

    def test_inconsistent_declared_counts(self):
        with tempfile.TemporaryDirectory() as tmp:
            f = Path(tmp)/"unit.xml"
            for summary in ('total="2"', 'failed="1"', 'passed="0"', 'skipped="?"', 'result="Failed"'):
                f.write_text(f'<test-run {summary}><test-case fullname="ok" result="Passed"/></test-run>')
                with self.subTest(summary=summary), self.assertRaises(ValueError), redirect_stdout(StringIO()):
                    main([str(f)])


if __name__ == '__main__':
    unittest.main()
