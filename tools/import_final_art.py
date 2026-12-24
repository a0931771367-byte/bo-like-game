#!/usr/bin/env python3
"""Imports the art department's final-production batches into the Unity project.

    python3 tools/import_final_art.py <folder holding batch1-swordsman/, batch2-chapter1/, ...>

Writes unity/Assets/Resources/Final/** plus Final/manifest.json (frame lists, reference heights, timings).
Only content the game already has data for is imported (6 classes, chapters 1-3); folder names are mapped to the
game's ids here. Safe to re-run: files are overwritten, Unity .meta files are left alone.
"""
import json, os, re, shutil, sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'Final')
MAX_SPRITE = 1024

CLASSES = {  # game class id -> (frames folder, file prefix)
    'swordsman': ('batch1-swordsman/frames', 'swordsman'),
    'mage': ('batch4-mage-ranger/mage/frames', 'mage'),
    'archer': ('batch4-mage-ranger/ranger/frames', 'ranger'),
    'merchant': ('batch7-later-classes/artificer/frames', 'artificer'),
    'acolyte': ('batch7-later-classes/priest/frames', 'priest'),
    'thief': ('batch7-later-classes/assassin/frames', 'assassin'),
}
ENEMIES = {  # game enemy id -> art folder
    'jelly': 'batch2-chapter1/enemies/pudding_purple',
    'fireJelly': 'batch2-chapter1/enemies/pudding_fire',
    'bug': 'batch2-chapter1/enemies/beetle',
    'ironBug': 'batch2-chapter1/enemies/iron_beetle',
    'wolf': 'batch2-chapter1/enemies/wolf',
    'jellyKing': 'batch2-chapter1/enemies/colossus',
    'nightWolf': 'batch5-chapter2/enemies/night_wolf',
    'bee': 'batch5-chapter2/enemies/bee',
    'flower': 'batch5-chapter2/enemies/flower',
    'mushroom': 'batch5-chapter2/enemies/poison_mushroom',
    'treant': 'batch5-chapter2/enemies/treant',
    'sandworm': 'batch6-chapter3/enemies/sandworm',
    'cactusTurret': 'batch6-chapter3/enemies/cactus_turret',
    'mummy': 'batch6-chapter3/enemies/mummy',
    'sandCrab': 'batch6-chapter3/enemies/sand_crab',
    'ruinGuardian': 'batch6-chapter3/enemies/ruins_guardian',
    'hermitCrab': 'batch9-chapter4/enemies/hermit_crab',
    'pirateParrot': 'batch9-chapter4/enemies/pirate_parrot',
    'tentacle': 'batch9-chapter4/enemies/tentacle',
    'dockOctopus': 'batch9-chapter4/enemies/dock_octopus',
    'iceBat': 'batch10-chapter5/enemies/ice_bat',
    'skeletonSoldier': 'batch10-chapter5/enemies/skeleton_soldier',
    'iceSpirit': 'batch10-chapter5/enemies/ice_spirit',
    'skeletonKnight': 'batch10-chapter5/enemies/skeleton_knight',
    'poisonJelly': 'batch2-chapter1/enemies/pudding_poison',
    'iceJelly': 'batch2-chapter1/enemies/pudding_ice',
    'wolfLord': 'batch13-missing-art/wolfLord',   # 銀牙狼王 (wolfKing uses sprite: wolfLord)
    'clockworkSoldier': 'batch16-chapter6/enemies/clockwork_soldier',
    'bombRat': 'batch16-chapter6/enemies/bomb_rat',
    'gearSentry': 'batch16-chapter6/enemies/gear_sentry',
    'oilJelly': 'batch16-chapter6/enemies/oil_jelly',
    'clockworkCaptain': 'batch16-chapter6/enemies/clockwork_captain',
    'factoryCore': 'batch16-chapter6/enemies/factory_core',
}
# Transparent px added on the right of every frame, so the pivot (bottom centre) sits under the chest instead of the
# haunches: the long tail pulls the canvas centre back and the head would cover the hero (design doc 10 §11.3).
ENEMY_PAD_RIGHT = {'wolfLord': 160}
BACKGROUNDS = {  # room bg key -> layer folder(s), later folders override earlier ones
    'chapter1': ['ch1layers', 'batch2-chapter1/layers'],
    'chapter2': ['batch5-chapter2/layers'],
    'chapter3': ['batch6-chapter3/layers'],
    'chapter4': ['batch9-chapter4/layers'],
    'chapter5': ['batch10-chapter5/layers'],
    'chapter6': ['batch16-chapter6/layers'],
}
FX_DIRS = ['batch1-swordsman/fx', 'batch2-chapter1/fx', 'batch5-chapter2/fx', 'batch6-chapter3/fx', 'batch9-chapter4/fx', 'batch10-chapter5/fx', 'batch16-chapter6/fx',
           'batch7-later-classes/artificer/fx', 'batch7-later-classes/priest/fx', 'batch7-later-classes/assassin/fx']
