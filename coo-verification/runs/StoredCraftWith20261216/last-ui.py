from pathlib import Path
r=Path(__file__).parent
exec((r/'bag-play.py').read_text().replace("w='boxed'", "w='final'").replace("'made-save'","'final-save'").replace("'made-continue'","'final-continue'").replace("'made-continue/pantry.txt'","'final-continue/pantry.txt'"))
assert 'Preview' in (r/'final/browse.labels.txt').read_text()
assert 'installed camp bench' in (r/'final/browse.labels.txt').read_text().split('Uses 1')[-1]
assert stock()==(r/'final-continue'/'pantry.txt').read_text().splitlines()[-1]
