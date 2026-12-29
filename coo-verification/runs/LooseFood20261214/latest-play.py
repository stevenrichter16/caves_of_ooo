from pathlib import Path
import runpy
folder=Path(__file__).resolve().parent
case=runpy.run_path(str(folder/'eat-in-place.py'))
case['run']('final-floor','../TakeOne20261214/world-one-saved')
