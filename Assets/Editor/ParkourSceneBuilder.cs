using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-click builder for the parkour prototype: materials, prefabs, map, player,
/// camera, spawners, HUD, and menus. Run via menu: Parkour > Build Game Scene.
/// </summary>
public static class ParkourSceneBuilder
{
    const string ScenePath = "Assets/Scenes/Parkour.unity";
    const string PlayerModelPath = "Assets/Models/Survivor.fbx";
    // Si el personaje sale viendo hacia atrás, cambia esto a 180.
    const float PlayerModelYaw = 0f;
    const float PlayerModelHeight = 1.9f;

    static Material groundMat, wallMat, obstacleMat, platformMat, movingMat, playerMat, skinMat, zombieMat, zombieHeadMat, eyeMat, coinMat,
        gunMat, npcMat, npcCapMat, barBgMat, barFillMat,
        doctorCoatMat, goalMat, stateIconMat, patrolMat,
        flashMat, healCrossMat, healBaseMat;
    static Text promptTextRef, objectiveTextRef;
    static AudioClip coinClip, jumpClip, zombieClip;

    [MenuItem("Parkour/Build Game Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Prefabs");
        CreateMaterials();
        LoadAudio();

        GameObject coinPrefab = BuildCoinPrefab();
        GameObject zombiePrefab = BuildZombiePrefab();
        GameObject healthPrefab = BuildHealthPickupPrefab();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        BuildLighting();
        BuildMap();
        BuildNavMeshVolume();
        BuildPatrolPoints();
        GameObject player = BuildPlayer();
        GameObject camera = BuildCamera(player);
        player.GetComponent<PlayerController>().cameraTransform = camera.transform;
        player.GetComponent<PlayerGun>().cameraTransform = camera.transform;
        MenuController menu = BuildUI(player);
        BuildAmmoNPC();
        Transform goal = BuildGoalZone();
        BuildDoctor(goal);
        BuildManagers(player, menu, coinPrefab, zombiePrefab, healthPrefab);

        // Etapa 3: ciudad, materiales procedurales, día/noche, vegetación dinámica y post-procesado.
        CityBuilder.Build();

        EnsureFolder("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        Debug.Log("Parkour prototype scene built and saved to " + ScenePath + ". Press Play!");
    }

    // ---------- Materials ----------

    static void CreateMaterials()
    {
        groundMat = MakeMaterial("Ground", new Color(0.45f, 0.47f, 0.5f));
        wallMat = MakeMaterial("Wall", new Color(0.3f, 0.32f, 0.38f));
        obstacleMat = MakeMaterial("Obstacle", new Color(0.85f, 0.5f, 0.2f));
        platformMat = MakeMaterial("Platform", new Color(0.25f, 0.65f, 0.75f));
        movingMat = MakeMaterial("MovingPlatform", new Color(0.6f, 0.3f, 0.8f));
        playerMat = MakeMaterial("Player", new Color(0.2f, 0.4f, 0.85f));
        skinMat = MakeMaterial("Skin", new Color(0.9f, 0.75f, 0.6f));
        zombieMat = MakeMaterial("Zombie", new Color(0.3f, 0.6f, 0.25f));
        zombieHeadMat = MakeMaterial("ZombieHead", new Color(0.4f, 0.7f, 0.3f));
        eyeMat = MakeMaterial("ZombieEye", new Color(0.9f, 0.1f, 0.1f));
        coinMat = MakeMaterial("Coin", new Color(1f, 0.85f, 0.1f));
        gunMat = MakeMaterial("Gun", new Color(0.12f, 0.12f, 0.14f));
        npcMat = MakeMaterial("NPC", new Color(0.55f, 0.42f, 0.25f));
        npcCapMat = MakeMaterial("NPCCap", new Color(0.2f, 0.3f, 0.15f));
        barBgMat = MakeUnlitMaterial("HealthBarBG", new Color(0.05f, 0.05f, 0.05f));
        barFillMat = MakeUnlitMaterial("HealthBarFill", new Color(0.9f, 0.15f, 0.15f));
        doctorCoatMat = MakeMaterial("DoctorCoat", new Color(0.95f, 0.95f, 0.97f));
        goalMat = MakeUnlitMaterial("GoalZone", new Color(0.2f, 0.9f, 0.35f));
        stateIconMat = MakeUnlitMaterial("ZombieStateIcon", Color.white);
        patrolMat = MakeUnlitMaterial("PatrolPoint", new Color(0.25f, 0.55f, 1f));
        flashMat = MakeUnlitMaterial("MuzzleFlash", new Color(1f, 0.85f, 0.35f));
        healCrossMat = MakeMaterial("HealCross", new Color(0.15f, 0.85f, 0.3f));
        healBaseMat = MakeMaterial("HealBase", new Color(0.95f, 0.95f, 0.95f));
    }

    static Material MakeUnlitMaterial(string name, Color color)
    {
        string path = $"Assets/Materials/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material MakeMaterial(string name, Color color)
    {
        string path = $"Assets/Materials/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (name == "Coin" && mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.8f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void LoadAudio()
    {
        coinClip = LoadClip("Assets/Sound/coin.mp3");
        jumpClip = LoadClip("Assets/Sound/jump.mp3");
        zombieClip = LoadClip("Assets/Sound/zombie.mp3");
    }

    static AudioClip LoadClip(string path)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null)
            Debug.LogWarning($"Audio clip not found at {path}; that sound will be silent.");
        return clip;
    }

    // ---------- Prefabs ----------

    static GameObject BuildCoinPrefab()
    {
        GameObject root = new GameObject("Coin");
        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.6f;
        Coin coin = root.AddComponent<Coin>();
        coin.pickupSound = coinClip;

        GameObject disc = VisualPrimitive(PrimitiveType.Cylinder, root.transform, "Disc",
            Vector3.zero, new Vector3(0.55f, 0.06f, 0.55f), coinMat);
        disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        return SavePrefab(root, "Assets/Prefabs/Coin.prefab");
    }

    static GameObject BuildZombiePrefab()
    {
        GameObject root = new GameObject("Zombie");

        // Collider para que las balas le peguen.
        CapsuleCollider body = root.AddComponent<CapsuleCollider>();
        body.height = 2f;
        body.radius = 0.4f;
        body.center = new Vector3(0f, 1f, 0f);

        // NavMeshAgent: se mueve por el NavMesh esquivando obstáculos.
        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f;
        agent.height = 2f;
        agent.speed = 1.6f;
        agent.angularSpeed = 360f;
        agent.acceleration = 12f;
        agent.stoppingDistance = 0.3f;

        Zombie zombie = root.AddComponent<Zombie>();
        zombie.groanSound = zombieClip;

        AudioSource audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f; // fully 3D so groans get louder as zombies close in
        audio.rolloffMode = AudioRolloffMode.Linear;
        audio.minDistance = 2f;
        audio.maxDistance = 25f;

        VisualPrimitive(PrimitiveType.Capsule, root.transform, "Body",
            new Vector3(0f, 1f, 0f), new Vector3(0.8f, 1f, 0.8f), zombieMat);
        GameObject head = VisualPrimitive(PrimitiveType.Sphere, root.transform, "Head",
            new Vector3(0f, 2.15f, 0f), Vector3.one * 0.55f, zombieHeadMat);
        VisualPrimitive(PrimitiveType.Sphere, head.transform, "EyeL",
            new Vector3(-0.18f, 0.1f, 0.42f), Vector3.one * 0.18f, eyeMat);
        VisualPrimitive(PrimitiveType.Sphere, head.transform, "EyeR",
            new Vector3(0.18f, 0.1f, 0.42f), Vector3.one * 0.18f, eyeMat);
        // Outstretched zombie arms.
        VisualPrimitive(PrimitiveType.Cube, root.transform, "ArmL",
            new Vector3(-0.3f, 1.5f, 0.55f), new Vector3(0.16f, 0.16f, 0.7f), zombieMat);
        VisualPrimitive(PrimitiveType.Cube, root.transform, "ArmR",
            new Vector3(0.3f, 1.5f, 0.55f), new Vector3(0.16f, 0.16f, 0.7f), zombieMat);

        // Barra de vida flotando sobre la cabeza.
        GameObject bar = new GameObject("HealthBar");
        bar.transform.SetParent(root.transform);
        bar.transform.localPosition = new Vector3(0f, 2.75f, 0f);
        GameObject barBg = VisualPrimitive(PrimitiveType.Cube, bar.transform, "Background",
            Vector3.zero, new Vector3(1f, 0.14f, 0.02f), barBgMat);
        GameObject barFill = VisualPrimitive(PrimitiveType.Cube, bar.transform, "Fill",
            new Vector3(0f, 0f, -0.015f), new Vector3(0.96f, 0.1f, 0.02f), barFillMat);
        barBg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        barFill.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Esfera que cambia de color según el estado de la IA.
        GameObject icon = VisualPrimitive(PrimitiveType.Sphere, root.transform, "StateIcon",
            new Vector3(0f, 3.1f, 0f), Vector3.one * 0.25f, stateIconMat);
        Renderer iconRenderer = icon.GetComponent<Renderer>();
        iconRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        zombie.stateIcon = iconRenderer;

        ZombieHealth health = root.AddComponent<ZombieHealth>();
        health.ignoreFlash = new[] { iconRenderer };
        health.healthBarRoot = bar.transform;
        health.healthBarFill = barFill.transform;
        health.fillWidth = 0.96f;

        return SavePrefab(root, "Assets/Prefabs/Zombie.prefab");
    }

    static GameObject SavePrefab(GameObject temp, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
        Object.DestroyImmediate(temp);
        return prefab;
    }

    // ---------- Scene pieces ----------

    static void BuildLighting()
    {
        GameObject lightGo = new GameObject("Directional Light");
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.color = new Color(1f, 0.96f, 0.88f);
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    static void BuildMap()
    {
        GameObject map = new GameObject("Map");
        Transform parent = map.transform;

        // Suelo ampliado hacia la derecha (+X): antes iba de -20 a 20, ahora de -20 a 40.
        Box(parent, "Ground", new Vector3(10f, -0.5f, 0f), new Vector3(60f, 1f, 40f), groundMat);

        // Perimeter walls.
        Box(parent, "Wall_N", new Vector3(10f, 1.5f, 19.5f), new Vector3(60f, 3f, 1f), wallMat);
        Box(parent, "Wall_S", new Vector3(10f, 1.5f, -19.5f), new Vector3(60f, 3f, 1f), wallMat);
        Box(parent, "Wall_E", new Vector3(39.5f, 1.5f, 0f), new Vector3(1f, 3f, 40f), wallMat);
        Box(parent, "Wall_W", new Vector3(-19.5f, 1.5f, 0f), new Vector3(1f, 3f, 40f), wallMat);

        // Obstacles.
        Box(parent, "VaultBox", new Vector3(2f, 0.5f, -3f), new Vector3(3f, 1f, 1f), obstacleMat);
        Box(parent, "Crate_Big", new Vector3(5f, 1f, 2f), new Vector3(2f, 2f, 2f), obstacleMat);
        Box(parent, "Crate_Small", new Vector3(6.8f, 0.75f, 3.6f), new Vector3(1.5f, 1.5f, 1.5f), obstacleMat);
        Box(parent, "MidWall", new Vector3(0f, 1.5f, 8f), new Vector3(8f, 3f, 0.5f), wallMat);
        GameObject ramp = Box(parent, "Ramp", new Vector3(-4f, 0.7f, -8f), new Vector3(4f, 0.3f, 3f), obstacleMat);
        ramp.transform.rotation = Quaternion.Euler(0f, 0f, -20f);

        // Static parkour platforms (ascending course).
        Vector3 platScale = new Vector3(3f, 0.3f, 3f);
        Box(parent, "Plat_1", new Vector3(-8f, 0.9f, -4f), platScale, platformMat);
        Box(parent, "Plat_2", new Vector3(-12f, 1.8f, 0f), platScale, platformMat);
        Box(parent, "Plat_3", new Vector3(-8f, 2.7f, 4f), platScale, platformMat);
        Box(parent, "Plat_4", new Vector3(-12f, 3.6f, 8f), platScale, platformMat);
        Box(parent, "Plat_Top", new Vector3(-6f, 4.2f, 10f), new Vector3(4f, 0.4f, 4f), platformMat);
        Box(parent, "Ledge_E", new Vector3(14f, 4.4f, 3f), new Vector3(3f, 0.4f, 6f), platformMat);

        // Moving platforms.
        MovingBox(parent, "Mover_Horizontal", new Vector3(3f, 1.2f, -10f), new Vector3(11f, 1.2f, -10f), 2.2f);
        MovingBox(parent, "Mover_Elevator", new Vector3(14f, 0.6f, -2f), new Vector3(14f, 4.6f, -2f), 1.6f);
        MovingBox(parent, "Mover_Diagonal", new Vector3(5f, 2f, 8f), new Vector3(12f, 3.8f, 13f), 2f);

        // ---- Zona nueva (lado derecho) ----
        Box(parent, "R_Crate_Big", new Vector3(24f, 1f, -12f), new Vector3(2f, 2f, 2f), obstacleMat);
        Box(parent, "R_Crate_Small", new Vector3(26f, 0.75f, -10f), new Vector3(1.5f, 1.5f, 1.5f), obstacleMat);
        Box(parent, "R_VaultBox", new Vector3(32f, 0.5f, -13f), new Vector3(3f, 1f, 1f), obstacleMat);
        Box(parent, "R_Cover_1", new Vector3(27f, 1f, 0f), new Vector3(0.5f, 2f, 6f), wallMat);
        Box(parent, "R_Cover_2", new Vector3(34f, 1f, -5f), new Vector3(6f, 2f, 0.5f), wallMat);
        Box(parent, "R_Crate_Cover", new Vector3(22f, 0.75f, 3f), new Vector3(1.5f, 1.5f, 1.5f), obstacleMat);
        Box(parent, "R_Plat_1", new Vector3(23f, 0.9f, 8f), platScale, platformMat);
        Box(parent, "R_Plat_2", new Vector3(27f, 1.8f, 11f), platScale, platformMat);
        Box(parent, "R_Plat_3", new Vector3(31f, 2.7f, 14f), platScale, platformMat);
        Box(parent, "R_Plat_Top", new Vector3(35.5f, 3.6f, 10f), new Vector3(4f, 0.4f, 4f), platformMat);
        MovingBox(parent, "R_Mover_Long", new Vector3(20f, 1.4f, -17f), new Vector3(31f, 1.4f, -17f), 2.5f);
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static void MovingBox(Transform parent, string name, Vector3 from, Vector3 to, float speed)
    {
        GameObject go = Box(parent, name, from, new Vector3(3f, 0.3f, 3f), movingMat);
        go.AddComponent<NavMeshModifier>().ignoreFromBuild = true; // se mueve: no hornear
        MovingPlatform mp = go.AddComponent<MovingPlatform>();
        mp.waypoints = new[] { from, to };
        mp.speed = speed;
    }

    static GameObject BuildPlayer()
    {
        GameObject root = new GameObject("Player") { tag = "Player" };
        root.transform.position = new Vector3(0f, 0.2f, -14f);

        CharacterController cc = root.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 1f, 0f);

        PlayerController controller = root.AddComponent<PlayerController>();
        controller.jumpSound = jumpClip;
        root.AddComponent<PlayerHealth>();
        root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        BuildGun(root);

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerModelPath);
        if (modelAsset != null)
        {
            AttachPlayerModel(root, modelAsset);
            PlaceGunInHand(root);
        }
        else
        {
            Debug.LogWarning($"Player model not found at {PlayerModelPath}; using capsule placeholder.");
            VisualPrimitive(PrimitiveType.Capsule, root.transform, "Body",
                new Vector3(0f, 1f, 0f), new Vector3(0.8f, 1f, 0.8f), playerMat);
            GameObject head = VisualPrimitive(PrimitiveType.Sphere, root.transform, "Head",
                new Vector3(0f, 2.15f, 0f), Vector3.one * 0.55f, skinMat);
            // Small nose so the facing direction is readable.
            VisualPrimitive(PrimitiveType.Cube, head.transform, "Nose",
                new Vector3(0f, 0f, 0.45f), Vector3.one * 0.15f, skinMat);
        }

        return root;
    }

    /// <summary>Pistola hecha con primitivas, al lado derecho del jugador, apuntando al frente.</summary>
    static void BuildGun(GameObject player)
    {
        GameObject gun = new GameObject("Gun");
        gun.transform.SetParent(player.transform, false);
        gun.transform.localPosition = new Vector3(0.38f, 1.2f, 0.45f);

        VisualPrimitive(PrimitiveType.Cube, gun.transform, "Slide",
            new Vector3(0f, 0.04f, 0.05f), new Vector3(0.1f, 0.1f, 0.38f), gunMat);
        GameObject barrel = VisualPrimitive(PrimitiveType.Cylinder, gun.transform, "Barrel",
            new Vector3(0f, 0.04f, 0.28f), new Vector3(0.06f, 0.06f, 0.06f), gunMat);
        barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        GameObject grip = VisualPrimitive(PrimitiveType.Cube, gun.transform, "Grip",
            new Vector3(0f, -0.1f, -0.07f), new Vector3(0.08f, 0.2f, 0.1f), gunMat);
        grip.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);

        GameObject muzzle = new GameObject("Muzzle");
        muzzle.transform.SetParent(gun.transform, false);
        muzzle.transform.localPosition = new Vector3(0f, 0.04f, 0.36f);

        // Destello: forma brillante + luz que se prenden un instante al disparar.
        GameObject flash = VisualPrimitive(PrimitiveType.Sphere, muzzle.transform, "FlashVisual",
            new Vector3(0f, 0f, 0.1f), new Vector3(0.16f, 0.16f, 0.32f), flashMat);
        flash.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        GameObject flashCross = VisualPrimitive(PrimitiveType.Cube, flash.transform, "Star",
            Vector3.zero, new Vector3(2.2f, 0.25f, 0.4f), flashMat);
        flashCross.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Light flashLight = new GameObject("FlashLight").AddComponent<Light>();
        flashLight.transform.SetParent(muzzle.transform, false);
        flashLight.transform.localPosition = new Vector3(0f, 0f, 0.15f);
        flashLight.type = LightType.Point;
        flashLight.color = new Color(1f, 0.75f, 0.35f);
        flashLight.range = 6f;
        flashLight.shadows = LightShadows.None;
        MuzzleFlash muzzleFlash = muzzle.AddComponent<MuzzleFlash>();
        muzzleFlash.flashVisual = flash;
        muzzleFlash.flashLight = flashLight;

        PlayerGun playerGun = player.AddComponent<PlayerGun>();
        playerGun.muzzle = muzzle.transform;
        playerGun.gunModel = gun.transform;
        playerGun.muzzleFlash = muzzleFlash;
    }

