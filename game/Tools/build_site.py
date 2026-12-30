"""Generate the static site from the shipped art, translations and store listings."""
import csv
import json
import shutil
import sys
from html import escape
from pathlib import Path
from urllib.parse import urlsplit
from PIL import Image

tools = Path(__file__).resolve().parent
resources = tools.parent / 'Assets/Resources'
site = tools.parents[1] / 'site'
media = site / 'media'
settings = json.loads((site / 'settings.json').read_text())
missing = [k for k in 'BASE_URL PUBLISHER SUPPORT_EMAIL APP_STORE_URL PLAY_URL'.split()
           if not settings.get(k, '').strip()]
if missing:
    print('Missing:', ', '.join(missing))
    if '--release' in sys.argv:
        sys.exit(3)
for key in ('BASE_URL', 'APP_STORE_URL', 'PLAY_URL'):
    url = urlsplit(settings[key])
    if settings[key] and (url.scheme != 'https' or not url.hostname):
        sys.exit('Expected HTTPS for ' + key)
base = escape(settings['BASE_URL'].rstrip('/'))
strings = json.loads((tools / 'site_strings.json').read_text())
listings = json.loads((tools / 'listings.json').read_text())
assert strings.keys() == listings.keys() and len(strings) == 15
assert all(t.keys() == strings['en'].keys() and all(t.values()) for t in strings.values())

media.mkdir(exist_ok=True)
for font in ('Title', 'Body'):
    shutil.copy(resources / 'Fonts' / (font + '.ttf'), media)
icon = Image.open(tools.parents[1] / 'Idle_Merge_Siege_Handoff/creative/icon/play_512.png')
icon.resize((96, 96)).save(media / 'icon.png')
icon.convert('RGB').save(media / 'share.jpg', quality=92)
art = dict(scene_table=800, scene_cloth=800, fort_gate=526, unit_E02=380,
           unit_E01=170, unit_F02=170, unit_F01=170, unit_G02=170,
           prop_spyglass=360, prop_compass=240, env_brazier=110, container_seal_ring=280,
           prop_quill_ink=250, ground_meadow=640)
art.update({'seal_seg_'+str(i): 280 for i in range(8)})
for name, size in art.items():
    folder = 'Ground' if name == 'ground_meadow' else 'UI'
    im = Image.open(resources / folder / (name+'.png')).convert('RGBA')
    if 'seal' not in name:
        im = im.crop(im.getbbox())
    if name == 'scene_cloth':
        im = im.crop((90, 120, 990, 2220))
    im.thumbnail((size, size*3), Image.Resampling.LANCZOS)
    im.save(media / (name+'.webp'), quality=86)


def path(lang, page):
    return '/' + (lang+'/' if lang != 'en' else '') + (page+'/' if page else '')


def pic(name, cls=''):
    return f'<img class="{cls}" src="/media/{name}.webp" alt="" draggable="false">'


seal = '<div class="seal">' + pic('container_seal_ring') + ''.join(
    pic(f'seal_seg_{i}', 'chip' if not i else '') for i in range(8)) + '</div>'


def store(name, key):
    if missing:
        label = t['soon'].format(store=('the ' if lang=='en' and name=='App Store' else '') + name)
        return "<span><span>"+label.replace(name, "<b>"+name+"</b>")+"</span></span>"
    return f'<a href="{escape(settings[key])}">{name}</a>'


