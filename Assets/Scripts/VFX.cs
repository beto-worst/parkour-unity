using UnityEngine;

/// <summary>
/// Spawns simple one-shot particle bursts, fully configured in code (no prefabs needed).
/// </summary>
public static class VFX
{
    public static void CoinBurst(Vector3 position)
    {
        Burst(position, new Color(1f, 0.85f, 0.2f), count: 20, speed: 3.5f, size: 0.12f, life: 0.5f);
    }

    public static void DeathBurst(Vector3 position)
    {
        Burst(position, new Color(0.85f, 0.1f, 0.1f), count: 45, speed: 6f, size: 0.2f, life: 1.1f);
    }

    public static void MuzzleFlash(Vector3 position)
    {
        Burst(position, new Color(1f, 0.8f, 0.3f), count: 8, speed: 2.5f, size: 0.1f, life: 0.08f, gravity: 0f);
    }

    public static void HitSpark(Vector3 position)
    {
        Burst(position, new Color(1f, 0.9f, 0.6f), count: 10, speed: 3f, size: 0.06f, life: 0.25f);
    }

    public static void BloodHit(Vector3 position)
    {
        Burst(position, new Color(0.35f, 0.6f, 0.2f), count: 14, speed: 3f, size: 0.1f, life: 0.4f);
    }

    public static void ZombieDeath(Vector3 position)
    {
        Burst(position, new Color(0.3f, 0.6f, 0.25f), count: 50, speed: 5f, size: 0.2f, life: 1f);
    }

    public static void MissionComplete(Vector3 position)
    {
        Burst(position, new Color(0.3f, 1f, 0.4f), count: 80, speed: 6f, size: 0.18f, life: 1.4f, gravity: 0.3f);
    }

    public static void HealBurst(Vector3 position)
    {
        Burst(position, new Color(0.3f, 1f, 0.4f), count: 30, speed: 2.5f, size: 0.12f, life: 0.7f, gravity: -0.4f);
    }

    /// <summary>Humito que sale de la pistola después del disparo.</summary>
    public static void GunSmoke(Vector3 position)
    {
        Smoke(position, count: 6, radius: 0.03f, speed: 0.4f, size: 0.12f, endSize: 0.45f, life: 0.6f,
            color: new Color(0.85f, 0.85f, 0.85f, 0.45f), rise: -0.15f, flat: false);
    }

    /// <summary>Nube de polvo en el piso cuando el jugador cae. strength va de 0 a 1.</summary>
    public static void LandingDust(Vector3 position, float strength)
    {
        strength = Mathf.Clamp01(strength);
        Smoke(position + Vector3.up * 0.08f,
            count: Mathf.RoundToInt(Mathf.Lerp(14, 34, strength)),
            radius: 0.35f, speed: Mathf.Lerp(1.8f, 3.6f, strength),
            size: 0.35f, endSize: Mathf.Lerp(0.9f, 1.6f, strength), life: 0.9f,
            color: new Color(0.72f, 0.68f, 0.62f, 0.6f), rise: -0.05f, flat: true);
    }

