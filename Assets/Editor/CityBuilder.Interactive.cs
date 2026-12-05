using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Etapa 4 - Dinamismo y elementos interactivos.
/// Parte 1: clima dinámico (lluvia, tormenta, relámpagos), niebla reactiva con neblina de piso
///          y partículas que el jugador, el doctor y los zombies apartan al caminar.
/// Parte 2: cajas y barriles destructibles (algunos explosivos), la puerta de la clínica que hay que romper
///          y la reja de la zona segura que se abre al encender 3 generadores.
/// Además: medidor de FPS (F3) para la parte de optimización.
/// </summary>
public static partial class CityBuilder
{
    static Material barrelRedMat, generatorMat, statusBulbMat, chainLinkMat, rainMat, splashMat, mistMat,
        ammoBoxMat, redCrossMat;

    static void BuildInteractive(Transform root)
    {
        CreateInteractiveMaterials();

        GameObject healthPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HealthPickup.prefab");
        GameObject ammoPrefab = BuildAmmoPickupPrefab();
        GameObject[] loot = healthPrefab != null ? new[] { ammoPrefab, ammoPrefab, healthPrefab } : new[] { ammoPrefab };

        Transform parent = new GameObject("Interactive").transform;
        parent.SetParent(root, false);

        BuildDestructibles(parent, loot);
        BuildClinic(parent);
        BuildSafeZone(parent);
        BuildWeather(root);
        BuildReactiveFog(root);
        AddParticlePushers();
        BuildFPSCounter();
    }

    // =====================================================================
    // MATERIALES
    // =====================================================================

    static void CreateInteractiveMaterials()
    {
        barrelRedMat = Plain("City_BarrelRed", new Color(0.65f, 0.1f, 0.08f), 0.5f, 0.3f);
        generatorMat = Plain("City_Generator", new Color(0.25f, 0.32f, 0.22f), 0.4f, 0.4f);
        ammoBoxMat = Plain("City_AmmoBox", new Color(0.3f, 0.35f, 0.18f), 0.3f, 0.2f);
        redCrossMat = Plain("City_RedCross", new Color(0.85f, 0.08f, 0.08f), 0.3f);
        statusBulbMat = Plain("City_StatusBulb", Color.white, 0.8f);
        statusBulbMat.EnableKeyword("_EMISSION");
        statusBulbMat.SetColor("_EmissionColor", Color.black);
        statusBulbMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        // Reja ciclónica: textura con transparencia (recorte alfa) y doble cara.
        Texture2D chain = ProceduralTextures.ChainLink();
        chainLinkMat = GetOrCreate("City_ChainLink", LitShader());
        chainLinkMat.SetTexture("_BaseMap", chain);
        chainLinkMat.mainTexture = chain;
        chainLinkMat.SetColor("_BaseColor", Color.white);
        chainLinkMat.SetFloat("_Metallic", 0.6f);
        chainLinkMat.SetFloat("_Smoothness", 0.45f);
        chainLinkMat.SetFloat("_AlphaClip", 1f);
        chainLinkMat.SetFloat("_Cutoff", 0.5f);
        chainLinkMat.SetFloat("_Cull", 0f);
        chainLinkMat.EnableKeyword("_ALPHATEST_ON");
        chainLinkMat.doubleSidedGI = true;
        chainLinkMat.renderQueue = (int)RenderQueue.AlphaTest;
        EditorUtility.SetDirty(chainLinkMat);

        Texture2D streak = ProceduralTextures.RainStreak();
        Texture2D puff = ProceduralTextures.SoftPuff();
        rainMat = ParticleMat("City_Rain", "Universal Render Pipeline/Particles/Unlit", streak, new Color(0.75f, 0.8f, 0.9f, 0.5f));
        splashMat = ParticleMat("City_RainSplash", "Universal Render Pipeline/Particles/Unlit", puff, new Color(0.8f, 0.85f, 0.95f, 0.45f));
        mistMat = ParticleMat("City_GroundMist", "Universal Render Pipeline/Particles/Lit", puff, new Color(0.85f, 0.88f, 0.92f, 0.3f));
        AssetDatabase.SaveAssets();
    }

