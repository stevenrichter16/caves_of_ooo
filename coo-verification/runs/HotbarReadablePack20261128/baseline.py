from importlib import import_module
from play_helpers import *
snap = import_module('caravan-media').snap
snap('01-previous-hotbar')
keys('I')
snap('02-previous-inventory')
