using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Builds a dungeon level out of the Kenney modular dungeon pieces that are already in the project.
// Use it from the top menu: Tools > Bad Souls > Build Level  (and Delete Generated Level to remove it again).
// The level is built far away from the old one (see Origin), so nothing of your old level is touched.
public static class LevelGenerator
{
    const string RootName = "Generated Level";
    const string KitPath = "Assets/Art/kenney_modular-dungeon-kit_1.0/Models/FBX format/";
    const string OutputFolder = "Assets/GeneratedLevel";

    const float Cell = 4f;            // every piece of the kit is 4 units wide
    const float WallHeight = 4.15f;
    const float WallThickness = 0.62f;
    const float UpperY = 4.05f;       // how high the second floor (the galleries) is, same as the top of the stairs
    const float TorchChance = 0.10f;  // chance that a wall segment gets a torch

    // where the level is built in the scene (far from the old level)
    static readonly Vector3 Origin = new Vector3(300f, 0f, 0f);

    // The map has two floors. Every character is one 4x4 cell. Top of the list = north.
    //   #  nothing (void)
    //   .  floor
    //   o  floor with a pillar
    //   G  floor with a gate (arch)
    //   S  floor where the player starts
    //   T  a cell where a staircase goes (the staircase piece brings its own floor and walls)
    static readonly string[] Layout =
    {
        "########################################",
        "##.......####.............####........##",
        "##.......####..o.o.o.o.o..####..o..o..##",
        "##...S....G...............####........##",
        "##.......####.............####........##",
        "##.......####.............####........##",
        "#####.#############.##############.#####",
        "#####.#############.##############.#####",
        "##........#########G##############.#####",
        "##........#########.##############.#####",
        "##..o..o..#####.........#######.......##",
        "##........#####.o.....o.#######.......##",
        "##........#T###.........####T##..o.o..##",
        "##..o..o..#T###.........####T##.......##",
        "##..........G..............G..........##",
        "##........#####.........#######.......##",
        "##..o..o..#####.........#######..o.o..##",
        "##........#####.o.....o.#######.......##",
        "##........#####.........#######.......##",
        "##..o..o..#########.##############.#####",
        "##........#########.##############.#####",
        "####.##############G##############.#####",
        "####.##############.###########.......##",
        "####.##############.###########.......##",
        "##........####...........######.......##",
        "##........####...........######..o.o..##",
        "##....o....G....o..o..o.....G.........##",
        "##........####...........######.......##",
        "##........####...........######.......##",
        "########################################"
    };

    // second floor, it sits above empty parts of the first floor
    static readonly string[] UpperLayout =
    {
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "##########.....##########.....##########",
        "##########.....##########.....##########",
        "##########.o.o.##########.o.o.##########",
        "##########.....##########.....##########",
        "##########.....##########.....##########",
        "###########T################T###########",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################",
        "########################################"
    };

    static readonly string[][] Floors = { Layout, UpperLayout };

    // Staircases: the first cell of the stairs (column, row) and the way they climb (N, E, S or W).
    // A staircase is 2 cells long. Its low end must touch a floor cell on the first floor
    // and its high end must touch a floor cell on the upper floor.
    static readonly (int col, int row, char dir)[] Stairs =
    {
        (11, 13, 'N'),
        (28, 13, 'N'),
    };

