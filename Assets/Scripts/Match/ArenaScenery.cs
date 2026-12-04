using System.Collections.Generic;
using UnityEngine;
using TrashRoyale.Util;

namespace TrashRoyale.Match
{
    /// <summary>
    /// Builds the whole battlefield picture in code from an <see cref="ArenaLook"/>:
    /// painted ground, flowing river, plank bridges, props, weather and towers.
    /// Nothing here has colliders or affects gameplay.
    /// </summary>
    public static class ArenaScenery
    {
        const float W = ArenaController.HalfWidth;
        const float L = ArenaController.HalfLength;
        const float BridgeX = 2.8f;

        static readonly Dictionary<Color, Material> Lit = new();
        static readonly Dictionary<Color, Material> Flat = new();
        static readonly Dictionary<int, Mesh> Meshes = new();
        static ArenaLook _look = ArenaLook.All[0];
        static System.Random _rng = new System.Random(1);

        public static ArenaLook Look => _look;

        public static void Build(int index)
        {
            // Materials and meshes belong to the previous scene: start over.
            Lit.Clear(); Flat.Clear(); Meshes.Clear();
            index = Mathf.Clamp(index, 0, ArenaLook.All.Length - 1);
            _look = ArenaLook.All[index];
            _rng = new System.Random(971 + index * 131);
            var root = new GameObject("Scenery").transform;
            BuildGround(root);
            BuildRiver(root);
            BuildBridges(root);
            BuildBorder(root);
            BuildProps(root);
            if (_look.Weather != Weather.None) AmbientMotes.Create(root, _look.Weather);
        }

        // ------------------------------------------------------------ ground

        static void BuildGround(Transform root)
        {
            Plane(root, "Outside", NoiseTexture(_look.Outside, 128, 128, 0.14f), new Vector3(0, -0.24f, 4f), 40f, 40f, new Vector2(5, 5));
            var field = FieldTexture();
            float bankZ = ArenaController.RiverHalfThickness;
            float half = L - bankZ;
            // Two slabs with a trench between them for the river.
            for (int side = -1; side <= 1; side += 2)
            {
                Part(root, PrimitiveType.Cube, Color.Lerp(_look.GroundB, Color.black, 0.45f),
                    new Vector3(0, -0.22f, side * (bankZ + half * 0.5f)), new Vector3(W * 2f + 0.3f, 0.4f, half));
                var top = Plane(root, side < 0 ? "PlayerSide" : "EnemySide", field,
                    new Vector3(0, 0.001f, side * (bankZ + half * 0.5f)), W * 2f, half, Vector2.one);
                var mat = top.GetComponent<MeshRenderer>().sharedMaterial;
                float v = half / (L * 2f);
                mat.mainTextureScale = new Vector2(1f, v);
                mat.mainTextureOffset = new Vector2(0f, side < 0 ? 0f : 1f - v);
            }
        }

        static Texture2D FieldTexture()
        {
            const int ppu = 48;
            int tw = Mathf.RoundToInt(W * 2f * ppu), th = Mathf.RoundToInt(L * 2f * ppu);
            var px = new Color32[tw * th];
            for (int y = 0; y < th; y++)
            {
                float z = (y + 0.5f) / ppu - L;
                for (int x = 0; x < tw; x++)
                {
                    float wx = (x + 0.5f) / ppu - W;
                    Color c = GroundColor(wx, z);

                    // Lanes: from each bridge to the princess towers, then across to the king.
                    float az = Mathf.Abs(z), ax = Mathf.Abs(wx);
                    float lane = Mathf.Min(
                        Segment(ax, az, BridgeX, 0f, BridgeX, L - 1.2f),
                        Segment(ax, az, BridgeX, L - 1.2f, 0f, L - 0.8f)) - 0.55f;
                    float pad = Mathf.Min(
                        Mathf.Max(Mathf.Abs(ax - BridgeX), Mathf.Abs(az - (L - 1.2f))) - 0.95f,
                        Mathf.Max(ax - 1.35f, Mathf.Abs(az - (L - 0.5f)) - 1.25f));
                    float road = Mathf.Min(lane, pad);
                    float rough = (Mathf.PerlinNoise(wx * 3.1f + 7f, z * 3.1f + 3f) - 0.5f) * 0.22f;
                    if (road + rough < 0f)
                    {
                        Color p = _look.Path * (0.92f + 0.16f * Mathf.PerlinNoise(wx * 5f, z * 5f));
                        if (road + rough > -0.09f) p *= 0.82f;
                        p.a = 1f;
                        c = _look.Ground == GroundStyle.Neon && road + rough > -0.07f ? _look.River : p;
                    }

                    // Darken towards the river bank and the outer edge.
                    float edge = Mathf.Min(W - ax, az - ArenaController.RiverHalfThickness);
                    if (edge < 0.22f) c = Color.Lerp(c, Color.black, 0.22f * (1f - Mathf.Clamp01(edge / 0.22f)));
                    c.a = 1f;
                    px[y * tw + x] = c;
                }
            }
            return Make(tw, th, px, TextureWrapMode.Clamp);
        }

