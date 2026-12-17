"""Rebuild the cellar source and Unity mesh manifest. Blender 4.2, metres.
Unity axes are used for layout: X right, Y up, Z towards the entrance.
The hatch is behind-left when looking into the tower from its entrance.
"""
import bpy, json, math, random
from pathlib import Path
from mathutils import Vector

HERE = Path(__file__).resolve().parent
random.seed(71226)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
bpy.context.scene.unit_settings.system = 'METRIC'
materials = {}
COLORS = {
 'Basalt': '#56554F', 'Schiefer': '#62615A', 'FeuchterStein': '#484D45',
 'WarmerStein': '#6B665B', 'Moertel': '#343831', 'Boden': '#66645B',
 'BodenHell': '#747166', 'Eiche': '#62462E', 'EicheHell': '#765639',
 'Eisen': '#292E2D', 'Licht': '#FFD29A'
}
def srgb(v): return v/12.92 if v < .04045 else ((v+.055)/1.055)**2.4
for name, color in COLORS.items():
    rgb=[int(color[i:i+2],16)/255 for i in (1,3,5)]
    m=bpy.data.materials.new(name); m.diffuse_color=(*[srgb(v) for v in rgb],1)
    m.use_nodes=True; bs=m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Roughness'].default_value=.9 if name!='Eisen' else .65
    if name=='Licht':
        bs.inputs['Emission Color'].default_value=m.diffuse_color
        bs.inputs['Emission Strength'].default_value=3
    materials[name]=m

groups={}; colliders=[]
def bv(v): return (v[0],-v[2],v[1])
def box(name,p,s,mat='Basalt',bevel=.025,rough=0,group='Mauerwerk',collision=False):
    bpy.ops.mesh.primitive_cube_add(size=1,location=bv(p))
    o=bpy.context.object;o.name=name;o.scale=(s[0],s[2],s[1])
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if rough:
        for v in o.data.vertices:
            v.co+=Vector((random.uniform(-rough,rough),random.uniform(-rough,rough),random.uniform(-rough,rough)*.45))
    if bevel:
        mod=o.modifiers.new('Behauene Kanten','BEVEL');mod.width=bevel;mod.segments=1
        bpy.ops.object.modifier_apply(modifier=mod.name)
    o.data.materials.append(materials[mat]);groups.setdefault(group,[]).append(o)
    if collision: colliders.append(dict(name=name,group=group,center=list(p),size=list(s)))
    return o

half=8.4; floor=-3.6; ceiling=-.28
hx0,hx1=-3.55,-1.65; hz0,hz1=-3.0,2.76

# Solid backing closes small mortar gaps; individual bevelled blocks retain depth.
for side in range(4):
    xwall=side<2; sign=-1 if side%2==0 else 1
    p=(sign*8.1,-1.94,0) if xwall else (0,-1.94,sign*8.1)
    size=(.52,3.32,16.8) if xwall else (15.72,3.32,.52)
    box('Mauerkern_'+str(side),p,size,'Moertel',0,group='Mauerkern',collision=True)
    length=16.8 if xwall else 15.65
    for row in range(8):
        cursor=-length/2
        first=True
        while cursor<length/2-.02:
            width=random.uniform(.72,1.25)
            if first and row%2: width*=.48
            width=min(width,length/2-cursor);first=False
            along=cursor+width/2;cursor+=width
            y=floor+(row+.5)*(3.32/8)
            p=(sign*8.1,y,along) if xwall else (along,y,sign*8.1)
            s=(.66,3.32/8-.022,width-.018) if xwall else (width-.018,3.32/8-.022,.66)
            box('Kellerstein',p,s,random.choices(['Basalt','Schiefer','FeuchterStein','WarmerStein'],[5,3,1,1])[0],random.uniform(.018,.05),.018)

# Foundation slab and large uneven-looking flagstones; collision remains flat.
box('Kellerboden',(0,floor-.19,0),(16.8,.28,16.8),'Moertel',0,group='Fundament')
colliders.append(dict(name='Kellerboden',group='Fundament',center=[0,floor-.14,0],size=[16.8,.28,16.8]))
for ix in range(12):
    for iz in range(12):
        box('Bodenplatte',(-7.7+ix*1.4,floor-.025,-7.7+iz*1.4),(1.383,.05,1.383),random.choice(['Boden','Boden','BodenHell']),.014,group='Bodenplatten')

# Four ceiling pieces leave an actual opening. Upper floor and cellar ceiling are the same slab.
rects=[(-8.4,hx0,-8.4,8.4),(hx1,8.4,-8.4,8.4),(hx0,hx1,-8.4,hz0),(hx0,hx1,hz1,8.4)]
for i,(x0,x1,z0,z1) in enumerate(rects):
    box('Decke_'+str(i),((x0+x1)/2,-.15,(z0+z1)/2),(x1-x0,.26,z1-z0),'Boden',0,group='Decke',collision=True)
    nx=max(1,math.ceil((x1-x0)/1.2));nz=max(1,math.ceil((z1-z0)/1.2))
    dx=(x1-x0)/nx;dz=(z1-z0)/nz
    for x in range(nx):
        for z in range(nz):
            box('Turmboden_Platte',(x0+(x+.5)*dx,-.004,z0+(z+.5)*dz),(dx-.014,.032,dz-.014),random.choice(['Boden','BodenHell']),.009,group='Turmboden')

# Eighteen 20 cm risers, 32 cm treads, continuous solid collision boxes.
for i in range(18):
    top=-(i+1)*.2;z=hz0+(i+.5)*.32
    height=top-floor+.18
    box('Stufe_%02d'%(i+1),((hx0+hx1)/2,floor-.18+height/2,z),(1.9,height,.325),'Schiefer' if i%3 else 'WarmerStein',.018,group='Treppe',collision=True)
    # Subtle line across the front of each tread highlights its edge in low light.
    box('Stufenkante',((hx0+hx1)/2,top-.027,z+.135),(1.87,.045,.045),'BodenHell',.008,group='Treppe')