PORTRAITS = ('batch13-missing-art/portraits', {'swordsman': 'swordsman', 'mage': 'mage', 'ranger': 'archer', 'artificer': 'merchant', 'priest': 'acolyte', 'assassin': 'thief'})
PICKUPS = 'batch12-pickups'   # 48 px icons; the @2x files are the ones imported, under the plain name
BOSS_BG = {'chapter3_boss': ('batch13-missing-art/bg_chapter3_boss/bg_chapter3_boss_wide.png', 'chapter3')}  # one 2560-wide painting (shown centred, sides cropped by the screen) + the chapter's ground
ITEM_DIRS = ['batch2-chapter1/items', 'batch5-chapter2/items', 'batch6-chapter3/items', 'batch9-chapter4/items', 'batch10-chapter5/items',
             'batch16-chapter6/items', 'batch16-chapter6/terrain']   # chapter 6 terrain (conveyor, vent, low steam) is looked up like the water / ice paintings
UI_DIR = 'batch3-ui'
RUN_FIX = {'swordsman': 'batch11-run-fix/swordsman', 'mage': 'batch11-run-fix/mage',
           'merchant': 'batch11-run-fix/artificer', 'acolyte': 'batch11-run-fix/priest'}  # class id -> folder with the redrawn run frames + anims_run.json
# Px the redrawn run frames are moved sideways on their canvas. 祭司's new run is drawn 40 px ahead of his idle (hat
# centre), which reads as a hop forward when he starts running; -22 leaves the same lean the 機關師 has.
RUN_SHIFT = {'acolyte': -22}
# Same-named frames that replace the originals (祭司: lantern joined to the staff in idle / attack / ult).
FRAME_FIX = {'acolyte': 'batch11-run-fix/priest/lantern_fix_other_actions'}
BG_SCALE = {'L0_sky': 0.5, 'L1_mid': 0.5, 'L2_near': 0.5, 'L3_ground': 1.0, 'L4_fg_top': 0.5, 'L4_fg_bottom': 0.5}


def natural(s):
    return [int(t) if t.isdigit() else t for t in re.split(r'(\d+)', s)]


def save(im, *parts):
    path = os.path.join(OUT, *parts)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path, optimize=True)


def feet_crop(ref):
    """Rows of empty canvas under the feet of the reference frame (the art leaves ~5 px)."""
    box = ref.getbbox()
    return ref.height - box[3] if box else 0


def fit(ims):
    """One uniform scale for a set so no frame exceeds MAX_SPRITE."""
    m = max(max(i.size) for i in ims)
    return min(1.0, MAX_SPRITE / m)


def level_run(ims):
    """The run cycles are drawn with a big hop (the head travels a third of the body height), which reads as
    jumping in game (罐子 12/2). Airborne frames are lowered until the feet touch the ground or the head reaches
    the cycle's average height, and the deepest crouches are raised a little, so only a small bob is left."""
    boxes = [im.getbbox() for im in ims]
    ground = max(b[3] for b in boxes)
    mean_top = sum(b[1] for b in boxes) / len(boxes)
    out = []
    for im, b in zip(ims, boxes):
        if b[1] < mean_top:
            dy = round(min(ground - b[3], mean_top - b[1]))      # down: an airborne stride
        else:
            dy = -round(min(24, (b[1] - mean_top) * 0.5))        # up a little: a deep crouch (feet may float ≤ 24 px)
        moved = Image.new('RGBA', im.size, (0, 0, 0, 0))
        moved.paste(im, (0, dy))
        out.append(moved)
    return out


def shifted(im, dx, crop):
    """The frame moved dx px sideways on its canvas, with `crop` rows taken off the bottom."""
    out = Image.new('RGBA', (im.width, im.height - crop), (0, 0, 0, 0))
    out.paste(im, (dx, 0))
    return out


