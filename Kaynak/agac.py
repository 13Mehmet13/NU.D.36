# Poly Haven "fir_tree_01" (CC0) taramasından oyun ağacı: yakın ağ + 16x4 açılı uzak görüntü (impostor)
# Kullanım: Blender -b --disable-autoexec -P agac.py -- <fir.blend> <texture klasörü> <çıkış klasörü>
import bpy, sys, os, math, random, struct
import numpy as np, mathutils
A=sys.argv[sys.argv.index("--")+1:]; BL,TX,CK=A; os.makedirs(CK,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=BL, load_ui=False, use_scripts=False)
random.seed(36); HEDEF=11000; AZ,EL,W,H=16,4,128,256
kaynak=[bpy.data.objects["fir_tree_01_%s_LOD2"%k] for k in "abc"]
sahne=bpy.data.scenes.new("s"); bpy.context.window.scene=sahne
def oku(me):
    me.calc_loop_triangles(); mats=[m.name if m else "" for m in me.materials]
    nt=len(me.loop_triangles); tv=np.empty(nt*3,int); me.loop_triangles.foreach_get("vertices",tv); tl=np.empty(nt*3,int); me.loop_triangles.foreach_get("loops",tl)
    tm=np.empty(nt,int); me.loop_triangles.foreach_get("material_index",tm)
    co=np.empty(len(me.vertices)*3); me.vertices.foreach_get("co",co); co=co.reshape(-1,3)
    no=np.empty(len(me.loops)*3); me.corner_normals.foreach_get("vector",no); no=no.reshape(-1,3)
    uv=np.empty(len(me.loops)*3); me.attributes["UVMap"].data.foreach_get("vector",uv); uv=uv.reshape(-1,3)[:,:2]
    igne=np.array(["twig" in m for m in mats])[tm]; return co,no,uv,tv.reshape(-1,3),tl.reshape(-1,3),igne
