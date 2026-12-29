# Converte FBX/GLB do jogo em GLB leve para o teste no navegador (pip install bpy).
# Uso: python converter_modelos.py scripts/modelos.json <pasta dos .glb>
import bpy,sys,os,glob
A=os.path.abspath(os.path.join(os.path.dirname(__file__),'../../../Freyja/Assets/_Project/Art'))+'/'
def tex_for(p):
    d=os.path.dirname(p); b=os.path.splitext(os.path.basename(p))[0]
    for c in [f'{d}/BaseColor.jpg',f'{d}/Gato_Ruivo_BaseColor.jpg',f'{d}/{b}_BaseColor.jpg',f'{d}/BaseColor.png',f'{d}/{b}.png',f'{d}/{b}_BaseColor.png',f'{d}/{b}.jpg']+glob.glob(f'{d}/*asecolor*'):
        if os.path.exists(c) and not c.endswith('.meta'): return c
def conv(out,kind,tris,ts,files):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for f in files:
        p=A+f; before=set(bpy.data.objects)
        (bpy.ops.import_scene.gltf if p.endswith('.glb') else bpy.ops.import_scene.fbx)(filepath=p)
        for o in set(bpy.data.objects)-before:
            if o.type!='MESH' : continue
            if o.name.startswith('Icosphere'): bpy.data.objects.remove(o); continue
            for sl in o.material_slots:
                m=sl.material
                if not m: continue
                if kind in('kit','boneco'): continue
                img=None
                if m.node_tree:
                    for n in m.node_tree.nodes:
                        if n.type=='TEX_IMAGE' and n.image and n.image.size[0]>0 and 'ormal' not in n.image.name: img=n.image
                if not img:
                    t=tex_for(p); img=bpy.data.images.load(t) if t else None
                m.use_nodes=True; nt=m.node_tree; nt.nodes.clear()
                b=nt.nodes.new('ShaderNodeBsdfPrincipled'); ou=nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(b.outputs[0],ou.inputs[0]); b.inputs['Roughness'].default_value=1
                if img:
                    if img.size[0]>ts: img.scale(ts,ts)
                    x=nt.nodes.new('ShaderNodeTexImage'); x.image=img; nt.links.new(x.outputs[0],b.inputs['Base Color'])
                m.blend_method='OPAQUE'
    if kind=='boneco':
        for a in list(bpy.data.actions):
            if not a.name.endswith(('Man_Idle','Man_Run','Man_Death')): bpy.data.actions.remove(a)
    ms=[o for o in bpy.data.objects if o.type=='MESH']
    tot=0
    for o in ms: o.data.calc_loop_triangles(); tot+=len(o.data.loop_triangles)
    r=tris/max(tot,1)
    for o in ms:
        bpy.context.view_layer.objects.active=o
        if kind!='kit':
            # Solda as costuras de UV: sem isso a simplificação abre frestas.
            import bmesh
            bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bm.to_mesh(o.data); bm.free()
        if r<1:
            md=o.modifiers.new('d','DECIMATE'); md.ratio=r
            while o.modifiers[0]!=md: bpy.ops.object.modifier_move_up(modifier='d')
            bpy.ops.object.modifier_apply(modifier='d')
        for a in list(o.data.color_attributes): o.data.color_attributes.remove(a)
    bpy.ops.export_scene.gltf(filepath=out,export_format='GLB',export_image_format='JPEG' if kind!='kit' else 'AUTO',export_jpeg_quality=82,export_animations=kind in('anim','boneco'),export_tangents=False,export_morph=False,export_all_influences=False,export_animation_mode='ACTIONS')
    print('OK',out,tot,os.path.getsize(out)//1024,'K',flush=True)
if __name__=='__main__':
    import json
    for j in json.load(open(sys.argv[1])):
        j[0]=os.path.join(sys.argv[2],os.path.basename(j[0]))
        try: conv(*j)
        except Exception as e: print('ERR',j[0],repr(e)[:300],flush=True)
