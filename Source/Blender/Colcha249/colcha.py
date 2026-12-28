import bpy
from math import sin, cos, pi
from pathlib import Path

def export(root):
    target = root/'Freyja/Assets/_Project/Resources/Colcha249.fbx'
    scene = bpy.data.scenes.new("Colcha do bote")
    verts, faces, slots = [], [], []
    nx, ny = 24, 44
    # Duas depressões, bainha franzida e dobra sobre os bancos.
    for j in range(ny+1):
        y = (j/ny-.5)*2.25
        w = .632 - .147 * (abs(y)/1.13)**3
        for i in range(nx+1):
            u = i/nx*2-1
            x = u*w
            seam = sin(i*pi/4)**2 * sin(j*pi/4)**2
            fold = .014*sin(15*y+u*3) + .008*sin(34*x+9*y)
            bed = .787 + .023*seam + fold - .043*sin(pi*u)**2
            bed += .067*max(0,1-abs(y-.32)/.55) - .038*max(0,1-abs(y+.48)/.32)
            if i == 0 or i == nx: bed = .525 + .045*sin(12*y+u)
            elif i in (1,nx-1): bed -= .052
            if j in (0,ny): bed -= .132
            elif j in (1,ny-1): bed -= .038
            verts.append((x+.012*sin(y*15)*u,y+.017*sin(x*15),bed))
            if i*j:
                k = len(verts)-1
                faces.append((k-nx-2,k-nx-1,k,k-1))
                a,b=i-1,j-1
                edge=min(a,b,nx-i,ny-j)
                slot = (a//4+b//4)%2
                if edge==0: slot=3
                elif edge==1 or b in (4,39): slot=2
                elif b in (3,40): slot=4 if a%3 else 2
                elif a%4 in (1,2) and b%4 in (1,2): slot=1-slot
                slots.append(slot)
    mesh=bpy.data.meshes.new("Colcha")
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    obj=bpy.data.objects.new("Colcha",mesh)
    scene.collection.objects.link(obj)
    for name,col in [('Anil',(.035,.172,.225)),('Maré',(.073,.292,.33)),('Linho',(.87,.64,.34)),('Debrum',(.016,.075,.12)),('Telha',(.58,.153,.048))]:
        mat=bpy.data.materials.new('Bote_'+name)
        mat.diffuse_color=(*col,1)
        mat.use_nodes=True
        node=mat.node_tree.nodes.get('Principled BSDF')
        node.inputs['Base Color'].default_value=(*col,1)
        node.inputs['Roughness'].default_value=.98
        mesh.materials.append(mat)
    for p,slot in zip(mesh.polygons,slots): p.material_index=slot
    with bpy.context.temp_override(scene=scene,view_layer=scene.view_layers[0]):
        bpy.ops.export_scene.fbx(filepath=str(target),object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_space_transform=True,bake_anim=False,add_leaf_bones=False)
    bpy.data.libraries.write(str(root/'Source/Blender/Colcha249/Colcha.blend'),{scene},fake_user=True)
    print(len(faces)*2,target.stat().st_size)
    mats=list(mesh.materials)
    bpy.data.scenes.remove(scene)
    bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.meshes.remove(mesh)
    for mat in mats: bpy.data.materials.remove(mat)

if __name__ == '__main__':
    export(Path(__file__).resolve().parents[3])
