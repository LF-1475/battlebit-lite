using System.Collections.Generic;
using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 玩家组装工厂：完全用代码搭人体、相机、命中盒、武器挂点。
    /// 好处是工程里不需要任何预制体资产，导入即用。
    /// </summary>
    public static class PlayerFactory
    {
        public static PlayerActor Create(ushort id, string name, int team, bool isLocal, bool isBot,
                                         bool simulated, byte primary, byte secondary,
                                         Vector3 pos, float yaw)
        {
            GameObject go = new GameObject("P" + id + "_" + name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.layer = Layers.Body;

            CharacterController cc = go.AddComponent<CharacterController>();
            cc.radius = PlayerMotor.Radius;
            cc.height = PlayerMotor.StandHeight;
            cc.center = new Vector3(0f, PlayerMotor.StandHeight * 0.5f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.42f;

            PlayerActor actor = go.AddComponent<PlayerActor>();
            actor.Id = id;
            actor.PlayerName = name;
            actor.Team = team;
            actor.IsLocal = isLocal;
            actor.IsBot = isBot;
            actor.Simulated = simulated;
            actor.HideOwnBody = isLocal;

            PlayerMotor motor = go.AddComponent<PlayerMotor>();
            PlayerLook look = go.AddComponent<PlayerLook>();
            PlayerHealth health = go.AddComponent<PlayerHealth>();
            WeaponController weapon = go.AddComponent<WeaponController>();

            // ---- 头部枢轴（俯仰） ----
            Transform headPivot = Lib.Node(go.transform, "HeadPivot", new Vector3(0f, 1.62f, 0f));
            Transform camPivot = Lib.Node(headPivot, "CameraPivot", Vector3.zero);
            Transform weaponRoot = Lib.Node(headPivot, "WeaponRoot", new Vector3(0.19f, -0.17f, 0.42f));

            look.BodyRoot = go.transform;
            look.HeadPivot = headPivot;
            look.CameraPivot = camPivot;

            // ---- 命中盒 ----
            GameObject headBox = new GameObject("HitHead");
            headBox.transform.SetParent(headPivot, false);
            headBox.transform.localPosition = new Vector3(0f, 0.07f, 0f);
            headBox.layer = Layers.Hitbox;
            SphereCollider sc = headBox.AddComponent<SphereCollider>();
            sc.radius = 0.17f;
            sc.isTrigger = false;
            Hitbox hbHead = headBox.AddComponent<Hitbox>();
            hbHead.Owner = actor;
            hbHead.Part = BodyPart.Head;
            hbHead.Multiplier = 1f;

            GameObject chestBox = new GameObject("HitChest");
            chestBox.transform.SetParent(go.transform, false);
            chestBox.transform.localPosition = new Vector3(0f, 1.16f, 0f);
            chestBox.layer = Layers.Hitbox;
            BoxCollider bc = chestBox.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.56f, 0.62f, 0.34f);
            Hitbox hbChest = chestBox.AddComponent<Hitbox>();
            hbChest.Owner = actor;
            hbChest.Part = BodyPart.Chest;

            GameObject legBox = new GameObject("HitLegs");
            legBox.transform.SetParent(go.transform, false);
            legBox.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            legBox.layer = Layers.Hitbox;
            BoxCollider bl = legBox.AddComponent<BoxCollider>();
            bl.size = new Vector3(0.44f, 0.92f, 0.32f);
            Hitbox hbLeg = legBox.AddComponent<Hitbox>();
            hbLeg.Owner = actor;
            hbLeg.Part = BodyPart.Limb;
            hbLeg.Multiplier = 0.85f;

            // ---- 外观 ----
            List<Renderer> visuals = new List<Renderer>();
            BuildBody(go.transform, team, visuals);

            // ---- 相机（仅本地） ----
            if (isLocal)
            {
                GameObject camGo = new GameObject("FpsCamera");
                camGo.transform.SetParent(camPivot, false);
                Camera cam = camGo.AddComponent<Camera>();
                cam.nearClipPlane = 0.03f;
                cam.farClipPlane = 500f;
                cam.fieldOfView = look.BaseFov;
                cam.depth = 0f;
                cam.allowHDR = false;
                cam.allowMSAA = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.52f, 0.6f, 0.7f);
                cam.cullingMask = ~0;
                camGo.AddComponent<AudioListener>();
                look.BindCamera(cam);
            }

            actor.Bind(motor, look, health, weapon, headPivot, weaponRoot, visuals.ToArray());
            look.Init(yaw, 0f);
            weapon.Init(actor, primary, secondary);

            actor.SetVisible(isLocal ? true : true);
            return actor;
        }

        static void BuildBody(Transform root, int team, List<Renderer> visuals)
        {
            Color uniform = team == 0
                ? new Color(0.26f, 0.33f, 0.45f)
                : new Color(0.42f, 0.3f, 0.24f);
            Color gear = team == 0
                ? new Color(0.17f, 0.2f, 0.27f)
                : new Color(0.24f, 0.19f, 0.16f);
            Color skin = new Color(0.55f, 0.44f, 0.36f);

            Material mUniform = Lib.Lit(uniform, 0.1f);
            Material mGear = Lib.Lit(gear, 0.15f, 0.1f);
            Material mSkin = Lib.Lit(skin, 0.05f);

            AddVisual(root, "Torso", new Vector3(0f, 1.16f, 0f), new Vector3(0.5f, 0.62f, 0.3f), mUniform, visuals);
            AddVisual(root, "Vest", new Vector3(0f, 1.18f, 0.02f), new Vector3(0.54f, 0.42f, 0.34f), mGear, visuals);
            AddVisual(root, "Hip", new Vector3(0f, 0.86f, 0f), new Vector3(0.44f, 0.2f, 0.28f), mGear, visuals);
            AddVisual(root, "LegL", new Vector3(-0.12f, 0.44f, 0f), new Vector3(0.17f, 0.86f, 0.22f), mGear, visuals);
            AddVisual(root, "LegR", new Vector3(0.12f, 0.44f, 0f), new Vector3(0.17f, 0.86f, 0.22f), mGear, visuals);
            AddVisual(root, "ArmL", new Vector3(-0.31f, 1.14f, 0.04f), new Vector3(0.14f, 0.52f, 0.16f), mUniform, visuals);
            AddVisual(root, "ArmR", new Vector3(0.31f, 1.14f, 0.04f), new Vector3(0.14f, 0.52f, 0.16f), mUniform, visuals);

            GameObject head = AddVisual(root, "Head", new Vector3(0f, 1.68f, 0f), new Vector3(0.24f, 0.26f, 0.24f), mSkin, visuals);
            AddVisual(head.transform, "Helmet", new Vector3(0f, 0.06f, 0f), new Vector3(1.12f, 0.6f, 1.12f), mGear, visuals);
            AddVisual(head.transform, "Visor", new Vector3(0f, 0f, 0.52f), new Vector3(0.8f, 0.35f, 0.08f), Lib.Lit(new Color(0.1f, 0.12f, 0.14f), 0.6f, 0.3f), visuals);
        }

        static GameObject AddVisual(Transform parent, string name, Vector3 localPos, Vector3 scale,
                                    Material mat, List<Renderer> visuals)
        {
            GameObject go = Lib.Box(parent, name, localPos, scale, mat, false);
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) visuals.Add(mr);
            return go;
        }
    }
}
