using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

// Offline Blender Boolean on copies of the existing Unity wall meshes; no stairs/floors are modified.
internal static class CastleWindowBuilder
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string Backend = "BlenderSource/Environment/Castle/Tower/cut_castle_windows.py";
    const string Folder = "Assets/GameObjects/Environment/Castle/TowerJoin/Windowed";
    const string Blender = @"C:\Program Files\Blender Foundation\Blender 4.2\blender.exe";

    sealed class Wall
    {
        public MeshFilter filter;
        public MeshCollider collider;
        public Mesh source;
        public Bounds bounds;
        public readonly List<Opening> cuts = new();
    }
    sealed class Opening
    {
        public Vector3 start, end, tangent;
        public float width, height;
        public int tier, floor;
        public Vector3 Center => (start + end) * 0.5f + Vector3.up * (height * 0.35f);
        public Vector3 Direction => (end - start).normalized;
    }
    sealed class MeshResult
    {
        public Wall wall;
        public Mesh mesh;
    }
    sealed class Candidate
    {
        public Opening opening;
        public List<Wall> walls;
        public float angle, score;
    }

    [MenuItem("HP3/Lighting/Build Castle Windows", priority = 20)]
    static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || Lightmapping.isRunning ||
            AdaptiveProbeVolumes.isRunning || scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Castle windows", "Stop Play Mode and any lighting bake, and open SampleScene.", "OK");
            return;
        }
        if (!File.Exists(Blender) || !File.Exists(Backend))
        {
            EditorUtility.DisplayDialog("Castle windows", "Blender 4.2 or the Boolean script is missing.", "OK");
            return;
        }
        var castle = scene.GetRootGameObjects().FirstOrDefault(x => x.name == "Castel");
        var reference = scene.GetRootGameObjects().SingleOrDefault(x => x.name == "Window");
        if (!castle || !reference) { EditorUtility.DisplayDialog("Castle windows", "The Castel root or Window reference was not found.", "OK"); return; }
        var referenceMeshes = reference.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh).ToArray();
        if (referenceMeshes.Length == 0) return;
        Bounds rb = WorldBounds(referenceMeshes[0].sharedMesh, referenceMeshes[0].transform);
        foreach (var f in referenceMeshes) rb.Encapsulate(WorldBounds(f.sharedMesh, f.transform));
        // Import contains a 2 x 4.0126 pointed-round arch profile with square depth.
        float height = rb.size.y, width = height * (2f / 4.0126f);
        if (height < 0.5f || height > 5f) { EditorUtility.DisplayDialog("Castle windows", $"Unexpected Window reference height: {height:F2}m.", "OK"); return; }

        var walls = new List<Wall>();
        try
        {
            foreach (var f in castle.GetComponentsInChildren<MeshFilter>(false))
            {
                if (!f.sharedMesh || !IsWall(OriginalName(f.sharedMesh.name))) continue;
                var collider = f.GetComponent<MeshCollider>();
                if (!collider || !collider.enabled) continue;
                var source = OriginalMesh(f.sharedMesh);
                walls.Add(new Wall { filter = f, collider = collider, source = source, bounds = WorldBounds(source, f.transform) });
            }
        }
        catch (Exception e) { EditorUtility.DisplayDialog("Castle windows", e.Message, "OK"); return; }
        var lower = walls.FirstOrDefault(w => w.source.name == "TowerGateArch");
        var upper = walls.FirstOrDefault(w => w.source.name == "UpperInner_Closed_Short");
        if (lower == null || upper == null)
        {
            EditorUtility.DisplayDialog("Castle windows", "The original lower and upper wall meshes were not found.", "OK");
            return;
        }
        var gate = scene.GetRootGameObjects().FirstOrDefault(x => x.name == "Dor");
        if (!gate) { EditorUtility.DisplayDialog("Castle windows", "Main gate (Dor) not found. Cannot guarantee entrance clearance.", "OK"); return; }

        var stairBounds = castle.GetComponentsInChildren<MeshRenderer>(false)
            .Where(r => IsStairOrFloor(r.transform, castle.transform))
            .Select(r => r.bounds).ToArray();
        List<Opening> windows = new List<Opening>();
        var previousColliders = walls.Select(w => w.collider.sharedMesh).ToArray();
        try
        {
            // Validate against uncut masonry even on a second run; restore the currently installed colliders afterwards.
            for (int i = 0; i < walls.Count; i++)
                if (previousColliders[i] != walls[i].source) walls[i].collider.sharedMesh = walls[i].source;
            Physics.SyncTransforms();
            // The lower body has three levels, the shorter upper body has two nominal levels.
            // Snap the nominal levels to matching horizontal floor meshes when available.
            PlaceTier(lower, 3, 0, width, height, walls, stairBounds, rb.center, gate.transform.position, windows);
            PlaceTier(upper, 2, 1, width, height, walls, stairBounds, rb.center, gate.transform.position, windows);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Castle Windows] " + e.Message);
            EditorUtility.DisplayDialog("Castle windows", e.Message + "\nNo meshes have been changed.", "OK");
            return;
        }
        finally
        {
            for (int i = 0; i < walls.Count; i++)
                if (walls[i].collider.sharedMesh != previousColliders[i]) walls[i].collider.sharedMesh = previousColliders[i];
            Physics.SyncTransforms();
        }
        if (!EditorUtility.DisplayDialog("Castle windows", $"Rebuild {windows.Count} open arches ({width:F2} x {height:F2}m), two per level, through {walls.Count(w => w.cuts.Count > 0)} masonry meshes? Old cuts are replaced. Gate, stairs and floors stay intact; original wall assets are retained. The APV must be rebaked afterwards.", "Build windows", "Cancel")) return;
        if (!EditorSceneManager.SaveScene(scene)) return;

        var results = new List<MeshResult>();
        string temp = Path.GetFullPath("Library/HP3CastleWindowWork/" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            var affected = walls.Where(w => w.cuts.Count > 0).ToArray();
            var inputs = new List<string>();
            for (int i = 0; i < affected.Length; i++)
            {
                EditorUtility.DisplayProgressBar("Castle windows", "Preparing masonry " + affected[i].filter.name, 0.1f);
                string path = Path.Combine(temp, i + ".bin");
                ExportWall(affected[i], path);
                inputs.Add(path);
            }
            EditorUtility.DisplayProgressBar("Castle windows", "Blender: cutting actual stone meshes. This can take a few minutes.", 0.3f);
            RunBlender(inputs, temp);
            for (int i = 0; i < affected.Length; i++)
            {
                string output = inputs[i] + ".out";
                if (!File.Exists(output)) throw new IOException("Missing Blender result for " + affected[i].filter.name);
                Mesh mesh = ImportWall(affected[i], output);
                // Verify the center and two lateral rays through the opening in each new wall before touching the scene.
                foreach (var cut in affected[i].cuts)
                {
                    if (new[]{0.20f,0.35f,0.70f}.Any(y => new[]{-0.28f,0f,0.28f}.Any(x => RayBlocked(mesh, affected[i].filter.transform, cut, x, y))))
                    {
                        UnityEngine.Object.DestroyImmediate(mesh);
                        throw new InvalidOperationException($"Boolean result still blocks tier {cut.tier+1}, floor {cut.floor+1} in {affected[i].filter.name}.");
                    }
                }
                results.Add(new MeshResult { wall = affected[i], mesh = mesh });
            }
            // All cutters verified, only now create new assets and swap both render and collision meshes.
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(Folder).Replace('\\','/'), Path.GetFileName(Folder));
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Castle window openings");
            foreach (var r in results)
            {
                string original = r.wall.source.name;
                r.mesh.name = original + "_Windows";
                AssetDatabase.CreateAsset(r.mesh, AssetDatabase.GenerateUniqueAssetPath(Folder + "/" + r.mesh.name + ".asset"));
            }
            // Reset walls not needed by the new layout, so old openings cannot remain behind.
            foreach (var w in walls)
            {
                Mesh next = results.FirstOrDefault(r => r.wall == w)?.mesh ?? w.source;
                if (w.filter.sharedMesh == next && w.collider.sharedMesh == next) continue;
                Undo.RecordObject(w.filter, "Assign windowed wall");
                Undo.RecordObject(w.collider, "Assign windowed collider");
                w.filter.sharedMesh = next;
                w.collider.sharedMesh = null;
                w.collider.sharedMesh = next;
                PrefabUtility.RecordPrefabInstancePropertyModifications(w.filter);
                PrefabUtility.RecordPrefabInstancePropertyModifications(w.collider);
            }
            Undo.RecordObject(reference, "Hide cutter reference");
            reference.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
            Undo.CollapseUndoOperations(group);
            Physics.SyncTransforms();
            foreach (var c in windows) Debug.Log($"[Castle Windows] Tower {c.tier+1}, floor {c.floor+1}, opening at {c.Center:F2}");
            Debug.Log($"[Castle Windows] {windows.Count} openings built; original meshes retained, collision updated. Re-bake Castle APV after inspection.");
            EditorUtility.DisplayDialog("Castle windows", $"{windows.Count} open arches built. Inspect the stairs and windows, then rebake the APV.", "OK");
        }
        catch (Exception e)
        {
            foreach (var r in results) if (r.mesh && !EditorUtility.IsPersistent(r.mesh)) UnityEngine.Object.DestroyImmediate(r.mesh);
            Debug.LogError("[Castle Windows] " + e);
            EditorUtility.DisplayDialog("Castle windows", e.Message + "\nInspect the Console. Mesh assignment only starts after all cuts pass validation.", "OK");
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    static string OriginalName(string name)
    {
        int i = name.IndexOf("_Windows", StringComparison.Ordinal);
        return i < 0 ? name : name.Substring(0, i);
    }

    static Mesh OriginalMesh(Mesh current)
    {
        string name = OriginalName(current.name);
        if (name == current.name) return current;
        const string root = "Assets/GameObjects/Environment/Castle/";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(root + "TowerJoin/" + name + ".asset") ??
                   AssetDatabase.LoadAssetAtPath<Mesh>(root + "TowerPalette/" + name + ".asset");
        if (!mesh) throw new InvalidOperationException("Original masonry missing: " + name);
        return mesh;
    }

    static Bounds WorldBounds(Mesh mesh, Transform t)
    {
        Bounds b = mesh.bounds;
        var world = new Bounds(t.TransformPoint(b.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
            world.Encapsulate(t.TransformPoint(b.center + Vector3.Scale(b.extents,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
        return world;
    }

    static bool IsWall(string n)
    {
        return n == "TowerGateArch" || n.StartsWith("UpperInner_") || n.StartsWith("UpperWall_") ||
               (n.Contains("Mauerring") && (n.Contains("Palette") || n.Contains("Innen") || n.Contains("Reihe")));
    }

    static bool IsStairOrFloor(Transform t, Transform castle)
    {
        for (; t && t != castle; t = t.parent)
        {
            string n = t.name.ToLowerInvariant();
            if (n.StartsWith("stufe") || n.Contains("maueraufstieg") || n.Contains("treppenstufe") ||
                n.Contains("turmboden") || n.Contains("terrasse") || n.StartsWith("cylinder.00") ||
                n.Contains("transition_")) return true;
        }
        return false;
    }

    static void PlaceTier(Wall primary, int count, int tier, float width, float height, List<Wall> walls,
                          Bounds[] obstacles, Vector3 reference, Vector3 gatePosition, List<Opening> output)
    {
        Bounds b = primary.bounds;
        float bottom = b.min.y + 0.16f, span = (b.max.y - bottom) / count;
        float minRadius = Mathf.Min(b.extents.x, b.extents.z);
        Vector3 center = b.center; center.y = 0;
        Vector3 toward = reference - center; toward.y = 0;
        float angle0 = Mathf.Atan2(toward.x, toward.z);
        Vector3 gateDirection = gatePosition - center; gateDirection.y = 0;
        float gateAngle = Mathf.Atan2(gateDirection.x, gateDirection.z) * Mathf.Rad2Deg;
        float inner = Mathf.Max(0.6f, Mathf.Min(minRadius - 2f, 2.7f));
        float outer = walls.Max(w => (new Vector2(w.bounds.center.x-center.x,w.bounds.center.z-center.z)).magnitude +
                                      Mathf.Max(w.bounds.extents.x,w.bounds.extents.z)) + 0.9f;
        for (int floor = 0; floor < count; floor++)
        {
            float nominal = bottom + floor * span;
            float level = nominal;
            // Prefer the nearest matching broad, horizontal floor over the nominal level.
            var real = obstacles.Where(x => x.size.y < 0.5f && x.size.x > 3f && x.size.z > 3f &&
                  Mathf.Abs(x.max.y - nominal) < 0.8f && Mathf.Abs(x.center.x-center.x) < minRadius &&
                  Mathf.Abs(x.center.z-center.z) < minRadius).OrderBy(x => Mathf.Abs(x.max.y-nominal)).ToArray();
            if (real.Length > 0) level = real[0].max.y;
            float ideal = angle0 + (floor + tier) * 2.0943951f;
            var candidates = new List<Candidate>();
            for (int h = 0; h < 9; h++)
            {
                float sill = level + 1.15f + h * 0.18f;
                if (sill + height > bottom + (floor+1)*span - 0.22f || sill + height > b.max.y - 0.15f) continue;
                for (int k = 0; k < 36; k++)
                {
                    int shift = k == 0 ? 0 : ((k+1)/2)*(k%2==1 ? 1 : -1);
                    float a = ideal + shift * Mathf.PI / 18f;
                    float degrees = a * Mathf.Rad2Deg;
                    // The gate root can be at the hinge. Reserve a wide sector around that point on the entrance level.
                    if (tier == 0 && floor == 0 && Mathf.Abs(Mathf.DeltaAngle(gateAngle, degrees)) < 70f) continue;
                    Vector3 dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    Vector3 tang = Vector3.Cross(Vector3.up, dir);
                    // Radial opening reaches through both masonry skins, but never the opposite side.
                    Vector3 basePoint = new Vector3(center.x, sill, center.z);
                    var cut = new Opening { start = basePoint + dir*inner, end = basePoint + dir*outer,
                                             tangent=tang, width=width,height=height,tier=tier,floor=floor };
                    if (obstacles.Any(o => ObstacleIntersects(o, cut))) continue;
                    var hit = walls.Where(w => w.bounds.max.y > sill + 0.08f && w.bounds.min.y < sill + height - 0.08f &&
                                                  WallHits(w, cut)).ToList();
                    if (!hit.Contains(primary)) continue;
                    // Lower tower must have aligned apertures through its inner and outer masonry.
                    if (tier == 0 && !hit.Any(w => w != primary && w.source.name.Contains("Innen"))) continue;
                    // Don't carve through the edge of a parapet or another floor's masonry by accident.
                    if (hit.Any(w => sill < w.bounds.min.y+0.08f || sill+height > w.bounds.max.y-0.08f)) continue;
                    // Leave a strip of intact masonry on each side, especially beside existing stair passages.
                    if (hit.Any(w => !SideClearance(w, cut))) continue;
                    float preferred = Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(ideal*Mathf.Rad2Deg,degrees)),
                                                Mathf.Abs(Mathf.DeltaAngle(ideal*Mathf.Rad2Deg+180f,degrees)));
                    candidates.Add(new Candidate { opening=cut, walls=hit, angle=degrees, score=h*4f+preferred*0.12f });
                }
            }
            // Search both positions jointly; prefer opposite sides and similar sill heights rather than two adjacent cuts.
            Candidate first = null, second = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < candidates.Count; i++)
                for (int j = i+1; j < candidates.Count; j++)
                {
                    var a = candidates[i]; var c = candidates[j];
                    float separation = Mathf.Abs(Mathf.DeltaAngle(a.angle,c.angle));
                    if (separation < 95f) continue;
                    float score = a.score+c.score+(180f-separation)*0.12f+
                                  Mathf.Abs(a.opening.start.y-c.opening.start.y)*12f;
                    if (score < best) { best=score; first=a; second=c; }
                }
            if (first == null) throw new InvalidOperationException($"Could not find two safe windows in tower {tier+1}, floor {floor+1} ({candidates.Count} candidate positions). Existing windows remain unchanged. No entrance/stair clearance was relaxed.");
            foreach (var selected in new[]{first,second})
            {
                foreach (var w in selected.walls) w.cuts.Add(selected.opening);
                output.Add(selected.opening);
            }
        }
    }

    static bool ObstacleIntersects(Bounds b, Opening cut)
    {
        // Reserve a safe sill above steps as well as the physical cut. Conservative AABB projection.
        Vector3 d=cut.Direction,t=cut.tangent,delta=b.center-cut.start;
        float er=Mathf.Abs(d.x)*b.extents.x+Mathf.Abs(d.z)*b.extents.z;
        float et=Mathf.Abs(t.x)*b.extents.x+Mathf.Abs(t.z)*b.extents.z;
        float r=Vector3.Dot(delta,d),side=Vector3.Dot(delta,t);
        if (r+er < 0 || r-er > Vector3.Distance(cut.start,cut.end) || Mathf.Abs(side)>et+cut.width*0.5f+0.1f) return false;
        return b.max.y > cut.start.y-0.75f && b.min.y < cut.start.y+cut.height+0.12f;
    }

    static bool WallHits(Wall w, Opening cut)
    {
        int hits=0;
        foreach(float y in new[]{0.22f,0.45f,0.70f})
            foreach(float side in new[]{-0.25f,0f,0.25f})
            {
                Vector3 p=cut.end+Vector3.up*(cut.height*y)+cut.tangent*(cut.width*side);
                if(w.collider.Raycast(new Ray(p,-cut.Direction),out _,Vector3.Distance(cut.start,cut.end))) hits++;
            }
        return hits >= 3;
    }

    static bool SideClearance(Wall w, Opening cut)
    {
        // At least 0.65m of masonry between the window and the closest existing passage, on each side.
        // Several samples tolerate the small mortar gaps between the individual stylized stones.
        foreach (float sign in new[]{-1f,1f})
        {
            int hits = 0;
            foreach (float margin in new[]{0.35f,0.65f})
                foreach (float y in new[]{0.22f,0.43f,0.64f})
                {
                    Vector3 p = cut.end+Vector3.up*(cut.height*y)+cut.tangent*(sign*(cut.width*0.5f+margin));
                    if (w.collider.Raycast(new Ray(p,-cut.Direction),out _,Vector3.Distance(cut.start,cut.end))) hits++;
                }
            if (hits < 5) return false;
        }
        return true;
    }

    static void WriteVector(BinaryWriter bw, Vector3 v){bw.Write(v.x);bw.Write(v.y);bw.Write(v.z);}
    static void ExportWall(Wall wall,string path)
    {
        var f=wall.filter; Mesh mesh=wall.source; Matrix4x4 m=f.transform.localToWorldMatrix;
        using var data=MeshUtility.AcquireReadOnlyMeshData(mesh);
        var md=data[0]; int n=md.vertexCount;
        using var pos=new NativeArray<Vector3>(n,Allocator.Temp);
        using var norm=new NativeArray<Vector3>(n,Allocator.Temp);
        using var uv0=new NativeArray<Vector2>(n,Allocator.Temp);
        using var uv1=new NativeArray<Vector2>(n,Allocator.Temp);
        md.GetVertices(pos);
        if(md.HasVertexAttribute(VertexAttribute.Normal))md.GetNormals(norm);
        if(md.HasVertexAttribute(VertexAttribute.TexCoord0))md.GetUVs(0,uv0);
        if(md.HasVertexAttribute(VertexAttribute.TexCoord1))md.GetUVs(1,uv1);
        using var bw=new BinaryWriter(File.Create(path));
        bw.Write(n);bw.Write(md.subMeshCount);
        var normalMatrix=m.inverse.transpose;
        for(int i=0;i<n;i++){
            WriteVector(bw,m.MultiplyPoint3x4(pos[i]));
            WriteVector(bw,normalMatrix.MultiplyVector(norm[i]).normalized);
            bw.Write(uv0[i].x);bw.Write(uv0[i].y);bw.Write(uv1[i].x);bw.Write(uv1[i].y);
        }
        for(int i=0;i<md.subMeshCount;i++){
            var sm=md.GetSubMesh(i);
            using var indices=new NativeArray<int>(sm.indexCount,Allocator.Temp);
            md.GetIndices(indices,i,true);bw.Write(indices.Length);
            if(m.determinant < 0) for(int k=0;k<indices.Length;k+=3){bw.Write(indices[k]);bw.Write(indices[k+2]);bw.Write(indices[k+1]);}
            else foreach(var idx in indices)bw.Write(idx);
        }
        bw.Write(wall.cuts.Count);
        foreach(var c in wall.cuts)WriteCutter(bw,c);
    }

    static void WriteCutter(BinaryWriter bw,Opening c)
    {
        var profile=new List<Vector2>{new Vector2(-0.5f,0),new Vector2(0.5f,0),new Vector2(0.5f,0.5004f)};
        for(int i=1;i<=12;i++){
            float a=i*Mathf.PI/12f;
            profile.Add(new Vector2(0.5f*Mathf.Cos(a),0.5004f+0.4996f*Mathf.Sin(a)));
        }
        int n=profile.Count;bw.Write(n*2);
        foreach(var p in profile)WriteVector(bw,c.start+c.tangent*(p.x*c.width)+Vector3.up*(p.y*c.height));
        foreach(var p in profile)WriteVector(bw,c.end+c.tangent*(p.x*c.width)+Vector3.up*(p.y*c.height));
        // tangent x up points along direction; profile is CCW when viewed along its normal.
        bw.Write(n+2);
        bw.Write(n);for(int i=n-1;i>=0;i--)bw.Write(i);
        bw.Write(n);for(int i=0;i<n;i++)bw.Write(n+i);
        for(int i=0;i<n;i++){int j=(i+1)%n;bw.Write(4);bw.Write(i);bw.Write(j);bw.Write(n+j);bw.Write(n+i);}
    }

    static void RunBlender(List<string> inputs,string temp)
    {
        string Quote(string s)=>"\""+s+"\"";
        var psi=new ProcessStartInfo(Blender,"-b --factory-startup -t 4 --python-exit-code 1 --python "+Quote(Path.GetFullPath(Backend))+" -- "+string.Join(" ",inputs.Select(Quote))){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetFullPath(".")};
        using var process=Process.Start(psi);
        var stdout=process.StandardOutput.ReadToEndAsync();var stderr=process.StandardError.ReadToEndAsync();
        if(!process.WaitForExit(600000)){process.Kill();throw new TimeoutException("Blender Boolean exceeded 10 minutes.");}
        File.WriteAllText(Path.Combine(temp,"blender.log"),stdout.Result+"\n"+stderr.Result);
        if(process.ExitCode!=0)throw new IOException("Blender Boolean failed. Log: "+Path.Combine(temp,"blender.log"));
        Debug.Log(stdout.Result);
    }

    static Mesh ImportWall(Wall w,string path)
    {
        using var br=new BinaryReader(File.OpenRead(path));
        int n=br.ReadInt32(),sub=br.ReadInt32();
        var p=new Vector3[n];var normals=new Vector3[n];var uv0=new Vector2[n];var uv1=new Vector2[n];
        Matrix4x4 m=w.filter.transform.worldToLocalMatrix,normalMatrix=w.filter.transform.localToWorldMatrix.transpose;
        Vector3 Read()=>new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
        for(int i=0;i<n;i++){p[i]=m.MultiplyPoint3x4(Read());normals[i]=normalMatrix.MultiplyVector(Read()).normalized;uv0[i]=new Vector2(br.ReadSingle(),br.ReadSingle());uv1[i]=new Vector2(br.ReadSingle(),br.ReadSingle());}
        var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.vertices=p;mesh.normals=normals;mesh.uv=uv0;mesh.uv2=uv1;mesh.subMeshCount=sub;
        for(int i=0;i<sub;i++){int count=br.ReadInt32();var indices=new int[count];for(int j=0;j<count;j++)indices[j]=br.ReadInt32();if(m.determinant < 0)for(int j=0;j<count;j+=3)(indices[j+1],indices[j+2])=(indices[j+2],indices[j+1]);mesh.SetTriangles(indices,i,false);}
        mesh.RecalculateBounds();mesh.RecalculateTangents();
        return mesh;
    }

    static bool RayBlocked(Mesh mesh,Transform t,Opening c,float offset,float y = 0.35f)
    {
        // Both triangle orientations count. Test in wall-local coordinates without creating a temporary collider.
        var o=t.InverseTransformPoint(c.end+Vector3.up*(c.height*y)+c.tangent*(c.width*offset));
        var dst=t.InverseTransformPoint(c.start+Vector3.up*(c.height*y)+c.tangent*(c.width*offset));
        Vector3 d=dst-o; var p=mesh.vertices; var ix=mesh.triangles;
        for(int i=0;i<ix.Length;i+=3){
            Vector3 a=p[ix[i]],e1=p[ix[i+1]]-a,e2=p[ix[i+2]]-a,h=Vector3.Cross(d,e2);
            float det=Vector3.Dot(e1,h);if(Mathf.Abs(det)<1e-12f)continue;
            float inv=1/det;Vector3 s=o-a;float u=inv*Vector3.Dot(s,h);if(u<0||u>1)continue;
            Vector3 q=Vector3.Cross(s,e1);float v=inv*Vector3.Dot(d,q);if(v<0||u+v>1)continue;
            float z=inv*Vector3.Dot(e2,q);if(z>0&&z<1)return true;
        }
        return false;
    }
}



