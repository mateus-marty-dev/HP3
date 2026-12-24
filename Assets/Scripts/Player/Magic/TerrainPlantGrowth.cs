using System.Collections.Generic;
using UnityEngine;

// The garden's painted vegetation uses Unity's tree brush, including the grass.
// Keep state on the terrain so stowing the wand cannot interrupt growth.
[DisallowMultipleComponent, RequireComponent(typeof(Terrain))]
public sealed class TerrainPlantGrowth : MonoBehaviour
{
    private const float Duration = 2f;
    private const int LastStage = 3;

    private sealed class Plant
    {
        public int index;
        public Vector3 localRoot;
        public TreeInstance original;
        public int stage;
        public float elapsed;
        public bool growing;
    }

    private Terrain terrain;
    private TerrainCollider ground;
    private TerrainData source;
    private TerrainData runtimeData;
    private readonly List<Plant> plants = new();
    private readonly List<Plant> growing = new();

    private void Awake()
    {
        terrain = GetComponent<Terrain>();
        ground = GetComponent<TerrainCollider>();
        source = terrain.terrainData;
        if (source == null) return;

        TreePrototype[] prototypes = source.treePrototypes;
        bool[] allowed = new bool[prototypes.Length];
        for (int i = 0; i < prototypes.Length; i++)
        {
            GameObject prefab = prototypes[i].prefab;
            allowed[i] = prefab != null && IsGardenPlant(prefab.name);
        }

        for (int i = 0; i < source.treeInstanceCount; i++)
        {
            TreeInstance tree = source.GetTreeInstance(i);
            if (!allowed[tree.prototypeIndex]) continue;
            plants.Add(new Plant
            {
                index = i,
                localRoot = Vector3.Scale(tree.position, source.size),
                original = tree
            });
        }
    }

    private static bool IsGardenPlant(string name) =>
        name is "Plant_5" or "Grass_Wide_Tall" or "Fern_1" or "Grass_Common_Tall" or "Flower_1_Group";

    private static bool InRange(Plant plant, Vector3 center, float radius)
    {
        float dx = plant.localRoot.x - center.x;
        float dz = plant.localRoot.z - center.z;
        return !plant.growing && plant.stage < LastStage && dx * dx + dz * dz <= radius * radius;
    }

    public bool CanGrowAt(Vector3 point, float radius)
    {
        if (!isActiveAndEnabled || !terrain.isActiveAndEnabled || !terrain.drawTreesAndFoliage ||
            terrain.terrainData != (runtimeData != null ? runtimeData : source)) return false;

        Vector3 center = point - terrain.transform.position;
        foreach (Plant plant in plants)
            if (InRange(plant, center, radius)) return true;
        return false;
    }

    public void GrowAt(Vector3 point, float radius)
    {
        if (!CanGrowAt(point, radius)) return;
        if (runtimeData == null)
        {
            runtimeData = Instantiate(source);
            runtimeData.hideFlags = HideFlags.DontSave;
            terrain.terrainData = runtimeData;
            if (ground != null && ground.terrainData == source)
                ground.terrainData = runtimeData;
        }

        Vector3 center = point - terrain.transform.position;
        foreach (Plant plant in plants)
        {
            if (!InRange(plant, center, radius)) continue;
            plant.growing = true;
            plant.elapsed = 0f;
            growing.Add(plant);
        }
    }

    private void Update()
    {
        for (int i = growing.Count - 1; i >= 0; i--)
        {
            Plant plant = growing[i];
            plant.elapsed += Time.deltaTime;
            float step = Mathf.SmoothStep(0f, 1f, plant.elapsed / Duration);
            float factor = 1f + 0.15f * (plant.stage + step);
            TreeInstance tree = plant.original;
            tree.widthScale *= factor;
            tree.heightScale *= factor;
            runtimeData.SetTreeInstance(plant.index, tree);
            if (plant.elapsed < Duration) continue;
            plant.stage++;
            plant.growing = false;
            growing.RemoveAt(i);
        }
    }

    private void OnDestroy()
    {
        if (runtimeData == null) return;
        if (terrain != null && terrain.terrainData == runtimeData) terrain.terrainData = source;
        if (ground != null && ground.terrainData == runtimeData) ground.terrainData = source;
        Destroy(runtimeData);
    }
}
