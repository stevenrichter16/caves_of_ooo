from ground import *
if __name__=='__main__':
 prefix=sys.argv[1]
 for key in sys.argv[2:]:
  report(prefix+key,src,[('setup','prepare-pull'),('cast','tap Digit3;wait .29;tap '+dict(pull='Numpad6',blocked='Numpad8',cancel='Escape')[key])])