def sade(o):
    # Gövde (en büyük bağlı parça) ayrı ağa alınır, sadeleştirilir; iğne kartlarına dokunulmaz
    import bmesh; ikili=[]
    for govde in (True,False):
        y=o.copy(); y.data=o.data.copy(); sahne.collection.objects.link(y); b=bmesh.new(); b.from_mesh(y.data); b.verts.ensure_lookup_table(); gor=set(); buyuk=[]
        for v in b.verts:
            if v in gor: continue
            ada=[v]; gor.add(v)
            for x in ada:
                for e in x.link_edges:
                    w=e.other_vert(x)
                    if w not in gor: gor.add(w); ada.append(w)
            if len(ada)>len(buyuk): buyuk=ada
        q=set(buyuk); bmesh.ops.delete(b,geom=[v for v in b.verts if (v in q)!=govde],context="VERTS"); b.to_mesh(y.data); b.free()
        if govde: m=y.modifiers.new("d","DECIMATE"); m.ratio=1500/sum(len(p.vertices)-2 for p in y.data.polygons)
        n=bpy.data.meshes.new_from_object(y.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(y); ikili.append(oku(n))
    a,c=ikili; print("AGAC sade",o.name,len(a[3]),len(c[3])); return np.r_[a[0],c[0]],np.r_[a[1],c[1]],np.r_[a[2],c[2]],np.r_[a[3],c[3]+len(a[0])],np.r_[a[4],c[4]+len(a[1])],np.r_[a[5],c[5]]
def parcalar(tv,sec,n):
    p=np.arange(n)
    for _ in range(60):
        m=p[tv[sec]].min(1); q=p.copy()
        for k in range(3): np.minimum.at(q,tv[sec][:,k],m)
        q=q[q]
        if (q==p).all(): break
        p=q
    return p
for si,o in enumerate(kaynak):
    co,no,uv,tv,tl,igne=sade(o); par=parcalar(tv,np.arange(len(tv)),len(co)); kok=par[tv[:,0]]
    dal=set(np.unique(kok[igne])); gov=np.unique(kok[~igne],return_counts=True)
    # iğneli dallar: rastgele seyrelt, kalanları kökünden büyüt
    say=dict(zip(*np.unique(kok[igne],return_counts=True))); top=sum(say.values()); oran=min(1,HEDEF*.86/top); buyut=min(1.42,oran**-.42)
    kal={k for k in dal if random.random()<oran}
    # gövde parçaları: önce büyükler
    boyut=[]
    for k,c in zip(*gov):
        v=co[np.unique(tv[(kok==k)&~igne])]; boyut.append((np.ptp(v,axis=0).max(),k,c))
    boyut.sort(reverse=True); but=0; gk=set()
    for b,k,c in boyut:
        if but+c>2300 and gk: continue
        gk.add(k); but+=c
    print("AGAC",o.name,"üçgen",len(tv),"iğne",top,"oran %.2f"%oran,"gövde",[(round(b,1),c) for b,_,c in boyut[:4]],len(boyut),"alınan",but)
    R=np.hypot(co[:,0],co[:,1]).max(); Z=co[:,2].max(); yeni=co.copy()
    for k in kal:
        i=np.where(par==k)[0]; v=co[i]; d=np.hypot(v[:,0],v[:,1]); q=v[d.argmin()]; yeni[i]=q+(v-q)*buyut
    V,N,U,C,T=[],[],[],[],[[],[]]; har={}
    for s,mask in ((0,~igne&np.isin(kok,list(gk))),(1,igne&np.isin(kok,list(kal)))):
        for a,l in zip(tv[mask],tl[mask]):
            t=[]
            for vi,li in zip(a,l):
                an=(vi,round(uv[li][0],4),round(uv[li][1],4),s); j=har.get(an)
                if j is None:
                    j=har[an]=len(V); p=yeni[vi]; h=p[2]/Z; r=math.hypot(p[0],p[1]); cr=R*max(.12,1-h)
                    y=np.array([p[0],p[1],(p[2]-Z*.42)*.45]); y/=np.linalg.norm(y)+1e-6; n=no[li]
                    if s: n=y*.72+n*(.28 if np.dot(n,y)>0 else -.28); n/=np.linalg.norm(n)+1e-6
                    ka=min(1,.34+.66*min(1,r/cr)**1.3) if s else .5
                    V.append(p); N.append(n); U.append(uv[li]); C.append((ka,min(1,r/R)*h))
                t.append(j)
            T[s]+=[t[0],t[2],t[1]]         # y/z değişimi elliliği çevirir
    V=np.array(V,"f4"); N=np.array(N,"f4"); U=np.array(U,"f4"); C=np.array(C,"f4")
    with open(f"{CK}/agac{si}.bytes","wb") as f:
        f.write(struct.pack("<iiif",len(V),len(T[0]),len(T[1]),Z)); f.write(V[:,[0,2,1]].tobytes()); f.write(N[:,[0,2,1]].tobytes()); f.write(U.tobytes()); f.write(C.tobytes()); f.write(np.array(T[0]+T[1],"i4").tobytes())
    print("AGAC çıktı",si,"köşe",len(V),"üçgen",len(T[0])//3,len(T[1])//3,"boy %.1f"%Z)
    # impostor: aynı ağ, 64 yönden tek karede
    me=bpy.data.meshes.new("i%d"%si); tri=np.array(T[0]+T[1]).reshape(-1,3)[:,[0,2,1]]; me.from_pydata(V.tolist(),[],tri.tolist()); L=me.uv_layers.new(); vi=np.empty(len(me.loops),int); me.loops.foreach_get("vertex_index",vi); L.data.foreach_set("uv",U[vi].ravel())
    an=me.attributes.new("nn","FLOAT_VECTOR","POINT"); an.data.foreach_set("vector",N.ravel()); ac=me.attributes.new("ka","FLOAT","POINT"); ac.data.foreach_set("value",C[:,0].copy()); me.polygons.foreach_set("material_index",np.r_[np.zeros(len(T[0])//3,int),np.ones(len(T[1])//3,int)])
    def mal(tur,igneli):
        m=bpy.data.materials.new("m"); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); O=t.nodes.new("ShaderNodeOutputMaterial"); E=t.nodes.new("ShaderNodeEmission"); a=t.nodes.new("ShaderNodeAttribute")
        if tur=="renk":
            i=t.nodes.new("ShaderNodeTexImage"); i.image=bpy.data.images.load(f"{TX}/fir_tree_01_{'twig' if igneli else 'bark'}_diff_1k.png",check_existing=True); a.attribute_name="ka"; x=t.nodes.new("ShaderNodeVectorMath"); x.operation="SCALE"; t.links.new(i.outputs[0],x.inputs[0]); t.links.new(a.outputs["Fac"],x.inputs["Scale"]); t.links.new(x.outputs[0],E.inputs[0])
        else:
            a.attribute_name="nn"; s=t.nodes.new("ShaderNodeSeparateXYZ"); c=t.nodes.new("ShaderNodeCombineXYZ"); x=t.nodes.new("ShaderNodeVectorMath"); x.operation="MULTIPLY_ADD"; x.inputs[1].default_value=(.5,)*3; x.inputs[2].default_value=(.5,)*3
            t.links.new(a.outputs["Vector"],s.inputs[0]); t.links.new(s.outputs[0],c.inputs[0]); t.links.new(s.outputs[2],c.inputs[1]); t.links.new(s.outputs[1],c.inputs[2]); t.links.new(c.outputs[0],x.inputs[0]); t.links.new(x.outputs[0],E.inputs[0])
        if igneli:
            al=t.nodes.new("ShaderNodeTexImage"); al.image=bpy.data.images.load(f"{TX}/fir_tree_01_twig_alpha_1k.png",check_existing=True); al.image.colorspace_settings.name="Non-Color"; g=t.nodes.new("ShaderNodeMath"); g.operation="GREATER_THAN"; g.inputs[1].default_value=.35; tr=t.nodes.new("ShaderNodeBsdfTransparent"); mx=t.nodes.new("ShaderNodeMixShader"); t.links.new(al.outputs[0],g.inputs[0]); t.links.new(g.outputs[0],mx.inputs[0]); t.links.new(tr.outputs[0],mx.inputs[1]); t.links.new(E.outputs[0],mx.inputs[2]); t.links.new(mx.outputs[0],O.inputs[0])
        else: t.links.new(E.outputs[0],O.inputs[0])
        return m
    for x in list(sahne.collection.objects): bpy.data.objects.remove(x)
    hy=Z*1.04; hx=hy/2; mer=mathutils.Vector((0,0,Z/2))
    for e in range(EL):
        for z in range(AZ):
            az=z*2*math.pi/AZ; el=math.radians(e*25); d=mathutils.Vector((math.cos(el)*math.cos(az),math.cos(el)*math.sin(az),math.sin(el))); r=mathutils.Vector((-math.sin(az),math.cos(az),0)); u=r.cross(-d)
            m=mathutils.Matrix((r,-d,u)); q=m.to_4x4(); q.translation=mathutils.Vector(((z+.5)*hx,e*0,(e+.5)*hy))-m@mer; ob=bpy.data.objects.new("i",me); sahne.collection.objects.link(ob); ob.matrix_world=q
    k=bpy.data.cameras.new("k"); k.type="ORTHO"; k.ortho_scale=max(AZ*hx,EL*hy); k.clip_end=500; ko=bpy.data.objects.new("k",k); ko.location=(AZ*hx/2,-200,EL*hy/2); ko.rotation_euler=(math.pi/2,0,0); sahne.collection.objects.link(ko); sahne.camera=ko
    r=sahne.render; r.engine="CYCLES"; sahne.cycles.samples=24; sahne.cycles.use_denoising=False; sahne.cycles.transparent_max_bounces=24; sahne.cycles.max_bounces=0; r.film_transparent=True; r.resolution_x,r.resolution_y=AZ*W,EL*H; r.image_settings.file_format="PNG"; r.image_settings.color_mode="RGBA"
    for tur in ("renk","normal"):
        me.materials.clear(); me.materials.append(mal(tur,False)); me.materials.append(mal(tur,True)); me.polygons.foreach_set("material_index",np.r_[np.zeros(len(T[0])//3,int),np.ones(len(T[1])//3,int)]); sahne.view_settings.view_transform="Standard" if tur=="renk" else "Raw"; r.filepath=f"{CK}/uzak{si}_{tur}.png"; bpy.ops.render.render(write_still=True)
print("AGAC BITTI")
