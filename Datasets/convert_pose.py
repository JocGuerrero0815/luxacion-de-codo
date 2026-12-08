import json
import math
import shutil
import sys
from collections import Counter
from datetime import datetime
from pathlib import Path
from urllib.parse import unquote

source = Path(r'C:/Users/joseg/Documentos PC/Yolo/Test_3')
target = Path(__file__).resolve().parent / 'codo_pose'
order = ['hombro', 'brazo', 'codo', 'antebrazo', 'mano']
annotation_file = Path(sys.argv[1]) if len(sys.argv) > 1 else source / 'data.json'
tasks = json.loads(annotation_file.read_text(encoding='utf-8'))
val_names = {p.name for p in (target / 'images/val').iterdir()}
rows = []
counts = Counter()
seen = set()
for task in tasks:
    name = Path(unquote(task['data']['img'])).name
    assert name not in seen, f'Imagen repetida: {name}'
    seen.add(name)
    annotations = [a for a in task['annotations'] if not a.get('was_cancelled')]
    assert len(annotations) == 1, f'{name}: se esperaba una anotacion'
    results = annotations[0]['result']
    boxes = [r for r in results if r['type'] == 'rectanglelabels']
    assert len(boxes) == 1, f'{name}: {len(boxes)} cajas'
    box = boxes[0]['value']
    assert box['rectanglelabels'] == ['Biomodelo'], f'{name}: clase inesperada'
    assert box.get('rotation', 0) == 0, f'{name}: caja rotada'
    x, y, w, h = [float(box[k])/100 for k in ['x','y','width','height']]
    assert w > 0 and h > 0 and x >= 0 and y >= 0 and x+w <= 1.000001 and y+h <= 1.000001, f'{name}: caja invalida'
    values = [0, x+w/2, y+h/2, w, h]
    points = {}
    for r in results:
        if r['type'] != 'keypointlabels':
            continue
        label = r['value']['keypointlabels'][0].lower()
        assert label in order and label not in points, f'{name}: punto desconocido o duplicado {label}'
        statuses = [s['value']['choices'] for s in results if s['type'] == 'choices' and s.get('from_name') == 'visibilidad' and s['id'] == r['id']]
        assert len(statuses) == 1 and statuses[0] in [['Visible'], ['Ocluido']], f'{name}: visibilidad invalida de {label}'
        visibility = 2 if statuses[0] == ['Visible'] else 1
        px, py = float(r['value']['x'])/100, float(r['value']['y'])/100
        assert 0 <= px <= 1 and 0 <= py <= 1, f'{name}: punto fuera de imagen'
        points[label] = [px, py, visibility]
        counts[visibility] += 1
    for label in order:
        values.extend(points.get(label, [0, 0, 0]))
        if label not in points:
            counts[0] += 1
    assert len(values) == 20 and all(math.isfinite(v) for v in values)
    image = source / 'data/images' / name
    if not image.is_file():
        image = source / 'imagenes' / name.split('-', 1)[-1]
    assert image.is_file(), f'Imagen no encontrada: {name}'
    rows.append((name, image, 'val' if name in val_names else 'train', values))
assert val_names <= seen, 'Faltan imagenes de validacion anteriores'
stamp = datetime.now().strftime('%Y%m%d_%H%M%S')
staging = target.with_name('codo_pose_staging_' + stamp)
backup = target.with_name('codo_pose_backup_' + stamp)
for split in ['train', 'val']:
    (staging / 'images' / split).mkdir(parents=True)
    (staging / 'labels' / split).mkdir(parents=True)
for name, image, split, values in rows:
    shutil.copy2(image, staging / 'images' / split / name)
    text = ' '.join(str(int(v)) if i == 0 or i >= 7 and (i-7)%3 == 0 else f'{v:.8f}' for i,v in enumerate(values))
    (staging / 'labels' / split / (Path(name).stem+'.txt')).write_text(text+'\n', encoding='utf-8')
(staging / 'data.yaml').write_text(f"path: '{target.as_posix()}'\ntrain: images/train\nval: images/val\nnames:\n  0: Biomodelo\nkpt_shape: [5, 3]\n", encoding='utf-8')
shutil.copy2(annotation_file, staging / 'annotations_source.json')
(staging / 'keypoint_order.json').write_text(json.dumps(order), encoding='utf-8')
for label_file in staging.glob('labels/*/*.txt'):
    tokens = label_file.read_text().split()
    assert len(tokens) == 20
    assert all(tokens[i] in ['0','1','2'] for i in [7,10,13,16,19])
target.rename(backup)
try:
    staging.rename(target)
except Exception:
    backup.rename(target)
    raise
print(json.dumps({'images': len(rows), 'splits': dict(Counter(r[2] for r in rows)), 'visibility': dict(counts), 'backup': str(backup), 'dataset': str(target)}, ensure_ascii=False))