    /// <summary>NPC de munición en la esquina superior izquierda del mapa.</summary>
    static void BuildAmmoNPC()
    {
        GameObject root = new GameObject("AmmoNPC");
        root.transform.position = new Vector3(-16.5f, 0f, 16.5f);

        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.height = 2f;
        col.radius = 0.45f;
        col.center = new Vector3(0f, 1f, 0f);

        VisualPrimitive(PrimitiveType.Capsule, root.transform, "Body",
            new Vector3(0f, 1f, 0f), new Vector3(0.8f, 1f, 0.8f), npcMat);
        GameObject head = VisualPrimitive(PrimitiveType.Sphere, root.transform, "Head",
            new Vector3(0f, 2.15f, 0f), Vector3.one * 0.55f, skinMat);
        VisualPrimitive(PrimitiveType.Cylinder, head.transform, "Cap",
            new Vector3(0f, 0.35f, 0f), new Vector3(1.05f, 0.18f, 1.05f), npcCapMat);
        VisualPrimitive(PrimitiveType.Cube, head.transform, "CapBrim",
            new Vector3(0f, 0.3f, 0.45f), new Vector3(0.8f, 0.06f, 0.5f), npcCapMat);
        VisualPrimitive(PrimitiveType.Cube, root.transform, "Backpack",
            new Vector3(0f, 1.3f, -0.45f), new Vector3(0.6f, 0.7f, 0.3f), npcCapMat);

        // Caja de munición a un lado (con collider para que no la atravieses).
        GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        crate.name = "AmmoCrate";
        crate.transform.SetParent(root.transform, false);
        crate.transform.localPosition = new Vector3(1.1f, 0.3f, 0.2f);
        crate.transform.localScale = new Vector3(0.9f, 0.6f, 0.6f);
        crate.GetComponent<Renderer>().sharedMaterial = npcCapMat;
        VisualPrimitive(PrimitiveType.Cube, crate.transform, "Stripe",
            new Vector3(0f, 0f, 0f), new Vector3(1.02f, 0.25f, 1.02f), coinMat);

        // Rombo amarillo flotando para que se vea de lejos.
        GameObject marker = VisualPrimitive(PrimitiveType.Cube, root.transform, "Marker",
            new Vector3(0f, 3f, 0f), Vector3.one * 0.35f, coinMat);
        marker.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);

