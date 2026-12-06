using System.Collections.Generic;
using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 打击感表现层：曳光、枪口火焰、弹着点、血雾。全部走对象池，
    /// 移动端也不会因为连发产生 GC 尖峰。
    /// </summary>
    public class Fx : MonoBehaviour
    {
        public static Fx I;

        Shader _blend;
        Material _baseMat;

        class TracerFx
        {
            public GameObject go;
            public LineRenderer lr;
            public Material mat;
            public float t, life;
        }

        class Flash
        {
            public GameObject go;
            public Material mat;
            public float t, life;
            public Vector3 dir;
        }

        List<TracerFx> _tracers = new List<TracerFx>();
        List<Flash> _flashes = new List<Flash>();
        List<Flash> _impacts = new List<Flash>();

        void Awake()
        {
            I = this;
            _blend = Lib.BlendShader;
            _baseMat = Lib.Blend(Color.white);
        }

        void OnDestroy() { if (I == this) I = null; }

        // ---------------- 曳光 ----------------
        public void Tracer(Vector3 from, Vector3 to, float width)
        {
            if ((to - from).sqrMagnitude < 0.04f) return;
            TracerFx t = GetTracer();
            t.go.SetActive(true);
            t.lr.SetPosition(0, from);
            t.lr.SetPosition(1, to);
            float w = Mathf.Max(0.012f, width * 0.006f);
            t.lr.startWidth = w;
            t.lr.endWidth = w * 0.35f;
            t.life = 0.05f;
            t.t = 0f;
            SetAlpha(t.mat, 0.9f);
        }

        TracerFx GetTracer()
        {
            for (int i = 0; i < _tracers.Count; i++)
                if (!_tracers[i].go.activeSelf) return _tracers[i];

            GameObject go = new GameObject("tracer");
            go.transform.SetParent(transform, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.View;
            lr.textureMode = LineTextureMode.Stretch;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            Material m = new Material(_blend);
            m.color = new Color(1f, 0.86f, 0.45f, 0.9f);
            lr.sharedMaterial = m;
            TracerFx t = new TracerFx();
            t.go = go; t.lr = lr; t.mat = m;
            _tracers.Add(t);
            return t;
        }

        // ---------------- 枪口火焰 ----------------
        public void Muzzle(Vector3 pos, Vector3 dir)
        {
            Flash f = GetFlash(_flashes, "muzzle", 0.06f);
            f.go.SetActive(true);
            f.go.transform.position = pos + dir * 0.06f;
            f.go.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            f.go.transform.localScale = Vector3.one * Random.Range(0.22f, 0.34f);
            f.life = 0.045f;
            f.t = 0f;
            SetAlpha(f.mat, 0.95f);
        }

        // ---------------- 弹着点 ----------------
        public void Impact(Vector3 pos, Vector3 normal)
        {
            Flash f = GetFlash(_impacts, "impact", 0.2f);
            f.go.SetActive(true);
            f.go.transform.position = pos + normal * 0.01f;
            f.go.transform.rotation = Quaternion.LookRotation(normal);
            f.go.transform.localScale = Vector3.one * Random.Range(0.1f, 0.16f);
            f.mat.color = new Color(1f, 0.93f, 0.72f, 1f);
            f.life = 0.12f;
            f.t = 0f;
            SetAlpha(f.mat, 1f);
        }

        public void Blood(Vector3 pos, float scale)
        {
            Flash f = GetFlash(_impacts, "blood", 0.2f);
            f.go.SetActive(true);
            f.go.transform.position = pos;
            f.go.transform.rotation = Quaternion.identity;
            f.go.transform.localScale = Vector3.one * (0.18f * scale);
            f.mat.color = new Color(0.75f, 0.08f, 0.08f, 1f);
            f.life = 0.22f;
            f.t = 0f;
            SetAlpha(f.mat, 0.95f);
        }

        Flash GetFlash(List<Flash> list, string name, float size)
        {
            for (int i = 0; i < list.Count; i++)
                if (!list[i].go.activeSelf) return list[i];

            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = Lib.QuadMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material m = new Material(_blend);
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            Flash f = new Flash();
            f.go = go; f.mat = m;
            list.Add(f);
            return f;
        }

        static void SetAlpha(Material m, float a)
        {
            Color c = m.color;
            c.a = a;
            m.color = c;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _tracers.Count; i++)
            {
                TracerFx t = _tracers[i];
                if (!t.go.activeSelf) continue;
                t.t += dt;
                float k = 1f - Mathf.Clamp01(t.t / t.life);
                SetAlpha(t.mat, 0.9f * k);
                if (t.t >= t.life) t.go.SetActive(false);
            }
            StepFlashes(_flashes, dt);
            StepFlashes(_impacts, dt);
        }

        void StepFlashes(List<Flash> list, float dt)
        {
            for (int i = 0; i < list.Count; i++)
            {
                Flash f = list[i];
                if (!f.go.activeSelf) continue;
                f.t += dt;
                float k = 1f - Mathf.Clamp01(f.t / f.life);
                SetAlpha(f.mat, k);
                if (f.t >= f.life) f.go.SetActive(false);
            }
        }
    }
}
