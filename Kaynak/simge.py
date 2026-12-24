# HUD simgeleri: oyunun kendi modelleri tepeden/yandan çizilir. blender -b -P Kaynak/simge.py
import bpy, os, math, mathutils
K = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); C = K + "/Assets/Resources/HUD/"
def bul(y): a = K + "/Assets/Bolum4/Resources/" + y; return a if os.path.exists(a) else K + "/Assets/Resources/" + y
def ciz(ad, cikti, en, boy, yan=False, doku=True, disla=()):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=bul("Modeller/" + ad + ".fbx")); s = bpy.context.scene
    m = bpy.data.materials.new("m"); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); b.inputs["Roughness"].default_value = .55
    if doku: t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(bul("Doku/Model/" + ad + "_renk.png")); m.node_tree.links.new(t.outputs[0], b.inputs["Base Color"])
    else: b.inputs["Base Color"].default_value = (.30, .30, .295, 1)
    P = []
    for o in [o for o in s.objects if o.type == "MESH"]:
        if any(d in o.name for d in disla): bpy.data.objects.remove(o); continue
        o.data.materials.clear(); o.data.materials.append(m); P += [o.matrix_world @ mathutils.Vector(k) for k in o.bound_box]
    a = [min(p[i] for p in P) for i in range(3)]; z = [max(p[i] for p in P) for i in range(3)]; c = mathutils.Vector([(a[i] + z[i]) / 2 for i in range(3)]); u = [z[i] - a[i] for i in range(3)]
    print("SIMGE", ad, [round(x, 2) for x in u])
    k = bpy.data.cameras.new("k"); k.type = "ORTHO"; k.clip_end = 500; ko = bpy.data.objects.new("k", k); s.collection.objects.link(ko); s.camera = ko
    if yan: ko.location = c + mathutils.Vector((100, 0, 0)); ko.rotation_euler = (math.pi / 2, 0, math.pi / 2); w, h = u[1], u[2]
    else: ko.location = c + mathutils.Vector((0, 0, 100)); ko.rotation_euler = (0, 0, math.pi); w, h = u[0], u[1]
    k.ortho_scale = max(w * 1.04, h * 1.04 * en / boy) if en >= boy else max(h * 1.04, w * 1.04 * boy / en)
    for guc, yon in ((3.2, (-.5, .35, 1)), (1.2, (.8, -.4, .5))) if not yan else ((3.0, (.8, -.4, 1)), (1.0, (.6, .7, .1))):
        l = bpy.data.lights.new("l", "SUN"); l.energy = guc; l.angle = .2; lo = bpy.data.objects.new("l", l); lo.rotation_euler = mathutils.Vector(yon).to_track_quat("Z", "Y").to_euler(); s.collection.objects.link(lo)
    w_ = bpy.data.worlds.new("w"); s.world = w_; w_.use_nodes = True; w_.node_tree.nodes["Background"].inputs[0].default_value = (.5, .52, .56, 1); w_.node_tree.nodes["Background"].inputs[1].default_value = .7
    s.render.engine = "CYCLES"; s.cycles.samples = 24; s.cycles.use_denoising = False; s.view_settings.view_transform = "Standard"; s.render.film_transparent = True; s.render.resolution_x, s.render.resolution_y = en, boy; s.render.resolution_percentage = 100; s.render.image_settings.color_mode = "RGBA"; s.render.filepath = C + cikti + ".png"; bpy.ops.render.render(write_still=True)
ciz("Nu_D36", "ucak_Nu_D36", 512, 384, doku=False); ciz("Hurricane", "ucak_Hurricane", 512, 384, doku=False)
ciz("Bomba", "simge_bomba", 128, 384); ciz("Roket", "simge_roket", 96, 384); ciz("Lokomotif", "simge_lokomotif", 512, 192, yan=True, doku=False); ciz("Vagon", "simge_vagon", 512, 192, yan=True, doku=False)
