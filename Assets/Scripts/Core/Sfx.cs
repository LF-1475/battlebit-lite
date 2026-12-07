using System.Collections.Generic;
using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 程序化音效：所有声音都用代码合成 PCM，不依赖任何音频资产。
    /// 16 个 3D AudioSource 轮流播放，移动端零 GC。
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;

        const int Rate = 44100;
        AudioSource[] _pool;
        AudioSource _ui;
        int _idx;
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();

        public static void Init(GameObject host)
        {
            if (I != null) return;
            Sfx s = host.AddComponent<Sfx>();
            I = s;
        }

        void Awake()
        {
            I = this;
            BuildPool();
            BuildAll();
        }

        void BuildPool()
        {
            _pool = new AudioSource[16];
            for (int i = 0; i < _pool.Length; i++)
            {
                GameObject go = new GameObject("sfx" + i);
                go.transform.SetParent(transform, false);
                AudioSource a = go.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.spatialBlend = 1f;
                a.rolloffMode = AudioRolloffMode.Linear;
                a.minDistance = 2.5f;
                a.maxDistance = 140f;
                a.dopplerLevel = 0f;
                a.spread = 12f;
                a.volume = 1f;
                _pool[i] = a;
            }

            GameObject ugo = new GameObject("sfx2d");
            ugo.transform.SetParent(transform, false);
            _ui = ugo.AddComponent<AudioSource>();
            _ui.playOnAwake = false;
            _ui.spatialBlend = 0f;
            _ui.volume = 1f;
        }

        AudioSource Next()
        {
            AudioSource a = _pool[_idx];
            _idx = (_idx + 1) % _pool.Length;
            return a;
        }

        public void Play(string id, Vector3 pos, float vol, float pitchJitter)
        {
            AudioClip c;
            if (!_clips.TryGetValue(id, out c) || c == null) return;
            AudioSource a = Next();
            a.transform.position = pos;
            a.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            a.clip = c;
            a.volume = vol;
            a.Play();
        }

        public void Play2D(string id, float vol)
        {
            AudioClip c;
            if (!_clips.TryGetValue(id, out c) || c == null) return;
            _ui.pitch = 1f;
            _ui.PlayOneShot(c, vol);
        }

        // ==================================================================
        void BuildAll()
        {
            // 八把枪各自的音色
            Add("shot_1", Gun(0.30f, 0.35f, 95f, 26f, 0.75f, 2101));    // K4 步枪
            Add("shot_2", Gun(0.26f, 0.30f, 130f, 34f, 0.55f, 2203));   // MP7 冲锋
            Add("shot_3", Gun(0.55f, 0.26f, 70f, 16f, 1.05f, 2309));    // SVD 精确射手
            Add("shot_4", Gun(0.85f, 0.20f, 52f, 9f, 1.25f, 2411));     // AWM 狙击
            Add("shot_5", Gun(0.34f, 0.30f, 82f, 22f, 0.9f, 2503));     // M249 机枪
            Add("shot_6", Gun(0.45f, 0.24f, 66f, 18f, 1.15f, 2609), 2); // 霰弹
            Add("shot_7", Gun(0.20f, 0.42f, 150f, 42f, 0.5f, 2707));    // G17 手枪
            Add("shot_8", Gun(0.30f, 0.33f, 88f, 24f, 0.8f, 2803));     // SCAR

            Add("dry", Click(0.05f, 1800f, 0.35f, 2901));
            Add("reload_in", Click(0.07f, 900f, 0.5f, 3001));
            Add("reload_out", Click(0.09f, 620f, 0.55f, 3109));
            Add("switch", Click(0.06f, 1100f, 0.4f, 3203));
            Add("hit_body", Click(0.045f, 2400f, 0.55f, 3301));
            Add("hit_head", Click(0.06f, 3200f, 0.7f, 3407));
            Add("hit_wall", Click(0.04f, 1600f, 0.35f, 3503));
            Add("step", Step(3601));
            Add("land", Step(3701), 1.6f);
            Add("hurt", Hurt(3803));
            Add("die", Hurt(3907) );
            Add("ui_click", Click(0.05f, 900f, 0.35f, 4001));
            Add("ui_ok", Click(0.08f, 1400f, 0.4f, 4103));
        }

        void Add(string id, AudioClip c, float vol = 1f)
        {
            if (c == null) return;
            _clips[id] = c;
        }

        // ---------------- 合成器 ----------------
        /// <summary>枪声：低通白噪 + 低频冲击 + 击发脆响。</summary>
        AudioClip Gun(float dur, float lpCoef, float thumpHz, float decay, float gain, int seed)
        {
            int n = Mathf.Max(256, (int)(Rate * dur));
            float[] d = new float[n];
            System.Random r = new System.Random(seed);
            float lp = 0f;
            float lp2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Exp(-t * decay);
                float noise = (float)(r.NextDouble() * 2.0 - 1.0);

                lp += (noise - lp) * lpCoef;
                lp2 += (lp - lp2) * 0.08f;

                float body = lp * env;
                float tail = lp2 * Mathf.Exp(-t * decay * 0.55f) * 0.6f;
                float thump = Mathf.Sin(2f * Mathf.PI * thumpHz * t) * Mathf.Exp(-t * decay * 1.4f) * 0.55f;
                float crack = noise * Mathf.Exp(-t * 220f) * 0.45f;

                d[i] = Mathf.Clamp((body * 0.75f + tail + thump + crack) * gain, -1f, 1f);
            }
            AudioClip c = AudioClip.Create("shot", n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip Click(float dur, float hz, float gain, int seed)
        {
            int n = (int)(Rate * dur);
            float[] d = new float[n];
            System.Random r = new System.Random(seed);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Exp(-t * 60f);
                float s = Mathf.Sin(2f * Mathf.PI * hz * t) * 0.6f;
                float nz = (float)(r.NextDouble() * 2 - 1) * 0.4f;
                d[i] = Mathf.Clamp((s + nz) * env * gain, -1f, 1f);
            }
            AudioClip c = AudioClip.Create("click", n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip Step(int seed)
        {
            int n = (int)(Rate * 0.13f);
            float[] d = new float[n];
            System.Random r = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Exp(-t * 42f);
                float nz = (float)(r.NextDouble() * 2 - 1);
                lp += (nz - lp) * 0.12f;
                float thud = Mathf.Sin(2f * Mathf.PI * 72f * t) * Mathf.Exp(-t * 30f) * 0.5f;
                d[i] = Mathf.Clamp((lp * 0.8f + thud) * env * 0.55f, -1f, 1f);
            }
            AudioClip c = AudioClip.Create("step", n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip Hurt(int seed)
        {
            int n = (int)(Rate * 0.35f);
            float[] d = new float[n];
            System.Random r = new System.Random(seed);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Exp(-t * 12f);
                float thump = Mathf.Sin(2f * Mathf.PI * 110f * t) * Mathf.Exp(-t * 9f) * 0.7f;
                float nz = (float)(r.NextDouble() * 2 - 1) * 0.18f * Mathf.Exp(-t * 22f);
                d[i] = Mathf.Clamp((thump + nz) * env, -1f, 1f);
            }
            AudioClip c = AudioClip.Create("hurt", n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        // ---------------- 便捷入口 ----------------
        public static void Shot(byte weaponId, Vector3 pos)
        {
            if (I == null) return;
            I.Play("shot_" + weaponId, pos, 0.85f, 0.06f);
        }

        public static void Empty(Vector3 pos) { if (I != null) I.Play("dry", pos, 0.7f, 0.08f); }
        public static void ReloadIn(Vector3 pos) { if (I != null) I.Play("reload_in", pos, 0.8f, 0.05f); }
        public static void ReloadOut(Vector3 pos) { if (I != null) I.Play("reload_out", pos, 0.8f, 0.05f); }
        public static void Switch(Vector3 pos) { if (I != null) I.Play("switch", pos, 0.7f, 0.05f); }
        public static void Step(Vector3 pos, float vol) { if (I != null) I.Play("step", pos, vol, 0.12f); }
        public static void Land(Vector3 pos) { if (I != null) I.Play("land", pos, 0.9f, 0.1f); }
        public static void Hurt(Vector3 pos) { if (I != null) I.Play("hurt", pos, 0.8f, 0.1f); }
        public static void HitWall(Vector3 pos) { if (I != null) I.Play("hit_wall", pos, 0.5f, 0.15f); }
        public static void HitBody(Vector3 pos) { if (I != null) I.Play2D("hit_body", 0.65f); }
        public static void HitHead(Vector3 pos) { if (I != null) I.Play2D("hit_head", 0.8f); }
        public static void UiClick() { if (I != null) I.Play2D("ui_click", 0.5f); }
    }
}
