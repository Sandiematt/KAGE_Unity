"""Run before render.py: takes the skirt from the working copy beside this file, and not from characters/, which the other parts are using."""
import importlib.util, os, sys
sys.dont_write_bytecode = True
sys.path.insert(0,'D:/GAME DEV/KAGE/kage_unity/Tools/kage_combat')
import characters
here = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location('characters.akari_skirt',os.path.join(here,'work_skirt.py'))
module = importlib.util.module_from_spec(spec); sys.modules['characters.akari_skirt'] = module; spec.loader.exec_module(module); characters.akari_skirt = module