    /// <summary>Material de partículas transparente.</summary>
    static Material ParticleMat(string name, string shaderName, Texture2D tex, Color color)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        Material mat = GetOrCreate(name, shader);
        mat.SetTexture("_BaseMap", tex);
        mat.mainTexture = tex;
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // =====================================================================
    // PARTE 2: DESTRUCTIBLES
    // =====================================================================

    static GameObject BuildAmmoPickupPrefab()
    {
        GameObject root = new GameObject("AmmoPickup");
        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.7f;
        root.AddComponent<AmmoPickup>();
        Prim(PrimitiveType.Cube, root.transform, "Box", Vector3.zero, new Vector3(0.5f, 0.3f, 0.32f), ammoBoxMat);
        Prim(PrimitiveType.Cube, root.transform, "Band", Vector3.zero, new Vector3(0.52f, 0.08f, 0.34f), flowerMat);
        Light glow = new GameObject("Glow").AddComponent<Light>();
        glow.transform.SetParent(root.transform, false);
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.85f, 0.3f);
        glow.range = 2.5f;
        glow.intensity = 1.5f;
        glow.shadows = LightShadows.None;

        const string path = "Assets/Prefabs/AmmoPickup.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void BuildDestructibles(Transform parent, GameObject[] loot)
    {
        Transform group = new GameObject("Destructibles").transform;
        group.SetParent(parent, false);

        // Cajas de madera (sueltan munición o curación a veces).
        Vector3[] crates =
        {
            new Vector3(-14.5f, 0f, -5f), new Vector3(2f, 0f, 13f), new Vector3(10f, 0f, 6f),
            new Vector3(19.5f, 0f, 5.5f), new Vector3(24f, 0f, 14f), new Vector3(29f, 0f, -14.3f),
            new Vector3(-5f, 0f, -12.5f),
        };
        for (int i = 0; i < crates.Length; i++)
            Crate(group, crates[i], i % 3 == 0 ? 1.2f : 1f, loot);

        // Barriles explosivos (rojos). Los dos juntos explotan en cadena.
        Vector3[] explosive =
        {
            new Vector3(25f, 0f, -7f), new Vector3(26.1f, 0f, -6.3f), new Vector3(21f, 0f, -4f),
            new Vector3(6f, 0f, -13f), new Vector3(-2f, 0f, 3f), new Vector3(-15f, 0f, -2f),
            new Vector3(29.5f, 0f, -9.5f),
        };
        foreach (Vector3 p in explosive) Barrel(group, p, true);

        // Barriles de metal normales.
        Barrel(group, new Vector3(22.5f, 0f, -5.2f), false);
        Barrel(group, new Vector3(-14f, 0f, 3f), false);
        Barrel(group, new Vector3(16f, 0f, 10f), false);
    }

    static void MakeNavObstacle(GameObject go, bool capsule)
    {
        // No se hornea en el NavMesh: hace un "hueco" que desaparece cuando se destruye.
        go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        NavMeshObstacle obstacle = go.AddComponent<NavMeshObstacle>();
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false;
        if (capsule)
        {
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.radius = 0.5f;
            obstacle.height = 2f;
        }
        else
        {
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = Vector3.one;
        }
    }

    static void Crate(Transform parent, Vector3 pos, float size, GameObject[] loot)
    {
        GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube); // UV de 0 a 1 en cada cara
        crate.name = "Crate_Destructible";
        crate.transform.SetParent(parent, false);
        crate.transform.position = pos + Vector3.up * (size / 2f);
        crate.transform.rotation = Quaternion.Euler(0f, Rand(0f, 90f), 0f);
        crate.transform.localScale = Vector3.one * size;
        crate.GetComponent<Renderer>().sharedMaterial = crateMat;

