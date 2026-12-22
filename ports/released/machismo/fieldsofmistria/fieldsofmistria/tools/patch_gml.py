#!/usr/bin/env python3
import os, shutil, sys, zipfile

KEYBOARD_SCRIPT = 'gml/scripts/UI/Anchor/anchor_utils.gml'
KEYBOARD_FUNC = 'function text_input_popup_configuration('
KEYBOARD_SPAWN = '    return popup.spawn();\n'
KEYBOARD_HOOK = '    rhh_osk_attach(popup, starting_text);\n'

INPUT_SCRIPT = 'gml/scripts/GameplaySystems/Input/InputUtils.gml'
GLYPH_INDEX = '            index = gp_input_to_index(keycode);\n'
GLYPH_INDEX_SWAPPABLE = '            index = rhh_glyph_index(keycode);\n'


def hook_keyboard(src):
    start = src.find(KEYBOARD_FUNC)
    spawn = src.find(KEYBOARD_SPAWN, start)
    end = src.find('\nfunction ', start + 1)
    if start < 0 or spawn < 0 or 0 <= end < spawn:
        return None
    return src[:spawn] + KEYBOARD_HOOK + src[spawn:]


def swappable_glyphs(src):
    if src.count(GLYPH_INDEX) != 1:
        return None
    return src.replace(GLYPH_INDEX, GLYPH_INDEX_SWAPPABLE)


CHANGES = [
    (KEYBOARD_SCRIPT, hook_keyboard),
    (INPUT_SCRIPT, swappable_glyphs),
]

resources, port_scripts = sys.argv[1], sys.argv[2]
out_root = os.path.join(resources, 'assets_modded')
gml_out = os.path.join(out_root, 'gml')
if os.path.isdir(gml_out):
    shutil.rmtree(gml_out)

with zipfile.ZipFile(os.path.join(resources, 'assets.zip')) as z:
    patched = {}
    for script, change in CHANGES:
        result = change(z.read(script).decode('utf-8'))
        if result is None:
            sys.exit(f'{script} not as expected; script changes not installed')
        patched[script] = result

    # The game takes gml/ whole from one pack (gml/gml.meta.toml)
    for info in z.infolist():
        if not info.filename.startswith('gml/') or info.is_dir():
            continue
        path = os.path.join(out_root, info.filename)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        if info.filename in patched:
            with open(path, 'w', encoding='utf-8', newline='') as f:
                f.write(patched[info.filename])
        else:
            with z.open(info) as fin, open(path, 'wb') as fout:
                shutil.copyfileobj(fin, fout)

shutil.copytree(port_scripts, os.path.join(gml_out, 'scripts', 'RHH'))
print('script changes installed in', gml_out)
