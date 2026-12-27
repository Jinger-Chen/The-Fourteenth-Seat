"""Extract only the original vector letterforms, without running the scene's export script."""
import json,ast
from pathlib import Path
project=Path(__file__).resolve().parent
if not (project/'Assets').exists():project=project/'Unity'
source=project/'Assets/GalleryOpening/Writing/Source/make_houy_script.py'
nodes=ast.parse(source.read_text()).body
shapes=next(ast.literal_eval(n.value) for n in nodes if isinstance(n,ast.Assign) and n.targets[0].id=='SIGNS')
assert len(shapes)==14
Path(__file__).with_name("HouySigns.json").write_text(json.dumps(shapes,indent=1))