        Destructible d = crate.AddComponent<Destructible>();
        d.damageThreshold = 40f;
        d.debrisType = Destructible.DebrisType.Wood;
        d.fragments = new Vector3Int(2, 2, 2);
        d.debrisLifetime = 4f;
        d.lootPrefabs = loot;
        d.lootChance = 0.45f;
        MakeNavObstacle(crate, false);
    }

    static void Barrel(Transform parent, Vector3 pos, bool explosive)
    {
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.name = explosive ? "Barrel_Explosive" : "Barrel_Metal";
        barrel.transform.SetParent(parent, false);
        barrel.transform.position = pos + Vector3.up * 0.6f;
        barrel.transform.localScale = new Vector3(0.8f, 0.6f, 0.8f);
        barrel.GetComponent<Renderer>().sharedMaterial = explosive ? barrelRedMat : lampMetalMat;

        // Aros del barril (y franja de peligro en los explosivos).
        Prim(PrimitiveType.Cylinder, barrel.transform, "RingTop", new Vector3(0f, 0.95f, 0f), new Vector3(1.04f, 0.03f, 1.04f), lampMetalMat);
        Prim(PrimitiveType.Cylinder, barrel.transform, "RingBottom", new Vector3(0f, -0.95f, 0f), new Vector3(1.04f, 0.03f, 1.04f), lampMetalMat);
        if (explosive)
            Prim(PrimitiveType.Cylinder, barrel.transform, "Hazard", Vector3.zero, new Vector3(1.03f, 0.12f, 1.03f), metalMat);

        Destructible d = barrel.AddComponent<Destructible>();
        d.debrisType = Destructible.DebrisType.Metal;
        d.fragments = new Vector3Int(2, 3, 2);
        d.debrisLifetime = 3.5f;
        d.breakForce = explosive ? 9f : 4f;
        d.damageThreshold = explosive ? 25f : 75f;
        d.explosive = explosive;
        d.scoreOnBreak = explosive ? 10 : 5;
        d.lootChance = 0f;
        MakeNavObstacle(barrel, true);
    }

    /// <summary>Clínica donde está atrapado el doctor: muros, techo y una puerta tapiada que hay que romper.</summary>
    static void BuildClinic(Transform parent)
    {
        Transform clinic = new GameObject("Clinic").transform;
        clinic.SetParent(parent, false);
        const float h = 4f, t = 0.3f;

        Block(clinic, "Wall_W", new Vector3(33.15f, h / 2f, 16f), new Vector3(t, h, 6f), brickMat, UV.LocalMeters, 1f, true);
        Block(clinic, "Wall_N", new Vector3(36f, h / 2f, 18.85f), new Vector3(6f, h, t), brickMat, UV.LocalMeters, 1f, true);
        Block(clinic, "Wall_E", new Vector3(38.85f, h / 2f, 16f), new Vector3(t, h, 6f), brickMat, UV.LocalMeters, 1f, true);
        Block(clinic, "Wall_S_Left", new Vector3(34f, h / 2f, 13.15f), new Vector3(2f, h, t), brickMat, UV.LocalMeters, 1f, true);
        Block(clinic, "Wall_S_Right", new Vector3(38f, h / 2f, 13.15f), new Vector3(2f, h, t), brickMat, UV.LocalMeters, 1f, true);
        Block(clinic, "Lintel", new Vector3(36f, 3.4f, 13.15f), new Vector3(2f, 1.2f, t), brickMat, UV.LocalMeters, 1f, true);
        Block(clinic, "Roof", new Vector3(36f, h + 0.15f, 16f), new Vector3(6.4f, 0.3f, 6.4f), concreteMat, UV.LocalMeters, 3f, true);

        // Cruz roja sobre la puerta.
        Block(clinic, "Cross_V", new Vector3(36f, 3.4f, 12.97f), new Vector3(0.22f, 0.8f, 0.05f), redCrossMat);
        Block(clinic, "Cross_H", new Vector3(36f, 3.4f, 12.97f), new Vector3(0.8f, 0.22f, 0.05f), redCrossMat);

        // Luz interior (siempre prendida).
        Light inside = new GameObject("InsideLight").AddComponent<Light>();
        inside.transform.SetParent(clinic, false);
        inside.transform.position = new Vector3(36f, 3.4f, 16f);
        inside.type = LightType.Point;
        inside.color = new Color(1f, 0.85f, 0.65f);
        inside.range = 7f;
        inside.intensity = 2.5f;
        inside.shadows = LightShadows.None;

        // Puerta tapiada destructible.
        GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "Door_Destructible";
        door.transform.SetParent(clinic, false);
        door.transform.position = new Vector3(36f, 1.4f, 13.15f);
        door.transform.localScale = new Vector3(2f, 2.8f, 0.2f);
        door.GetComponent<Renderer>().sharedMaterial = crateMat;
        Destructible d = door.AddComponent<Destructible>();
        d.damageThreshold = 100f;
        d.debrisType = Destructible.DebrisType.Wood;
        d.fragments = new Vector3Int(3, 4, 1);
        d.debrisLifetime = 5f;
        d.breakForce = 5f;
        d.scoreOnBreak = 15;
        d.lootChance = 0f;
        MakeNavObstacle(door, false);
    }

    // =====================================================================
    // PARTE 2: BLOQUEADOR (zona segura + generadores)
    // =====================================================================

    static void BuildSafeZone(Transform parent)
    {
        Transform zone = new GameObject("SafeZone").transform;
        zone.SetParent(parent, false);

        // Reja alrededor de la zona verde (esquina inferior izquierda). Hueco de 3 m para la puerta.
        FenceSegment(zone, new Vector3(-19f, 0f, -11.5f), new Vector3(-16.5f, 0f, -11.5f));
        FenceSegment(zone, new Vector3(-13.5f, 0f, -11.5f), new Vector3(-12.5f, 0f, -11.5f));
        FenceSegment(zone, new Vector3(-12.5f, 0f, -11.5f), new Vector3(-12.5f, 0f, -19f));

        // Puerta corrediza (se hunde en el piso al abrirse).
        GameObject gate = new GameObject("SafeGate");
        gate.transform.SetParent(zone, false);
        gate.transform.position = new Vector3(-15f, 1.5f, -11.5f);
        Block(gate.transform, "Mesh", gate.transform.position, new Vector3(3f, 3f, 0.04f), chainLinkMat, UV.LocalMeters, 1f);
        Block(gate.transform, "Frame_Top", gate.transform.position + new Vector3(0f, 1.45f, 0f), new Vector3(3f, 0.1f, 0.1f), lampMetalMat);
        Block(gate.transform, "Frame_Bottom", gate.transform.position + new Vector3(0f, -1.45f, 0f), new Vector3(3f, 0.1f, 0.1f), lampMetalMat);
        Block(gate.transform, "Frame_L", gate.transform.position + new Vector3(-1.45f, 0f, 0f), new Vector3(0.1f, 3f, 0.1f), lampMetalMat);
        Block(gate.transform, "Frame_R", gate.transform.position + new Vector3(1.45f, 0f, 0f), new Vector3(0.1f, 3f, 0.1f), lampMetalMat);
        Block(gate.transform, "Frame_Mid", gate.transform.position, new Vector3(3f, 0.08f, 0.08f), lampMetalMat);
        BoxCollider gateCol = gate.AddComponent<BoxCollider>();
        gateCol.size = new Vector3(3f, 3f, 0.3f);
        gate.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        NavMeshObstacle gateObstacle = gate.AddComponent<NavMeshObstacle>();
        gateObstacle.shape = NavMeshObstacleShape.Box;
        gateObstacle.size = new Vector3(3f, 3f, 0.4f);
        gateObstacle.carving = true;

        // Luces de estado arriba de los postes de la puerta (rojo = cerrado, verde = abierto).
        Light[] indicators = new Light[2];
        for (int i = 0; i < 2; i++)
        {
            Vector3 p = new Vector3(i == 0 ? -16.6f : -13.4f, 3.25f, -11.5f);
            GameObject bulb = Block(zone, "Indicator", p, new Vector3(0.2f, 0.2f, 0.2f), statusBulbMat);
            bulb.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Light l = new GameObject("IndicatorLight").AddComponent<Light>();
            l.transform.SetParent(bulb.transform, false);
            l.transform.localPosition = Vector3.up * 0.2f;
            l.type = LightType.Point;
            l.range = 4f;
            l.intensity = 3f;
            l.shadows = LightShadows.None;
            indicators[i] = l;
        }

        // Letrero.
        GameObject sign = new GameObject("Sign_ZonaSegura");
        sign.transform.SetParent(zone, false);
        sign.transform.position = new Vector3(-15f, 3.7f, -11.45f);
        sign.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        TextMesh tm = sign.AddComponent<TextMesh>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        tm.text = "ZONA SEGURA";
        tm.fontSize = 64;
        tm.characterSize = 0.06f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = new Color(0.4f, 1f, 0.5f);
        sign.GetComponent<MeshRenderer>().sharedMaterial = font.material;

        SafeZoneGate gateLogic = zone.gameObject.AddComponent<SafeZoneGate>();
        gateLogic.gate = gate.transform;
        gateLogic.indicators = indicators;
        gateLogic.taskText = MakeHudText("TaskText", new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(1200f, 40f),
            26, TextAnchor.UpperCenter, new Color(1f, 0.9f, 0.5f));

        // Generadores (hay que encender los 3).
        Text prompt = MakeHudText("SwitchPrompt", new Vector2(0.5f, 0f), new Vector2(0f, 210f), new Vector2(900f, 50f),
            32, TextAnchor.MiddleCenter, new Color(0.6f, 1f, 0.7f));
        prompt.enabled = false;
        Generator(zone, new Vector3(38.2f, 0f, -3f), -90f, prompt);
        Generator(zone, new Vector3(4f, 0f, 18.2f), 180f, prompt);
        Generator(zone, new Vector3(-18.2f, 0f, 8.5f), 90f, prompt);
    }

    /// <summary>Tramo de reja: postes, barras y malla ciclónica con collider.</summary>
    static void FenceSegment(Transform parent, Vector3 from, Vector3 to)
    {
        const float h = 3f;
        Vector3 dir = to - from;
        float len = dir.magnitude;
        Vector3 mid = (from + to) / 2f;
        bool alongX = Mathf.Abs(dir.x) > Mathf.Abs(dir.z);

        GameObject panel = Block(parent, "Fence", mid + Vector3.up * (h / 2f),
            alongX ? new Vector3(len, h, 0.04f) : new Vector3(0.04f, h, len), chainLinkMat, UV.LocalMeters, 1f);
        BoxCollider col = panel.AddComponent<BoxCollider>();
        col.size = alongX ? new Vector3(len, h, 0.3f) : new Vector3(0.3f, h, len);

        Block(parent, "Rail_Top", mid + Vector3.up * h, alongX ? new Vector3(len, 0.08f, 0.08f) : new Vector3(0.08f, 0.08f, len), lampMetalMat);
        Block(parent, "Rail_Bottom", mid + Vector3.up * 0.1f, alongX ? new Vector3(len, 0.06f, 0.06f) : new Vector3(0.06f, 0.06f, len), lampMetalMat);

        int posts = Mathf.Max(1, Mathf.CeilToInt(len / 1.5f));
        for (int i = 0; i <= posts; i++)
        {
            Vector3 p = Vector3.Lerp(from, to, (float)i / posts);
            Prim(PrimitiveType.Cylinder, parent, "Post", p + Vector3.up * (h / 2f), new Vector3(0.12f, h / 2f, 0.12f), lampMetalMat);
        }
    }

    static void Generator(Transform parent, Vector3 pos, float yaw, Text prompt)
    {
        GameObject root = new GameObject("Generator");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Prim(PrimitiveType.Cube, root.transform, "Body", new Vector3(0f, 0.6f, 0f), new Vector3(1.3f, 1.2f, 0.8f), generatorMat);
        Prim(PrimitiveType.Cube, root.transform, "Panel", new Vector3(0f, 0.75f, 0.41f), new Vector3(0.9f, 0.6f, 0.02f), lampMetalMat);
        Prim(PrimitiveType.Cube, root.transform, "Vent", new Vector3(0f, 0.25f, 0.41f), new Vector3(1f, 0.25f, 0.02f), metalMat);
        Prim(PrimitiveType.Cylinder, root.transform, "Exhaust", new Vector3(0.45f, 1.45f, -0.2f), new Vector3(0.12f, 0.25f, 0.12f), lampMetalMat);

        // Palanca (gira al activarla).
        Transform lever = new GameObject("Lever").transform;
        lever.SetParent(root.transform, false);
        lever.localPosition = new Vector3(-0.3f, 0.75f, 0.45f);
        Prim(PrimitiveType.Cube, lever, "Bar", new Vector3(0f, 0.18f, 0f), new Vector3(0.05f, 0.36f, 0.05f), lampMetalMat);
        Prim(PrimitiveType.Sphere, lever, "Knob", new Vector3(0f, 0.38f, 0f), Vector3.one * 0.1f, barrelRedMat);

        GameObject bulb = Prim(PrimitiveType.Sphere, root.transform, "StatusBulb", new Vector3(0.3f, 0.95f, 0.45f), Vector3.one * 0.14f, statusBulbMat);
        bulb.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Light light = new GameObject("StatusLight").AddComponent<Light>();
        light.transform.SetParent(root.transform, false);
        light.transform.localPosition = new Vector3(0.3f, 1.1f, 0.7f);
        light.type = LightType.Point;
        light.range = 3.5f;
        light.intensity = 2.5f;
        light.shadows = LightShadows.None;

        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.6f, 0f);
        bc.size = new Vector3(1.3f, 1.2f, 0.8f);

        // Trigger de interacción.
        GameObject trig = new GameObject("InteractTrigger");
        trig.transform.SetParent(root.transform, false);
        SphereCollider sc = trig.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 2.2f;
        sc.center = new Vector3(0f, 1f, 0.6f);
        trig.AddComponent<InteractTrigger>();
        trig.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

        PowerSwitch ps = root.AddComponent<PowerSwitch>();
        ps.lever = lever;
        ps.statusLight = light;
        ps.statusBulb = bulb.GetComponent<Renderer>();
        ps.promptText = prompt;
    }

    // =====================================================================
    // PARTE 1: CLIMA DINÁMICO
    // =====================================================================

    static void BuildWeather(Transform root)
    {
        GameObject go = new GameObject("Weather");
        go.transform.SetParent(root, false);

        // ---- Lluvia (partículas estiradas que chocan con el mundo y salpican) ----
        GameObject rainGo = new GameObject("Rain");
        rainGo.transform.SetParent(go.transform, false);
        rainGo.transform.position = new Vector3(10f, 15f, 0f);
        ParticleSystem rain = rainGo.AddComponent<ParticleSystem>();
        rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = rain.main;
        main.loop = true;
        main.startLifetime = 1.3f;
        main.startSpeed = 22f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.04f);
        main.startColor = Color.white;
        main.gravityModifier = 0.3f;
        main.maxParticles = 3000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = rain.emission;
        emission.rateOverTime = 0f;
        var shape = rain.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(36f, 36f, 1f);
        shape.rotation = new Vector3(90f, 0f, 0f); // emite hacia abajo
        var forces = rain.externalForces;
        forces.enabled = true;
        forces.multiplier = 0.3f;                 // el viento inclina la lluvia
        var col = rain.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.World;
        col.quality = ParticleSystemCollisionQuality.Low; // optimización
        col.lifetimeLoss = 1f;                    // la gota muere al tocar algo
        col.bounce = 0f;
        var rr = rainGo.GetComponent<ParticleSystemRenderer>();
        rr.renderMode = ParticleSystemRenderMode.Stretch;
        rr.velocityScale = 0.035f;
        rr.lengthScale = 1f;
        rr.sharedMaterial = rainMat;
        rr.shadowCastingMode = ShadowCastingMode.Off;

        // Salpicaduras al chocar (sub-emisor de colisión).
        GameObject splashGo = new GameObject("RainSplash");
        splashGo.transform.SetParent(rainGo.transform, false);
        ParticleSystem splash = splashGo.AddComponent<ParticleSystem>();
        splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var sm = splash.main;
        sm.loop = false;
        sm.playOnAwake = false;
        sm.startLifetime = 0.25f;
        sm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        sm.gravityModifier = 1f;
        sm.maxParticles = 1500;
        sm.simulationSpace = ParticleSystemSimulationSpace.World;
        var se = splash.emission;
        se.rateOverTime = 0f;
        se.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)2) });
        var ss = splash.shape;
        ss.shapeType = ParticleSystemShapeType.Hemisphere;
        ss.radius = 0.05f;
        var sr = splashGo.GetComponent<ParticleSystemRenderer>();
        sr.sharedMaterial = splashMat;
        sr.shadowCastingMode = ShadowCastingMode.Off;
        var subs = rain.subEmitters;
        subs.enabled = true;
        subs.AddSubEmitter(splash, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
        rain.Play();

        // ---- Relámpago (luz direccional que parpadea) ----
        Light lightning = new GameObject("Lightning").AddComponent<Light>();
        lightning.transform.SetParent(go.transform, false);
        lightning.type = LightType.Directional;
        lightning.color = new Color(0.75f, 0.8f, 1f);
        lightning.shadows = LightShadows.None;
        lightning.intensity = 0f;
        lightning.enabled = false;

        WeatherSystem weather = go.AddComponent<WeatherSystem>();
        weather.rain = rain;
        weather.lightningLight = lightning;
        weather.wetMaterials = new[] { asphaltMat, sidewalkMat, brickMat, concreteMat };
    }

    // =====================================================================
    // PARTE 1: NIEBLA REACTIVA + PARTÍCULAS INTERACTIVAS
    // =====================================================================

    static void BuildReactiveFog(Transform root)
    {
        GameObject zone = new GameObject("FogZone");
        zone.transform.SetParent(root, false);
        zone.transform.position = new Vector3(27f, 0f, -8f);

        GameObject mistGo = new GameObject("GroundMist");
        mistGo.transform.SetParent(zone.transform, false);
        mistGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        ParticleSystem mist = mistGo.AddComponent<ParticleSystem>();
        mist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = mist.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = 9f;
        main.startSpeed = 0.15f;
        main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = Color.white;
        main.maxParticles = 250;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = mist.emission;
        emission.rateOverTime = 5f;
        var shape = mist.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(18f, 0.6f, 16f);
        var colorLife = mist.colorOverLifetime;
        colorLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        colorLife.color = g;
        var rot = mist.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
        var noise = mist.noise;
        noise.enabled = true;
        noise.strength = 0.2f;
        noise.frequency = 0.2f;
        var forces = mist.externalForces;
        forces.enabled = true;                   // viento + campos de fuerza del jugador/NPCs
        forces.multiplier = 1f;
        var limit = mist.limitVelocityOverLifetime;
        limit.enabled = true;                    // frena para que la neblina regrese lentamente
        limit.limit = 0.8f;
        limit.dampen = 0.15f;
        var mr = mistGo.GetComponent<ParticleSystemRenderer>();
        mr.sharedMaterial = mistMat;
        mr.sortMode = ParticleSystemSortMode.Distance;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mist.Play();

        ReactiveFog fog = zone.AddComponent<ReactiveFog>();
        fog.groundMist = mist;
    }

    /// <summary>
    /// Campos de fuerza que apartan partículas (neblina, hojas) alrededor del jugador, el doctor y los zombies.
    /// </summary>
    static void AddParticlePushers()
    {
        GameObject player = GameObject.Find("Player");
        if (player != null) AddPusher(player.transform, 2.3f);
        GameObject doctor = GameObject.Find("Doctor");
        if (doctor != null) AddPusher(doctor.transform, 1.8f);

        const string zombiePath = "Assets/Prefabs/Zombie.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(zombiePath) != null)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(zombiePath);
            if (contents.transform.Find("ParticlePusher") == null) AddPusher(contents.transform, 1.8f);
            PrefabUtility.SaveAsPrefabAsset(contents, zombiePath);
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    static void AddPusher(Transform owner, float range)
    {
        GameObject go = new GameObject("ParticlePusher");
        go.transform.SetParent(owner, false);
        go.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        ParticleSystemForceField ff = go.AddComponent<ParticleSystemForceField>();
        ff.shape = ParticleSystemForceFieldShape.Sphere;
        ff.endRange = range;
        ff.gravity = -5f;           // negativo = empuja hacia afuera
        ff.gravityFocus = 0f;
        ff.rotationSpeed = 1.5f;    // remolino
        ff.rotationAttraction = 0.2f;
    }

    // =====================================================================
    // OPTIMIZACIÓN: medidor de FPS
    // =====================================================================

    static void BuildFPSCounter()
    {
        Text text = MakeHudText("FPSText", new Vector2(0f, 1f), new Vector2(30f, -115f), new Vector2(420f, 120f),
            22, TextAnchor.UpperLeft, Color.white);
        if (text == null) return;
        text.rectTransform.pivot = new Vector2(0f, 1f);
        FPSCounter counter = text.gameObject.AddComponent<FPSCounter>();
        counter.text = text;
    }

    static Text MakeHudText(string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color)
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(canvas.transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(anchor.x, anchor.y);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = align;
        text.color = color;
        text.raycastTarget = false;
        go.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.75f);
        return text;
    }
}