        static Color GroundColor(float x, float z)
        {
            Color a = _look.GroundA, b = _look.GroundB;
            float fine = Mathf.PerlinNoise(x * 9f + 11f, z * 9f + 5f);
            float big = Mathf.PerlinNoise(x * 0.7f + 31f, z * 0.7f + 17f);
            float u = x + 20f, v = z + 20f;
            Color c;
            switch (_look.Ground)
            {
                case GroundStyle.Grass:
                    c = ((int)u + (int)v) % 2 == 0 ? a : b;
                    c *= 0.9f + 0.2f * fine;
                    if (Hash((int)(u * 16f), (int)(v * 16f)) > 0.975f) c *= 1.2f;
                    break;
                case GroundStyle.Cobble:
                {
                    float row = v * 1.7f;
                    float col = u * 1.3f + ((int)row % 2) * 0.5f;
                    float gap = Mathf.Min(Frac(col), 1f - Frac(col), Frac(row), 1f - Frac(row));
                    c = Color.Lerp(a, b, Hash((int)col, (int)row));
                    c *= 0.93f + 0.14f * fine;
                    if (gap < 0.06f) c *= 0.7f;
                    else if (Frac(row) > 0.86f) c *= 1.1f;
                    break;
                }
                case GroundStyle.Sand:
                {
                    float ripple = Mathf.Sin((v + big * 2.4f) * 7f) * 0.025f;
                    c = Color.Lerp(a, b, big) * (0.96f + 0.08f * fine + ripple);
                    break;
                }
                case GroundStyle.Cracked:
                {
                    c = Color.Lerp(a, b, big) * (0.88f + 0.24f * fine);
                    float crack = Mathf.Abs(Mathf.PerlinNoise(x * 1.3f + 50f, z * 1.3f + 50f) - 0.5f);
                    if (crack < 0.012f) c = Color.Lerp(_look.River, c, 0.25f);
                    else if (crack < 0.03f) c *= 0.7f;
                    break;
                }
                case GroundStyle.Planks:
                {
                    int plank = (int)(u * 2f);
                    float len = v * 0.55f + Hash(plank, 3);
                    c = Color.Lerp(a, b, Hash(plank, (int)len));
                    c *= 0.94f + 0.12f * Mathf.PerlinNoise(x * 22f, z * 1.6f);
                    if (Frac(u * 2f) < 0.06f || Frac(len) < 0.012f) c *= 0.65f;
                    break;
                }
                case GroundStyle.Marble:
                {
                    c = ((int)u + (int)v) % 2 == 0 ? a : b;
                    float vein = Mathf.Abs(Mathf.PerlinNoise(x * 2.2f + big * 3f, z * 2.2f) - 0.5f);
                    if (vein < 0.015f) c *= 0.86f;
                    if (Frac(u) < 0.025f || Frac(v) < 0.025f) c *= 0.8f;
                    break;
                }
                case GroundStyle.Snow:
                    c = Color.Lerp(b, a, Mathf.Clamp01(big * 1.6f - 0.3f)) * (0.98f + 0.04f * fine);
                    if (Hash((int)(u * 20f), (int)(v * 20f)) > 0.985f) c = Color.white;
                    break;
                default: // Neon
                    c = ((int)u + (int)v) % 2 == 0 ? a : b;
                    if (Frac(u) < 0.04f || Frac(v) < 0.04f)
                        c = Color.Lerp(c, z < 0f ? _look.River : _look.RiverShine, 0.55f);
                    break;
            }
            c.a = 1f;
            return c;
        }

        // ------------------------------------------------------------ river and bridges

        static void BuildRiver(Transform root)
        {
            const int tw = 256, th = 64;
            var px = new Color32[tw * th];
            for (int y = 0; y < th; y++)
            {
                for (int x = 0; x < tw; x++)
                {
                    // Sine waves with whole periods so the texture wraps without a seam.
                    float u = x / (float)tw * Mathf.PI * 2f, v = y / (float)th;
                    float wave = Mathf.Sin(u * 3f + v * 11f) + Mathf.Sin(u * 7f - v * 17f);
                    Color c = _look.River * (0.9f + 0.07f * wave);
                    if (wave > 1.45f) c = Color.Lerp(c, _look.RiverShine, 0.75f);
                    c.a = 1f;
                    px[y * tw + x] = c;
                }
            }
            var tex = Make(tw, th, px, TextureWrapMode.Repeat);
            float width = _look.RiverGlows ? 1f : 0.92f;
            var shader = Resources.Load<Shader>("Shaders/Flow");
            var mat = new Material(shader != null ? shader : SafeShader.Sprite);
            mat.mainTexture = tex;
            mat.mainTextureScale = new Vector2(5f, 1f);
            mat.color = new Color(width, width, width, 1f);
            var river = Quad(root, "River", new Vector3(0, -0.1f, 0), 40f, ArenaController.RiverHalfThickness * 2f);
            river.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static void BuildBridges(Transform root)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * BridgeX;
                for (int i = 0; i < 7; i++)
                {
                    Color c = _look.Bridge * (i % 2 == 0 ? 1f : 0.87f);
                    c.a = 1f;
                    Part(root, PrimitiveType.Cube, c, new Vector3(x, -0.02f, -0.6f + i * 0.2f), new Vector3(1.6f, 0.1f, 0.185f));
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    float rx = x + e * 0.84f;
                    Part(root, PrimitiveType.Cube, Shade(_look.Bridge, 0.7f), new Vector3(rx, 0.17f, 0), new Vector3(0.1f, 0.08f, 1.45f));
                    for (int p = -1; p <= 1; p++)
                        Part(root, PrimitiveType.Cube, Shade(_look.Bridge, 0.55f), new Vector3(rx, 0.08f, p * 0.68f), new Vector3(0.17f, 0.3f, 0.17f));
                }
            }
        }

