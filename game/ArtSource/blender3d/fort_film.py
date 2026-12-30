"""blender -b fort_break.blend -P fort_film.py -- <out> <part> <parts>"""
import bpy, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fort_shots as fs
a = sys.argv[sys.argv.index('--')+1:]; n, m = int(a[1]), int(a[2]); sc = bpy.context.scene
c = fs.setup(720, 560, 10.2, 10); fs.cam(c, 14, 26); fr = list(range(1, sc.frame_end+1, 2))
for f in range(1, sc.frame_end+1):
    sc.frame_set(f)
    if f in fr and fr.index(f) % m == n: sc.render.filepath = f'{a[0]}/film_{fr.index(f):03d}.png'; bpy.ops.render.render(write_still=True)
