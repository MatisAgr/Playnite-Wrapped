"""Checks the translations against en_US.xaml.

python tools/checkloc.py           -> one line per language: missing texts, and errors
python tools/checkloc.py de_DE     -> also prints the missing texts in English, ready to paste and translate

Exit code 1 when a file has errors (unknown key, wrong {0} placeholders, empty text).
Missing texts are not errors: Wrapped shows them in English.
"""
import re, sys, pathlib
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape

FOLDER = pathlib.Path(__file__).resolve().parent.parent / 'src' / 'PlayniteWrapped' / 'Localization'
KEY = '{http://schemas.microsoft.com/winfx/2006/xaml}Key'


def read(path):
    try:
        return {e.get(KEY): e.text or '' for e in ET.parse(path).getroot()}
    except ET.ParseError as err:
        sys.exit(f'{path.name}: not valid XML ({err}). Check & < > in your texts: write &amp; &lt; &gt;')


def placeholders(s):
    return sorted(set(re.findall(r'\{(\d+)[^}]*\}', s)))


en = read(FOLDER / 'en_US.xaml')
wanted = sys.argv[1] if len(sys.argv) > 1 else None
failed = False
for path in sorted(FOLDER.glob('*.xaml')):
    lang = path.stem
    if lang == 'en_US' or (wanted and lang != wanted):
        continue
    tr = read(path)
    errors = [f'unknown key {k}' for k in tr if k not in en]
    errors += [f'{k}: needs {{{",".join(placeholders(en[k]))}}}, has {{{",".join(placeholders(v))}}}'
               for k, v in tr.items() if k in en and placeholders(en[k]) != placeholders(v)]
    errors += [f'empty {k}' for k, v in tr.items() if not v.strip()]
    missing = [k for k in en if k not in tr]
    done = 100 * (len(en) - len(missing)) // len(en)
    print(f'{lang}: {done}% translated, {len(missing)} missing, {len(errors)} errors')
    for e in errors:
        print('   ' + e)
    if wanted and missing:
        print('\nMissing texts (English), paste them before </ResourceDictionary> and translate:\n')
        for k in missing:
            print(f'    <sys:String x:Key="{k}">{escape(en[k])}</sys:String>')
    failed |= bool(errors)

if wanted and not (FOLDER / f'{wanted}.xaml').exists():
    sys.exit(f'No {wanted}.xaml yet: copy en_US.xaml to {wanted}.xaml and translate it.')
sys.exit(1 if failed else 0)