def import_class(src, cid, folder, prefix, manifest):
    d = os.path.join(src, folder)
    spec_path = os.path.join(d, 'anims.json')
    # Redrawn smooth run cycles (batch 11) replace the original hop: same pivot, already level, so no compensation.
    fixed = os.path.join(src, RUN_FIX.get(cid, '-'))
    fixed_spec = json.load(open(os.path.join(fixed, 'anims_run.json'))) if os.path.isfile(os.path.join(fixed, 'anims_run.json')) else None
    fix_dir = os.path.join(src, FRAME_FIX.get(cid, '-'))
    if not os.path.isfile(spec_path):
        # Only the fixes are here (the class's own batch is not): patch the already imported class in place.
        if cid not in manifest['classes'] or not (fixed_spec or os.path.isdir(fix_dir)):
            return False
        crop = 5   # every class canvas leaves 5 px under the feet ("pivot": "bottom-center (y=5px)")
        if fixed_spec:
            a = fixed_spec['run']
            for i in range(a['frames']):
                save(shifted(Image.open(os.path.join(fixed, f'{prefix}_run_{i}.png')).convert('RGBA'), RUN_SHIFT.get(cid, 0), crop), 'chars', cid, f'run_{i}.png')
            old = manifest['classes'][cid]['anims']['run']['n']
            for i in range(a['frames'], old):      # frames the shorter cycle no longer has must not stay loadable
                for ext in ('.png', '.png.meta'):
                    f = os.path.join(OUT, 'chars', cid, f'run_{i}{ext}')
                    if os.path.isfile(f): os.remove(f)
            manifest['classes'][cid]['anims']['run'] = {'n': a['frames'], 'ms': a.get('ms', 80), 'hold': 0}
        if os.path.isdir(fix_dir):
            for f in sorted(os.listdir(fix_dir)):
                if f.startswith(prefix + '_') and f.endswith('.png'):
                    save(shifted(Image.open(os.path.join(fix_dir, f)).convert('RGBA'), 0, crop), 'chars', cid, f[len(prefix) + 1:])
        return True
    spec = json.load(open(spec_path))
    idle0 = Image.open(os.path.join(fix_dir if os.path.isfile(os.path.join(fix_dir, f'{prefix}_idle_0.png')) else d, f'{prefix}_idle_0.png')).convert('RGBA')
    crop = feet_crop(idle0)
    box = idle0.getbbox()
    anims = {}
    for name, a in spec.items():
        fd = d
        if name == 'run' and fixed_spec:
            a, fd = fixed_spec['run'], fixed
        n = a['frames']
        ims = [Image.open(os.path.join(fix_dir if os.path.isfile(os.path.join(fix_dir, f'{prefix}_{name}_{i}.png')) else fd, f'{prefix}_{name}_{i}.png')).convert('RGBA') for i in range(n)]
        if name == 'run' and fd == d:
            ims = level_run(ims)
        elif name == 'run' and RUN_SHIFT.get(cid):
            ims = [shifted(im, RUN_SHIFT[cid], 0) for im in ims]
        for i in range(n):
            im = ims[i]
            save(im.crop((0, 0, im.width, im.height - crop)), 'chars', cid, f'{name}_{i}.png')
        anims[name] = {'n': n, 'ms': a.get('ms', 80), 'hold': a.get('hold_last_ms', 0)}
    manifest['classes'][cid] = {'refH': box[3] - box[1], 'anims': anims}
    return True