        AddInteractTrigger(root.transform, 3f);

        AmmoNPC npc = root.AddComponent<AmmoNPC>();
        npc.promptText = promptTextRef;
        npc.marker = marker.transform;

        // Se gira al final para que las piezas hijas queden alineadas con el cuerpo.
        root.transform.rotation = Quaternion.Euler(0f, 135f, 0f); // mirando al centro del mapa
    }

    /// <summary>Trigger Volume esférico para que el NPC detecte al jugador.</summary>
    static void AddInteractTrigger(Transform npc, float radius)
    {
        GameObject go = new GameObject("InteractTrigger");
        go.transform.SetParent(npc, false);
        SphereCollider sphere = go.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = radius;
        sphere.center = new Vector3(0f, 1f, 0f);
        go.AddComponent<InteractTrigger>();
        go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
    }

    /// <summary>
    /// NavMeshSurface en modo Volume = equivalente al NavMesh Bounds Volume de Unreal.
    /// La caja cubre todo el mapa; NavMeshBaker lo genera al dar Play.
    /// </summary>
    static void BuildNavMeshVolume()
    {
        GameObject go = new GameObject("NavMesh (Bounds Volume)");
        NavMeshSurface surface = go.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Volume;
        surface.center = new Vector3(10f, 2f, 0f);
        surface.size = new Vector3(60f, 10f, 40f);
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        go.AddComponent<NavMeshBaker>();
    }

    /// <summary>Puntos de patrulla (equivalente a Target Points) repartidos por el mapa.</summary>
    static void BuildPatrolPoints()
    {
        Vector2[] points =
        {
            new Vector2(-12f, -10f), new Vector2(-9f, -15f), new Vector2(-15f, -2f), new Vector2(-15f, 12f),
            new Vector2(-2f, 13f), new Vector2(8f, 16f), new Vector2(1f, 3f), new Vector2(10f, -5f),
            new Vector2(18f, 10f), new Vector2(18f, 17f), new Vector2(20f, -10f), new Vector2(24f, -2f),
            new Vector2(31f, 5f), new Vector2(36f, 2f), new Vector2(30f, -9f), new Vector2(36f, -10f),
        };

        GameObject parent = new GameObject("PatrolPoints");
        for (int i = 0; i < points.Length; i++)
        {
            GameObject p = new GameObject($"PatrolPoint_{i + 1:00}");
            p.transform.SetParent(parent.transform);
            p.transform.position = new Vector3(points[i].x, 0f, points[i].y);
            p.AddComponent<PatrolPoint>();

            // Marca azul en el piso para que se vea en el juego.
            VisualPrimitive(PrimitiveType.Cylinder, p.transform, "Marker",
                new Vector3(0f, 0.015f, 0f), new Vector3(0.8f, 0.01f, 0.8f), patrolMat)
                .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    /// <summary>Zona verde de entrega en la esquina inferior izquierda.</summary>
    static Transform BuildGoalZone()
    {
        GameObject root = new GameObject("DoctorGoal");
        root.transform.position = new Vector3(-16f, 0f, -16f); // esquina inferior izquierda

        // Disco en el piso (sin collider para no estorbar).
        VisualPrimitive(PrimitiveType.Cylinder, root.transform, "Disc",
            new Vector3(0f, 0.02f, 0f), new Vector3(5f, 0.02f, 5f), goalMat)
            .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Columna alta para verla desde lejos.
        VisualPrimitive(PrimitiveType.Cylinder, root.transform, "Beacon",
            new Vector3(0f, 4f, 0f), new Vector3(0.25f, 4f, 0.25f), goalMat)
            .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        return root.transform;
    }

    /// <summary>Doctor que espera en la esquina superior derecha y sigue al jugador.</summary>
    static void BuildDoctor(Transform goal)
    {
        GameObject root = new GameObject("Doctor");
        root.transform.position = new Vector3(36f, 0.1f, 16.5f); // esquina superior derecha

        CharacterController cc = root.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 1f, 0f);

        VisualPrimitive(PrimitiveType.Capsule, root.transform, "Coat",
            new Vector3(0f, 1f, 0f), new Vector3(0.8f, 1f, 0.8f), doctorCoatMat);
        GameObject head = VisualPrimitive(PrimitiveType.Sphere, root.transform, "Head",
            new Vector3(0f, 2.15f, 0f), Vector3.one * 0.55f, skinMat);
        VisualPrimitive(PrimitiveType.Cylinder, head.transform, "Hair",
            new Vector3(0f, 0.3f, -0.05f), new Vector3(1.02f, 0.2f, 1.02f), gunMat);
        // Ojos para ver hacia dónde mira.
        VisualPrimitive(PrimitiveType.Sphere, head.transform, "EyeL",
            new Vector3(-0.18f, 0.05f, 0.44f), Vector3.one * 0.12f, gunMat);
        VisualPrimitive(PrimitiveType.Sphere, head.transform, "EyeR",
            new Vector3(0.18f, 0.05f, 0.44f), Vector3.one * 0.12f, gunMat);
        // Cruz roja en el pecho.
        VisualPrimitive(PrimitiveType.Cube, root.transform, "CrossV",
            new Vector3(0f, 1.45f, 0.4f), new Vector3(0.1f, 0.32f, 0.04f), eyeMat);
        VisualPrimitive(PrimitiveType.Cube, root.transform, "CrossH",
            new Vector3(0f, 1.45f, 0.4f), new Vector3(0.32f, 0.1f, 0.04f), eyeMat);
        // Maletín.
        VisualPrimitive(PrimitiveType.Cube, root.transform, "Bag",
            new Vector3(0.5f, 0.75f, 0f), new Vector3(0.15f, 0.35f, 0.45f), npcMat);

        // Cruz roja flotando encima.
        GameObject marker = new GameObject("Marker");
        marker.transform.SetParent(root.transform, false);
        marker.transform.localPosition = new Vector3(0f, 3f, 0f);
        VisualPrimitive(PrimitiveType.Cube, marker.transform, "V",
            Vector3.zero, new Vector3(0.15f, 0.5f, 0.15f), eyeMat);
        VisualPrimitive(PrimitiveType.Cube, marker.transform, "H",
            Vector3.zero, new Vector3(0.5f, 0.15f, 0.15f), eyeMat);

        root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        AddInteractTrigger(root.transform, 3f);

        DoctorNPC doctor = root.AddComponent<DoctorNPC>();
        doctor.goal = goal;
        doctor.objectiveText = objectiveTextRef;
        doctor.marker = marker.transform;

        root.transform.rotation = Quaternion.Euler(0f, 225f, 0f); // mirando hacia el centro
    }

    /// <summary>
    /// Instantiates the FBX under the player root, scaled to the controller's height
    /// with its feet on the ground, regardless of the model's authored scale or pivot.
    /// </summary>
    static void AttachPlayerModel(GameObject root, GameObject modelAsset)
    {
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        model.name = "Model";
        // Unpack so embedded cameras/lights can be stripped and the transform freely adjusted.
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.transform.SetParent(root.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, PlayerModelYaw, 0f);

        foreach (Camera cam in model.GetComponentsInChildren<Camera>(true))
            Object.DestroyImmediate(cam.gameObject);
        foreach (Light light in model.GetComponentsInChildren<Light>(true))
            Object.DestroyImmediate(light.gameObject);

        Bounds bounds = RenderBounds(model);
        if (bounds.size.y > 0.001f)
            model.transform.localScale = Vector3.one * (PlayerModelHeight / bounds.size.y);

        // Recompute after scaling, then shift so feet touch root origin, centered on the controller.
        bounds = RenderBounds(model);
        Vector3 rootPos = root.transform.position;
        // Centra usando la cadera (si existe) para que el brazo extendido no desplace el cuerpo.
        Transform hips = FindDeep(model.transform, "Hips");
        Vector3 center = hips != null ? hips.position : bounds.center;
        model.transform.localPosition = new Vector3(
            rootPos.x - center.x, rootPos.y - bounds.min.y, rootPos.z - center.z);
    }

    static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    /// <summary>Mueve la pistola a la mano derecha del modelo (hueso "Hand.R").</summary>
    static void PlaceGunInHand(GameObject player)
    {
        Transform gun = player.transform.Find("Gun");
        Transform hand = FindDeep(player.transform, "Hand.R");
        if (gun == null || hand == null)
        {
            Debug.LogWarning("No se encontró el hueso Hand.R; la pistola se queda en su posición por defecto.");
            return;
        }
        Vector3 fwd = player.transform.forward;
        gun.position = hand.position + fwd * 0.06f + Vector3.up * 0.08f;
        gun.rotation = player.transform.rotation;
    }

    /// <summary>Botiquín: caja blanca con cruz verde, gira y cura al tocarlo.</summary>
    static GameObject BuildHealthPickupPrefab()
    {
        GameObject root = new GameObject("HealthPickup");
        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.7f;
        root.AddComponent<HealthPickup>();

        VisualPrimitive(PrimitiveType.Cube, root.transform, "Box",
            Vector3.zero, new Vector3(0.6f, 0.6f, 0.25f), healBaseMat);
        VisualPrimitive(PrimitiveType.Cube, root.transform, "CrossV",
            Vector3.zero, new Vector3(0.14f, 0.44f, 0.28f), healCrossMat);
        VisualPrimitive(PrimitiveType.Cube, root.transform, "CrossH",
            Vector3.zero, new Vector3(0.44f, 0.14f, 0.28f), healCrossMat);

        Light glow = new GameObject("Glow").AddComponent<Light>();
        glow.transform.SetParent(root.transform, false);
        glow.type = LightType.Point;
        glow.color = new Color(0.3f, 1f, 0.4f);
        glow.range = 3f;
        glow.intensity = 2f;
        glow.shadows = LightShadows.None;

        return SavePrefab(root, "Assets/Prefabs/HealthPickup.prefab");
    }

    static Bounds RenderBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers)
            bounds.Encapsulate(r.bounds);
        return bounds;
    }

    static GameObject VisualPrimitive(PrimitiveType type, Transform parent, string name,
        Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject BuildCamera(GameObject player)
    {
        GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
        go.AddComponent<Camera>();
        go.AddComponent<AudioListener>();
        ThirdPersonCamera cam = go.AddComponent<ThirdPersonCamera>();
        cam.target = player.transform;
        go.transform.position = player.transform.position + new Vector3(0f, 3f, -6f);
        return go;
    }

    static void BuildManagers(GameObject player, MenuController menu, GameObject coinPrefab, GameObject zombiePrefab, GameObject healthPrefab)
    {
        GameObject go = new GameObject("GameManager");

        GameManager gm = go.AddComponent<GameManager>();
        gm.player = player.GetComponent<PlayerController>();
        gm.playerHealth = player.GetComponent<PlayerHealth>();
        gm.playerGun = player.GetComponent<PlayerGun>();
        gm.menu = menu;

        CoinSpawner coins = go.AddComponent<CoinSpawner>();
        coins.coinPrefab = coinPrefab;

        ZombieSpawner zombies = go.AddComponent<ZombieSpawner>();
        zombies.zombiePrefab = zombiePrefab;

        // Curación cada 30 segundos.
        HealthPickupSpawner heals = go.AddComponent<HealthPickupSpawner>();
        heals.pickupPrefab = healthPrefab;
        heals.interval = 30f;
    }

    // ---------- UI ----------

    static MenuController BuildUI(GameObject player)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        GameObject canvasGo = new GameObject("Canvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasGo.AddComponent<GraphicRaycaster>();

        // Contorno de pantalla rojo (mordida) / verde (curación). Va primero para quedar detrás del HUD.
        GameObject vignetteGo = new GameObject("ScreenVignette", typeof(RectTransform), typeof(Image));
        vignetteGo.transform.SetParent(canvasGo.transform, false);
        RectTransform vrt = vignetteGo.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero;
        vrt.anchorMax = Vector2.one;
        vrt.offsetMin = Vector2.zero;
        vrt.offsetMax = Vector2.zero;
        Image vignetteImage = vignetteGo.GetComponent<Image>();
        vignetteImage.color = Color.clear;
        vignetteImage.raycastTarget = false;
        ScreenFX screenFx = canvasGo.AddComponent<ScreenFX>();
        screenFx.vignette = vignetteImage;

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<InputSystemUIInputModule>();

        // --- HUD ---
        Image healthFill = MakeBar(canvasGo.transform, "HealthBar", new Vector2(30f, -30f),
            new Color(0.8f, 0.15f, 0.15f), uiSprite, font, "HP");
        Image staminaFill = MakeBar(canvasGo.transform, "StaminaBar", new Vector2(30f, -70f),
            new Color(0.2f, 0.7f, 0.3f), uiSprite, font, "ST");

        Text scoreText = MakeText(canvasGo.transform, "ScoreText", "Score: 0", font, 36,
            TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(400f, 50f));
        scoreText.color = Color.white;

        // Mira al centro de la pantalla.
        Text crosshair = MakeText(canvasGo.transform, "Crosshair", "+", font, 44, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        crosshair.color = new Color(1f, 1f, 1f, 0.85f);
        crosshair.raycastTarget = false;

        // Contador de balas (abajo a la derecha).
        Text ammoText = MakeText(canvasGo.transform, "AmmoText", "Balas: 12 / 36", font, 40,
            TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 30f), new Vector2(500f, 60f));
        ammoText.rectTransform.pivot = new Vector2(1f, 0f);
        ammoText.rectTransform.anchoredPosition = new Vector2(-30f, 30f);
        ammoText.color = Color.white;

        // Texto de interacción con el NPC (abajo al centro).
        Text prompt = MakeText(canvasGo.transform, "PromptText", "", font, 34, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 160f), new Vector2(900f, 60f));
        prompt.color = new Color(1f, 0.9f, 0.4f);
        prompt.enabled = false;
        promptTextRef = prompt;

        // Objetivo de la misión (arriba al centro).
        Text objective = MakeText(canvasGo.transform, "ObjectiveText", "", font, 32, TextAnchor.UpperCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1200f, 50f));
        objective.rectTransform.pivot = new Vector2(0.5f, 1f);
        objective.rectTransform.anchoredPosition = new Vector2(0f, -30f);
        objective.color = new Color(0.6f, 1f, 0.65f);
        objective.raycastTarget = false;
        Outline outline = objective.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
        objectiveTextRef = objective;

        // Leyenda de colores de los estados del zombie (abajo a la izquierda).
        Text legend = MakeText(canvasGo.transform, "ZombieStateLegend",
            "Zombies:  <color=#4CE64C>●</color> Patrulla   <color=#FFE61A>●</color> Detecta   " +
            "<color=#FF801A>●</color> Persigue   <color=#FF1A1A>●</color> Ataca   <color=#4D99FF>●</color> Busca",
            font, 24, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(30f, 30f), new Vector2(900f, 40f));
        legend.rectTransform.pivot = new Vector2(0f, 0f);
        legend.rectTransform.anchoredPosition = new Vector2(30f, 30f);
        legend.supportRichText = true;
        legend.color = Color.white;
        legend.raycastTarget = false;

        HUDController hud = canvasGo.AddComponent<HUDController>();
        hud.playerHealth = player.GetComponent<PlayerHealth>();
        hud.playerController = player.GetComponent<PlayerController>();
        hud.playerGun = player.GetComponent<PlayerGun>();
        hud.ammoText = ammoText;
        hud.healthFill = healthFill;
        hud.staminaFill = staminaFill;
        hud.scoreText = scoreText;

        // --- Menus ---
        MenuController menu = canvasGo.AddComponent<MenuController>();

        GameObject pausePanel = MakePanel(canvasGo.transform, "PausePanel", new Color(0f, 0f, 0f, 0.75f));
        MakeText(pausePanel.transform, "Title", "PAUSED", font, 56, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(500f, 80f))
            .color = Color.white;
        MakeButton(pausePanel.transform, "ResumeButton", "Resume", font, uiSprite, new Vector2(0f, 70f), menu.OnResumeClicked);
        MakeButton(pausePanel.transform, "SaveButton", "Save Game", font, uiSprite, new Vector2(0f, 5f), menu.OnSaveClicked);
        MakeButton(pausePanel.transform, "LoadButton", "Load Game", font, uiSprite, new Vector2(0f, -60f), menu.OnLoadClicked);
        MakeButton(pausePanel.transform, "QuitButton", "Quit", font, uiSprite, new Vector2(0f, -125f), menu.OnQuitClicked);
        Text feedback = MakeText(pausePanel.transform, "Feedback", "", font, 28, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -195f), new Vector2(500f, 40f));
        feedback.color = new Color(1f, 0.9f, 0.4f);
        feedback.enabled = false;

        GameObject deathPanel = MakePanel(canvasGo.transform, "DeathPanel", new Color(0.25f, 0f, 0f, 0.85f));
        MakeText(deathPanel.transform, "Title", "YOU DIED", font, 72, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(600f, 100f))
            .color = new Color(0.9f, 0.2f, 0.2f);
        MakeButton(deathPanel.transform, "RestartButton", "Restart", font, uiSprite, new Vector2(0f, -10f), menu.OnRestartClicked);
        MakeButton(deathPanel.transform, "LoadButton", "Load Save", font, uiSprite, new Vector2(0f, -75f), menu.OnLoadClicked);

        menu.pausePanel = pausePanel;
        menu.deathPanel = deathPanel;
        menu.feedbackText = feedback;
        pausePanel.SetActive(false);
        deathPanel.SetActive(false);

        return menu;
    }

    static Image MakeBar(Transform parent, string name, Vector2 topLeftOffset, Color fillColor,
        Sprite sprite, Font font, string label)
    {
        GameObject bg = new GameObject(name, typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(parent, false);
        RectTransform rt = bg.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = topLeftOffset;
        rt.sizeDelta = new Vector2(320f, 28f);
        bg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(bg.transform, false);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(3f, 3f);
        fillRt.offsetMax = new Vector2(-3f, -3f);
        Image fill = fillGo.GetComponent<Image>();
        fill.sprite = sprite;
        fill.color = fillColor;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;

        Text labelText = MakeText(bg.transform, "Label", label, font, 18, TextAnchor.MiddleLeft,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        labelText.color = Color.white;
        RectTransform labelRt = labelText.rectTransform;
        labelRt.offsetMin = new Vector2(8f, 0f);
        labelRt.offsetMax = Vector2.zero;

        return fill;
    }

    static GameObject MakePanel(Transform parent, string name, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    static Text MakeText(Transform parent, string name, string content, Font font, int size,
        TextAnchor anchor, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        if (sizeDelta != Vector2.zero)
        {
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }
        Text text = go.GetComponent<Text>();
        text.text = content;
        text.font = font;
        text.fontSize = size;
        text.alignment = anchor;
        return text;
    }

    static void MakeButton(Transform parent, string name, string label, Font font, Sprite sprite,
        Vector2 anchoredPos, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(240f, 52f);

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = new Color(0.85f, 0.85f, 0.85f);

        Button button = go.GetComponent<Button>();
        UnityEventTools.AddPersistentListener(button.onClick, onClick);

        Text text = MakeText(go.transform, "Text", label, font, 26, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        text.color = new Color(0.1f, 0.1f, 0.1f);
        RectTransform textRt = text.rectTransform;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;
    }

    // ---------- Helpers ----------

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
