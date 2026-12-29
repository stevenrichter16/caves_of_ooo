import importlib.util
import pathlib
import shutil
import subprocess
import sys

work = pathlib.Path(__file__).resolve().parent
helper = work.with_name('EquipmentPlacement20261129') / 'packaged-equipment.py'
spec = importlib.util.spec_from_file_location('packaged_equipment', helper)
play = importlib.util.module_from_spec(spec)
spec.loader.exec_module(play)
package = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else work.parent.parent / 'builds/mac-route-source-labels-20261201'
source = next(pathlib.Path(sys.argv[1]).iterdir()) if len(sys.argv) > 1 else next((work.parent.parent / 'checkpoints/SettlingTrayCue20261127/Ready3610').iterdir())
receipt = {'archive': str(source), 'game': source.name, 'files': play.pins(source)}
metadata = play.read_json(source / 'Quick.json')
assert metadata['GameID'] == source.name and metadata['Turn'] >= 0, metadata
play.ROOT = work
play.SOURCE = source / 'Quick.json'
play.fixture = lambda: (receipt, source, metadata)
subprocess.run(['/usr/bin/codesign', '--verify', '--deep', '--strict', str(package / 'CavesOfOoo.app')], check=True)
run = play.PackagedRun(package)
run.input = work.with_name('StandaloneMac4d4b20261129') / 'route-input'
manifest = play.read_json(package / 'input-pins.json')
build = play.read_json(package / 'build-report.json')
assert manifest['commit'] == build['commit']
assert build['result'] == 'Succeeded' and build['errors'] == 0
run.app_pins = play.pins(run.app)
run.retained = manifest['retainedApps']
assert all(play.pins(pathlib.Path(app)) == pins for app, pins in run.retained.items())
run.protect()
try:
    run.launch('starting')
    print('READY', run.output, flush=True)
    for line in sys.stdin:
        args = line.split()
        if not args: continue
        if args[0] == 'quit': break
        if args[0] == 'repeat':
            n = int(args[1])
            assert 1 <= n <= 150
            run.keys(*([args[2]] * n))
            print('REPEATED', n, args[2], flush=True)
        elif args[0] == 'snap':
            run.screenshot(args[1]); print((run.output / (args[1] + '.txt')).read_text(), flush=True)
        elif args[0] == 'save':
            files = [run.slot / name for name in ('Quick.sav.gz', 'Quick.json')]
            before = [file.stat().st_mtime_ns for file in files]
            run.keys('F5')
            play.until(lambda: all(file.stat().st_mtime_ns != pin for file, pin in zip(files, before)), 'Private F5 did not finish')
            destination = work / args[1] / source.name
            destination.mkdir(parents=True)
            for name in play.pins(run.slot): shutil.copy2(run.slot / name, destination / name)
            print('SAVED', destination, play.read_json(destination / 'Quick.json')['Turn'], flush=True)
        elif args[0] == 'relaunch':
            run.stop(); run.launch(args[1]); print('RELAUNCHED', args[1], flush=True)
        else:
            run.keys(*args)
            print('KEYS', args, flush=True)
finally:
    try: run.stop()
    finally: run.restore()
print('COMPLETE', run.output, flush=True)
