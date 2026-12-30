#!/usr/bin/env python3
"""Small flat drawings of the interface as transparent pictures for the game.
Usage: bits.py PARTS_DIR OUT_DIR      then: build_ui.py PARTS_DIR OUT_DIR
Some are cut out of drawings.html (one SVG of one moment), the others are drawn here. All are our own work."""
import pathlib, random, subprocess, sys, tempfile, urllib.parse
HERE = pathlib.Path(__file__).resolve().parent
CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
PARTS, OUT = (pathlib.Path(a).resolve() for a in sys.argv[1:3])
OUT.mkdir(parents=True, exist_ok=True)

def shoot(url, name, w, h, k):
    # Chrome keeps a smallest window width of about 500, so the picture is cut out of a larger window
    from PIL import Image
    W, H = max(w, 600), max(h, 400); p = OUT / f"{name}.png"
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files", "--default-background-color=00000000",
        f"--force-device-scale-factor={k}", f"--window-size={W},{H}", "--virtual-time-budget=4000", f"--screenshot={p}", url], check=True, capture_output=True, timeout=120)
    im = Image.open(p).convert("RGBA").crop((0, 0, w * k, h * k))
    assert im.getbbox(), name + " is empty"
    im.save(p); print(name, im.size)

# --- cut out of drawings.html: name -> moment, svg size
CUT = {"bit_map_flag": ("map", 34, 38, 4), "bit_star_outline": ("map", 16, 16, 5), "bit_scout_seal_circle": ("scout", 84, 73, 3), "bit_scout_board": ("scout", 238, 152, 3),
       "bit_star_empty": ("result_win", 46, 46, 4), "bit_leave_diagram": ("leave_run", 216, 112, 3), "bit_help_chalk": ("help_offer", 264, 176, 3),
       "bit_unlock_rays": ("unlock", 360, 360, 2), "bit_scales_twine": ("buy_look", 360, 110, 3), "bit_lock_icon": ("book", 11, 11, 6)}
INJECT = """<script>
var q=new URLSearchParams(location.search).get('cut').split('x');
var hit=[].filter.call(document.querySelectorAll('svg'),function(v){var b=(v.getAttribute('viewBox')||'').split(/[ ,]+/);
  return (b[2]==q[0]&&b[3]==q[1])||(v.getAttribute('width')==q[0]&&v.getAttribute('height')==q[1]);})[0];
var c=hit.cloneNode(true);var css=getComputedStyle(document.documentElement);var ink=css.getPropertyValue('--ink');
document.body.innerHTML='';document.documentElement.style.background='transparent';document.body.style.cssText='margin:0;padding:0;background:transparent;--ink:'+ink;
c.setAttribute('style','position:absolute;left:0;top:0;width:'+q[0]+'px;height:'+q[1]+'px');document.body.appendChild(c);
</script></body>"""
tmp = HERE / "_bits_tmp.html"
tmp.write_text((HERE / "drawings.html").read_text(encoding="utf-8").replace("</body>", INJECT), encoding="utf-8")
try:
    for name, (moment, w, h, k) in CUT.items():
        shoot(f"{tmp.as_uri()}?mode=moment&id={moment}&cut={w}x{h}&parts={urllib.parse.quote(PARTS.as_uri(), safe='')}", name, w, h, k)
finally:
    tmp.unlink()

# --- drawn here
def terrain(seed, cross, mirror):
    """Ink hills, woods, one river with a bridge. Same places as MapScreen: node k from the top lies at y = 12 + 58 k."""
    X = [78, 184, 280, 188, 86, 180, 282, 196, 96, 176]; r = random.Random(seed)
    nodes = [(X[(19 - k) % 10], 12 + 58 * k) for k in range(20)]
    (ax, ay), (bx, by) = nodes[cross], nodes[cross + 1]; cx, cy = (ax + bx) / 2, (ay + by) / 2
    d = -26 if mirror else 26
    river = lambda o: f"M -10 {cy+d+o} Q {cx*.45} {cy+d*1.7+o} {cx} {cy+o} Q {(cx+370)/2} {cy-d*1.6+o} 370 {cy-d*.6+o}"
    s = [f'<path d="{river(0)}" fill="none" stroke="rgba(126,152,146,.36)" stroke-width="18"/>']
    for o in (-9, 9): s.append(f'<path d="{river(o)}" fill="none" stroke="rgba(124,96,62,.42)" stroke-width="1.1"/>')
    s.append(f'<g transform="translate({cx} {cy}) rotate(90)" fill="none" stroke="#7C5E3A" stroke-width="2.2"><path d="M -14 -11 Q 0 -18 14 -11 M -14 11 Q 0 4 14 11"/><path d="M -10 -11 V 9 M 0 -15 V 6 M 10 -11 V 9" stroke="#8C6D46" stroke-width="1.3"/></g>')
    def free(x, y, m): return all(abs(x - nx) > m + 34 or abs(y - ny) > 34 for nx, ny in nodes) and abs(y - cy) > 62
    taken, tries = [], 0
    while len(taken) < 15 and tries < 4000:
        tries += 1; hill = len(taken) < 7; x, y = r.uniform(46, 314), r.uniform(40, 1130)
        if not free(x, y, 30 if hill else 14) or any(abs(x - a) < 70 and abs(y - b) < 52 for a, b in taken): continue
        taken.append((x, y))
        if hill:
            w, h = r.uniform(34, 44), r.uniform(28, 38)
            s.append(f'<path d="M {x-w} {y} Q {x-2} {y-h} {x+w} {y} M {x-w*.45} {y+13} Q {x+w*.3} {y-h*.6} {x+w*.95} {y+13}" fill="none" stroke="rgba(130,98,60,.44)" stroke-width="1.4" stroke-linecap="round"/>')
        else:
            for j, (ox, oy) in enumerate(((0, 0), (13, 8), (-8, 13))):
                a, b = x + ox, y + oy
                s.append((f'<polygon points="{a},{b-11} {a-6},{b+1} {a+6},{b+1}"' if (j + len(taken)) % 2 else f'<circle cx="{a}" cy="{b-4}" r="5.5"') + ' fill="rgba(134,114,78,.21)" stroke="rgba(120,92,56,.47)"/>' + f'<path d="M {a} {b+1} v 4" stroke="rgba(120,92,56,.46)" stroke-width="1.1"/>')
    return "".join(s)

