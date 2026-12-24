# Bagel Fat One, the headline font, has no č š ž đ, and its ć puts the accent on the next letter. This makes the missing
# Croatian letters out of the font's own shapes (the caron is its circumflex upside down) and writes them as a small
# extra font, web/src/fonts/bagel-hr.woff2. The font is under the SIL Open Font License (web/src/fonts/OFL.txt).
# Only needed again if the font changes: pip install fonttools brotli, then: python paket/slova-hr.py
import os
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.reverseContourPen import ReverseContourPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.subset import Options, Subsetter
from fontTools.ttLib import TTFont

root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'web')
font = TTFont(os.path.join(root, 'node_modules/@fontsource/bagel-fat-one/files/bagel-fat-one-latin-400-normal.woff2'))
cmap, glyphs, glyf = font.getBestCmap(), font.getGlyphSet(), font['glyf']


def contours(char):
    pen = DecomposingRecordingPen(glyphs)
    glyphs[cmap[ord(char)]].draw(pen)
    out = [[]]
    for op in pen.value:
        out[-1].append(op)
        if op[0] == 'closePath':
            out.append([])
    return out[:-1]


def draw(pen, parts):
    for part in parts:
        for op, args in part:
            getattr(pen, op)(*args)


def make(char, base, extras, wider=0):
    """base is a letter of the font; extras are (contours, transform, flipped) laid over it."""
    pen = TTGlyphPen(None)
    draw(pen, contours(base))
    for parts, transform, flipped in extras:
        draw(TransformPen(ReverseContourPen(pen) if flipped else pen, transform), parts)
    name = f'uni{ord(char):04X}'
    font.setGlyphOrder(font.getGlyphOrder() + [name]) if name not in font.getGlyphOrder() else None
    glyf[name] = pen.glyph()
    glyf[name].recalcBounds(glyf)
    font['hmtx'][name] = (glyphs[cmap[ord(base)]].width + wider, glyf[name].xMin)
    for table in font['cmap'].tables:
        if table.isUnicode():
            table.cmap[ord(char)] = name


# The accents as they sit on a and A: the last contour. (centre x, bottom + top) turn the circumflex over in place.
small, large = [contours('â')[-1]], [contours('Â')[-1]]
acute, ACUTE = [contours('á')[-1]], [contours('Á')[-1]]
for char, base, middle in [('č', 'c', 262), ('š', 's', 271), ('ž', 'z', 263)]:
    make(char, base, [(small, (1, 0, 0, -1, middle - 266, 555 + 780), True)])
for char, base, middle in [('Č', 'C', 345), ('Š', 'S', 322), ('Ž', 'Z', 309)]:
    make(char, base, [(large, (1, 0, 0, -1, middle - 352, 758 + 1005), True)])
make('ć', 'c', [(acute, (1, 0, 0, 1, 285 - 311, 0), False)])
make('Ć', 'C', [(ACUTE, (1, 0, 0, 1, 365 - 400, 0), False)])
# đ: the hyphen, smaller, across the stem. Đ is there already, as the Icelandic Ð.
make('đ', 'd', [(contours('-'), (0.82, 0, 0, 0.6, 462 - 0.82 * 261, 648 - 0.6 * 363), False)], wider=30)
make('Đ', 'Ð', [])
# The font's „ has a single comma: use two.
comma = contours('‚')
make('„', '‚', [(comma, (1, 0, 0, 1, 262, 0), False)], wider=262)

options = Options(flavor='woff2', layout_features=[])
subset = Subsetter(options)
subset.populate(text='čćšžđČĆŠŽĐ„')
subset.subset(font)
font.flavor = 'woff2'
out = os.path.join(root, 'src/fonts/bagel-hr.woff2')
font.save(out)
print(out, os.path.getsize(out), 'bytes', len(font.getBestCmap()), 'letters')