def import_enemy(src, eid, folder, manifest):
    d = os.path.join(src, folder)
    if not os.path.isdir(d):
        return False
    prefix = os.path.basename(folder) + '_'
    frames = {}
    for f in sorted(os.listdir(d), key=natural):
        if not f.endswith('.png') or f.startswith('_') or not f.startswith(prefix):
            continue
        im = Image.open(os.path.join(d, f)).convert('RGBA')
        pad = ENEMY_PAD_RIGHT.get(eid, 0)
        if pad:
            wide = Image.new('RGBA', (im.width + pad, im.height), (0, 0, 0, 0))
            wide.paste(im, (0, 0))
            im = wide
        frames[f[len(prefix):-4]] = im
    if not frames:
        return False
    ref_name = next(n for n in ('idle_0', 'walk_0', 'fly_0', 'float_0', next(iter(frames))) if n in frames)
    ref = frames[ref_name]
    crop = feet_crop(ref)
    box = ref.getbbox()
    s = fit(list(frames.values()))
    for name, im in frames.items():
        im = im.crop((0, 0, im.width, im.height - crop))
        if s < 1:
            im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
        save(im, 'enemies', eid, name + '.png')
    spec = {}
    for cand in (os.path.join(d, os.path.basename(folder) + '.json'),):
        if os.path.isfile(cand):
            spec = json.load(open(cand))
    if not spec:
        shared = os.path.join(os.path.dirname(d), 'enemies.json')
        if os.path.isfile(shared):
            spec = json.load(open(shared)).get(os.path.basename(folder), {})
    entry = {'frames': list(frames.keys()), 'refH': round((box[3] - box[1]) * s, 1), 'refW': round((box[2] - box[0]) * s, 1)}
    if 'facing' in spec and str(spec['facing']).startswith('left'):
        entry['facesLeft'] = True
    if isinstance(spec.get('frames'), dict) and spec['frames'].get('walk_ms'):
        entry['walkMs'] = spec['frames']['walk_ms']
    # Batch 16 format: per-animation fps, the size against the hero, and pixel anchors (muzzle, impact) on the canvas.
    anims = spec.get('anims') if isinstance(spec.get('anims'), dict) else {}
    for key, name in (('walkMs', 'walk'), ('walkMs', 'run'), ('idleMs', 'idle')):
        if anims.get(name, {}).get('fps'):
            entry[key] = round(1000 / anims[name]['fps'])
    if spec.get('size_vs_hero'):
        entry['heroRatio'] = spec['size_vs_hero']
    for a in anims.values():
        for k in ('muzzle_px', 'impact_px'):
            if k in a:
                # From the canvas's top-left to "px right of the pivot, px above the feet", in imported pixels.
                entry[k.replace('_px', '')] = [round((a[k][0] - ref.width / 2) * s, 1), round((ref.height - crop - a[k][1]) * s, 1)]
    manifest['enemies'][eid] = entry
    return True


def fade(im, top, bottom):
    """Multiplies alpha by a vertical ramp: `top`/`bottom` are the fractions of the height that fade in/out."""
    w, h = im.size
    ramp = Image.new('L', (1, h))
    px = ramp.load()
    for y in range(h):
        a = 1.0
        if top > 0 and y < h * top: a = min(a, y / (h * top))
        if bottom > 0 and y > h * (1 - bottom): a = min(a, (h - 1 - y) / (h * bottom))
        px[0, y] = int(255 * max(0.0, a))
    alpha = Image.composite(im.getchannel('A'), Image.new('L', im.size, 0), ramp.resize(im.size))
    from PIL import ImageChops
    im.putalpha(ImageChops.multiply(im.getchannel('A'), ramp.resize(im.size)))
    return im


def import_background(src, key, folders, manifest):
    layers = {}
    for folder in folders:
        d = os.path.join(src, folder)
        if not os.path.isdir(d):
            continue
        for f in os.listdir(d):
            if f.endswith('.png'):
                layers['L0_sky' if f == 'L0_back.png' else f[:-4]] = os.path.join(d, f)
    need = ['L0_sky', 'L1_mid', 'L2_near', 'L3_ground']
    if any(n not in layers for n in need):
        return False
    Image.MAX_IMAGE_PIXELS = None
    if 'L4_fg_top' not in layers and 'L4_fg' in layers:
        fg = Image.open(layers['L4_fg']).convert('RGBA')
        w, h = fg.size
        layers['L4_fg_top'] = fade(fg.crop((0, 0, w, int(h * 0.34))), 0, 0.35)
        layers['L4_fg_bottom'] = fade(fg.crop((0, int(h * 0.42), w, h)), 0.25, 0)
    entry = {}
    for name, scale in BG_SCALE.items():
        if name not in layers:
            continue
        im = layers[name]
        if isinstance(im, str):
            im = Image.open(im)
        im = im.convert('RGB' if name == 'L0_sky' else 'RGBA')
        srcw, srch = im.size
        cap = 1100 if name == 'L3_ground' else 1080   # px high: plenty for a 720-high game view at 2x
        if srch * scale > cap:
            scale = cap / srch
        if scale != 1:
            im = im.resize((round(srcw * scale), round(srch * scale)), Image.LANCZOS)
        save(im, 'bg', key, name + '.png')
        # Size on screen in the game's 720-high pixel space: the paintings are drawn for a 2160-high frame.
        entry[name] = {'w': round(srcw / 3, 1), 'h': round(srch / 3, 1)}
    manifest['bg'][key] = entry
    return True