        static void BuildBorder(Transform root)
        {
            // Low stone kerb around the playing field.
            for (int side = -1; side <= 1; side += 2)
            {
                for (float z = -L + 0.4f; z < L; z += 0.8f)
                {
                    if (Mathf.Abs(z) < 0.9f) continue;
                    Part(root, PrimitiveType.Cube, Shade(_look.Stone, Range(0.8f, 1f)),
                        new Vector3(side * (W + 0.18f), 0.07f, z), new Vector3(0.32f, 0.26f, 0.74f));
                }
                for (float x = -W + 0.4f; x < W; x += 0.8f)
                    Part(root, PrimitiveType.Cube, Shade(_look.Stone, Range(0.8f, 1f)),
                        new Vector3(x, 0.07f, side * (L + 0.18f)), new Vector3(0.74f, 0.26f, 0.32f));
            }
        }

        // ------------------------------------------------------------ props

        static void BuildProps(Transform root)
        {
            // Side strips.
            for (int side = -1; side <= 1; side += 2)
                for (float z = -8.4f; z < 9f; z += 1.25f)
                {
                    if (Mathf.Abs(z) < 1.1f) continue;
                    Prop(root, Pick(), new Vector3(side * Range(5.35f, 5.9f), -0.2f, z + Range(-0.25f, 0.25f)), Range(0.8f, 1.1f), side);
                    if (_rng.NextDouble() < 0.7)
                        Prop(root, Pick(), new Vector3(side * Range(6.6f, 8.2f), -0.2f, z + Range(-0.5f, 0.5f)), Range(0.9f, 1.4f), side);
                }
            // The land behind the enemy king, which fills the top of the screen.
            for (float z = 9.4f; z < 17f; z += 1.7f)
                for (float x = -7.5f; x <= 7.5f; x += 1.9f)
                    if (_rng.NextDouble() < 0.8)
                        Prop(root, Pick(), new Vector3(x + Range(-0.5f, 0.5f), -0.2f, z + Range(-0.4f, 0.4f)), Range(0.9f, 1.35f), x < 0 ? -1 : 1);
        }

        static Decor Pick() => _look.Props[_rng.Next(_look.Props.Length)];

