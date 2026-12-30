"""Editor-only Boolean backend for HP3 castle windows (Unity binary mesh interchange)."""
import bpy, numpy as np, struct, sys, os
from collections import defaultdict, Counter
from mathutils import Vector

def read(path):
    with open(path,'rb') as f:
        n,s=struct.unpack('<ii',f.read(8))
        v=np.fromfile(f,dtype='<f4',count=n*10).reshape(n,10)
        tris=[np.fromfile(f,dtype='<i4',count=struct.unpack('<i',f.read(4))[0]).reshape(-1,3) for _ in range(s)]
        cuts=[]
        for _ in range(struct.unpack('<i',f.read(4))[0]):
            p=np.fromfile(f,dtype='<f4',count=struct.unpack('<i',f.read(4))[0]*3).reshape(-1,3)
            faces=[]
            for _ in range(struct.unpack('<i',f.read(4))[0]):
                faces.append(tuple(np.fromfile(f,dtype='<i4',count=struct.unpack('<i',f.read(4))[0])))
            cuts.append((p,faces))
    return v,tris,cuts

def write(path,v,tris):
    with open(path,'wb') as f:
        f.write(struct.pack('<ii',len(v),len(tris)))
        np.asarray(v,dtype='<f4').tofile(f)
        for t in tris:
            a=np.asarray(t,dtype='<i4').reshape(-1)
            f.write(struct.pack('<i',len(a))); a.tofile(f)

def object_mesh(name,v,faces,mats):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(v,[],faces);mesh.update()
    ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob)
    for mat in mats: mesh.materials.append(mat)
    return ob

def dispose(ob):
    m=ob.data;bpy.data.objects.remove(ob,do_unlink=True)
    if m.users==0:bpy.data.meshes.remove(m)

def process(src,dst):
    v,sub,cuts=read(src)
    # Weld by position only for topology identification; untouched triangles retain their original data.
    _,weld=np.unique(np.round(v[:,:3].astype('float64')*100000).astype('int64'),axis=0,return_inverse=True)
    parent=list(range(int(weld.max())+1))
    def find(a):
        while parent[a]!=a:
            parent[a]=parent[parent[a]];a=parent[a]
        return a
    def union(a,b):
        a,b=find(a),find(b)
        if a!=b:parent[b]=a
    alltris=np.concatenate(sub); mid=np.repeat(np.arange(len(sub)),[len(t) for t in sub])
    for a,b,c in weld[alltris]:
        union(int(a),int(b));union(int(a),int(c))
    groups=defaultdict(list)
    for i,a in enumerate(weld[alltris[:,0]]):groups[find(int(a))].append(i)
    materials=[bpy.data.materials.new('Slot_%d'%i) for i in range(len(sub))]
    cutters=[]
    for p,faces in cuts:
        ob=object_mesh('WindowCutter',p,faces,materials)
        # The profile prism is closed. Unity writes winding in Blender's orientation.
        cutters.append((ob,p.min(0),p.max(0)))
    newv=[]; outs=[[] for _ in sub]; changed=0
    for ids in groups.values():
        ts=alltris[ids]; ms=mid[ids]; coords=v[ts.flatten(),:3]
        mn,mx=coords.min(0),coords.max(0)
        hits=[ob for ob,lo,hi in cutters if np.all(mx>=lo-0.00002) and np.all(mn<=hi+0.00002)]
        if not hits:
            for t,m in zip(ts,ms):outs[m].extend(t.tolist())
            continue
        # Rebuild only intersected stones as welded manifold geometry. Keep per-corner UVs.
        ws=weld[ts.flatten()]
        _,first,inv=np.unique(ws,return_index=True,return_inverse=True)
        faces=inv.reshape(-1,3)
        valid=np.array([len(set(x))==3 for x in faces])
        if not np.any(valid):continue
        source=ts[valid]; ms=ms[valid]
        ob=object_mesh('Stone',coords[first],faces[valid],materials)
        mesh=ob.data
        uv0=mesh.uv_layers.new(name='UV0');uv1=mesh.uv_layers.new(name='UV1')
        for p,tri,m in zip(mesh.polygons,source,ms):
            p.material_index=int(m)
            for loop,idx in zip(p.loop_indices,tri):
                uv0.data[loop].uv=v[idx,6:8];uv1.data[loop].uv=v[idx,8:10]
        bpy.context.view_layer.objects.active=ob; ob.select_set(True)
        # Most HP3 stones are separate closed meshes. Exact handles overlapping triangles more reliably.
        for cutter in hits:
            if not ob.data.polygons:break
            cap=int(Counter(ms.tolist()).most_common(1)[0][0])
            for poly in cutter.data.polygons:poly.material_index=cap
            mod=ob.modifiers.new('Arch opening','BOOLEAN');mod.operation='DIFFERENCE';mod.solver='EXACT';mod.object=cutter
            mod.use_self=True
            bpy.ops.object.modifier_apply(modifier=mod.name)
        mesh=ob.data;mesh.calc_loop_triangles()
        uv0=mesh.uv_layers.get('UV0');uv1=mesh.uv_layers.get('UV1')
        for tri in mesh.loop_triangles:
            m=min(int(tri.material_index),len(outs)-1)
            normal=np.array(tri.normal)
            for li,idx in zip(tri.loops,tri.vertices):
                pos=mesh.vertices[idx].co
                a=uv0.data[li].uv if uv0 else (0,0); b=uv1.data[li].uv if uv1 else (0,0)
                outs[m].append(len(v)+len(newv));newv.append([*pos,*normal,*a,*b])
        changed+=1;dispose(ob)
    for ob,_,_ in cutters:dispose(ob)
    if not changed:raise RuntimeError('No masonry components intersected the window cutters.')
    # Compact unused vertices, preserve the original attributes of all untouched masonry.
    verts=np.concatenate([v,np.asarray(newv,dtype=np.float32).reshape(-1,10)])
    indices=[np.asarray(x,dtype=np.int32) for x in outs]
    used=np.unique(np.concatenate(indices)); remap=np.full(len(verts),-1,dtype=np.int32);remap[used]=np.arange(len(used))
    write(dst,verts[used],[remap[x] for x in indices])
    print('HP3 WINDOW RESULT:',os.path.basename(src),'stones processed',changed,'triangles',len(alltris),'->',sum(len(x)//3 for x in indices),flush=True)

if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:]
    for arg in args:
        process(arg,arg+'.out')