# Stone curb around the opening, kept almost flush for an unobstructed approach.
for x in (hx0-.07,hx1+.07):
    box('Klappenrahmen',(x,-.015,(hz0+hz1)/2),(.14,.13,hz1-hz0+.28),'Eisen',.015,group='Rahmen')
for z in (hz0-.07,hz1+.07):
    box('Klappenrahmen',((hx0+hx1)/2,-.015,z),(1.9,.13,.14),'Eisen',.015,group='Rahmen')

# Hatch geometry is modelled locally about the long hinge. Unity's existing door script rotates local Z.
hp=(hx0,0,(hz0+hz1)/2)
lidw=1.87;lidl=5.72
for j in range(8):
    box('Eichenbohle',(.025+(j+.5)*lidw/8,-.065,0),(lidw/8-.009,.13,lidl), 'Eiche' if j%3 else 'EicheHell',.012,group='Klappe')
for z in (-2.25,0,2.25):
    box('Eisenband',(.96,.009,z),(1.86,.026,.11),'Eisen',.012,group='Klappe')
    box('Unterzug',(.96,-.18,z),(1.85,.12,.15),'Eiche',.012,group='Klappe')
    box('Scharnier',(.022,.022,z),(.11,.085,.32),'Eisen',.022,group='Klappe')
    for x in (.15,1.72):
        box('Niet',(x,.031,z),(.045,.022,.045),'Eisen',.01,group='Klappe')
# Recessed pull handle at the top end, accessible while standing on the floor.
box('Griffplatte',(1.51,.018,-2.25),(.25,.025,.35),'Eisen',.018,group='Klappe')
for z in (-2.36,-2.14): box('Griffhalter',(1.51,.055,z),(.045,.06,.035),'Eisen',.01,group='Klappe')
box('Griff',(1.51,.085,-2.25),(.05,.035,.25),'Eisen',.014,group='Klappe')
colliders.append(dict(name='Klappe_Collider',group='Klappe',center=[.96,-.065,0],size=[1.88,.13,5.72]))

# Timber supports and ceiling beams. Keep the stair shaft and landing clear.
for z in (-5.8,5.8):
    box('Deckenbalken',(0,-.41,z),(15.5,.26,.24),'Eiche',.02,group='Tragwerk',collision=True)
for x in (-5.8,5.8):
    for z in (-5.8,5.8):
        box('Stuetzfuss',(x,-3.42,z),(.56,.36,.56),'Basalt',.045,group='Tragwerk',collision=True)
        box('Stuetzpfeiler',(x,-1.93,z),(.29,2.65,.29),'Eiche',.025,group='Tragwerk',collision=True)
        box('Kapitell',(x,-.58,z),(.62,.16,.43),'Eiche',.018,group='Tragwerk')

# Four compact iron lanterns. No repeating moss stripe on the stone courses.
lanterns=[(-7.65,-1.35,-4.7),(7.65,-1.35,-4.7),(-7.65,-1.35,4.7),(7.65,-1.35,4.7)]
for x,y,z in lanterns:
    box('Laternenruecken',(x,y,z),(.09,.62,.38),'Eisen',.025,group='Laternen')
    xx=x+(.16 if x<0 else -.16)
    box('Laternenglas',(xx,y,z),(.22,.38,.24),'Licht',.025,group='Laternen')
    for yy in (y-.24,y+.24):box('Laternenkappe',(xx,yy,z),(.32,.085,.34),'Eisen',.02,group='Laternen')
    for zz in (z-.14,z+.14):box('Laternenstrebe',(xx+(.14 if x<0 else -.14),y,zz),(.025,.46,.025),'Eisen',.005,group='Laternen')

# Export joined meshes grouped by purpose, with material submeshes and flat bevel normals.
manifest=dict(materials=[dict(name=k,color=v) for k,v in COLORS.items()],meshes=[],colliders=colliders,hatchPivot=list(hp),lanterns=[list(p) for p in lanterns])
for name,objects in groups.items():
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join()
    o=bpy.context.object;o.name=name
    bpy.context.scene.cursor.location=(0,0,0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    me=o.data;me.calc_loop_triangles()
    verts=[];normals=[];uv=[];indices=[[] for m in me.materials]
    for tri in me.loop_triangles:
        for vi in tri.vertices:
            p=me.vertices[vi].co; n=tri.normal
            indices[tri.material_index].append(len(verts))
            verts.append([p.x,p.z,-p.y]);normals.append([n.x,n.z,-n.y]);uv.append([p.x,p.y])
    manifest['meshes'].append(dict(name=name,vertices=[round(v,6) for p in verts for v in p],normals=[round(v,6) for p in normals for v in p],uv=[round(v,6) for p in uv for v in p],submeshes=[dict(triangles=t) for t in indices],materials=[m.name for m in me.materials]))
    if name=='Klappe':o.location=bv(hp)

HERE.mkdir(parents=True,exist_ok=True)
(HERE/'cellar_meshes.json').write_text(json.dumps(manifest,separators=(',',':')),encoding='utf-8')
# Save a useful source viewport; all individual stones remain disconnected mesh islands.
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D':
        a.spaces.active.region_3d.view_distance=22
        a.spaces.active.region_3d.view_location=(0,0,-1)
bpy.ops.wm.save_as_mainfile(filepath=str(HERE/'Keller_Rechteckig.blend'))
print('CELLAR_COMPLETE',len(manifest['meshes']),'meshes',sum(len(m['vertices'])//9 for m in manifest['meshes']),'triangles')
