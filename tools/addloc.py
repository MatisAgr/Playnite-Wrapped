import sys, json
from xml.sax.saxutils import escape
fr, en = json.load(open(sys.argv[1], encoding='utf-8'))
for f, d in (('src/PlayniteWrapped/Localization/fr_FR.xaml', fr), ('src/PlayniteWrapped/Localization/en_US.xaml', en)):
    s = open(f, encoding='utf-8').read()
    add = ''.join(f'    <sys:String x:Key="LOCWrapped_{k}">{escape(v)}</sys:String>\n' for k, v in d.items() if f'"LOCWrapped_{k}"' not in s)
    s = s.replace('</ResourceDictionary>', add + '</ResourceDictionary>')
    open(f, 'w', encoding='utf-8').write(s)