def home():
    movie = '<video controls muted playsinline preload="none" poster="/media/play.webp" width="590" height="1280" src="/media/play.mp4"></video>' if (media/'play.mp4').exists() else ''
    scout, fight = [escape(listing['description'].splitlines()[i].lstrip('- ・')) for i in (3, 5)]
    return f'''
<section class="hero">
<div class="title"><h1>Idle Merge <strong>Siege</strong></h1><p>{escape(listing['subtitle'])}</p></div>
<div class="demo">
<div class="field done">
{pic('fort_gate','gate')}{seal}{pic('env_brazier','fire')}{pic('env_brazier','fire right')}
<div class="pair">{pic('unit_E02','toy')}<span>➜</span>{pic('unit_E02','toy')}</div>
<div class="champ">♛{pic('unit_E02')}</div>
</div>
<div class="actions"><span role="status">{t['broken']}</span>
<button hidden data-replay="{ui['result.again']}" data-instruction="{ui['tutorial.merge']}" data-result="{t['broken']}">{t['merge']}</button></div>
</div>
<div class="stores">{store('App Store','APP_STORE_URL')}{store('Google Play','PLAY_URL')}</div>
</section>
<script src="/demo.js"></script>
<div class="story">
<section><div class="paper">{pic('prop_spyglass','scope')}
<div class="formation">{pic('unit_F02')*2}{pic('unit_F01')*2}</div></div>
<div><h2>{ui['scout.title']}</h2><p>{scout}</p></div></section>
<section><div class="formation grass">{pic('unit_E01')*2}{pic('unit_G02')*2}</div>
<div><h2>{t['rows']}</h2><p>{t['place']}</p></div></section>
<section><div class="fort">{pic('fort_gate')}{seal}</div>
<div><h2>{ui['battle.siege']}</h2><p>{fight}</p></div></section>
{movie}<p class="fair">{t['fair']}</p></div>'''


urls = []
for lang, words in strings.items():
    t = {k: escape(v) for k, v in words.items()}
    listing = listings[lang]
    with (resources/'Strings'/(lang+'.csv')).open(encoding='utf-8-sig') as f:
        ui = {row[0]: escape(row[1]) for row in csv.reader(f) if row}
    email = escape(settings['SUPPORT_EMAIL'])
    contact = f'<a href="mailto:{email}">{email}</a>' if email else t['pending']
    publisher = escape(settings['PUBLISHER'])
    info = f'<p>{publisher + "<br>" if publisher else ""}{contact}</p>'
    pages = {
        '': home(),
        'privacy': f"<p>{t['fair']}</p><p>{t['data']}</p><p>{t['save']}</p><p>{t['web']}</p>",
        'support': f"""<p>{t['contact']}</p>{info}<h2>{t['lost']}</h2><p>{t['recover']} {t['save']}</p>
<h2>{ui['settings.title']}</h2><p>{t['options']}</p>
<p>{ui['settings.language']} · {ui['settings.motion']} · {ui['settings.sound']} · {ui['settings.music']}</p><p>{t['fair']}</p>"""
    }
    labels = {'': 'Idle Merge Siege', 'privacy': ui['settings.privacy'], 'support': ui['settings.support']}
    for page, content in pages.items():
        url = base + path(lang, page)
        urls.append(url)
        title = labels[''] + ' | ' + (labels[page] if page else escape(listing['subtitle']))
        desc = {'': escape(listing['short']), 'privacy': t['data'], 'support': t['contact']+' '+t['options']}[page]
        if page:
            content = f'''<article><a href="{path(lang,'')}">Idle Merge Siege</a>
<h1>{labels[page]}</h1>{content}{info if page=='privacy' else ''}</article>'''
        alternates = ''.join(f'<link rel="alternate" hreflang="{code}" href="{base+path(code,page)}">' for code in strings)
        langs = ''.join(f'<a lang="{code}" href="{path(code,page)}">{escape(s["name"])}</a>' for code,s in strings.items())
        nav = ''.join(f'<a href="{path(lang,p)}">{label}</a>' for p,label in labels.items() if p != page)
        dest = site / path(lang,page).strip('/')
        dest.mkdir(parents=True,exist_ok=True)
        (dest/'index.html').write_text(f'''<!doctype html>
<html lang="{lang}" dir="{"rtl" if lang=="ar" else "ltr"}"><head>
<meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>{title}</title><meta name="description" content="{desc}">
<link rel="canonical" href="{url}">{alternates}
<meta property="og:title" content="{title}"><meta property="og:description" content="{desc}">
<meta property="og:image" content="{base}/media/share.jpg"><meta property="og:url" content="{url}">
<link rel="icon" href="/media/icon.png"><link rel="stylesheet" href="/site.css"></head>
<body><main>{content}</main><footer><nav aria-label="{ui['settings.language']}">{langs}</nav>{nav}</footer></body></html>
''')
(site/'robots.txt').write_text('User-agent: *\nAllow: /\nSitemap: '+base+'/sitemap.xml\n')
(site/'sitemap.xml').write_text('<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n' +
    ''.join(f'<url><loc>{url}</loc></url>\n' for url in urls) + '</urlset>\n')
