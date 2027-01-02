#!/usr/bin/env python3
"""Cut the generated UI sheets into the transparent textures consumed by Unity."""
from pathlib import Path
from PIL import Image
import hashlib

root = Path(__file__).resolve().parents[1]
sources = root / 'Docs/Concept Art/Sources UI'
target = root / 'Assets/Resources/Art/TacticalUI'

def save(name, image):
    path = target / (name + '.png')
    image.save(path)
    meta = Path(str(path) + '.meta')
    if not meta.exists():
        guid = hashlib.md5(('ttd-generated-ui-' + name).encode()).hexdigest()
        meta.write_text('fileFormatVersion: 2\nguid: ' + guid + '\n')

def fit(image, size):
    image.thumbnail(size, Image.Resampling.LANCZOS)
    result = Image.new('RGBA', size)
    result.alpha_composite(image, ((size[0]-image.width)//2, (size[1]-image.height)//2))
    return result

sheet = Image.open(sources / 'panneaux-boutons.png').convert('RGBA')
save('button', fit(sheet.crop((42, 80, 735, 265)), (384, 104)))
save('button_hover', fit(sheet.crop((785, 80, 1490, 270)), (384, 104)))
save('button_active', fit(sheet.crop((785, 80, 1490, 270)), (384, 104)))
save('panel', fit(sheet.crop((38, 318, 900, 945)), (384, 280)))
save('reward_card', fit(sheet.crop((1000, 320, 1475, 935)), (224, 288)))

icons = Image.open(sources / 'icones-ameliorations.png').convert('RGBA')
boxes = {
    'arrow': (45, 70, 475, 270), 'triple': (540, 28, 980, 285),
    'explosion': (1020, 12, 1500, 320), 'acid': (160, 325, 350, 638),
    'puddle': (520, 345, 990, 625), 'shield': (1100, 325, 1410, 645),
    'heart': (105, 650, 440, 1010), 'tendons': (535, 665, 980, 995),
    'repair': (1045, 650, 1460, 1015),
}
for name, bounds in boxes.items():
    save('reward_' + name, fit(icons.crop(bounds), (192, 192)))
