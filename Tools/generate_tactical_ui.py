#!/usr/bin/env python3
"""Rebuild the small, transparent UI textures used by TacticalUI."""
from pathlib import Path
from PIL import Image, ImageDraw
import hashlib

ROOT = Path(__file__).resolve().parents[1] / 'Assets/Resources/TacticalUI'
ROOT.mkdir(parents=True, exist_ok=True)
S = 4

def canvas(w, h):
    im = Image.new('RGBA', (w*S, h*S))
    return im, ImageDraw.Draw(im)
def poly(draw, points, fill, outline=None, width=1):
    draw.polygon([(int(x*S), int(y*S)) for x,y in points], fill=fill)
    if outline:
        draw.line([(int(x*S), int(y*S)) for x,y in points+[points[0]]], fill=outline, width=width*S, joint='curve')
def line(draw, points, fill, width=1):
    draw.line([(int(x*S), int(y*S)) for x,y in points], fill=fill, width=width*S, joint='curve')
def ellipse(draw, box, fill, outline=None, width=1):
    draw.ellipse(tuple(int(v*S) for v in box), fill=fill, outline=outline, width=width*S)
def save(im, name):
    path = ROOT / (name+'.png')
    im.resize((im.width//S, im.height//S), Image.Resampling.LANCZOS).save(path)
    guid=hashlib.md5(('ttd-tactical-ui-'+name).encode()).hexdigest()
    (ROOT/(name+'.png.meta')).write_text('fileFormatVersion: 2\nguid: '+guid+'\n')

def panel(name, fill, edge, inner):
    im,d=canvas(64,64)
    points=[(10,1),(54,1),(63,10),(63,54),(54,63),(10,63),(1,54),(1,10)]
    poly(d,points,fill,edge,1)
    line(d,[(11,3),(53,3),(61,11)],inner,1)
    line(d,[(3,53),(11,61),(53,61)],inner,1)
    save(im,name)
panel('panel', '#24101bea','#74444a', '#4d2b31')
panel('button', '#30151ceF','#8b5d54', '#543039')
panel('button_hover', '#482019fa','#ffac3f', '#c27432')
panel('button_active', '#60301afF','#ffd27a', '#ff9c31')

# Icon silhouettes are deliberately simple and legible at HUD size.
def icon(name, kind):
    im,d=canvas(64,64)
    bone='#edc19b'; shade='#a86657'; red='#682838'; glow='#ff9b27'; dark='#29151d'
    if kind=='engine':
        poly(d,[(5,37),(13,25),(39,24),(54,29),(59,43),(7,43)],red,shade,2)
        poly(d,[(7,26),(8,13),(20,13),(24,25)],dark,bone,2)
        ellipse(d,(26,23,41,38),glow)
        for x in (24,30,37): line(d,[(x,20),(x+3,38)],bone,3)
        poly(d,[(43,20),(60,31),(56,39),(45,34)],bone,shade,1)
        poly(d,[(43,38),(59,46),(47,43)],bone)
    elif kind=='ballista':
        poly(d,[(5,39),(12,32),(53,32),(60,40),(55,45),(9,45)],red,shade,2)
        line(d,[(9,13),(18,28),(46,28),(55,13)],bone,4)
        line(d,[(9,13),(32,24),(55,13)],'#efb69b',1)
        line(d,[(32,33),(32,11)],bone,3)
        poly(d,[(28,14),(32,6),(36,14)],bone)
    else:
        poly(d,[(6,39),(14,32),(51,32),(59,40),(54,45),(10,45)],red,shade,2)
        for pts in [[(30,34),(15,27),(12,12),(27,24)],[(33,34),(47,25),(52,10),(38,24)],[(31,31),(25,19),(32,8),(38,20)]]:
            poly(d,pts,'#84a52f','#b5c65a',2)
        ellipse(d,(26,22,39,35),'#c68c25','#f6c05c',2)
    for x in (15,45):
        ellipse(d,(x-6,39,x+6,51),dark,shade,2)
        ellipse(d,(x-2,43,x+2,47),glow)
    save(im,name)
icon('icon_engine','engine'); icon('icon_ballista','ballista'); icon('icon_gastric','gastric')
for name,fill,edge in [('pa_on','#ffb332','#ffe0a0'),('pa_off','#50313a','#8a6260')]:
    im,d=canvas(18,12); poly(d,[(4,1),(17,1),(14,11),(1,11)],fill,edge,1); save(im,name)
im,d=canvas(64,10); poly(d,[(1,1),(63,1),(63,9),(1,9)],'#20121a','#926c62',1); save(im,'health_track')
im,d=canvas(64,6); poly(d,[(0,0),(64,0),(64,6),(0,6)],'#77c642'); line(d,[(0,1),(64,1)],'#b8e86d',1); save(im,'health_fill')
