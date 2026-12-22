#!/usr/bin/env python3
import os
import shutil
import sys
import zipfile


def stays_stored(info):
    return info.is_dir() or info.filename.lower().endswith('.png')


src = sys.argv[1]
with zipfile.ZipFile(src) as zin:
    entries = zin.infolist()
    if any(not stays_stored(i) and i.compress_type == zipfile.ZIP_DEFLATED for i in entries):
        print('assets.zip is already recompressed')
        sys.exit(0)

    tmp = src + '.repack'
    with zipfile.ZipFile(tmp, 'w') as zout:
        for info in entries:
            out = zipfile.ZipInfo(info.filename, info.date_time)
            out.external_attr = info.external_attr
            out.compress_type = zipfile.ZIP_STORED if stays_stored(info) else zipfile.ZIP_DEFLATED
            if info.is_dir():
                zout.writestr(out, b'')
                continue
            with zin.open(info) as fin, zout.open(out, 'w') as fout:
                shutil.copyfileobj(fin, fout, 1 << 20)

os.replace(tmp, src)
print('assets.zip recompressed')
