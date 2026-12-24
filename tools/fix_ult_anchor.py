#!/usr/bin/env python3
"""Re-registers the ultimate frames on the hero's feet (審查部 12/24).

The ult sheets were centred on each frame's bounding box, effects included, so the body slid up to 200 px between
frames while the game kept the shadow and the skill's ring where the hero stands. Each frame is re-cut so that the
body sits where it does in idle. The game pivots sprites at bottom-centre, so only the canvas changes.

ANCHOR lists, per frame, the x of the body's centre over the feet in the ORIGINAL frame (thrown lanterns, wings and
ground effects not counted). Run again after re-importing a class from source: frames already fixed (width differs
from the original) are skipped.

  python3 tools/fix_ult_anchor.py
"""
import os
from PIL import Image

CHARS = os.path.join(os.path.dirname(__file__), '..', 'unity', 'Assets', 'Resources', 'Final', 'chars')
# class: (original width, idle body offset from canvas centre, anchors)
ANCHOR = {
    'acolyte': (762, -23, [337, 285, 367, 186, 181, 176]),
    'mage': (550, 17, [250, 324, 300, 190, 280, 280]),
    'merchant': (554, 0, [280, 265, 272, 374, 396, 272]),
    'thief': (826, 37, [450, 484, 438, 350, 364, 428]),
}

def main():
    for cid, (w0, idle_off, anchors) in ANCHOR.items():
        for i, ax in enumerate(anchors):
            path = os.path.join(CHARS, cid, f'ult_{i}.png')
            im = Image.open(path).convert('RGBA')
            if im.width != w0:
                print(f'{cid} ult_{i}: already fixed'); continue
            box = im.getchannel('A').point(lambda a: 255 if a > 8 else 0).getbbox()
            pivot = ax - idle_off                       # where the canvas centre has to be
            half = max(pivot - box[0], box[2] - pivot) + 4
            out = Image.new('RGBA', (half * 2, im.height), (0, 0, 0, 0))
            out.paste(im, (half - pivot, 0))
            out.save(path)
            print(f'{cid} ult_{i}: {w0} -> {out.width} px, body moved {w0 // 2 - pivot:+d} px')

if __name__ == '__main__':
    main()
