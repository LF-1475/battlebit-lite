using System.Collections.Generic;
using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 运行时资源工厂：材质、字体、基础网格、几何体。整个项目不依赖任何美术资产，
    /// 这样只要把脚本丢进空工程就能跑，也方便打包。
    /// </summary>
    public static class Lib
    {
        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        static Font _font;
        static Mesh _cube;
        static Mesh _quad;
        static Mesh _cyl;

        // ---------------- 字体 ----------------
        public static Font UIFont
        {
            get
            {
                if (_font == null)
                {
                    _font = TryBuiltinFont("Arial.ttf");
                    if (_font == null) _font = TryBuiltinFont("LegacyRuntime.ttf");
                    if (_font == null)
                    {
                        try
                        {
                            _font = Font.CreateDynamicFontFromOSFont(
                                new string[] { "Arial", "Roboto", "Droid Sans", "Noto Sans", "Liberation Sans" }, 16);
                        }
                        catch (System.Exception) { }
                    }
                }
                return _font;
            }
        }

        static Font TryBuiltinFont(string name)
        {
            try { return Resources.GetBuiltinResource<Font>(name); }
            catch (System.Exception) { return null; }
        }

        // ---------------- Shader ----------------
        static Shader _std, _unlit, _blend;

        public static Shader Standard
        {
            get
            {
                if (_std == null)
                {
                    _std = Shader.Find("Standard");
                    if (_std == null) _std = Shader.Find("Legacy Shaders/Diffuse");
                    if (_std == null) _std = Shader.Find("Mobile/Diffuse");
                    if (_std == null) _std = Shader.Find("Unlit/Color");
                }
                return _std;
            }
        }

        public static Shader UnlitShader
        {
            get
            {
                if (_unlit == null) _unlit = Shader.Find("Unlit/Color");
                if (_unlit == null) _unlit = Shader.Find("Sprites/Default");
                return _unlit;
            }
        }

        public static Shader BlendShader
        {
            get
            {
                if (_blend == null) _blend = Shader.Find("Sprites/Default");
                if (_blend == null) _blend = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                return _blend;
            }
        }

        // ---------------- 材质缓存 ----------------
        static string Key(Color c, float a, float b, int kind)
        {
            return kind + "_" + Mathf.RoundToInt(c.r * 255f) + "_" + Mathf.RoundToInt(c.g * 255f) + "_" +
                   Mathf.RoundToInt(c.b * 255f) + "_" + Mathf.RoundToInt(c.a * 255f) + "_" +
                   Mathf.RoundToInt(a * 100f) + "_" + Mathf.RoundToInt(b * 100f);
        }

        public static Material Lit(Color c, float smoothness = 0.12f, float metallic = 0f)
        {
            return Lit(c, smoothness, metallic, null, 1f);
        }

        public static Material Lit(Color c, float smoothness, float metallic, Texture2D tex, float tiling)
        {
            string k = Key(c, smoothness, metallic, 1) + (tex != null ? "_" + tex.name + "_" + tiling.ToString("0.0") : "");
            Material m;
            if (_mats.TryGetValue(k, out m) && m != null) return m;
            m = new Material(Standard);
            if (m.HasProperty("_Color")) m.color = c;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (tex != null)
            {
                m.mainTexture = tex;
                m.mainTextureScale = new Vector2(tiling, tiling);
            }
            m.enableInstancing = true;
            _mats[k] = m;
            return m;
        }

        public static Material Unlit(Color c)
        {
            string k = Key(c, 0, 0, 2);
            Material m;
            if (_mats.TryGetValue(k, out m) && m != null) return m;
            m = new Material(UnlitShader);
            if (m.HasProperty("_Color")) m.color = c;
            _mats[k] = m;
            return m;
        }

        public static Material Blend(Color c)
        {
            string k = Key(c, 0, 0, 3);
            Material m;
            if (_mats.TryGetValue(k, out m) && m != null) return m;
            m = new Material(BlendShader);
            if (m.HasProperty("_Color")) m.color = c;
            _mats[k] = m;
            return m;
        }

        public static void WipeCache() { _mats.Clear(); }

        // ---------------- 基础网格 ----------------
        public static Mesh CubeMesh
        {
            get
            {
                if (_cube == null)
                {
                    GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    _cube = tmp.GetComponent<MeshFilter>().sharedMesh;
                    Object.Destroy(tmp);
                }
                return _cube;
            }
        }

        public static Mesh QuadMesh
        {
            get
            {
                if (_quad == null)
                {
                    GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    _quad = tmp.GetComponent<MeshFilter>().sharedMesh;
                    Object.Destroy(tmp);
                }
                return _quad;
            }
        }

        public static Mesh CylinderMesh
        {
            get
            {
                if (_cyl == null)
                {
                    GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    _cyl = tmp.GetComponent<MeshFilter>().sharedMesh;
                    Object.Destroy(tmp);
                }
                return _cyl;
            }
        }

        // ---------------- 几何体工厂 ----------------
        public static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size,
                                     Material mat, bool withCollider)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = CubeMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            if (withCollider) go.AddComponent<BoxCollider>();
            return go;
        }

        public static GameObject Cyl(Transform parent, string name, Vector3 localPos, Vector3 size,
                                     Material mat, bool withCollider)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = CylinderMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            if (withCollider)
            {
                CapsuleCollider cc = go.AddComponent<CapsuleCollider>();
                cc.radius = 0.5f;
                cc.height = 2f;
            }
            return go;
        }

        public static GameObject Quad(Transform parent, string name, Vector3 localPos, Vector2 size,
                                      Material mat)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = QuadMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        public static Transform Node(Transform parent, string name, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            for (int i = 0; i < go.transform.childCount; i++)
                SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
        }

        public static Color Hex(string hex)
        {
            Color c;
            if (ColorUtility.TryParseHtmlString(hex, out c)) return c;
            return Color.magenta;
        }
    }
}
