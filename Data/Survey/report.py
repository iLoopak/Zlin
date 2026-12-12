"""Export only the route, timing and clearance records from local Unity runs."""
from pathlib import Path
import subprocess,sys
base=Path(__file__).parent
checks=base.parent.parent/'Checks'
lines=['Zlín / macOS / Unity 6000.3.29f1 / Apple M2','2026-12-12']
for run,description in [
    ('extension-base','c567abf, -realtime, 1280 × 720'),
    ('east-final','-realtime, 1280 × 720'),
    ('east-link','-link, 1280 × 720'),
    ('east-record','-recordEdge, 1280 × 720'),
    ('east-south','-south, 1024 × 640'),
    ('extension-plan','-site, 916 × 590')]:
 records=(checks/run/'player.log').read_text().splitlines()
 assert any(line.startswith('ROUTE PASS') for line in records),run
 lines.extend(['',run+'    '+description])
 lines.extend(line for line in records if line.startswith(('ROUTE ','TIMING ','MOVEMENT ','CROSS ','SOUTH ')))
lines.extend(['','Site.bytes',subprocess.check_output([sys.executable,str(base/'check-east.py')],text=True)])
(checks/'Extension'/'results.txt').write_text('\n'.join(lines))