    // Enemy patrol routes as (column, row, floor) in the maps above. floor 0 = first floor, 1 = upper floor.
    // One enemy is made per route and it starts at the first point. Delete a line to get one enemy less.
    static readonly Vector3Int[][] EnemyRoutes =
    {
        // plaza
        new[] { new Vector3Int(16, 11, 0), new Vector3Int(22, 11, 0), new Vector3Int(22, 17, 0), new Vector3Int(16, 17, 0) },
        new[] { new Vector3Int(22, 17, 0), new Vector3Int(16, 17, 0), new Vector3Int(16, 11, 0), new Vector3Int(22, 11, 0) },
        // west hall
        new[] { new Vector3Int(4, 9, 0),   new Vector3Int(7, 9, 0),   new Vector3Int(7, 19, 0),  new Vector3Int(4, 19, 0) },
        new[] { new Vector3Int(3, 10, 0),  new Vector3Int(3, 19, 0),  new Vector3Int(8, 19, 0),  new Vector3Int(8, 10, 0) },
        // crypt
        new[] { new Vector3Int(14, 3, 0),  new Vector3Int(24, 3, 0) },
        new[] { new Vector3Int(24, 4, 0),  new Vector3Int(14, 4, 0) },
        // east chamber
        new[] { new Vector3Int(32, 11, 0), new Vector3Int(36, 11, 0), new Vector3Int(36, 17, 0), new Vector3Int(32, 17, 0) },
        new[] { new Vector3Int(32, 14, 0), new Vector3Int(36, 14, 0) },
        // south hall
        new[] { new Vector3Int(15, 25, 0), new Vector3Int(23, 25, 0) },
        new[] { new Vector3Int(23, 27, 0), new Vector3Int(15, 27, 0) },
        // south east room, south west cave, north east room
        new[] { new Vector3Int(32, 23, 0), new Vector3Int(36, 23, 0), new Vector3Int(36, 27, 0), new Vector3Int(32, 27, 0) },
        new[] { new Vector3Int(3, 25, 0),  new Vector3Int(8, 25, 0),  new Vector3Int(8, 27, 0),  new Vector3Int(3, 27, 0) },
        new[] { new Vector3Int(31, 3, 0),  new Vector3Int(36, 3, 0) },
        // upper galleries (one in the west, one in the east)
        new[] { new Vector3Int(11, 10, 1), new Vector3Int(13, 10, 1), new Vector3Int(13, 8, 1),  new Vector3Int(11, 8, 1) },
        new[] { new Vector3Int(26, 10, 1), new Vector3Int(28, 10, 1), new Vector3Int(28, 8, 1),  new Vector3Int(26, 8, 1) },
    };

    static Dictionary<string, GameObject> prefabs;
    static Material wallMaterial;
    static Material flameMaterial;

    [MenuItem("Tools/Bad Souls/Build Level")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Build Level", "Stop Play mode first.", "OK");
            return;
        }

        if (!LoadPrefabs()) return;

        // remove an older generated level so we never get two on top of each other
        DeleteExisting();

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Level");
        root.transform.position = Vector3.zero;

        Transform floors = NewChild(root.transform, "Floors");
        Transform ceiling = NewChild(root.transform, "Ceiling");
        Transform walls = NewChild(root.transform, "Walls");
        Transform props = NewChild(root.transform, "Props");
        Transform lights = NewChild(root.transform, "Torches");
        Transform patrol = NewChild(root.transform, "Patrol Points");
        Transform enemies = NewChild(root.transform, "Enemies");

        System.Random rng = new System.Random(12345); // same seed = same level every time
        Vector3Int start = new Vector3Int(-1, -1, 0);
        int wallCount = 0;

        // build the first floor and then the upper floor with the same code
        for (int layer = 0; layer < Floors.Length; layer++)
        {
            string[] map = Floors[layer];

            for (int r = 0; r < map.Length; r++)
            {
                for (int c = 0; c < map[r].Length; c++)
                {
                    char ch = map[r][c];
                    if (ch == '#' || ch == 'T') continue; // T is built by the staircase piece

                    Vector3 center = CellCenter(c, r, layer);
                    if (ch == 'S') start = new Vector3Int(c, r, layer);

                    // ---- floor (sometimes a floor with cracks and stones for variety) ----
                    string floorName = "template-floor";
                    if (ch == '.' && rng.NextDouble() < 0.18)
                        floorName = rng.NextDouble() < 0.5 ? "template-floor-detail" : "template-floor-detail-a";

                    GameObject floor = Spawn(floorName, floors, center, Quaternion.Euler(0f, 90f * rng.Next(4), 0f));
                    BoxCollider floorBox = floor.AddComponent<BoxCollider>();
                    floorBox.center = new Vector3(0f, -0.1f, 0f); // thin box just under the floor
                    floorBox.size = new Vector3(Cell, 0.2f, Cell);

                    // ---- ceiling (the same floor piece turned upside down) ----
                    Spawn("template-floor", ceiling, center + Vector3.up * (WallHeight - 0.05f), Quaternion.Euler(180f, 0f, 0f));

                    // ---- walls on every side that has nothing next to it ----
                    // (dc, dr) is the neighbour in map rows/columns, yaw is how the wall piece must be turned
                    // the wall piece points "inward" along its -z side
                    for (int d = 0; d < 4; d++)
                    {
                        int dc = d == 2 ? 1 : (d == 3 ? -1 : 0);
                        int dr = d == 0 ? -1 : (d == 1 ? 1 : 0);   // map row -1 = north = world +z
                        if (IsFloor(map, c + dc, r + dr)) continue;

                        float yaw = d == 0 ? 0f : (d == 1 ? 180f : (d == 2 ? 90f : 270f));
                        Vector3 edge = center + new Vector3(dc * Cell * 0.5f, 0f, -dr * Cell * 0.5f);

                        GameObject wall = Spawn("template-wall-top", walls, edge, Quaternion.Euler(0f, yaw, 0f));
                        BoxCollider wallBox = wall.AddComponent<BoxCollider>();
                        wallBox.center = new Vector3(0f, WallHeight * 0.5f, -WallThickness * 0.5f);
                        wallBox.size = new Vector3(Cell, WallHeight, WallThickness);
                        wallCount++;

                        // some walls get a torch
                        if (ch != 'G' && rng.NextDouble() < TorchChance)
                            MakeTorch(lights, wall.transform);
                    }

                    // ---- small blocks in the corners where two walls meet from the inside ----
                    for (int k = 0; k < 4; k++)
                    {
                        int dc = (k == 0 || k == 3) ? 1 : -1;
                        int dr = (k < 2) ? -1 : 1;
                        bool diagonalEmpty = !IsFloor(map, c + dc, r + dr);
                        if (diagonalEmpty && IsFloor(map, c + dc, r) && IsFloor(map, c, r + dr))
                        {
                            Vector3 corner = center + new Vector3(dc * Cell * 0.5f, 0f, -dr * Cell * 0.5f);
                            MakeCornerFiller(walls, corner);
                        }
                    }

                    // ---- pillars and gates ----
                    if (ch == 'o')
                    {
                        GameObject pillar = Spawn("template-detail", props, center, Quaternion.identity);
                        BoxCollider pb = pillar.AddComponent<BoxCollider>();
                        pb.center = new Vector3(0f, 2.1f, 0f);
                        pb.size = new Vector3(1.8f, 4.2f, 1.8f);
                    }
                    else if (ch == 'G')
                    {
                        // the gate is 4.4 wide on its local x, so turn it across the way the path goes
                        bool pathGoesEastWest = IsFloor(map, c - 1, r) && IsFloor(map, c + 1, r);
                        Spawn("gate", props, center, Quaternion.Euler(0f, pathGoesEastWest ? 90f : 0f, 0f));
                    }
                }
            }
        }

