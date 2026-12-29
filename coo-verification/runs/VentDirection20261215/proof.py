from timber import *
import traceback
for fn,w,s in [(cut,'final-grove','../WaterFromPack20261214/grove-walk-beside'),(reload,'grove-continued','final-grove-cut'),(hollow,'final-log','peat-log-beside')]:
 if (r/s).is_dir():
  try:fn(w,s)
  except Exception:traceback.print_exc()