        static void Prop(Transform root, Decor kind, Vector3 pos, float s, int side)
        {
            var t = new GameObject(kind.ToString()).transform;
            t.SetParent(root, false);
            t.localPosition = pos;
            t.localScale = Vector3.one * s;
            Color wood = new Color(0.55f, 0.36f, 0.2f), dark = new Color(0.2f, 0.19f, 0.22f);
            Color leaf = new Color(0.22f, 0.55f, 0.27f), snow = new Color(0.95f, 0.98f, 1f);
            Color stone = _look.Stone;
            switch (kind)
            {
                case Decor.Barrel:
                {
                    Color c = _rng.NextDouble() < 0.5 ? wood : new Color(0.25f, 0.55f, 0.4f);
                    Part(t, PrimitiveType.Cylinder, c, V(0, 0.4f, 0), V(0.7f, 0.4f, 0.7f));
                    Part(t, PrimitiveType.Cylinder, dark, V(0, 0.2f, 0), V(0.74f, 0.04f, 0.74f));
                    Part(t, PrimitiveType.Cylinder, dark, V(0, 0.6f, 0), V(0.74f, 0.04f, 0.74f));
                    break;
                }
                case Decor.TrashBag:
                {
                    Color c = _rng.NextDouble() < 0.7 ? new Color(0.13f, 0.14f, 0.17f) : new Color(0.2f, 0.32f, 0.55f);
                    Part(t, PrimitiveType.Sphere, c, V(0, 0.28f, 0), V(0.85f, 0.65f, 0.8f));
                    Part(t, PrimitiveType.Sphere, c, V(0.35f, 0.2f, -0.25f), V(0.55f, 0.45f, 0.55f));
                    Cone(t, c, V(0, 0.55f, 0), 0.14f, 0.22f, 6);
                    break;
                }
                case Decor.Tires:
                    for (int i = 0; i < 3; i++)
                    {
                        Part(t, PrimitiveType.Cylinder, dark, V(i * 0.06f, 0.1f + i * 0.2f, 0), V(0.85f, 0.09f, 0.85f));
                        Part(t, PrimitiveType.Cylinder, new Color(0.45f, 0.45f, 0.5f), V(i * 0.06f, 0.2f + i * 0.2f, 0), V(0.35f, 0.01f, 0.35f));
                    }
                    break;
                case Decor.Crate:
                    Part(t, PrimitiveType.Cube, wood, V(0, 0.36f, 0), V(0.72f, 0.72f, 0.72f), Range(0f, 90f));
                    if (_rng.NextDouble() < 0.5) Part(t, PrimitiveType.Cube, Shade(wood, 1.2f), V(0.1f, 0.94f, 0), V(0.45f, 0.45f, 0.45f), Range(0f, 90f));
                    break;
                case Decor.Rock:
                    Part(t, PrimitiveType.Sphere, Shade(stone, 0.75f), V(0, 0.2f, 0), V(0.9f, 0.6f, 0.8f), Range(0f, 180f));
                    Cone(t, Shade(stone, 0.85f), V(0.28f, 0f, 0.15f), 0.3f, 0.7f, 5);
                    Cone(t, Shade(stone, 0.65f), V(-0.3f, 0f, -0.1f), 0.28f, 0.45f, 5);
                    break;
                case Decor.Wall:
                    Part(t, PrimitiveType.Cube, Shade(stone, 0.85f), V(0, 0.4f, 0), V(0.5f, 0.8f, 1.2f));
                    for (int i = -1; i <= 1; i += 2) Part(t, PrimitiveType.Cube, stone, V(0, 0.92f, i * 0.38f), V(0.56f, 0.26f, 0.36f));
                    break;
                case Decor.Banner:
                {
                    Color cloth = pos.z > 0 ? new Color(0.88f, 0.22f, 0.2f) : new Color(0.2f, 0.45f, 0.95f);
                    Part(t, PrimitiveType.Cylinder, wood, V(0, 0.9f, 0), V(0.1f, 0.9f, 0.1f));
                    Part(t, PrimitiveType.Sphere, new Color(1f, 0.8f, 0.25f), V(0, 1.85f, 0), V(0.18f, 0.18f, 0.18f));
                    var flag = Part(t, PrimitiveType.Cube, cloth, V(-side * 0.32f, 1.45f, 0), V(0.58f, 0.62f, 0.05f));
                    flag.AddComponent<Waver>();
                    break;
                }
                case Decor.Column:
                {
                    float h = _rng.NextDouble() < 0.35 ? Range(0.5f, 0.9f) : 1.8f;
                    Part(t, PrimitiveType.Cube, Shade(stone, 0.8f), V(0, 0.1f, 0), V(0.75f, 0.2f, 0.75f));
                    Part(t, PrimitiveType.Cylinder, stone, V(0, 0.2f + h * 0.5f, 0), V(0.48f, h * 0.5f, 0.48f));
                    if (h > 1.5f) Part(t, PrimitiveType.Cube, Shade(stone, 0.9f), V(0, 2.1f, 0), V(0.72f, 0.2f, 0.72f));
                    break;
                }
                case Decor.Stands:
                    for (int step = 0; step < 3; step++)
                    {
                        float sx = side * step * 0.36f;
                        Part(t, PrimitiveType.Cube, Shade(stone, 0.7f + step * 0.1f), V(sx, 0.2f + step * 0.2f, 0), V(0.36f, 0.4f + step * 0.4f, 1.3f));
                        for (int i = -1; i <= 1; i++)
                        {
                            var fan = Part(t, PrimitiveType.Sphere, Color.HSVToRGB((float)_rng.NextDouble(), 0.65f, 0.95f),
                                V(sx, 0.55f + step * 0.4f, i * 0.4f), V(0.24f, 0.28f, 0.24f));
                            if (_rng.NextDouble() < 0.5) fan.AddComponent<Waver>().Jump = 0.08f;
                        }
                    }
                    break;
                case Decor.Torch:
                    Part(t, PrimitiveType.Cylinder, dark, V(0, 0.55f, 0), V(0.14f, 0.55f, 0.14f));
                    Part(t, PrimitiveType.Cylinder, Shade(stone, 0.6f), V(0, 1.12f, 0), V(0.34f, 0.07f, 0.34f));
                    Glow(t, new Color(1f, 0.5f, 0.1f), V(0, 1.17f, 0), 0.2f, 0.55f).AddComponent<Flicker>();
                    Glow(t, new Color(1f, 0.88f, 0.25f), V(0, 1.2f, -0.08f), 0.11f, 0.32f).AddComponent<Flicker>();
                    break;
                case Decor.Spikes:
                    for (int i = 0; i < 4; i++)
                        Cone(t, i % 2 == 0 ? dark : Shade(stone, 0.55f), V(Range(-0.35f, 0.35f), 0, Range(-0.35f, 0.35f)), 0.17f, Range(0.5f, 1.1f), 4);
                    break;
                case Decor.Crystal:
                {
                    Color c = Color.HSVToRGB(_rng.NextDouble() < 0.5 ? 0.52f : 0.78f, 0.55f, 1f);
                    Part(t, PrimitiveType.Sphere, Shade(stone, 0.45f), V(0, 0.1f, 0), V(0.9f, 0.4f, 0.8f));
                    for (int i = 0; i < 3; i++)
                    {
                        var p = V((i - 1) * 0.26f, 0.15f, Range(-0.15f, 0.15f));
                        float h = i == 1 ? 1.15f : Range(0.55f, 0.8f);
                        var shard = Glow(t, Shade(c, i == 1 ? 1f : 0.82f), p, 0.17f, h);
                        shard.transform.localRotation = Quaternion.Euler(0, 0, (1 - i) * 22f);
                    }
                    break;
                }
                case Decor.Logs:
                    for (int i = 0; i < 3; i++)
                    {
                        var p = V(i == 2 ? 0 : (i - 0.5f) * 0.42f, i == 2 ? 0.52f : 0.2f, 0);
                        Part(t, PrimitiveType.Cylinder, Shade(wood, 0.8f), p, V(0.4f, 0.6f, 0.4f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
                        Part(t, PrimitiveType.Cylinder, new Color(0.85f, 0.66f, 0.42f), p + V(0, 0, -0.61f), V(0.34f, 0.01f, 0.34f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    }
                    break;
                case Decor.Stump:
                    Part(t, PrimitiveType.Cylinder, Shade(wood, 0.75f), V(0, 0.2f, 0), V(0.65f, 0.2f, 0.65f));
                    Part(t, PrimitiveType.Cylinder, new Color(0.85f, 0.66f, 0.42f), V(0, 0.41f, 0), V(0.56f, 0.01f, 0.56f));
                    Part(t, PrimitiveType.Cube, new Color(0.7f, 0.72f, 0.76f), V(0.08f, 0.62f, 0), V(0.05f, 0.34f, 0.3f)).transform.localRotation = Quaternion.Euler(0, 0, 20);
                    break;
                case Decor.Pine:
                case Decor.SnowPine:
                {
                    bool white = kind == Decor.SnowPine;
                    Part(t, PrimitiveType.Cylinder, Shade(wood, 0.7f), V(0, 0.2f, 0), V(0.22f, 0.25f, 0.22f));
                    for (int i = 0; i < 3; i++)
                    {
                        Cone(t, Shade(white ? new Color(0.3f, 0.52f, 0.55f) : leaf, 0.85f + i * 0.13f), V(0, 0.4f + i * 0.42f, 0), 0.68f - i * 0.15f, 0.7f, 7);
                        if (white) Cone(t, snow, V(0, 0.78f + i * 0.42f, 0), 0.34f - i * 0.075f, 0.34f, 7);
                    }
                    break;
                }
                case Decor.Anvil:
                    Part(t, PrimitiveType.Cube, wood, V(0, 0.2f, 0), V(0.5f, 0.4f, 0.4f));
                    Part(t, PrimitiveType.Cube, dark, V(0, 0.48f, 0), V(0.3f, 0.18f, 0.28f));
                    Part(t, PrimitiveType.Cube, new Color(0.42f, 0.43f, 0.5f), V(0, 0.65f, 0), V(0.85f, 0.18f, 0.38f));
                    Cone(t, new Color(0.42f, 0.43f, 0.5f), V(-0.42f, 0.65f, 0), 0.15f, 0.34f, 6).transform.localRotation = Quaternion.Euler(0, 0, 90);
                    break;
                case Decor.Chimney:
                    Part(t, PrimitiveType.Cube, Shade(stone, 0.7f), V(0, 0.45f, 0), V(0.95f, 0.9f, 0.95f));
                    Part(t, PrimitiveType.Cube, Shade(stone, 0.55f), V(0, 1.25f, 0), V(0.55f, 0.75f, 0.55f));
                    Glow(t, new Color(1f, 0.45f, 0.05f), V(0, 0.18f, -0.49f), 0.24f, 0.42f);
                    Glow(t, new Color(1f, 0.6f, 0.1f), V(0, 1.6f, 0), 0.2f, 0.3f).AddComponent<Flicker>();
                    break;
                case Decor.Hedge:
                    Part(t, PrimitiveType.Cube, Shade(leaf, 0.85f), V(0, 0.3f, 0), V(0.6f, 0.6f, 1.15f));
                    for (int i = -1; i <= 1; i++) Part(t, PrimitiveType.Sphere, leaf, V(0, 0.62f, i * 0.38f), V(0.6f, 0.42f, 0.46f));
                    break;
                case Decor.Fountain:
                    Part(t, PrimitiveType.Cylinder, stone, V(0, 0.15f, 0), V(1.15f, 0.15f, 1.15f));
                    Part(t, PrimitiveType.Cylinder, _look.River, V(0, 0.31f, 0), V(0.95f, 0.01f, 0.95f));
                    Part(t, PrimitiveType.Cylinder, Shade(stone, 0.9f), V(0, 0.55f, 0), V(0.22f, 0.28f, 0.22f));
                    Part(t, PrimitiveType.Cylinder, stone, V(0, 0.86f, 0), V(0.55f, 0.05f, 0.55f));
                    Glow(t, _look.RiverShine, V(0, 0.9f, 0), 0.1f, 0.45f).AddComponent<Flicker>();
                    break;
                case Decor.Snowman:
                    Part(t, PrimitiveType.Sphere, snow, V(0, 0.35f, 0), V(0.75f, 0.7f, 0.75f));
                    Part(t, PrimitiveType.Sphere, snow, V(0, 0.87f, 0), V(0.52f, 0.5f, 0.52f));
                    Cone(t, new Color(1f, 0.55f, 0.1f), V(0, 0.9f, -0.22f), 0.08f, 0.32f, 6).transform.localRotation = Quaternion.Euler(-90, 0, 0);
                    for (int i = -1; i <= 1; i += 2) Part(t, PrimitiveType.Sphere, dark, V(i * 0.1f, 1f, -0.22f), V(0.07f, 0.07f, 0.07f));
                    Part(t, PrimitiveType.Cylinder, dark, V(0, 1.2f, 0), V(0.34f, 0.12f, 0.34f));
                    break;
                case Decor.IceSpike:
                    for (int i = 0; i < 3; i++)
                        Cone(t, Shade(new Color(0.62f, 0.86f, 1f), 0.9f + i * 0.06f), V((i - 1) * 0.28f, 0, Range(-0.2f, 0.2f)), 0.2f, i == 1 ? 1.4f : Range(0.6f, 0.95f), 5);
                    break;
                case Decor.Tree:
                    Part(t, PrimitiveType.Cylinder, Shade(wood, 0.75f), V(0, 0.4f, 0), V(0.24f, 0.45f, 0.24f));
                    Part(t, PrimitiveType.Sphere, leaf, V(0, 1.15f, 0), V(1.15f, 1f, 1.1f));
                    Part(t, PrimitiveType.Sphere, Shade(leaf, 1.18f), V(0.28f, 1.45f, -0.2f), V(0.68f, 0.62f, 0.66f));
                    Part(t, PrimitiveType.Sphere, Shade(leaf, 0.85f), V(-0.35f, 0.95f, -0.15f), V(0.65f, 0.55f, 0.62f));
                    break;
                case Decor.Flowers:
                    for (int i = 0; i < 7; i++)
                    {
                        var p = V(Range(-0.55f, 0.55f), 0, Range(-0.55f, 0.55f));
                        Part(t, PrimitiveType.Cylinder, leaf, p + V(0, 0.14f, 0), V(0.05f, 0.14f, 0.05f));
                        Part(t, PrimitiveType.Sphere, Color.HSVToRGB((float)_rng.NextDouble(), 0.5f, 1f), p + V(0, 0.32f, 0), V(0.22f, 0.13f, 0.22f));
                    }
                    break;
                case Decor.Golem:
                {
                    Color moss = new Color(0.55f, 0.6f, 0.52f);
                    Part(t, PrimitiveType.Cube, moss, V(0, 0.55f, 0), V(0.8f, 0.7f, 0.55f), Range(-20f, 20f));
                    Part(t, PrimitiveType.Cube, Shade(moss, 1.1f), V(0, 1.12f, 0), V(0.46f, 0.4f, 0.42f));
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Part(t, PrimitiveType.Cube, Shade(moss, 0.85f), V(i * 0.58f, 0.42f, 0), V(0.3f, 0.85f, 0.34f));
                        Glow(t, new Color(0.4f, 1f, 0.8f), V(i * 0.11f, 1.1f, -0.24f), 0.06f, 0.1f);
                    }
                    Part(t, PrimitiveType.Sphere, leaf, V(0.15f, 1.38f, 0), V(0.38f, 0.22f, 0.34f));
                    break;
                }
                case Decor.Tower:
                {
                    float h = Range(1.3f, 3f);
                    Part(t, PrimitiveType.Cube, Shade(_look.Bridge, Range(0.8f, 1.2f)), V(0, h * 0.5f, 0), V(0.95f, h, 0.95f));
                    Color win = _rng.NextDouble() < 0.5 ? _look.River : _look.RiverShine;
                    for (float y = 0.3f; y < h - 0.2f; y += 0.36f)
                        for (int i = -1; i <= 1; i += 2)
                        {
                            if (_rng.NextDouble() < 0.25) continue;
                            Box(t, win, V(i * 0.22f, y, -0.49f), V(0.22f, 0.16f, 0.02f));
                        }
                    Box(t, win, V(0, h + 0.02f, 0), V(0.99f, 0.05f, 0.99f));
                    break;
                }
                case Decor.NeonPost:
                {
                    Color c = _rng.NextDouble() < 0.5 ? _look.River : _look.RiverShine;
                    Part(t, PrimitiveType.Cylinder, dark, V(0, 0.7f, 0), V(0.12f, 0.7f, 0.12f));
                    Box(t, c, V(0, 1.55f, 0), V(0.62f, 0.28f, 0.1f)).AddComponent<Flicker>().Amount = 0.08f;
                    Box(t, c, V(0, 0.04f, 0), V(0.5f, 0.05f, 0.5f));
                    break;
                }
            }
        }

        // ------------------------------------------------------------ towers

        /// <summary>Adds the stone tower model under <paramref name="parent"/>.</summary>
        public static void BuildTowerModel(Transform parent, Team team, bool king)
        {
            Color stone = _look.Stone;
            Color paint = team == Team.Player ? new Color(0.18f, 0.47f, 0.96f) : new Color(0.9f, 0.22f, 0.2f);
            Color gold = new Color(1f, 0.79f, 0.22f);
            float r = king ? 0.98f : 0.7f;
            float h = king ? 1.75f : 1.45f;

            Frustum(parent, Shade(stone, 0.68f), V(0, 0, 0), r * 1.22f, r * 1.1f, 0.3f, 8);
            Frustum(parent, stone, V(0, 0.3f, 0), r, r * 0.86f, h - 0.3f, 8);
            Frustum(parent, paint, V(0, h * 0.55f, 0), r * 0.95f, r * 0.93f, 0.18f, 8);
            Frustum(parent, Shade(stone, 0.82f), V(0, h, 0), r * 0.94f, r * 1.14f, 0.2f, 8);
            Frustum(parent, Shade(stone, 0.94f), V(0, h + 0.2f, 0), r * 1.1f, r * 1.1f, 0.08f, 8);
            Frustum(parent, paint, V(0, h + 0.28f, 0), r * 0.68f, r * 0.68f, 0.03f, 8);
            float top = h + 0.28f;
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f;
                Part(parent, PrimitiveType.Cube, stone, V(Mathf.Cos(a) * r * 0.93f, top + 0.13f, Mathf.Sin(a) * r * 0.93f),
                    V(0.3f, 0.28f, 0.22f), 90f - a * Mathf.Rad2Deg);
            }
            // Door and arrow slit face the camera.
            float front = -r * 0.9f;
            Part(parent, PrimitiveType.Cube, new Color(0.34f, 0.21f, 0.12f), V(0, 0.42f, front - 0.02f), V(r * 0.5f, 0.62f, 0.1f));
            Part(parent, PrimitiveType.Cube, new Color(0.13f, 0.11f, 0.16f), V(0, h - 0.25f, front + 0.02f), V(0.12f, 0.34f, 0.1f));

            if (!king)
            {
                // The princess on top.
                Frustum(parent, paint, V(0, top, 0), 0.26f, 0.12f, 0.45f, 8);
                Part(parent, PrimitiveType.Sphere, new Color(1f, 0.82f, 0.68f), V(0, top + 0.58f, 0), V(0.34f, 0.34f, 0.34f));
                Part(parent, PrimitiveType.Sphere, new Color(1f, 0.62f, 0.2f), V(0, top + 0.66f, 0.06f), V(0.36f, 0.28f, 0.34f));
                Frustum(parent, gold, V(0, top + 0.74f, 0), 0.1f, 0.14f, 0.1f, 6);
                return;
            }

            // The king, his beard and crown, plus two flags.
            Frustum(parent, paint, V(0, top, 0), 0.42f, 0.26f, 0.5f, 8);
            Part(parent, PrimitiveType.Sphere, new Color(1f, 0.8f, 0.64f), V(0, top + 0.7f, 0), V(0.52f, 0.5f, 0.5f));
            Part(parent, PrimitiveType.Sphere, new Color(0.95f, 0.62f, 0.18f), V(0, top + 0.56f, -0.16f), V(0.44f, 0.34f, 0.3f));
            Frustum(parent, gold, V(0, top + 0.9f, 0), 0.22f, 0.26f, 0.16f, 8);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                Cone(parent, gold, V(Mathf.Cos(a) * 0.2f, top + 1.05f, Mathf.Sin(a) * 0.2f), 0.08f, 0.2f, 4);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Part(parent, PrimitiveType.Cylinder, new Color(0.4f, 0.28f, 0.16f), V(s * 0.9f, top + 0.45f, 0.4f), V(0.07f, 0.45f, 0.07f));
                var flag = Part(parent, PrimitiveType.Cube, paint, V(s * 1.13f, top + 0.72f, 0.4f), V(0.42f, 0.3f, 0.04f));
                flag.AddComponent<Waver>();
            }
        }

        /// <summary>Broken stones left where a tower stood.</summary>
        public static void Rubble(Vector3 pos, bool king)
        {
            var t = new GameObject("Rubble").transform;
            t.position = new Vector3(pos.x, 0f, pos.z);
            float r = king ? 0.95f : 0.7f;
            Frustum(t, Shade(_look.Stone, 0.55f), V(0, 0, 0), r * 1.15f, r, 0.18f, 8);
            for (int i = 0; i < 12; i++)
                Part(t, PrimitiveType.Cube, Shade(_look.Stone, Range(0.5f, 0.95f)), V(Range(-r, r), Range(0.12f, 0.4f), Range(-r, r)),
                    V(Range(0.18f, 0.45f), Range(0.14f, 0.35f), Range(0.18f, 0.45f)), Range(0f, 90f));
        }

        // ------------------------------------------------------------ helpers

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Range(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        static float Frac(float v) => v - Mathf.Floor(v);
        static float Hash(int a, int b) => Frac(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f);

        static Color Shade(Color c, float k) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);

        static float Segment(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy));
            float ex = px - ax - dx * t, ey = py - ay - dy * t;
            return Mathf.Sqrt(ex * ex + ey * ey);
        }

        public static Material LitMaterial(Color c)
        {
            if (Lit.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(SafeShader.Opaque);
            m.color = c;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
            Lit[c] = m;
            return m;
        }

        static Material FlatMaterial(Color c)
        {
            if (Flat.TryGetValue(c, out var m) && m != null) return m;
            m = SafeShader.NewUnlitColorMaterial(c);
            Flat[c] = m;
            return m;
        }

        static GameObject Part(Transform parent, PrimitiveType type, Color color, Vector3 pos, Vector3 scale, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (yaw != 0f) go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.GetComponent<MeshRenderer>().sharedMaterial = LitMaterial(color);
            return go;
        }

        /// <summary>A box that ignores lighting (windows, neon).</summary>
        static GameObject Box(Transform parent, Color color, Vector3 pos, Vector3 scale)
        {
            var go = Part(parent, PrimitiveType.Cube, color, pos, scale);
            go.GetComponent<MeshRenderer>().sharedMaterial = FlatMaterial(color);
            return go;
        }

        /// <summary>A self-lit spike: flames, crystals, water jets.</summary>
        static GameObject Glow(Transform parent, Color color, Vector3 pos, float radius, float height)
        {
            var go = Cone(parent, color, pos, radius, height, 6);
            go.GetComponent<MeshRenderer>().sharedMaterial = FlatMaterial(color);
            return go;
        }

        static GameObject Cone(Transform parent, Color color, Vector3 basePos, float radius, float height, int sides)
            => Frustum(parent, color, basePos, radius, 0f, height, sides);

        static GameObject Frustum(Transform parent, Color color, Vector3 basePos, float bottom, float top, float height, int sides)
        {
            float widest = Mathf.Max(bottom, top);
            var go = new GameObject("Frustum");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = basePos;
            go.transform.localScale = new Vector3(widest, height, widest);
            go.AddComponent<MeshFilter>().sharedMesh = FrustumMesh(bottom / widest, top / widest, sides);
            go.AddComponent<MeshRenderer>().sharedMaterial = LitMaterial(color);
            return go;
        }

        /// <summary>Flat-shaded prism of unit height, base at y = 0.</summary>
        static Mesh FrustumMesh(float bottom, float top, int sides)
        {
            int key = sides * 1000000 + Mathf.RoundToInt(bottom * 999f) * 1000 + Mathf.RoundToInt(top * 999f);
            if (Meshes.TryGetValue(key, out var cached) && cached != null) return cached;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) (b, c) = (c, b);
                tris.Add(verts.Count); verts.Add(a);
                tris.Add(verts.Count); verts.Add(b);
                tris.Add(verts.Count); verts.Add(c);
            }
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides, am = (a0 + a1) * 0.5f;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                var outward = new Vector3(Mathf.Cos(am), 0.3f, Mathf.Sin(am));
                Vector3 b0 = d0 * bottom, b1 = d1 * bottom, t0 = d0 * top + Vector3.up, t1 = d1 * top + Vector3.up;
                if (bottom > 0f) Tri(b0, b1, t0, outward);
                if (top > 0f)
                {
                    Tri(t0, b1, t1, outward);
                    Tri(Vector3.up, t0, t1, Vector3.up);
                }
            }
            var mesh = new Mesh();
            mesh.vertices = verts.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Meshes[key] = mesh;
            return mesh;
        }

        static GameObject Quad(Transform parent, string name, Vector3 pos, float width, float depth)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(width, depth, 1f);
            return go;
        }

        static GameObject Plane(Transform parent, string name, Texture2D tex, Vector3 pos, float width, float depth, Vector2 tiling)
        {
            var go = Quad(parent, name, pos, width, depth);
            var m = new Material(SafeShader.Opaque);
            m.color = Color.white;
            m.mainTexture = tex;
            m.mainTextureScale = tiling;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        static Texture2D NoiseTexture(Color c, int w, int h, float strength)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float n = Hash(x / 4, y / 4) * 0.6f + Hash(x / 16 + 40, y / 16 + 9) * 0.4f;
                    px[y * w + x] = Shade(c, 1f - strength * 0.5f + strength * n);
                }
            return Make(w, h, px, TextureWrapMode.Repeat);
        }

        static Texture2D Make(int w, int h, Color32[] px, TextureWrapMode wrap)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.wrapMode = wrap;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 4;
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