    /// <summary>Partículas grandes y suaves que crecen y se desvanecen (humo/polvo).</summary>
    static void Smoke(Vector3 position, int count, float radius, float speed, float size, float endSize,
        float life, Color color, float rise, bool flat)
    {
        GameObject go = new GameObject("VFX_Smoke");
        go.transform.position = position;
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = color;
        main.gravityModifier = rise;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        if (flat)
        {
            // Anillo en el piso que sale hacia los lados.
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.rotation = new Vector3(90f, 0f, 0f);
            shape.radius = radius;
            shape.radiusThickness = 1f;
        }
        else
        {
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
        }

        // Frena con el tiempo para que la nube se quede flotando.
        ParticleSystem.LimitVelocityOverLifetimeModule limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.dampen = 0.15f;
        limit.limit = 0.2f;

        // Crece mientras vive.
        ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, endSize / size));

        // Se desvanece al final.
        ParticleSystem.ColorOverLifetimeModule colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
        colorOverLife.color = g;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetSmokeMaterial();

        ps.Emit(count);
        ps.Play();
        Object.Destroy(go, life + 0.5f);
    }

    static Material smokeMaterial;

    /// <summary>Material transparente con una textura redonda y suave (generada por código).</summary>
    static Material GetSmokeMaterial()
    {
        if (smokeMaterial != null) return smokeMaterial;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        smokeMaterial = new Material(shader);
        if (smokeMaterial.HasProperty("_BaseMap")) smokeMaterial.SetTexture("_BaseMap", tex);
        smokeMaterial.mainTexture = tex;
        if (smokeMaterial.HasProperty("_Surface"))
        {
            // Modo transparente en URP.
            smokeMaterial.SetFloat("_Surface", 1f);
            smokeMaterial.SetFloat("_Blend", 0f);
            smokeMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            smokeMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            smokeMaterial.SetFloat("_ZWrite", 0f);
            smokeMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            smokeMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        return smokeMaterial;
    }

    public static void WoodSplinters(Vector3 position, int count)
    {
        Burst(position, new Color(0.55f, 0.38f, 0.2f), count, speed: 4.5f, size: 0.07f, life: 0.7f, gravity: 1.2f);
    }

    public static void MetalSparks(Vector3 position)
    {
        Burst(position, new Color(1f, 0.85f, 0.4f), count: 18, speed: 6f, size: 0.04f, life: 0.35f, gravity: 1.2f);
    }

    /// <summary>Explosión: fuego, chispas, humo, polvo en el piso y un destello de luz.</summary>
    public static void Explosion(Vector3 position)
    {
        Burst(position, new Color(1f, 0.45f, 0.08f), count: 70, speed: 9f, size: 0.35f, life: 0.5f, gravity: -0.2f);
        Burst(position, new Color(1f, 0.85f, 0.3f), count: 35, speed: 5f, size: 0.45f, life: 0.3f, gravity: 0f);
        Burst(position, new Color(1f, 0.7f, 0.3f), count: 40, speed: 12f, size: 0.05f, life: 0.8f, gravity: 1f);
        Smoke(position, count: 22, radius: 0.8f, speed: 3f, size: 1.2f, endSize: 4f, life: 2.8f,
            color: new Color(0.18f, 0.17f, 0.16f, 0.75f), rise: -0.12f, flat: false);
        LandingDust(new Vector3(position.x, 0f, position.z), 1f);

        GameObject lightGo = new GameObject("VFX_ExplosionLight");
        lightGo.transform.position = position + Vector3.up * 0.5f;
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.6f, 0.25f);
        light.range = 14f;
        light.intensity = 30f;
        light.shadows = LightShadows.None;
        lightGo.AddComponent<FadeLight>().duration = 0.35f;
    }

    /// <summary>Apaga una luz poco a poco y la destruye.</summary>
    class FadeLight : MonoBehaviour
    {
        public float duration = 0.3f;
        Light lightRef;
        float start, startIntensity;

        void Start()
        {
            lightRef = GetComponent<Light>();
            start = Time.time;
            startIntensity = lightRef.intensity;
        }

        void Update()
        {
            float t = (Time.time - start) / duration;
            if (t >= 1f) { Destroy(gameObject); return; }
            lightRef.intensity = startIntensity * (1f - t) * (1f - t);
        }
    }

    public static void AmmoBurst(Vector3 position)
    {
        Burst(position, new Color(1f, 0.85f, 0.2f), count: 25, speed: 2.5f, size: 0.1f, life: 0.6f, gravity: -0.3f);
    }

    /// <summary>Línea rápida que muestra el recorrido de la bala.</summary>
    public static void Tracer(Vector3 from, Vector3 to)
    {
        GameObject go = new GameObject("VFX_Tracer");
        LineRenderer line = go.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.startWidth = 0.04f;
        line.endWidth = 0.015f;
        line.useWorldSpace = true;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.material = GetParticleMaterial(new Color(1f, 0.9f, 0.5f));
        Object.Destroy(go, 0.05f);
    }

    static void Burst(Vector3 position, Color color, int count, float speed, float size, float life, float gravity = 0.6f)
    {
        GameObject go = new GameObject("VFX_Burst");
        go.transform.position = position;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = life;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = color;
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetParticleMaterial(color);

        ps.Emit(count);
        ps.Play();
        Object.Destroy(go, life + 0.5f);
    }

    static Material particleMaterialTemplate;

    static Material GetParticleMaterial(Color color)
    {
        if (particleMaterialTemplate == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            particleMaterialTemplate = new Material(shader);
        }
        Material mat = new Material(particleMaterialTemplate);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        return mat;
    }
}