        // ---- staircases between the two floors ----
        foreach (var stair in Stairs)
            MakeStairs(props, stair.col, stair.row, stair.dir);

        // ---- NavMesh so the enemies can walk around ----
        BuildNavMesh(root);

        // ---- enemies and the player ----
        int enemyCount = SpawnEnemies(enemies, patrol);
        bool movedPlayer = MovePlayer(start);

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;

        EditorUtility.DisplayDialog("Build Level",
            "Level built at x = " + Origin.x + " in the scene.\n\n" +
            "Wall pieces placed: " + wallCount + "\n" +
            "Staircases: " + Stairs.Length + "\n" +
            "Enemies: " + enemyCount + "\n" +
            (movedPlayer ? "The player was moved to the start room.\n" : "No object tagged Player found, so the player was not moved.\n") +
            "\nIf the enemies don't move when you press Play, select '" + RootName +
            "' and click Bake on its NavMesh Surface component.",
            "OK");
    }

    [MenuItem("Tools/Bad Souls/Delete Generated Level")]
    public static void DeleteMenu()
    {
        if (DeleteExisting())
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        else
            EditorUtility.DisplayDialog("Delete Generated Level", "There is no '" + RootName + "' in this scene.", "OK");
    }

    // ------------------------------------------------------------------ helpers

    static bool DeleteExisting()
    {
        GameObject old = GameObject.Find(RootName);
        if (old == null) return false;
        Undo.DestroyObjectImmediate(old);
        return true;
    }

    static bool LoadPrefabs()
    {
        prefabs = new Dictionary<string, GameObject>();
        string[] names = { "template-floor", "template-floor-detail", "template-floor-detail-a", "template-wall-top", "template-detail", "gate", "stairs" };
        List<string> missing = new List<string>();

        foreach (string n in names)
        {
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(KitPath + n + ".fbx");
            if (p == null) missing.Add(n);
            else prefabs[n] = p;
        }

        if (missing.Count > 0)
        {
            EditorUtility.DisplayDialog("Build Level",
                "Could not find these pieces in\n" + KitPath + "\n\n" + string.Join(", ", missing), "OK");
            return false;
        }

        MeshRenderer wallRenderer = prefabs["template-wall-top"].GetComponentInChildren<MeshRenderer>();
        wallMaterial = wallRenderer != null ? wallRenderer.sharedMaterial : null;
        flameMaterial = GetFlameMaterial();
        return true;
    }

    static Transform NewChild(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static Vector3 CellCenter(int c, int r, int layer)
    {
        // map column goes east (+x), map row goes south (-z), the upper floor is higher up
        float y = layer == 0 ? 0f : UpperY;
        return Origin + new Vector3(c * Cell, y, -r * Cell);
    }

    // a T cell (stairs) counts as floor, so the cells next to it do not build a wall in front of the stairs
    static bool IsFloor(string[] map, int c, int r)
    {
        if (r < 0 || r >= map.Length) return false;
        if (c < 0 || c >= map[r].Length) return false;
        return map[r][c] != '#';
    }

    static GameObject Spawn(string prefabName, Transform parent, Vector3 position, Quaternion rotation)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[prefabName], parent);
        go.transform.SetPositionAndRotation(position, rotation);
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return go;
    }

    // Places one staircase piece. The piece is 8.4 long and climbs along its local +z:
    // flat floor from z -6.2 to -3.75, steps up to z 1.5, then a short flat top at about 4.05 high.
    // The origin of the piece is in the middle, which is the center of the second stair cell.
    static void MakeStairs(Transform parent, int col, int row, char dir)
    {
        int dx = dir == 'E' ? 1 : (dir == 'W' ? -1 : 0);
        int dz = dir == 'N' ? 1 : (dir == 'S' ? -1 : 0);
        float yaw = dir == 'N' ? 0f : (dir == 'E' ? 90f : (dir == 'S' ? 180f : 270f));

        Vector3 origin = CellCenter(col, row, 0) + new Vector3(dx, 0f, dz) * Cell;
        GameObject stairs = Spawn("stairs", parent, origin, Quaternion.Euler(0f, yaw, 0f));

        // The steps are too high to walk up with a CharacterController, so a smooth ramp collider
        // follows the steps. The player and the enemies walk on this invisible ramp.
        float runStart = -3.75f, runEnd = 1.5f, rise = UpperY;
        float length = Mathf.Sqrt((runEnd - runStart) * (runEnd - runStart) + rise * rise);
        float angle = Mathf.Atan2(rise, runEnd - runStart); // in radians

        GameObject ramp = new GameObject("Ramp Collider");
        ramp.transform.SetParent(stairs.transform, false);
        // move the box down a bit so the top of the box is on the ramp line
        ramp.transform.localPosition = new Vector3(0f,
            rise * 0.5f - 0.15f * Mathf.Cos(angle),
            (runStart + runEnd) * 0.5f + 0.15f * Mathf.Sin(angle));
        ramp.transform.localRotation = Quaternion.Euler(-angle * Mathf.Rad2Deg, 0f, 0f);
        BoxCollider rampBox = ramp.AddComponent<BoxCollider>();
        rampBox.size = new Vector3(3.4f, 0.3f, length);

        // flat floor at the bottom and at the top
        GameObject flat = new GameObject("Landing Colliders");
        flat.transform.SetParent(stairs.transform, false);
        BoxCollider bottom = flat.AddComponent<BoxCollider>();
        bottom.center = new Vector3(0f, -0.1f, (-6.2f + runStart) * 0.5f);
        bottom.size = new Vector3(3.6f, 0.2f, runStart + 6.2f);
        BoxCollider top = flat.AddComponent<BoxCollider>();
        top.center = new Vector3(0f, rise - 0.1f, (runEnd + 2.2f) * 0.5f);
        top.size = new Vector3(3.6f, 0.2f, 2.2f - runEnd);

        // the two side walls of the staircase
        BoxCollider left = flat.AddComponent<BoxCollider>();
        left.center = new Vector3(-2.0f, 4.25f, -2.0f);
        left.size = new Vector3(0.4f, 8.5f, 8.4f);
        BoxCollider right = flat.AddComponent<BoxCollider>();
        right.center = new Vector3(2.0f, 4.25f, -2.0f);
        right.size = new Vector3(0.4f, 8.5f, 8.4f);
    }

    // a block that fills the tiny hole where two walls meet at an inside corner
    static void MakeCornerFiller(Transform parent, Vector3 position)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Corner Filler";
        cube.transform.SetParent(parent, false);
        cube.transform.position = position + Vector3.up * (WallHeight * 0.5f);
        cube.transform.localScale = new Vector3(WallThickness, WallHeight, WallThickness);
        if (wallMaterial != null) cube.GetComponent<MeshRenderer>().sharedMaterial = wallMaterial;
    }

    static void MakeTorch(Transform parent, Transform wall)
    {
        // the room is on the -z side of the wall, so wall.forward points out of the room and inward = -forward
        Vector3 inward = -wall.forward;
        Vector3 pos = wall.position + inward * (WallThickness + 0.15f) + Vector3.up * 2.6f;

        GameObject torch = new GameObject("Torch");
        torch.transform.SetParent(parent, false);
        torch.transform.position = pos;

        // the flame: a small glowing ball
        GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flame.name = "Flame";
        flame.transform.SetParent(torch.transform, false);
        flame.transform.localScale = Vector3.one * 0.28f;
        Object.DestroyImmediate(flame.GetComponent<Collider>()); // no collider, the player should walk past it
        if (flameMaterial != null) flame.GetComponent<MeshRenderer>().sharedMaterial = flameMaterial;

        // the light that makes the room orange
        GameObject lightObject = new GameObject("Light");
        lightObject.transform.SetParent(torch.transform, false);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.62f, 0.3f);
        light.intensity = 6f;
        light.range = 10f;
        light.shadows = LightShadows.None;
        light.lightmapBakeType = LightmapBakeType.Realtime;
    }

    static Material GetFlameMaterial()
    {
        if (!AssetDatabase.IsValidFolder(OutputFolder))
            AssetDatabase.CreateFolder("Assets", "GeneratedLevel");

        string path = OutputFolder + "/TorchFlame.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) return null;

        Material m = new Material(shader);
        Color orange = new Color(1f, 0.6f, 0.2f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", orange);
        if (m.HasProperty("_Color")) m.SetColor("_Color", orange);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void BuildNavMesh(GameObject root)
    {
        NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders; // uses the floor, wall and ramp boxes
        surface.BuildNavMesh();

        // save the baked NavMesh as an asset so it is kept with the scene
        if (surface.navMeshData != null && !AssetDatabase.Contains(surface.navMeshData))
        {
            if (!AssetDatabase.IsValidFolder(OutputFolder))
                AssetDatabase.CreateFolder("Assets", "GeneratedLevel");
            string path = OutputFolder + "/NavMesh-GeneratedLevel.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);
            AssetDatabase.SaveAssets();
        }
    }

    static int SpawnEnemies(Transform parent, Transform patrolParent)
    {
        // we copy an enemy that is already in the scene, so it keeps all your settings
        Enemycontroller template = null;
        foreach (Enemycontroller e in Object.FindObjectsByType<Enemycontroller>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (e.transform.IsChildOf(parent.root)) continue; // not one from this level
            template = e;
            break;
        }

        if (template == null)
        {
            Debug.LogWarning("LevelGenerator: no Enemycontroller found in the scene, so no enemies were made. Put one enemy in the scene and build again.");
            return 0;
        }

        NavMeshAgent templateAgent = template.GetComponent<NavMeshAgent>();
        float height = templateAgent != null ? templateAgent.baseOffset : 1f;
        int made = 0;

        for (int i = 0; i < EnemyRoutes.Length; i++)
        {
            Vector3Int[] route = EnemyRoutes[i];
            Transform group = NewChild(patrolParent, "Route " + (i + 1));
            Transform[] points = new Transform[route.Length];

            for (int p = 0; p < route.Length; p++)
            {
                points[p] = NewChild(group, "Point " + (p + 1));
                points[p].position = CellCenter(route[p].x, route[p].y, route[p].z);
            }

            Vector3 startPos = points[0].position + Vector3.up * height;
            Vector3 look = points[Mathf.Min(1, points.Length - 1)].position - points[0].position;
            look.y = 0f;
            Quaternion rot = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity;

            GameObject enemy = Object.Instantiate(template.gameObject, startPos, rot, parent);
            enemy.name = "Enemy (generated " + (i + 1) + ")";
            enemy.SetActive(true);

            // give this enemy its own patrol route
            Enemycontroller ec = enemy.GetComponent<Enemycontroller>();
            SerializedObject so = new SerializedObject(ec);
            SerializedProperty list = so.FindProperty("patrolPoints");
            list.arraySize = points.Length;
            for (int p = 0; p < points.Length; p++)
                list.GetArrayElementAtIndex(p).objectReferenceValue = points[p];
            so.ApplyModifiedPropertiesWithoutUndo();
            made++;
        }

        return made;
    }

    static bool MovePlayer(Vector3Int start)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || start.x < 0) return false;

        Undo.RecordObject(player.transform, "Move player to new level");
        UnityEngine.CharacterController cc = player.GetComponent<UnityEngine.CharacterController>();
        if (cc != null) cc.enabled = false; // a CharacterController can block being moved
        player.transform.position = CellCenter(start.x, start.y, start.z) + Vector3.up * 1.1f;
        player.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // look south, out of the start room
        if (cc != null) cc.enabled = true;
        return true;
    }
}
