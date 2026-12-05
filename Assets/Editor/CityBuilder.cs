using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Etapa 3 - Diseño visual avanzado.
/// Convierte la arena en una manzana de ciudad: materiales procedurales, edificios con ventanas
/// que se prenden de noche, calles, faroles, autos, árboles y pasto que se mueven con el viento,
/// hojas cayendo, ciclo de día/noche y post-procesado (bloom, tonemapping).
/// Lo llama ParkourSceneBuilder al final de "Build Game Scene".
/// </summary>
public static partial class CityBuilder
{
    enum UV { Local01, LocalMeters, WorldMeters }

    static Material asphaltMat, brickMat, sidewalkMat, concreteMat, crateMat, metalMat, roofMat, grassGroundMat,
        barkMat, grassBladeMat, grassBladeMat2, lampMetalMat, bulbMat, glassMat, tireMat, paintLineMat, curbMat,
        benchWoodMat, doorMat, leafMat, flowerMat;
    static Material[] facadeMats, foliageMats, carPaintMats, awningMats;
    static Mesh[] blobMeshes;
    static Mesh coneMesh, tuftMesh;
    static System.Random rng;

    public static void Build()
    {
        rng = new System.Random(2024);
        CreateMaterials();
        CreateMeshes();

        GameObject city = new GameObject("City");
        Transform root = city.transform;

        ReskinArena();
        BuildArenaDetails(root);
        BuildOuterStreets(root);
        BuildBuildings(root);
        BuildAtmosphere(root);
        BuildInteractive(root);   // Etapa 4
    }

    // =====================================================================
    // MATERIALES
    // =====================================================================

    static void CreateMaterials()
    {
        ProceduralTextures.TexSet asphalt = ProceduralTextures.Asphalt();
        ProceduralTextures.TexSet brick = ProceduralTextures.Brick();
        ProceduralTextures.TexSet sidewalk = ProceduralTextures.Sidewalk();
        ProceduralTextures.TexSet concrete = ProceduralTextures.Concrete();
        ProceduralTextures.TexSet wood = ProceduralTextures.WoodCrate();
        ProceduralTextures.TexSet metal = ProceduralTextures.MetalHazard();
        ProceduralTextures.TexSet facade = ProceduralTextures.Facade();
        ProceduralTextures.TexSet roof = ProceduralTextures.Roof();
        ProceduralTextures.TexSet grass = ProceduralTextures.Grass();
        ProceduralTextures.TexSet bark = ProceduralTextures.Bark();
        Texture2D leaf = ProceduralTextures.Leaf();

        asphaltMat = Lit("City_Asphalt", Color.white, asphalt, 0.15f, 1f);
        brickMat = Lit("City_Brick", Color.white, brick, 0.1f, 1f);
        sidewalkMat = Lit("City_Sidewalk", Color.white, sidewalk, 0.2f, 1f);
        concreteMat = Lit("City_Concrete", Color.white, concrete, 0.15f, 0.8f);
        crateMat = Lit("City_WoodCrate", Color.white, wood, 0.2f, 1f);
        metalMat = Lit("City_MetalHazard", Color.white, metal, 0.5f, 1f, metallic: 0.6f);
        roofMat = Lit("City_Roof", Color.white, roof, 0.05f, 1f);
        grassGroundMat = Lit("City_GrassGround", Color.white, grass, 0.05f, 1f);
        barkMat = Lit("City_Bark", Color.white, bark, 0.1f, 1f);

        facadeMats = new[]
        {
            Lit("City_Facade_Cream", new Color(0.95f, 0.88f, 0.72f), facade, 0.25f, 1f),
            Lit("City_Facade_Terracotta", new Color(0.85f, 0.55f, 0.42f), facade, 0.25f, 1f),
            Lit("City_Facade_Blue", new Color(0.6f, 0.7f, 0.82f), facade, 0.25f, 1f),
            Lit("City_Facade_Gray", new Color(0.7f, 0.7f, 0.7f), facade, 0.25f, 1f),
        };

        grassBladeMat = Plain("City_GrassBlade", new Color(0.24f, 0.45f, 0.12f), 0.05f);
        grassBladeMat2 = Plain("City_GrassBlade2", new Color(0.36f, 0.52f, 0.16f), 0.05f);
        foliageMats = new[]
        {
            Plain("City_Foliage_1", new Color(0.2f, 0.42f, 0.14f), 0.1f),
            Plain("City_Foliage_2", new Color(0.3f, 0.5f, 0.16f), 0.1f),
            Plain("City_Foliage_Autumn", new Color(0.72f, 0.42f, 0.12f), 0.1f),
            Plain("City_Foliage_Pine", new Color(0.12f, 0.3f, 0.16f), 0.1f),
        };
        lampMetalMat = Plain("City_LampMetal", new Color(0.12f, 0.13f, 0.14f), 0.55f, 0.7f);
        bulbMat = Plain("City_Bulb", new Color(1f, 0.95f, 0.85f), 0.8f);
        bulbMat.EnableKeyword("_EMISSION");
        bulbMat.SetColor("_EmissionColor", Color.black);
        bulbMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        glassMat = Plain("City_CarGlass", new Color(0.08f, 0.1f, 0.13f), 0.95f);
        tireMat = Plain("City_Tire", new Color(0.06f, 0.06f, 0.06f), 0.2f);
        paintLineMat = Plain("City_PaintLine", new Color(0.92f, 0.9f, 0.82f), 0.3f);
        curbMat = Plain("City_Curb", new Color(0.68f, 0.67f, 0.64f), 0.15f);
        benchWoodMat = Plain("City_BenchWood", new Color(0.45f, 0.28f, 0.15f), 0.25f);
        doorMat = Plain("City_Door", new Color(0.25f, 0.15f, 0.1f), 0.3f);
        flowerMat = Plain("City_Flower", new Color(0.95f, 0.85f, 0.25f), 0.2f);
        carPaintMats = new[]
        {
            Plain("City_Car_Red", new Color(0.6f, 0.08f, 0.07f), 0.8f, 0.3f),
            Plain("City_Car_Blue", new Color(0.1f, 0.22f, 0.5f), 0.8f, 0.3f),
            Plain("City_Car_White", new Color(0.85f, 0.85f, 0.85f), 0.8f, 0.3f),
            Plain("City_Car_Green", new Color(0.18f, 0.35f, 0.25f), 0.8f, 0.3f),
            Plain("City_Car_Yellow", new Color(0.85f, 0.65f, 0.1f), 0.8f, 0.3f),
        };
        awningMats = new[]
        {
            Plain("City_Awning_Red", new Color(0.6f, 0.12f, 0.1f), 0.2f),
            Plain("City_Awning_Green", new Color(0.12f, 0.4f, 0.22f), 0.2f),
            Plain("City_Awning_Blue", new Color(0.12f, 0.25f, 0.5f), 0.2f),
        };

        // Hojas que caen: partículas iluminadas con recorte alfa y doble cara.
        Shader particleLit = Shader.Find("Universal Render Pipeline/Particles/Lit");
        leafMat = GetOrCreate("City_Leaf", particleLit != null ? particleLit : LitShader());
        leafMat.SetTexture("_BaseMap", leaf);
        leafMat.mainTexture = leaf;
        leafMat.SetColor("_BaseColor", Color.white);
        if (leafMat.HasProperty("_AlphaClip")) leafMat.SetFloat("_AlphaClip", 1f);
        if (leafMat.HasProperty("_Cutoff")) leafMat.SetFloat("_Cutoff", 0.5f);
        if (leafMat.HasProperty("_Cull")) leafMat.SetFloat("_Cull", 0f);
        leafMat.EnableKeyword("_ALPHATEST_ON");
        leafMat.doubleSidedGI = true;
        EditorUtility.SetDirty(leafMat);

        AssetDatabase.SaveAssets();
    }

