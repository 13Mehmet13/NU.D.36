# Taranmış kayaların (Poly Haven, CC0) uzak düzeyleri: 2400 ve 260 üçgen. Aynı UV ve doku.
import bpy, os
K=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),"Assets","Resources","Kaya")
for k in (1,2,3):
    for ek,hedef in (("_orta",2400),("_uzak",260)):
        bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f"{K}/kaya{k}/kaya{k}.fbx"); o=[x for x in bpy.context.scene.objects if x.type=="MESH"]
        o.sort(key=lambda x:-len(x.data.polygons)); [bpy.data.objects.remove(x) for x in o[1:]]; o=o[:1]        # dosyadaki hazır düzeylerden en ayrıntılısı
        for x in o:
            t=sum(len(p.vertices)-2 for p in x.data.polygons); m=x.modifiers.new("d","DECIMATE"); m.ratio=min(1,hedef/t)
        bpy.ops.export_scene.fbx(filepath=f"{K}/kaya{k}/kaya{k}{ek}.fbx",apply_scale_options="FBX_SCALE_ALL",axis_forward="-Z",axis_up="Y",use_mesh_modifiers=True,add_leaf_bones=False,path_mode="STRIP"); print("KAYA",k,ek,t,[tuple(round(a,3) for a in x.dimensions) for x in o],[tuple(round(a,2) for a in x.scale) for x in o],[tuple(round(a,2) for a in x.rotation_euler) for x in o])