OWN = {
 "bit_map_terrain_0": (360, 1160, 2, terrain(3, 13, False)),
 "bit_map_terrain_1": (360, 1160, 2, terrain(11, 5, True)),
 "bit_map_terrain_2": (360, 1160, 2, terrain(23, 9, False)),
 "bit_faction_disc": (20, 20, 5, '<circle cx="10" cy="10" r="8.6" fill="#F7EED9" stroke="#C49350" stroke-width="1.4"/>'),
 "bit_check_badge": (26, 26, 5, '<circle cx="13" cy="13" r="11.8" fill="#F4E7CB" stroke="#C49350" stroke-width="2"/>'),
 "bit_nest_rim": (100, 88, 3, '<rect x="2.6" y="3.4" width="94.8" height="82.6" rx="3" fill="none" stroke="#1A120A" stroke-opacity=".5" stroke-width="4"/><rect x="2" y="2" width="96" height="84" rx="3" fill="none" stroke="#D4A154" stroke-width="3.4"/><rect x="1.1" y="1.1" width="97.8" height="85.8" rx="3.6" fill="none" stroke="#FFE9B8" stroke-opacity=".6" stroke-width=".8"/>'),
 "bit_contact_shadow": (118, 17, 3, '<defs><radialGradient id="g"><stop offset="0" stop-color="#1C1006" stop-opacity=".6"/><stop offset=".5" stop-color="#1C1006" stop-opacity=".22"/><stop offset="1" stop-color="#1C1006" stop-opacity="0"/></radialGradient></defs><ellipse cx="59" cy="8.5" rx="59" ry="8.5" fill="url(#g)"/>'),
 "bit_speed_1": (24, 24, 5, '<path d="M9 5 L17 12 L9 19" fill="none" stroke="#F7EED9" stroke-width="3.6" stroke-linecap="round" stroke-linejoin="round"/>'),
 "bit_speed_2": (24, 24, 5, '<path d="M5 5.5 L12 12 L5 18.5 M12.5 5.5 L19.5 12 L12.5 18.5" fill="none" stroke="#F7EED9" stroke-width="3.4" stroke-linecap="round" stroke-linejoin="round"/>'),
 "bit_motion": (30, 30, 5, '<g fill="none" stroke="#1E1409" stroke-opacity=".28" stroke-width="4" stroke-linecap="round" transform="translate(.6 1.4)"><path d="M4 10 q5.5 -5 11 0 t11 0 M4 20 q5.5 -2 11 0 t11 0"/></g><g fill="none" stroke-width="3.8" stroke-linecap="round"><path d="M4 10 q5.5 -5 11 0 t11 0" stroke="#B9853F"/><path d="M4 20 q5.5 -2 11 0 t11 0" stroke="#7A5233"/></g>'),
 "bit_hand": (72, 84, 4, '<defs><linearGradient id="a" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFF6E2"/><stop offset="1" stop-color="#E2C99B"/></linearGradient></defs>'
   '<g transform="rotate(-14 36 42)"><path id="h" d="M24 12 a7 7 0 0 1 14 0 V36 q2 -4.5 7 -3.6 q4 .8 4.4 4.4 q2 -2.8 6 -1.8 q3.8 1 4 5 q2.4 -1.2 4.6 .6 q2 1.8 1.6 6 l-1.4 13 q-1.6 14 -15 15 h-8 q-8 0 -12.6 -7 L15 50 q-2.8 -5 1 -7.6 q4 -2.4 8 2 z" fill="#2A1B10" fill-opacity=".34" transform="translate(1.4 3)"/>'
   '<path d="M24 12 a7 7 0 0 1 14 0 V36 q2 -4.5 7 -3.6 q4 .8 4.4 4.4 q2 -2.8 6 -1.8 q3.8 1 4 5 q2.4 -1.2 4.6 .6 q2 1.8 1.6 6 l-1.4 13 q-1.6 14 -15 15 h-8 q-8 0 -12.6 -7 L15 50 q-2.8 -5 1 -7.6 q4 -2.4 8 2 z" fill="url(#a)" stroke="#6B4527" stroke-width="2.4" stroke-linejoin="round"/>'
   '<path d="M38 37 v10 M49.4 38 v9 M59.4 41 v7" stroke="#A9794A" stroke-width="2" stroke-linecap="round" fill="none"/><path d="M30.5 72.5 h25 l1.4 -5 q-14 3 -29 -1 z" fill="#3E7F74" stroke="#24504A" stroke-width="1.6" stroke-linejoin="round"/></g>'),
}
with tempfile.TemporaryDirectory() as d:
    for name, (w, h, k, body) in OWN.items():
        f = pathlib.Path(d) / f"{name}.html"
        f.write_text(f'<body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}" style="position:absolute;left:0;top:0">{body}</svg></body>')
        shoot(f.as_uri(), name, w, h, k)