    static Shader LitShader()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        return s != null ? s : Shader.Find("Standard");
    }

    static Material GetOrCreate(string name, Shader shader)
    {
        string path = $"Assets/Materials/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader) mat.shader = shader;
        return mat;
    }

    /// <summary>Material URP Lit con textura procedural (color + normales + emisión opcional).</summary>
    static Material Lit(string name, Color tint, ProceduralTextures.TexSet set, float smoothness, float bump, float metallic = 0f)
    {
        Material mat = GetOrCreate(name, LitShader());
        mat.SetColor("_BaseColor", tint);
        mat.SetTexture("_BaseMap", set.albedo);
        mat.mainTexture = set.albedo;
        mat.SetTextureScale("_BaseMap", Vector2.one);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        if (set.normal != null)
        {
            mat.SetTexture("_BumpMap", set.normal);
            mat.SetFloat("_BumpScale", bump);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (set.emission != null)
        {
            // Las ventanas empiezan apagadas; DayNightCycle les sube el brillo de noche.
            mat.SetTexture("_EmissionMap", set.emission);
            mat.SetColor("_EmissionColor", Color.black);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Material de un solo color.</summary>
    static Material Plain(string name, Color color, float smoothness, float metallic = 0f)
    {
        Material mat = GetOrCreate(name, LitShader());
        mat.SetColor("_BaseColor", color);
        mat.SetTexture("_BaseMap", null);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // =====================================================================
    // MALLAS PROCEDURALES
    // =====================================================================

    /// <summary>
    /// Caja con UVs en metros para que la textura no se estire:
    /// Local01 = la textura cubre cada cara completa; LocalMeters = medido desde la esquina del objeto;
    /// WorldMeters = medido en coordenadas del mundo (sin costuras entre objetos).
    /// </summary>
    static Mesh BoxMesh(Vector3 meshSize, Vector3 uvSize, UV mode, float tile, Vector3 uvOrigin)
    {
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        Vector3[] faceNormals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        foreach (Vector3 n in faceNormals)
        {
            Vector3 up = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;
            Vector3 right = Vector3.Cross(up, -n);
            Vector3 c = n * 0.5f;
            Vector3[] corners =
            {
                c - right * 0.5f - up * 0.5f,
                c - right * 0.5f + up * 0.5f,
                c + right * 0.5f + up * 0.5f,
                c + right * 0.5f - up * 0.5f,
            };
            int start = verts.Count;
            foreach (Vector3 p in corners)
            {
                verts.Add(Vector3.Scale(p, meshSize));
                normals.Add(n);
                Vector2 uv;
                if (mode == UV.Local01)
                {
                    uv = new Vector2(Vector3.Dot(p, right) + 0.5f, Vector3.Dot(p, up) + 0.5f);
                }
                else
                {
                    Vector3 m = Vector3.Scale(p + Vector3.one * 0.5f, uvSize) + uvOrigin;
                    uv = new Vector2(Vector3.Dot(m, right), Vector3.Dot(m, up)) / tile;
                }
                uvs.Add(uv);
            }
            tris.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        Mesh mesh = new Mesh { name = "CityBox" };
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Bloque con malla de UVs correctos (opcionalmente con collider).</summary>
    static GameObject Block(Transform parent, string name, Vector3 center, Vector3 size, Material mat,
        UV mode = UV.LocalMeters, float tile = 1f, bool collider = false, float yaw = 0f, Vector3? uvOffset = null)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 origin = mode == UV.WorldMeters ? center - size * 0.5f : (uvOffset ?? Vector3.zero);
        go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, size, mode, tile, origin);
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider) go.AddComponent<BoxCollider>();
        return go;
    }

    /// <summary>Primitiva sin collider (para detalles).</summary>
    static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 localScale,
        Material mat, Quaternion? localRot = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot ?? Quaternion.identity;
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject MeshObject(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 localScale, Quaternion localRot)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static void CreateMeshes()
    {
        blobMeshes = new Mesh[4];
        for (int i = 0; i < blobMeshes.Length; i++) blobMeshes[i] = LowPolyBlob(100 + i);
        coneMesh = LowPolyCone(7);
        tuftMesh = GrassTuft(5);
    }

    /// <summary>Esfera low-poly deformada (icosaedro subdividido + ruido), con caras planas.</summary>
    static Mesh LowPolyBlob(int seed)
    {
        System.Random r = new System.Random(seed);
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        var v = new List<Vector3>
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
        };
        int[] f =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
        };
        // Subdivide una vez.
        var mid = new Dictionary<long, int>();
        int Mid(int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (mid.TryGetValue(key, out int idx)) return idx;
            v.Add((v[a] + v[b]) * 0.5f);
            mid[key] = v.Count - 1;
            return v.Count - 1;
        }
        var faces = new List<int>();
        for (int i = 0; i < f.Length; i += 3)
        {
            int a = f[i], b = f[i + 1], c = f[i + 2];
            int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
            faces.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
        }
        for (int i = 0; i < v.Count; i++)
            v[i] = v[i].normalized * (0.5f * (0.85f + 0.3f * (float)r.NextDouble()));

        // Vértices separados por triángulo = sombreado plano (estilo low-poly).
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i < faces.Count; i += 3)
        {
            verts.Add(v[faces[i]]); verts.Add(v[faces[i + 2]]); verts.Add(v[faces[i + 1]]);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }
        Mesh m = new Mesh { name = "LowPolyBlob" };
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    /// <summary>Cono low-poly (base en y=0, punta en y=1) para pinos.</summary>
    static Mesh LowPolyCone(int sides)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        Vector3 apex = Vector3.up;
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * 0.5f;
            Vector3 p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * 0.5f;
            int s = verts.Count;
            verts.Add(p1); verts.Add(p0); verts.Add(apex);          // lado
            tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
            s = verts.Count;
            verts.Add(p0); verts.Add(p1); verts.Add(Vector3.zero);  // base
            tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
        }
        Mesh m = new Mesh { name = "LowPolyCone" };
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    /// <summary>Mata de pasto: varias hojas triangulares de doble cara, con el pivote en la base.</summary>
    static Mesh GrassTuft(int blades)
    {
        System.Random r = new System.Random(55);
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int b = 0; b < blades; b++)
        {
            float yaw = (float)r.NextDouble() * 360f;
            float h = 0.3f + (float)r.NextDouble() * 0.25f;
            float w = 0.05f;
            Vector3 lean = new Vector3(((float)r.NextDouble() - 0.5f) * 0.2f, 0f, ((float)r.NextDouble() - 0.5f) * 0.2f);
            Vector3 off = new Vector3(((float)r.NextDouble() - 0.5f) * 0.12f, 0f, ((float)r.NextDouble() - 0.5f) * 0.12f);
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 a = off + q * new Vector3(-w, 0f, 0f);
            Vector3 c = off + q * new Vector3(w, 0f, 0f);
            Vector3 top = off + lean + Vector3.up * h;
            int s = verts.Count;
            // Frente y reverso para que se vea de ambos lados.
            verts.Add(a); verts.Add(top); verts.Add(c);
            verts.Add(c); verts.Add(top); verts.Add(a);
            tris.AddRange(new[] { s, s + 1, s + 2, s + 3, s + 4, s + 5 });
        }
        Mesh m = new Mesh { name = "GrassTuft" };
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    // =====================================================================
    // ARENA: nuevos materiales para lo que ya existía
    // =====================================================================

    static void ReskinArena()
    {
        GameObject map = GameObject.Find("Map");
        if (map == null) return;

        foreach (Transform t in map.transform)
        {
            string n = t.name;
            Material mat;
            UV mode;
            float tile;
            if (n == "Ground") { mat = asphaltMat; mode = UV.WorldMeters; tile = 6f; }
            else if (n.StartsWith("Wall") || n == "MidWall" || n.StartsWith("R_Cover")) { mat = brickMat; mode = UV.LocalMeters; tile = 1f; }
            else if (n.Contains("Crate") || n.Contains("VaultBox") || n == "Ramp") { mat = crateMat; mode = UV.Local01; tile = 1f; }
            else if (n.Contains("Mover")) { mat = metalMat; mode = UV.Local01; tile = 1f; }
            else if (n.Contains("Plat") || n.Contains("Ledge")) { mat = concreteMat; mode = UV.LocalMeters; tile = 3f; }
            else continue;

            MeshFilter mf = t.GetComponent<MeshFilter>();
            if (mf == null) continue;
            Vector3 scale = t.localScale;
            Vector3 origin = mode == UV.WorldMeters ? t.position - scale * 0.5f : Vector3.zero;
            mf.sharedMesh = BoxMesh(Vector3.one, scale, mode, tile, origin); // misma forma, UVs en metros
            t.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }

    // =====================================================================
    // ARENA: banquetas, faroles, árboles, pasto, autos y bancas
    // =====================================================================

    static void BuildArenaDetails(Transform root)
    {
        Transform parent = new GameObject("Arena_Details").transform;
        parent.SetParent(root, false);

        // Banquetas pegadas a los muros (solo visuales, 2 m de ancho).
        Block(parent, "Sidewalk_N", new Vector3(10f, 0.01f, 18f), new Vector3(58f, 0.02f, 2f), sidewalkMat, UV.WorldMeters, 2f);
        Block(parent, "Sidewalk_S", new Vector3(10f, 0.01f, -18f), new Vector3(58f, 0.02f, 2f), sidewalkMat, UV.WorldMeters, 2f);
        Block(parent, "Sidewalk_W", new Vector3(-18f, 0.01f, 0f), new Vector3(2f, 0.02f, 34f), sidewalkMat, UV.WorldMeters, 2f);
        Block(parent, "Sidewalk_E", new Vector3(38f, 0.01f, 0f), new Vector3(2f, 0.02f, 34f), sidewalkMat, UV.WorldMeters, 2f);

        // Paso peatonal cerca del inicio del jugador.
        for (int i = 0; i < 7; i++)
            Block(parent, $"Crosswalk_{i}", new Vector3(-3f + i * 1f, 0.006f, -10.5f), new Vector3(0.5f, 0.012f, 3f), paintLineMat);

        // Faroles dentro de la arena (con collider).
        Vector3[] lampPos =
        {
            new Vector3(-2f, 0f, 18.4f), new Vector3(14f, 0f, 18.4f), new Vector3(29f, 0f, 18.4f),
            new Vector3(-10f, 0f, -18.4f), new Vector3(4f, 0f, -18.4f),
            new Vector3(-18.4f, 0f, -2f), new Vector3(-18.4f, 0f, 12f),
            new Vector3(38.4f, 0f, -8f), new Vector3(38.4f, 0f, 6f),
        };
        for (int i = 0; i < lampPos.Length; i++)
        {
            Vector3 p = lampPos[i];
            Vector3 toCenter = new Vector3(10f - p.x, 0f, -p.z);
            Vector3 arm = Mathf.Abs(p.z) > 17f ? new Vector3(0f, 0f, -Mathf.Sign(p.z)) : new Vector3(Mathf.Sign(toCenter.x), 0f, 0f);
            StreetLampAt(parent, p, arm, collider: true, flicker: i == 2 || i == 6);
        }

        // Árboles con jardinera y pasto que reacciona al jugador.
        Vector3[] treePos =
        {
            new Vector3(-17.6f, 0f, -8f), new Vector3(-17.6f, 0f, 5f),
            new Vector3(-8f, 0f, 17.6f), new Vector3(8f, 0f, 17.6f), new Vector3(22f, 0f, 17.6f),
            new Vector3(-5f, 0f, -17.6f), new Vector3(12f, 0f, -17.6f), new Vector3(36f, 0f, -17.6f),
            new Vector3(37.6f, 0f, 1.5f), new Vector3(37.6f, 0f, -12f),
        };
        for (int i = 0; i < treePos.Length; i++)
        {
            GrassBed(parent, treePos[i], new Vector2(2.6f, 2.6f), 22, playerReacts: true);
            Tree(parent, treePos[i], collider: true, pine: i % 4 == 3);
        }

        // Jardín pequeño en la zona del jugador (pasto y arbustos para probar la vegetación).
        GrassBed(parent, new Vector3(-9f, 0f, -15.5f), new Vector2(5f, 3f), 45, playerReacts: true);
        Bush(parent, new Vector3(-10.5f, 0f, -15.8f), true);
        Bush(parent, new Vector3(-7.5f, 0f, -15.2f), true);

        // Bancas y botes de basura.
        Bench(parent, new Vector3(8f, 0f, -18.3f), 0f);
        Bench(parent, new Vector3(17f, 0f, 18.3f), 180f);
        TrashCan(parent, new Vector3(-12.5f, 0f, 18.4f));
        TrashCan(parent, new Vector3(16f, 0f, -18.4f));

        // Autos abandonados como cobertura (con collider).
        Car(parent, new Vector3(18f, 0f, -8f), 15f, collider: true);
        Car(parent, new Vector3(31f, 0f, 5f), 90f, collider: true);
    }

    // =====================================================================
    // AFUERA: calles, banquetas y faroles alrededor de la arena
    // =====================================================================

    static void BuildOuterStreets(Transform root)
    {
        Transform parent = new GameObject("Streets").transform;
        parent.SetParent(root, false);

        // Piso general (banqueta) un poco por debajo de la arena.
        Block(parent, "OuterGround", new Vector3(10f, -0.51f, 0f), new Vector3(220f, 1f, 180f), sidewalkMat, UV.WorldMeters, 2f);

        // Calles: anillo de 10 m de ancho a 3 m de los muros.
        Road(parent, "Road_N", new Vector3(10f, 0f, 28f), new Vector3(86f, 0.02f, 10f), alongX: true, innerSide: -1);
        Road(parent, "Road_S", new Vector3(10f, 0f, -28f), new Vector3(86f, 0.02f, 10f), alongX: true, innerSide: 1);
        Road(parent, "Road_W", new Vector3(-28f, 0f, 0f), new Vector3(10f, 0.02f, 46f), alongX: false, innerSide: 0);
        Road(parent, "Road_E", new Vector3(48f, 0f, 0f), new Vector3(10f, 0.02f, 46f), alongX: false, innerSide: 0);

        // Faroles afuera, en la banqueta junto al muro, iluminando la calle.
        float[] xs = { -16f, -3f, 10f, 23f, 36f };
        foreach (float x in xs)
        {
            StreetLampAt(parent, new Vector3(x, 0f, 21.6f), Vector3.forward, false, false);
            StreetLampAt(parent, new Vector3(x, 0f, -21.6f), Vector3.back, false, x == 23f);
        }
        float[] zs = { -12f, 0f, 12f };
        foreach (float z in zs)
        {
            StreetLampAt(parent, new Vector3(-21.6f, 0f, z), Vector3.left, false, false);
            StreetLampAt(parent, new Vector3(41.6f, 0f, z), Vector3.right, false, z == 0f);
        }

        // Árboles en la banqueta del otro lado de la calle.
        for (float x = -28f; x <= 48f; x += 10f)
        {
            OuterTree(parent, new Vector3(x, 0f, 34.6f));
            OuterTree(parent, new Vector3(x + 5f, 0f, -34.6f));
        }
        for (float z = -18f; z <= 18f; z += 12f)
        {
            OuterTree(parent, new Vector3(-34.6f, 0f, z));
            OuterTree(parent, new Vector3(54.6f, 0f, z + 6f));
        }

        // Autos estacionados en la calle.
        float[] carX = { -24f, -6f, 15f, 33f, 42f };
        for (int i = 0; i < carX.Length; i++)
        {
            Car(parent, new Vector3(carX[i], 0.01f, 31.5f), 90f + (i % 2) * 180f, false);
            if (i % 2 == 0) Car(parent, new Vector3(carX[i] + 7f, 0.01f, -31.5f), -90f, false);
        }
        Car(parent, new Vector3(-31.5f, 0.01f, 8f), 0f, false);
        Car(parent, new Vector3(51.5f, 0.01f, -10f), 180f, false);
    }

    static void Road(Transform parent, string name, Vector3 center, Vector3 size, bool alongX, int innerSide)
    {
        Block(parent, name, center, size, asphaltMat, UV.WorldMeters, 6f);

        // Línea central discontinua.
        float length = alongX ? size.x : size.z;
        for (float d = -length / 2f + 3f; d < length / 2f - 3f; d += 4f)
        {
            Vector3 p = center + (alongX ? new Vector3(d, 0.016f, 0f) : new Vector3(0f, 0.016f, d));
            Vector3 s = alongX ? new Vector3(2f, 0.012f, 0.15f) : new Vector3(0.15f, 0.012f, 2f);
            Block(parent, name + "_Dash", p, s, paintLineMat);
        }

        // Guarniciones (bordes de la banqueta).
        float half = (alongX ? size.z : size.x) / 2f;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 p = center + (alongX ? new Vector3(0f, 0.065f, side * half) : new Vector3(side * half, 0.065f, 0f));
            Vector3 s = alongX ? new Vector3(size.x, 0.15f, 0.25f) : new Vector3(0.25f, 0.15f, size.z);
            // La guarnición del lado de la arena se corta en las esquinas para no tapar los cruces.
            if (alongX && side == innerSide) s.x -= 20f;
            Block(parent, name + "_Curb", p, s, curbMat);
        }
    }

    // =====================================================================
    // EDIFICIOS
    // =====================================================================

    static void BuildBuildings(Transform root)
    {
        Transform parent = new GameObject("Buildings").transform;
        parent.SetParent(root, false);

        // Primera fila (detallada): frente a 16 m de los muros, mirando hacia la arena.
        BuildingRow(parent, new Vector3(-51f, 0f, 36f), Vector3.right, Vector3.forward, 122f, true, 3, 10);
        BuildingRow(parent, new Vector3(-51f, 0f, -36f), Vector3.right, Vector3.back, 122f, true, 3, 10);
        BuildingRow(parent, new Vector3(-36f, 0f, -36f), Vector3.forward, Vector3.left, 72f, true, 3, 10);
        BuildingRow(parent, new Vector3(56f, 0f, -36f), Vector3.forward, Vector3.right, 72f, true, 3, 10);

        // Segunda fila (silueta de ciudad al fondo, más alta y sin detalles).
        BuildingRow(parent, new Vector3(-80f, 0f, 58f), Vector3.right, Vector3.forward, 180f, false, 8, 16);
        BuildingRow(parent, new Vector3(-80f, 0f, -58f), Vector3.right, Vector3.back, 180f, false, 8, 16);
        BuildingRow(parent, new Vector3(-58f, 0f, -58f), Vector3.forward, Vector3.left, 116f, false, 8, 16);
        BuildingRow(parent, new Vector3(78f, 0f, -58f), Vector3.forward, Vector3.right, 116f, false, 8, 16);
    }

    /// <summary>
    /// Fila de edificios. start = esquina inicial del frente, along = dirección de la fila,
    /// outward = hacia atrás (lejos de la arena). minFloors/maxFloors en pisos de 3 m.
    /// </summary>
    static void BuildingRow(Transform parent, Vector3 start, Vector3 along, Vector3 outward, float length,
        bool detailed, int minFloors, int maxFloors)
    {
        float t = 0f;
        while (t < length - 5f)
        {
            float width = 3f * Range(2, 6);
            width = Mathf.Min(width, Mathf.Max(6f, Mathf.Floor((length - t) / 3f) * 3f));
            float height = 3f * Range(minFloors, maxFloors + 1);
            float depth = 3f * Range(3, 6);
            Vector3 center = start + along * (t + width / 2f) + outward * (depth / 2f) + Vector3.up * (height / 2f);
            bool alongX = Mathf.Abs(along.x) > 0.5f;
            Vector3 size = alongX ? new Vector3(width, height, depth) : new Vector3(depth, height, width);

            Material facade = facadeMats[rng.Next(facadeMats.Length)];
            // Desplaza la textura por ventanas completas para que cada edificio tenga otras ventanas encendidas.
            Vector3 uvOffset = new Vector3(3f * rng.Next(4), 3f * rng.Next(4), 3f * rng.Next(4));
            GameObject b = Block(parent, "Building", center, size, facade, UV.LocalMeters, 12f, false, 0f, uvOffset);

            // Azotea con pretil.
            Block(b.transform, "Roof", center + Vector3.up * (height / 2f + 0.2f),
                new Vector3(size.x + 0.3f, 0.6f, size.z + 0.3f), roofMat, UV.LocalMeters, 4f);

            if (detailed)
            {
                Vector3 front = center - outward * (depth / 2f) + Vector3.down * (height / 2f);
                // Puerta.
                Block(b.transform, "Door", front + Vector3.up * 1.2f - outward * 0.05f,
                    alongX ? new Vector3(1.4f, 2.4f, 0.12f) : new Vector3(0.12f, 2.4f, 1.4f), doorMat);
                // Toldo de tienda en algunos.
                if (rng.NextDouble() < 0.55)
                {
                    GameObject awning = Block(b.transform, "Awning", front + Vector3.up * 3.1f - outward * 0.6f,
                        alongX ? new Vector3(width * 0.7f, 0.08f, 1.2f) : new Vector3(1.2f, 0.08f, width * 0.7f),
                        awningMats[rng.Next(awningMats.Length)]);
                    Vector3 tiltAxis = Vector3.Cross(Vector3.up, -outward);
                    awning.transform.rotation = Quaternion.AngleAxis(14f, tiltAxis); // el borde exterior baja
                }
                // Equipo en la azotea.
                Vector3 top = center + Vector3.up * (height / 2f + 0.5f);
                int ac = Range(1, 4);
                for (int i = 0; i < ac; i++)
                {
                    Vector3 off = new Vector3(Rand(-0.3f, 0.3f) * size.x, 0.4f, Rand(-0.3f, 0.3f) * size.z);
                    Block(b.transform, "AC", top + off, new Vector3(1.2f, 0.8f, 1.2f), lampMetalMat);
                }
                if (rng.NextDouble() < 0.35)
                {
                    GameObject tank = new GameObject("WaterTank");
                    tank.transform.SetParent(b.transform, false);
                    tank.transform.position = top + new Vector3(Rand(-0.25f, 0.25f) * size.x, 0f, Rand(-0.25f, 0.25f) * size.z);
                    Prim(PrimitiveType.Cylinder, tank.transform, "Tank", new Vector3(0f, 2.1f, 0f), new Vector3(1.8f, 0.9f, 1.8f), benchWoodMat);
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k * Mathf.PI / 2f + Mathf.PI / 4f;
                        Prim(PrimitiveType.Cube, tank.transform, "Leg", new Vector3(Mathf.Cos(a) * 0.7f, 0.6f, Mathf.Sin(a) * 0.7f),
                            new Vector3(0.1f, 1.2f, 0.1f), lampMetalMat);
                    }
                }
            }

            t += width + (rng.NextDouble() < 0.2 ? 2f : 0f); // a veces deja un callejón
        }
    }

    // =====================================================================
    // PROPS
    // =====================================================================

    static void StreetLampAt(Transform parent, Vector3 basePos, Vector3 armDir, bool collider, bool flicker)
    {
        GameObject root = new GameObject("StreetLamp");
        root.transform.SetParent(parent, false);
        root.transform.position = basePos;

        Prim(PrimitiveType.Cylinder, root.transform, "Base", new Vector3(0f, 0.25f, 0f), new Vector3(0.32f, 0.25f, 0.32f), lampMetalMat);
        Prim(PrimitiveType.Cylinder, root.transform, "Pole", new Vector3(0f, 2.6f, 0f), new Vector3(0.14f, 2.6f, 0.14f), lampMetalMat);

        Transform pivot = new GameObject("Arm").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0f, 5.1f, 0f);
        pivot.rotation = Quaternion.LookRotation(armDir.normalized);
        Prim(PrimitiveType.Cube, pivot, "ArmBar", new Vector3(0f, 0f, 0.65f), new Vector3(0.08f, 0.08f, 1.3f), lampMetalMat);
        Prim(PrimitiveType.Cube, pivot, "Head", new Vector3(0f, -0.05f, 1.35f), new Vector3(0.32f, 0.14f, 0.6f), lampMetalMat);
        GameObject bulb = Prim(PrimitiveType.Cube, pivot, "Bulb", new Vector3(0f, -0.13f, 1.35f), new Vector3(0.24f, 0.03f, 0.45f), bulbMat);
        bulb.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        Light light = new GameObject("Light").AddComponent<Light>();
        light.transform.SetParent(pivot, false);
        light.transform.localPosition = new Vector3(0f, -0.25f, 1.35f);
        light.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        light.type = LightType.Spot;
        light.spotAngle = 115f;
        light.innerSpotAngle = 60f;
        light.range = 13f;
        light.shadows = LightShadows.None;
        light.enabled = false;

        StreetLamp lamp = root.AddComponent<StreetLamp>();
        lamp.lampLight = light;
        lamp.bulb = bulb.GetComponent<Renderer>();
        lamp.flicker = flicker;

        if (collider)
        {
            CapsuleCollider cc = root.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, 2.6f, 0f);
            cc.height = 5.2f;
            cc.radius = 0.15f;
        }
    }

    static void Tree(Transform parent, Vector3 pos, bool collider, bool pine)
    {
        GameObject root = new GameObject(pine ? "Tree_Pine" : "Tree");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, Rand(0f, 360f), 0f);
        float s = Rand(0.85f, 1.2f);

        float trunkH = (pine ? 2f : 3f) * s;
        Prim(PrimitiveType.Cylinder, root.transform, "Trunk", new Vector3(0f, trunkH / 2f, 0f),
            new Vector3(0.32f * s, trunkH / 2f, 0.32f * s), barkMat);

        // La copa está en un pivote para que se mueva con el viento.
        Transform canopy = new GameObject("Canopy").transform;
        canopy.SetParent(root.transform, false);
        canopy.localPosition = new Vector3(0f, trunkH * 0.7f, 0f);
        WindSway sway = canopy.gameObject.AddComponent<WindSway>();
        sway.amplitude = 2.5f;
        sway.frequency = 0.9f;

        if (pine)
        {
            Material m = foliageMats[3];
            for (int i = 0; i < 3; i++)
            {
                float w = (2.6f - i * 0.6f) * s;
                MeshObject(canopy, "Cone", coneMesh, m, new Vector3(0f, (0.2f + i * 1.1f) * s, 0f),
                    new Vector3(w, 2f * s, w), Quaternion.Euler(0f, i * 25f, 0f));
            }
        }
        else
        {
            Material m = foliageMats[rng.Next(3)];
            MeshObject(canopy, "Leaves", blobMeshes[rng.Next(4)], m, new Vector3(0f, 1.3f * s, 0f),
                new Vector3(3.2f, 2.6f, 3.2f) * s, Quaternion.Euler(0f, Rand(0f, 360f), 0f));
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f + Rand(0f, 1f);
                MeshObject(canopy, "Leaves", blobMeshes[rng.Next(4)], m,
                    new Vector3(Mathf.Cos(a) * 1.1f, Rand(0.8f, 1.8f), Mathf.Sin(a) * 1.1f) * s,
                    Vector3.one * Rand(1.5f, 2.1f) * s, Quaternion.Euler(Rand(0f, 360f), Rand(0f, 360f), 0f));
            }
        }

        if (collider)
        {
            CapsuleCollider cc = root.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, trunkH / 2f, 0f);
            cc.height = trunkH;
            cc.radius = 0.25f * s;
        }
    }

    static void OuterTree(Transform parent, Vector3 pos)
    {
        GrassBed(parent, pos, new Vector2(1.4f, 1.4f), 6, playerReacts: false);
        Tree(parent, pos, false, rng.NextDouble() < 0.2);
    }

    /// <summary>Jardinera con pasto (cada mata se mueve con el viento y se dobla al pasar el jugador).</summary>
    static void GrassBed(Transform parent, Vector3 center, Vector2 size, int tufts, bool playerReacts)
    {
        GameObject bed = Block(parent, "GrassBed", center + Vector3.up * 0.015f, new Vector3(size.x, 0.03f, size.y),
            grassGroundMat, UV.WorldMeters, 3f);
        // Borde de la jardinera.
        float h = 0.12f;
        Block(bed.transform, "Edge", center + new Vector3(0f, h / 2f, size.y / 2f), new Vector3(size.x + 0.15f, h, 0.15f), curbMat);
        Block(bed.transform, "Edge", center + new Vector3(0f, h / 2f, -size.y / 2f), new Vector3(size.x + 0.15f, h, 0.15f), curbMat);
        Block(bed.transform, "Edge", center + new Vector3(size.x / 2f, h / 2f, 0f), new Vector3(0.15f, h, size.y), curbMat);
        Block(bed.transform, "Edge", center + new Vector3(-size.x / 2f, h / 2f, 0f), new Vector3(0.15f, h, size.y), curbMat);

        for (int i = 0; i < tufts; i++)
        {
            Vector3 p = center + new Vector3(Rand(-0.45f, 0.45f) * size.x, 0.03f, Rand(-0.45f, 0.45f) * size.y);
            if (Mathf.Abs(p.x - center.x) < 0.35f && Mathf.Abs(p.z - center.z) < 0.35f) continue; // deja espacio al tronco
            GameObject tuft = MeshObject(bed.transform, "GrassTuft", tuftMesh, rng.NextDouble() < 0.5 ? grassBladeMat : grassBladeMat2,
                Vector3.zero, Vector3.one * Rand(0.8f, 1.5f), Quaternion.Euler(0f, Rand(0f, 360f), 0f));
            tuft.transform.position = p;
            tuft.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (rng.NextDouble() < 0.15)
                Prim(PrimitiveType.Sphere, tuft.transform, "Flower", new Vector3(0f, 0.45f, 0f), Vector3.one * 0.07f, flowerMat);

            WindSway sway = tuft.AddComponent<WindSway>();
            sway.amplitude = 7f;
            sway.frequency = Rand(1.4f, 2.2f);
            if (playerReacts)
            {
                sway.bendRadius = 1.4f;
                sway.bendAngle = 45f;
            }
        }
    }

    static void Bush(Transform parent, Vector3 pos, bool playerReacts)
    {
        GameObject bush = MeshObject(parent, "Bush", blobMeshes[rng.Next(4)], foliageMats[rng.Next(2)],
            pos, new Vector3(1.3f, 0.9f, 1.3f), Quaternion.Euler(0f, Rand(0f, 360f), 0f));
        // La malla está centrada; se sube para que la base toque el piso.
        bush.transform.position = pos + Vector3.up * 0.3f;
        WindSway sway = bush.AddComponent<WindSway>();
        sway.amplitude = 3f;
        sway.frequency = 1.2f;
        if (playerReacts)
        {
            sway.bendRadius = 1.6f;
            sway.bendAngle = 18f;
        }
    }

    static void Car(Transform parent, Vector3 pos, float yaw, bool collider)
    {
        GameObject root = new GameObject("Car");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Material paint = carPaintMats[rng.Next(carPaintMats.Length)];

        Prim(PrimitiveType.Cube, root.transform, "Body", new Vector3(0f, 0.6f, 0f), new Vector3(1.8f, 0.6f, 4.2f), paint);
        Prim(PrimitiveType.Cube, root.transform, "Cabin", new Vector3(0f, 1.12f, -0.25f), new Vector3(1.6f, 0.5f, 2.2f), glassMat);
        Prim(PrimitiveType.Cube, root.transform, "Roof", new Vector3(0f, 1.39f, -0.25f), new Vector3(1.62f, 0.06f, 2.0f), paint);
        Prim(PrimitiveType.Cube, root.transform, "Bumper_F", new Vector3(0f, 0.4f, 2.12f), new Vector3(1.85f, 0.18f, 0.12f), lampMetalMat);
        Prim(PrimitiveType.Cube, root.transform, "Bumper_B", new Vector3(0f, 0.4f, -2.12f), new Vector3(1.85f, 0.18f, 0.12f), lampMetalMat);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Prim(PrimitiveType.Cylinder, root.transform, "Wheel", new Vector3(x * 0.86f, 0.35f, z * 1.35f),
                    new Vector3(0.7f, 0.12f, 0.7f), tireMat, Quaternion.Euler(0f, 0f, 90f));

        if (collider)
        {
            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.72f, 0f);
            bc.size = new Vector3(1.85f, 1.44f, 4.3f);
        }
    }

    static void Bench(Transform parent, Vector3 pos, float yaw)
    {
        GameObject root = new GameObject("Bench");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        for (int i = 0; i < 3; i++)
            Prim(PrimitiveType.Cube, root.transform, "Seat", new Vector3(0f, 0.45f, -0.15f + i * 0.15f), new Vector3(1.8f, 0.05f, 0.12f), benchWoodMat);
        Prim(PrimitiveType.Cube, root.transform, "Back", new Vector3(0f, 0.75f, -0.24f), new Vector3(1.8f, 0.3f, 0.05f), benchWoodMat);
        Prim(PrimitiveType.Cube, root.transform, "LegL", new Vector3(-0.8f, 0.22f, 0f), new Vector3(0.06f, 0.45f, 0.45f), lampMetalMat);
        Prim(PrimitiveType.Cube, root.transform, "LegR", new Vector3(0.8f, 0.22f, 0f), new Vector3(0.06f, 0.45f, 0.45f), lampMetalMat);
        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.45f, -0.05f);
        bc.size = new Vector3(1.8f, 0.9f, 0.5f);
    }

    static void TrashCan(Transform parent, Vector3 pos)
    {
        GameObject root = new GameObject("TrashCan");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        Prim(PrimitiveType.Cylinder, root.transform, "Can", new Vector3(0f, 0.45f, 0f), new Vector3(0.55f, 0.45f, 0.55f), foliageMats[3]);
        Prim(PrimitiveType.Cylinder, root.transform, "Lid", new Vector3(0f, 0.92f, 0f), new Vector3(0.6f, 0.03f, 0.6f), lampMetalMat);
        CapsuleCollider cc = root.AddComponent<CapsuleCollider>();
        cc.center = new Vector3(0f, 0.45f, 0f);
        cc.height = 0.9f;
        cc.radius = 0.28f;
    }

    // =====================================================================
    // ATMÓSFERA: cielo, día/noche, viento, hojas y post-procesado
    // =====================================================================

    static void BuildAtmosphere(Transform root)
    {
        // ---- Cielo procedural ----
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            Material sky = GetOrCreate("City_Sky", skyShader);
            sky.SetFloat("_SunSize", 0.04f);
            sky.SetFloat("_AtmosphereThickness", 1f);
            sky.SetColor("_SkyTint", new Color(0.5f, 0.55f, 0.65f));
            sky.SetColor("_GroundColor", new Color(0.3f, 0.3f, 0.32f));
            sky.SetFloat("_Exposure", 1.2f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.01f;
        RenderSettings.ambientMode = AmbientMode.Trilight;

        // ---- Sol + ciclo de día/noche ----
        GameObject sunGo = GameObject.Find("Directional Light");
        Light sun = sunGo != null ? sunGo.GetComponent<Light>() : null;
        if (sun != null)
        {
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
        }
        GameObject cycleGo = new GameObject("DayNightCycle");
        cycleGo.transform.SetParent(root, false);
        DayNightCycle cycle = cycleGo.AddComponent<DayNightCycle>();
        cycle.sun = sun;
        cycle.nightEmissiveMaterials = facadeMats;
        cycle.clockText = MakeClockText();

        // ---- Viento ----
        GameObject windGo = new GameObject("Wind");
        windGo.transform.SetParent(root, false);
        WindZone zone = windGo.AddComponent<WindZone>();
        zone.mode = WindZoneMode.Directional;
        WindController wind = windGo.AddComponent<WindController>();
        wind.windZone = zone;

        // ---- Hojas que caen (empujadas por el viento) ----
        GameObject leavesGo = new GameObject("FallingLeaves");
        leavesGo.transform.SetParent(root, false);
        leavesGo.transform.position = new Vector3(10f, 13f, 0f);
        ParticleSystem ps = leavesGo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 10f;
        main.startLifetime = 14f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.42f, 0.1f), new Color(0.95f, 0.8f, 0.25f));
        main.gravityModifier = 0.03f;
        main.maxParticles = 400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 16f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(80f, 2f, 60f);
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.separateAxes = true;
        rot.x = new ParticleSystem.MinMaxCurve(-3f, 3f);
        rot.y = new ParticleSystem.MinMaxCurve(-2f, 2f);
        rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 0.4f;
        var forces = ps.externalForces;
        forces.enabled = true;
        forces.multiplier = 0.6f;
        var col = ps.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.World;
        col.dampen = 1f;
        col.bounce = 0f;
        col.lifetimeLoss = 0f;
        var psr = leavesGo.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Mesh;
        psr.mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        psr.alignment = ParticleSystemRenderSpace.World;
        psr.sharedMaterial = leafMat;
        psr.shadowCastingMode = ShadowCastingMode.Off;
        ps.Play();

        // ---- Post-procesado (tonemapping, bloom, color) ----
        const string profilePath = "Assets/Settings/CityPostFX.asset";
        AssetDatabase.DeleteAsset(profilePath);
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, profilePath);

        Tonemapping tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);
        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(0.9f);
        bloom.scatter.Override(0.7f);
        ColorAdjustments color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.15f);
        color.contrast.Override(12f);
        color.saturation.Override(8f);
        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.22f);
        foreach (VolumeComponent component in profile.components)
            AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();

        GameObject volumeGo = new GameObject("PostProcessVolume");
        volumeGo.transform.SetParent(root, false);
        Volume volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;

        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camGo = GameObject.Find("Main Camera");
            if (camGo != null) cam = camGo.GetComponent<Camera>();
        }
        if (cam != null)
        {
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.farClipPlane = 400f;
        }
    }

    static Text MakeClockText()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;
        GameObject go = new GameObject("ClockText", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(canvas.transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-30f, -70f);
        rt.sizeDelta = new Vector2(600f, 40f);
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 24;
        text.alignment = TextAnchor.UpperRight;
        text.color = new Color(1f, 1f, 1f, 0.9f);
        text.raycastTarget = false;
        go.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.7f);
        return text;
    }

    // =====================================================================

    static int Range(int min, int maxExclusive) => rng.Next(min, maxExclusive);
    static float Rand(float min, float max) => min + (float)rng.NextDouble() * (max - min);
}
