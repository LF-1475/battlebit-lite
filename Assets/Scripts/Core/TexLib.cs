using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 程序化纹理：混凝土、金属、地面网格。256x256，带 mipmap，
    /// 让大面积纯色方块有材质感，同时不引入任何图片资源。
    /// </summary>
    public static class TexLib
    {
        static Texture2D _concrete, _metal, _ground, _crate;

        public static Texture2D Concrete
        {
            get
            {
                if (_concrete == null) _concrete = MakeConcrete(11);
                return _concrete;
            }
        }

        public static Texture2D Metal
        {
            get
            {
                if (_metal == null) _metal = MakeMetal(23);
                return _metal;
            }
        }

        public static Texture2D Ground
        {
            get
            {
                if (_ground == null) _ground = MakeGround(37);
                return _ground;
            }
        }

        public static Texture2D Crate
        {
            get
            {
                if (_crate == null) _crate = MakeCrate(41);
                return _crate;
            }
        }

        // ------------------------------------------------------------------
        static Texture2D New(int size)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        static float Rand01(System.Random r) { return (float)r.NextDouble(); }

        static Texture2D MakeConcrete(int seed)
        {
            const int S = 256;
            Texture2D t = New(S);
            System.Random r = new System.Random(seed);
            Color32[] px = new Color32[S * S];

            // 值噪声
            float[,] grid = new float[33, 33];
            for (int y = 0; y < 33; y++) for (int x = 0; x < 33; x++) grid[x, y] = Rand01(r);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float fx = x / 8f, fy = y / 8f;
                    int ix = (int)fx, iy = (int)fy;
                    float tx = fx - ix, ty = fy - iy;
                    tx = tx * tx * (3f - 2f * tx);
                    ty = ty * ty * (3f - 2f * ty);
                    float a = grid[ix, iy], b = grid[ix + 1, iy];
                    float c = grid[ix, iy + 1], d = grid[ix + 1, iy + 1];
                    float n = Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);

                    float grain = Rand01(r) * 0.12f;
                    float v = 0.72f + (n - 0.5f) * 0.22f + grain - 0.06f;

                    // 偶尔的深色斑点
                    if (Rand01(r) > 0.985f) v -= 0.18f;

                    byte g = (byte)(Mathf.Clamp01(v) * 255f);
                    px[y * S + x] = new Color32(g, g, (byte)(g * 0.98f), 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        static Texture2D MakeMetal(int seed)
        {
            const int S = 256;
            Texture2D t = New(S);
            System.Random r = new System.Random(seed);
            Color32[] px = new Color32[S * S];

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float baseV = 0.78f;
                    // 竖向波纹板
                    float wave = Mathf.Sin(x * 0.22f) * 0.06f;
                    // 横向接缝
                    float seam = (y % 64 < 2) ? -0.22f : 0f;
                    // 锈斑
                    float rust = Mathf.PerlinNoise(x * 0.045f + seed, y * 0.045f) > 0.72f ? -0.16f : 0f;
                    float grain = Rand01(r) * 0.06f;

                    float v = Mathf.Clamp01(baseV + wave + seam + rust + grain);
                    byte g = (byte)(v * 255f);
                    px[y * S + x] = new Color32((byte)(g * 0.95f), g, (byte)(g * 0.97f), 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        static Texture2D MakeGround(int seed)
        {
            const int S = 256;
            Texture2D t = New(S);
            System.Random r = new System.Random(seed);
            Color32[] px = new Color32[S * S];

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.08f + seed, y * 0.08f);
                    float v = 0.66f + (n - 0.5f) * 0.28f + Rand01(r) * 0.09f;

                    // 每 64 像素画一条路面分缝
                    if (x % 64 == 0 || y % 64 == 0) v -= 0.14f;

                    byte g = (byte)(Mathf.Clamp01(v) * 255f);
                    px[y * S + x] = new Color32(g, (byte)(g * 0.97f), (byte)(g * 0.9f), 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        static Texture2D MakeCrate(int seed)
        {
            const int S = 256;
            Texture2D t = New(S);
            System.Random r = new System.Random(seed);
            Color32[] px = new Color32[S * S];

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    // 木板纹理
                    float plank = Mathf.Abs(Mathf.Sin(y * 0.3f)) * 0.1f;
                    float grain = Mathf.PerlinNoise(x * 0.5f, y * 0.06f) * 0.16f;
                    float v = 0.64f + plank + grain - 0.08f;
                    if (y % 42 < 2) v -= 0.2f;

                    byte g = (byte)(Mathf.Clamp01(v) * 255f);
                    px[y * S + x] = new Color32(g, (byte)(g * 0.82f), (byte)(g * 0.62f), 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }
    }
}
