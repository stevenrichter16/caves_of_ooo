import importlib.util
from pathlib import Path
import subprocess
import sys

work = Path(__file__).resolve().parent
helper = work.with_name('EquipmentPlacement20261129') / 'packaged-equipment.py'
spec = importlib.util.spec_from_file_location('packaged_equipment', helper)
packaged = importlib.util.module_from_spec(spec)
spec.loader.exec_module(packaged)
archive = work.with_name('PeatWorksPaidClay20261129') / 'archives' / 'Booked'
source = next(archive.glob('*/Quick.json')).parent
receipt = {'archive': str(source), 'game': source.name, 'files': packaged.pins(source)}
packaged.ROOT = work
packaged.SOURCE = source / 'Quick.json'
packaged.fixture = lambda: (receipt, source, packaged.read_json(source / 'Quick.json'))
package = Path(sys.argv[1])
run = packaged.PackagedRun(package)
run.input = work.with_name('StandaloneMac4d4b20261129') / 'route-input'
run.geometry_source = helper.parent / 'equipment-ocr.swift'
subprocess.run(['/usr/bin/codesign', '--verify', '--deep', '--strict', str(run.app)], check=True)
run.verify_package()
run.protect()
try:
    run.launch('peat-booked')
    run.keys('C', 'Right')
    run.screenshot('camp-box-blocked', contains=('camp box', 'reserved in this box', 'payment held', 'step off the loading square'))
    print('Camp box pickup status is visible after Continue, including the blocked loading square.', flush=True)
finally:
    try:
        run.stop()
    finally:
        run.restore()
