using System.Collections.Generic;
using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 程序化竞技场：中央楼 + 集装箱群 + 掩体墙 + 箱子。
    /// 渲染走合并网格（draw call 极少），碰撞保留 BoxCollider（便宜且精确），
    /// 这是手机能跑满 60 帧的关键。
    /// </summary>
    public class MapGenerator : MonoBehaviour
    {
        public static MapGenerator I;

        public const float HalfSize = 60f;
        public const float WallHeight = 9f;

        Dictionary<Material, List<CombineInstance>> _combines = new Dictionary<Material, List<CombineInstance>>();
        List<GameObject> _solids = new List<GameObject>();
        Transform _root;

        Material _ground, _concrete, _metal, _wood, _accent;

        public Vector3[] SpawnA { get; private set; }
        public Vector3[] SpawnB { get; private set; }

        void Awake() { I = this; }

        public void Build(int seed)
        {
            Clear();

            _root = new GameObject("MapRoot").transform;
            _root.SetParent(transform, false);

            _ground = Lib.Lit(new Color(0.44f, 0.46f, 0.4f), 0.05f, 0f, TexLib.Ground, 6f);
            _concrete = Lib.Lit(new Color(0.72f, 0.71f, 0.67f), 0.08f, 0f, TexLib.Concrete, 2f);
            _metal = Lib.Lit(new Color(0.5f, 0.58f, 0.6f), 0.35f, 0.2f, TexLib.Metal, 2f);
            _wood = Lib.Lit(new Color(0.6f, 0.46f, 0.3f), 0.05f, 0f, TexLib.Crate, 1f);
            _accent = Lib.Lit(new Color(0.75f, 0.32f, 0.22f), 0.2f);

            System.Random rnd = new System.Random(seed);

            BuildGround();
            BuildOuterWalls();
            BuildCenterBuilding();
            BuildSideBuildings();
            BuildContainers(rnd);
            BuildCover(rnd);
            BuildCrates(rnd);
            Flush();

            BuildSpawns();
        }

        public void Clear()
        {
            if (_root != null) Destroy(_root.gameObject);
            _combines.Clear();
            _solids.Clear();
            _root = null;
        }

        // ------------------------------------------------------------------
        void AddBox(Vector3 center, Vector3 size, Material mat, Quaternion rot)
        {
            GameObject go = Lib.Box(_root, "s" + _solids.Count, center, size, mat, true);
            go.transform.rotation = rot;
            go.isStatic = true;
            _solids.Add(go);

            List<CombineInstance> list;
            if (!_combines.TryGetValue(mat, out list))
            {
                list = new List<CombineInstance>();
                _combines[mat] = list;
            }
            CombineInstance ci = new CombineInstance();
            ci.mesh = Lib.CubeMesh;
            ci.transform = Matrix4x4.TRS(center, rot, size);
            list.Add(ci);
        }

        void AddBox(Vector3 center, Vector3 size, Material mat)
        {
            AddBox(center, size, mat, Quaternion.identity);
        }

        void Flush()
        {
            foreach (KeyValuePair<Material, List<CombineInstance>> kv in _combines)
            {
                GameObject go = new GameObject("Merged_" + kv.Key.name);
                go.transform.SetParent(_root, false);
                go.isStatic = true;

                Mesh mesh = new Mesh();
                mesh.name = "map_" + kv.Key.name;
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds();

                MeshFilter mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kv.Key;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            for (int i = 0; i < _solids.Count; i++)
            {
                MeshRenderer mr = _solids[i].GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }
        }

        // ------------------------------------------------------------------
        void BuildGround()
        {
            AddBox(new Vector3(0f, -0.5f, 0f), new Vector3(HalfSize * 2f, 1f, HalfSize * 2f), _ground);

            // 地面分区色块，纯视觉，帮助判断距离
            for (int i = 0; i < 6; i++)
            {
                float z = -HalfSize + 20f * i + 10f;
                AddBox(new Vector3(0f, 0.012f, z), new Vector3(HalfSize * 2f - 2f, 0.02f, 4f),
                       Lib.Lit(new Color(0.34f, 0.36f, 0.3f), 0.02f));
            }
        }

        void BuildOuterWalls()
        {
            float s = HalfSize;
            AddBox(new Vector3(0f, WallHeight * 0.5f, s), new Vector3(s * 2f, WallHeight, 1f), _concrete);
            AddBox(new Vector3(0f, WallHeight * 0.5f, -s), new Vector3(s * 2f, WallHeight, 1f), _concrete);
            AddBox(new Vector3(s, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, s * 2f), _concrete);
            AddBox(new Vector3(-s, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, s * 2f), _concrete);
        }

        void BuildCenterBuilding()
        {
            // 14 x 14 的方形据点，四面各留两个门洞
            float h = 5.5f;
            float t = 0.5f;
            float half = 7f;

            for (int side = 0; side < 4; side++)
            {
                bool alongZ = side < 2;
                float sign = (side % 2 == 0) ? 1f : -1f;
                for (int seg = -1; seg <= 1; seg += 2)
                {
                    if (alongZ)
                    {
                        AddBox(new Vector3(sign * half, h * 0.5f, seg * 4.2f),
                               new Vector3(t, h, 5.2f), _concrete);
                    }
                    else
                    {
                        AddBox(new Vector3(seg * 4.2f, h * 0.5f, sign * half),
                               new Vector3(5.2f, h, t), _concrete);
                    }
                }
            }

            // 角柱
            for (int i = 0; i < 4; i++)
            {
                float x = ((i & 1) == 0) ? half : -half;
                float z = ((i & 2) == 0) ? half : -half;
                AddBox(new Vector3(x, h * 0.5f, z), new Vector3(1.1f, h, 1.1f), _concrete);
            }

            // 屋顶（只盖一半，留天窗，方便手雷/空投感）
            AddBox(new Vector3(0f, h + 0.25f, 3.5f), new Vector3(15f, 0.5f, 7f), _concrete);

            // 内部掩体
            AddBox(new Vector3(0f, 0.6f, 0f), new Vector3(3.2f, 1.2f, 1.2f), _concrete);
            AddBox(new Vector3(0f, 1.6f, 0f), new Vector3(1.2f, 1.2f, 1.2f), _wood);

            // 外部台阶（两侧）
            for (int i = 0; i < 4; i++)
            {
                AddBox(new Vector3(-half - 1.2f, 0.2f + i * 0.4f, 2.5f),
                       new Vector3(2.4f, 0.4f + i * 0.4f, 3f), _concrete);
            }
        }

        void BuildSideBuildings()
        {
            float[] cx = { -30f, 30f, -30f, 30f };
            float[] cz = { -30f, -30f, 30f, 30f };

            for (int b = 0; b < 4; b++)
            {
                float x = cx[b];
                float z = cz[b];
                float h = 4.2f;

                // 三面墙的 L 形小屋
                AddBox(new Vector3(x, h * 0.5f, z - 3f), new Vector3(8f, h, 0.5f), _concrete);
                AddBox(new Vector3(x - 4f, h * 0.5f, z), new Vector3(0.5f, h, 6f), _concrete);
                AddBox(new Vector3(x + 4f, h * 0.5f, z), new Vector3(0.5f, h, 6f), _concrete);
                AddBox(new Vector3(x, h + 0.2f, z - 0.5f), new Vector3(8.2f, 0.4f, 7f), _wood);

                // 屋顶沙袋
                AddBox(new Vector3(x - 2f, 1.0f, z + 2.2f), new Vector3(2.4f, 0.7f, 0.6f), _wood);
            }
        }

        void BuildContainers(System.Random rnd)
        {
            int count = 10;
            for (int i = 0; i < count; i++)
            {
                float x = (float)(rnd.NextDouble() * 76.0 - 38.0);
                float z = (float)(rnd.NextDouble() * 76.0 - 38.0);

                if (Mathf.Abs(x) < 12f && Mathf.Abs(z) < 12f) continue;
                if (Mathf.Abs(Mathf.Abs(x) - 30f) < 5f && Mathf.Abs(Mathf.Abs(z) - 30f) < 5f) continue;

                bool rot = rnd.NextDouble() > 0.5;
                Vector3 size = rot ? new Vector3(2.5f, 2.6f, 6.2f) : new Vector3(6.2f, 2.6f, 2.5f);
                AddBox(new Vector3(x, 1.3f, z), size, _metal);

                // 一部分叠一层
                if (rnd.NextDouble() > 0.55)
                    AddBox(new Vector3(x, 3.9f, z), size, _metal);
            }
        }

        void BuildCover(System.Random rnd)
        {
            for (int i = 0; i < 26; i++)
            {
                float x = (float)(rnd.NextDouble() * 96.0 - 48.0);
                float z = (float)(rnd.NextDouble() * 96.0 - 48.0);
                if (Mathf.Abs(x) < 9f && Mathf.Abs(z) < 9f) continue;

                bool rot = rnd.NextDouble() > 0.5;
                Vector3 size = rot ? new Vector3(0.35f, 1.1f, 2.6f) : new Vector3(2.6f, 1.1f, 0.35f);
                AddBox(new Vector3(x, 0.55f, z), size, _concrete);
            }
        }

        void BuildCrates(System.Random rnd)
        {
            for (int i = 0; i < 18; i++)
            {
                float x = (float)(rnd.NextDouble() * 80.0 - 40.0);
                float z = (float)(rnd.NextDouble() * 80.0 - 40.0);
                if (Mathf.Abs(x) < 10f && Mathf.Abs(z) < 10f) continue;

                float s = (float)(rnd.NextDouble() * 0.4 + 1.0);
                AddBox(new Vector3(x, s * 0.5f, z), new Vector3(s, s, s), _wood);

                if (rnd.NextDouble() > 0.6f)
                    AddBox(new Vector3(x + s * 0.6f, s * 0.5f, z), new Vector3(s, s, s), _accent);
            }
        }

        void BuildSpawns()
        {
            SpawnA = new Vector3[]
            {
                new Vector3(-50f, 1.2f, -6f),
                new Vector3(-50f, 1.2f, 0f),
                new Vector3(-50f, 1.2f, 6f),
                new Vector3(-46f, 1.2f, -3f),
                new Vector3(-46f, 1.2f, 3f)
            };
            SpawnB = new Vector3[]
            {
                new Vector3(50f, 1.2f, -6f),
                new Vector3(50f, 1.2f, 0f),
                new Vector3(50f, 1.2f, 6f),
                new Vector3(46f, 1.2f, -3f),
                new Vector3(46f, 1.2f, 3f)
            };
        }

        public Vector3 GetSpawn(int team, int index, out float yaw)
        {
            Vector3[] arr = team == 0 ? SpawnA : SpawnB;
            if (arr == null || arr.Length == 0)
            {
                yaw = team == 0 ? 90f : 270f;
                return new Vector3(team == 0 ? -50f : 50f, 1.2f, 0f);
            }
            int i = Mathf.Abs(index) % arr.Length;
            yaw = (team == 0 ? 90f : 270f);
            return arr[i];
        }
    }
}
