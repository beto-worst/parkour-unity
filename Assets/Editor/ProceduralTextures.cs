using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Genera texturas procedurales (sin imágenes externas): ruido, ladrillos, asfalto,
/// banqueta, madera, metal, fachadas con ventanas, pasto, corteza y hojas.
/// Cada una crea su albedo (color) y su mapa de normales a partir de un mapa de alturas.
/// Se guardan como PNG en Assets/Textures/Generated.
/// </summary>
public static class ProceduralTextures
{
    public const string Folder = "Assets/Textures/Generated";

    public struct TexSet
    {
        public Texture2D albedo;
        public Texture2D normal;
        public Texture2D emission;
    }

    // ===================== RUIDO =====================

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777215f;
        }
    }

    static int Wrap(int a, int p) => ((a % p) + p) % p;

    /// <summary>Ruido de valor que se repite sin costuras (periodo px, py).</summary>
    static float ValueNoise(float x, float y, int px, int py, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int xa = Wrap(x0, px), xb = Wrap(x0 + 1, px);
        int ya = Wrap(y0, py), yb = Wrap(y0 + 1, py);
        float a = Hash(xa, ya, seed), b = Hash(xb, ya, seed);
        float c = Hash(xa, yb, seed), d = Hash(xb, yb, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    /// <summary>Ruido fractal (varias capas). u, v van de 0 a 1.</summary>
    static float Fbm(float u, float v, int freqX, int freqY, int octaves, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        int fx = freqX, fy = freqY;
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * ValueNoise(u * fx, v * fy, fx, fy, seed + o * 31);
            norm += amp;
            amp *= 0.5f;
            fx *= 2;
            fy *= 2;
        }
        return sum / norm;
    }

    static float Fbm(float u, float v, int freq, int octaves, int seed) => Fbm(u, v, freq, freq, octaves, seed);

    // ===================== GUARDAR =====================

    static Texture2D Save(string name, Color[] pixels, int size, bool isNormal, bool alpha = false)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Textures", "Generated");

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        string path = $"{Folder}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.mipmapEnabled = true;
        importer.anisoLevel = 4;
        importer.alphaIsTransparency = alpha;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Texture2D NormalFromHeight(string name, float[] h, int size, float strength)
    {
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float l = h[y * size + Wrap(x - 1, size)], r = h[y * size + Wrap(x + 1, size)];
                float d = h[Wrap(y - 1, size) * size + x], u = h[Wrap(y + 1, size) * size + x];
                Vector3 n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        }
        return Save(name + "_N", px, size, true);
    }

    static Color Gray(float v) => new Color(v, v, v, 1f);

    // ===================== TEXTURAS =====================

    /// <summary>Asfalto con piedritas, parches y grietas. Repite cada ~6 m.</summary>
    public static TexSet Asphalt()
    {
        const int S = 512;
        Color[] c = new Color[S * S];
        float[] h = new float[S * S];
        float[] crack = new float[S * S];

        // Grietas: caminatas aleatorias.
        System.Random rng = new System.Random(7);
        for (int k = 0; k < 7; k++)
        {
            float x = rng.Next(S), y = rng.Next(S);
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            int len = 80 + rng.Next(160);
            for (int i = 0; i < len; i++)
            {
                ang += ((float)rng.NextDouble() - 0.5f) * 0.9f;
                x += Mathf.Cos(ang);
                y += Mathf.Sin(ang);
                int ix = Wrap((int)x, S), iy = Wrap((int)y, S);
                crack[iy * S + ix] = 1f;
                crack[iy * S + Wrap(ix + 1, S)] = Mathf.Max(crack[iy * S + Wrap(ix + 1, S)], 0.5f);
            }
        }

        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                int i = y * S + x;
                float n = Fbm(u, v, 8, 5, 11);
                float patch = Fbm(u, v, 3, 3, 23) > 0.62f ? -0.035f : 0f;
                float speck = Hash(x, y, 5) > 0.975f ? 0.1f + Hash(x, y, 6) * 0.08f : 0f;
                float val = 0.17f + n * 0.09f + speck + patch - crack[i] * 0.09f;
                c[i] = new Color(val, val, val * 1.04f, 1f);
                h[i] = n * 0.4f + speck * 3f - crack[i] * 0.8f;
            }

        return new TexSet { albedo = Save("Asphalt", c, S, false), normal = NormalFromHeight("Asphalt", h, S, 3f) };
    }

    /// <summary>Ladrillo rojo con mortero. 1 m por repetición (4 x 14 ladrillos).</summary>
    public static TexSet Brick()
    {
        const int S = 512, cols = 4, rows = 14;
        Color[] c = new Color[S * S];
        float[] h = new float[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                int row = Mathf.FloorToInt(v * rows);
                float shift = (row % 2 == 0) ? 0f : 0.5f;
                float cu = u * cols + shift;
                int col = Mathf.FloorToInt(cu);
                float bu = cu - col, bv = v * rows - row;
                float edge = Mathf.Min(Mathf.Min(bu, 1f - bu) * 4f, Mathf.Min(bv, 1f - bv)); // distancia al borde
                bool mortar = bu < 0.03f || bv < 0.12f;
                float grime = Fbm(u, v, 6, 4, 41);
                int i = y * S + x;
                if (mortar)
                {
                    float m = 0.55f + grime * 0.12f;
                    c[i] = new Color(m, m * 0.97f, m * 0.92f, 1f);
                    h[i] = 0.1f * grime;
                }
                else
                {
                    float r = Hash(Wrap(col, cols), row, 3);
                    Color baseCol = Color.Lerp(new Color(0.52f, 0.2f, 0.13f), new Color(0.66f, 0.3f, 0.18f), r);
                    if (Hash(Wrap(col, cols), row, 9) > 0.85f) baseCol *= 0.7f; // algunos más oscuros
                    float detail = Fbm(u, v, 32, 3, 17);
                    baseCol *= 0.8f + detail * 0.35f - grime * 0.15f;
                    baseCol.a = 1f;
                    c[i] = baseCol;
                    h[i] = 0.6f + Mathf.Clamp01(edge * 6f) * 0.4f + detail * 0.15f;
                }
            }
        return new TexSet { albedo = Save("Brick", c, S, false), normal = NormalFromHeight("Brick", h, S, 6f) };
    }

    /// <summary>Banqueta de losas de concreto. 2 m por repetición.</summary>
    public static TexSet Sidewalk()
    {
        const int S = 512, tiles = 2;
        Color[] c = new Color[S * S];
        float[] h = new float[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float tu = u * tiles, tv = v * tiles;
                int ix = Mathf.FloorToInt(tu), iy = Mathf.FloorToInt(tv);
                float fu = tu - ix, fv = tv - iy;
                bool joint = fu < 0.012f || fv < 0.012f;
                float n = Fbm(u, v, 8, 5, 51);
                float stain = Fbm(u, v, 3, 3, 52) > 0.63f ? -0.07f : 0f;
                float tint = (Hash(ix, iy, 4) - 0.5f) * 0.06f;
                float val = joint ? 0.33f : 0.6f + n * 0.12f + tint + stain;
                int i = y * S + x;
                c[i] = new Color(val, val * 0.98f, val * 0.95f, 1f);
                h[i] = joint ? 0f : 0.7f + n * 0.2f;
            }
        return new TexSet { albedo = Save("Sidewalk", c, S, false), normal = NormalFromHeight("Sidewalk", h, S, 4f) };
    }

    /// <summary>Concreto liso con poros. 3 m por repetición.</summary>
    public static TexSet Concrete()
    {
        const int S = 512;
        Color[] c = new Color[S * S];
        float[] h = new float[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float n = Fbm(u, v, 6, 6, 61);
                float pore = Hash(x, y, 62) > 0.993f ? -0.12f : 0f;
                float val = 0.5f + n * 0.14f + pore;
                int i = y * S + x;
                c[i] = new Color(val, val, val * 1.02f, 1f);
                h[i] = n * 0.5f + pore * 3f;
            }
        return new TexSet { albedo = Save("Concrete", c, S, false), normal = NormalFromHeight("Concrete", h, S, 2f) };
    }

    /// <summary>Caja de madera: tablas, marco y travesaño diagonal (una cara = 1 textura).</summary>
    public static TexSet WoodCrate()
    {
        const int S = 512;
        Color[] c = new Color[S * S];
        float[] h = new float[S * S];
        const float frame = 0.1f, brace = 0.06f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                bool isFrame = u < frame || u > 1f - frame || v < frame || v > 1f - frame;
                bool isBrace = Mathf.Abs(u - v) < brace;
                float grain, height;
                if (isFrame || isBrace)
                {
                    // Vetas a lo largo de la tabla del marco.
                    bool vertical = (u < frame || u > 1f - frame) && !(v < frame || v > 1f - frame);
                    grain = vertical ? Fbm(u, v, 2, 24, 4, 71) : Fbm(u, v, 24, 2, 4, 72);
                    if (isBrace && !isFrame) grain = Fbm(u + v, u - v, 24, 2, 4, 73);
                    height = 1f;
                }
                else
                {
                    float plank = v * 5f;
                    float pv = plank - Mathf.Floor(plank);
                    grain = Fbm(u, v, 3, 40, 4, 74 + Mathf.FloorToInt(plank));
                    height = pv < 0.05f ? 0f : 0.6f;
                }
                Color wood = Color.Lerp(new Color(0.42f, 0.27f, 0.13f), new Color(0.66f, 0.47f, 0.26f), grain);
                if (height == 0f) wood *= 0.35f;
                // Clavos en las esquinas del marco.
                float nu = Mathf.Min(u, 1f - u), nv = Mathf.Min(v, 1f - v);
                if (Mathf.Abs(nu - frame * 0.5f) < 0.012f && Mathf.Abs(nv - frame * 0.5f) < 0.012f) { wood = Gray(0.25f); height = 1.2f; }
                wood.a = 1f;
                int i = y * S + x;
                c[i] = wood;
                h[i] = height + grain * 0.1f;
            }
        return new TexSet { albedo = Save("WoodCrate", c, S, false), normal = NormalFromHeight("WoodCrate", h, S, 5f) };
    }

    /// <summary>Placa metálica antiderrapante con franjas de peligro en el borde.</summary>
    public static TexSet MetalHazard()
    {
        const int S = 512;
        Color[] c = new Color[S * S];
        float[] h = new float[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float border = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                int i = y * S + x;
                float scratch = Fbm(u, v, 16, 3, 81);
                if (border < 0.12f)
                {
                    bool yellow = Mathf.Repeat((u + v) * 8f, 1f) < 0.5f;
                    Color col = yellow ? new Color(0.95f, 0.72f, 0.08f) : Gray(0.08f);
                    col *= 0.85f + scratch * 0.2f;
                    col.a = 1f;
                    c[i] = col;
                    h[i] = 0.5f;
                }
                else
                {
                    // Rombos en relieve.
                    float gu = u * 12f, gv = v * 12f;
                    int cu = Mathf.FloorToInt(gu), cv = Mathf.FloorToInt(gv);
                    float fu = gu - cu - 0.5f, fv = gv - cv - 0.5f;
                    bool alt = (cu + cv) % 2 == 0;
                    float a = alt ? fu + fv : fu - fv, b = alt ? fu - fv : fu + fv;
                    bool diamond = Mathf.Abs(a) < 0.35f && Mathf.Abs(b) < 0.08f;
                    float val = 0.42f + scratch * 0.15f + (diamond ? 0.08f : 0f);
                    c[i] = new Color(val, val * 1.01f, val * 1.04f, 1f);
                    h[i] = diamond ? 1f : 0.3f;
                }
            }
        return new TexSet { albedo = Save("MetalHazard", c, S, false), normal = NormalFromHeight("MetalHazard", h, S, 4f) };
    }

    /// <summary>
    /// Fachada de edificio: 4 x 4 ventanas (12 m x 12 m). El color de la pared es claro
    /// para teñirlo desde el material. Incluye mapa de emisión con ventanas encendidas al azar.
    /// </summary>
    public static TexSet Facade()
    {
        const int S = 512, bays = 4;
        Color[] c = new Color[S * S];
        Color[] e = new Color[S * S];
        float[] h = new float[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                int bx = Mathf.FloorToInt(u * bays), by = Mathf.FloorToInt(v * bays);
                float fu = u * bays - bx, fv = v * bays - by;
                int i = y * S + x;

                float stucco = Fbm(u, v, 16, 4, 91);
                float drip = Fbm(u, v, 24, 3, 3, 92);           // manchas verticales de suciedad
                Color wall = Gray(0.86f) * (0.9f + stucco * 0.12f - drip * 0.12f);
                float height = 0.6f + stucco * 0.05f;
                Color emission = Color.black;

                bool cornice = fv < 0.07f;                       // franja entre pisos
                bool frame = fu > 0.2f && fu < 0.8f && fv > 0.26f && fv < 0.88f;
                bool glass = fu > 0.24f && fu < 0.76f && fv > 0.3f && fv < 0.84f;
                bool sill = fu > 0.18f && fu < 0.82f && fv > 0.22f && fv <= 0.26f;

                Color col;
                if (glass)
                {
                    bool mullion = Mathf.Abs(fu - 0.5f) < 0.012f || Mathf.Abs(fv - 0.6f) < 0.01f;
                    bool lit = Hash(bx, by, 93) < 0.42f;
                    float refl = Mathf.Clamp01(1f - Mathf.Abs((fu - fv) * 2.2f - 0.1f)) * 0.12f; // brillo diagonal
                    col = lit ? new Color(0.32f, 0.27f, 0.2f) : new Color(0.1f, 0.13f, 0.18f) + Gray(refl);
                    if (lit)
                    {
                        Color warm = Hash(bx, by, 94) < 0.8f ? new Color(1f, 0.75f, 0.42f) : new Color(0.65f, 0.8f, 1f);
                        // Cortina: un lado más oscuro.
                        float curtain = fu < 0.35f ? 0.45f : 1f;
                        emission = warm * (0.65f + 0.35f * Hash(bx, by, 95)) * curtain;
                    }
                    if (mullion) { col = Gray(0.78f); emission = Color.black; }
                    height = mullion ? 0.45f : 0f;
                }
                else if (frame) { col = Gray(0.8f); height = 0.45f; }
                else if (sill) { col = Gray(0.7f); height = 0.9f; }
                else if (cornice) { col = wall * 0.82f; height = 0.8f; }
                else col = wall;

                col.a = 1f;
                emission.a = 1f;
                c[i] = col;
                e[i] = emission;
                h[i] = height;
            }
        return new TexSet
        {
            albedo = Save("Facade", c, S, false),
            normal = NormalFromHeight("Facade", h, S, 8f),
            emission = Save("Facade_E", e, S, false),
        };
    }

    /// <summary>Grava de azotea.</summary>
    public static TexSet Roof()
    {
        const int S = 256;
        Color[] c = new Color[S * S];
        float[] h = new float[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float n = Fbm(u, v, 32, 3, 101);
                float val = 0.2f + n * 0.12f + (Hash(x, y, 102) > 0.9f ? 0.06f : 0f);
                int i = y * S + x;
                c[i] = new Color(val, val * 0.98f, val * 0.95f, 1f);
                h[i] = n;
            }
        return new TexSet { albedo = Save("Roof", c, S, false), normal = NormalFromHeight("Roof", h, S, 3f) };
    }

    /// <summary>Pasto para jardineras, con tierra en algunas partes.</summary>
    public static TexSet Grass()
    {
        const int S = 512;
        Color[] c = new Color[S * S];
        float[] h = new float[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float big = Fbm(u, v, 4, 4, 111);
                float blades = Fbm(u, v, 64, 96, 2, 112);
                float dirt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.75f, Fbm(u, v, 5, 3, 113)));
                Color g = Color.Lerp(new Color(0.16f, 0.34f, 0.09f), new Color(0.32f, 0.5f, 0.16f), big * 0.6f + blades * 0.4f);
                Color d = new Color(0.32f, 0.24f, 0.15f) * (0.8f + blades * 0.3f);
                Color col = Color.Lerp(g, d, dirt);
                col.a = 1f;
                int i = y * S + x;
                c[i] = col;
                h[i] = blades * (1f - dirt);
            }
        return new TexSet { albedo = Save("Grass", c, S, false), normal = NormalFromHeight("Grass", h, S, 3f) };
    }

    /// <summary>Corteza de árbol con vetas verticales.</summary>
    public static TexSet Bark()
    {
        const int S = 256;
        Color[] c = new Color[S * S];
        float[] h = new float[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float n = Fbm(u, v, 12, 2, 4, 121);
                float ridge = 1f - Mathf.Abs(n * 2f - 1f);
                Color col = Color.Lerp(new Color(0.18f, 0.12f, 0.08f), new Color(0.4f, 0.3f, 0.2f), ridge);
                col.a = 1f;
                int i = y * S + x;
                c[i] = col;
                h[i] = ridge;
            }
        return new TexSet { albedo = Save("Bark", c, S, false), normal = NormalFromHeight("Bark", h, S, 5f) };
    }

    /// <summary>Gota de lluvia alargada (para partículas estiradas).</summary>
    public static Texture2D RainStreak()
    {
        const int S = 64;
        Color[] c = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S - 0.5f, v = (y + 0.5f) / S;
                float a = Mathf.Exp(-u * u / 0.008f) * Mathf.Sin(Mathf.PI * v);
                c[y * S + x] = new Color(1f, 1f, 1f, a);
            }
        return Save("RainStreak", c, S, false, alpha: true);
    }

    /// <summary>Bola de humo suave (neblina, salpicaduras).</summary>
    public static Texture2D SoftPuff()
    {
        const int S = 128;
        Color[] c = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                float dx = u * 2f - 1f, dy = v * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float n = Fbm(u, v, 4, 4, 131);
                float a = Mathf.Clamp01(1f - r) ;
                a = a * a * (0.6f + 0.6f * n);
                c[y * S + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
        return Save("SoftPuff", c, S, false, alpha: true);
    }

    /// <summary>Malla de alambre (reja tipo ciclónica) con transparencia. 1 m por repetición.</summary>
    public static Texture2D ChainLink()
    {
        const int S = 256;
        Color[] c = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (float)x / S, v = (float)y / S;
                float d1 = Mathf.Repeat((u + v) * 8f, 1f), d2 = Mathf.Repeat((u - v) * 8f, 1f);
                float w1 = Mathf.Min(d1, 1f - d1), w2 = Mathf.Min(d2, 1f - d2);
                bool wire = w1 < 0.07f || w2 < 0.07f;
                float shade = 0.55f + 0.35f * (1f - Mathf.Min(w1, w2) / 0.07f);
                c[y * S + x] = new Color(shade, shade, shade * 1.03f, wire ? 1f : 0f);
            }
        return Save("ChainLink", c, S, false, alpha: true);
    }

    /// <summary>Hoja (con transparencia) para las hojas que caen.</summary>
    public static Texture2D Leaf()
    {
        const int S = 128;
        Color[] c = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float px = (x + 0.5f) / S * 2f - 1f;   // -1..1
                float t = (y + 0.5f) / S;              // 0..1 a lo largo de la hoja
                float width = 0.75f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.08f) / 0.9f));
                bool inside = Mathf.Abs(px) < width;
                bool stem = Mathf.Abs(px) < 0.04f && t < 0.2f;
                float vein = Mathf.Abs(px) < 0.035f ? 0.75f : 1f;
                float side = Mathf.Abs(Mathf.Repeat(t * 6f - Mathf.Abs(px) * 3f, 1f) - 0.5f) < 0.04f ? 0.85f : 1f;
                float shade = 0.85f + 0.15f * (1f - Mathf.Abs(px));
                Color col = Gray(shade * vein * side);
                col.a = (inside || stem) ? 1f : 0f;
                c[y * S + x] = col;
            }
        return Save("Leaf", c, S, false, alpha: true);
    }
}