def copy_pngs(src, folders, *out):
    n = 0
    for folder in folders:
        d = os.path.join(src, folder)
        if not os.path.isdir(d):
            continue
        for f in sorted(os.listdir(d)):
            if f.endswith('.png'):
                im = Image.open(os.path.join(d, f)).convert('RGBA')
                s = fit([im])
                if s < 1:
                    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
                save(im, *out, f)
                n += 1
    return n


def import_ui(src, manifest):
    d = os.path.join(src, UI_DIR)
    if not os.path.isdir(d):
        return False
    for sub in ('buttons', 'cards', 'combo', 'hud', 'menu', 'numbers'):
        for f in sorted(os.listdir(os.path.join(d, sub))):
            if f.endswith('.png') and not f.startswith('sample_'):
                shutil.copyfile(os.path.join(d, sub, f), os.path.join(OUT, 'ui', f) if os.makedirs(os.path.join(OUT, 'ui'), exist_ok=True) is None else '')
    manifest['numbers'] = json.load(open(os.path.join(d, 'numbers', 'numbers.json')))
    return True


def main():
    src = sys.argv[1]
    mpath = os.path.join(OUT, 'manifest.json')
    manifest = {'classes': {}, 'enemies': {}, 'bg': {}, 'numbers': {}}
    if os.path.isfile(mpath):
        manifest.update(json.load(open(mpath)))
    done = []
    for cid, (folder, prefix) in CLASSES.items():
        if import_class(src, cid, folder, prefix, manifest): done.append('class ' + cid)
    for eid, folder in ENEMIES.items():
        if import_enemy(src, eid, folder, manifest): done.append('enemy ' + eid)
    for key, folders in BACKGROUNDS.items():
        if import_background(src, key, folders, manifest): done.append('bg ' + key)
    done.append(f'fx {copy_pngs(src, FX_DIRS, "fx")}')
    done.append(f'items {copy_pngs(src, ITEM_DIRS, "items")}')
    if import_ui(src, manifest): done.append('ui')
    # HUD portraits per class (art names -> game ids), over the batch 3 swordsman one.
    pd = os.path.join(src, PORTRAITS[0])
    if os.path.isdir(pd):
        for art, cid in PORTRAITS[1].items():
            f = os.path.join(pd, f'portrait_{art}.png')
            if os.path.isfile(f):
                save(Image.open(f).convert('RGBA'), 'ui', f'portrait_{cid}.png')
        done.append('portraits')
    ud = os.path.join(src, 'batch16-chapter6/ui')
    if os.path.isdir(ud):
        for f in sorted(os.listdir(ud)):
            if f.endswith('.png') and not f.startswith('stage_'):   # the stage-select painting waits for all six chapters
                save(Image.open(os.path.join(ud, f)).convert('RGBA'), 'ui', f)
        done.append('ui chapter6')
    kd = os.path.join(src, PICKUPS)
    if os.path.isdir(kd):
        for f in sorted(os.listdir(kd)):
            if f.endswith('@2x.png'):
                save(Image.open(os.path.join(kd, f)).convert('RGBA'), 'items', f.replace('@2x', ''))
        done.append('pickups')
    for key, (painting, ground_from) in BOSS_BG.items():
        f = os.path.join(src, painting)
        if os.path.isfile(f) and ground_from in manifest['bg']:
            im = Image.open(f).convert('RGB')
            save(im, 'bg', key, 'L0_sky.png')
            shutil.copyfile(os.path.join(OUT, 'bg', ground_from, 'L3_ground.png'), os.path.join(OUT, 'bg', key, 'L3_ground.png'))
            # Drawn for a 1080-high frame; the game view is 720 high.
            manifest['bg'][key] = {'L0_sky': {'w': round(im.width / 1.5, 1), 'h': round(im.height / 1.5, 1)}, 'L3_ground': manifest['bg'][ground_from]['L3_ground']}
            done.append('bg ' + key)
    os.makedirs(OUT, exist_ok=True)
    json.dump(manifest, open(mpath, 'w'), indent=1, ensure_ascii=False)
    print('\n'.join(done))


if __name__ == '__main__':
    main()
