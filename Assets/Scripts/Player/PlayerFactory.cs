using System.Collections.Generic;
using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 玩家与武器建模工厂。每把枪按现实原型拼装（AR 系 / SCAR / MP7 / SVD / AWM / M249 / 泵动霰弹 / 手枪），
    /// 瞄具做成中空框，开镜时能透过镜框看前方。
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
            actor.NetDriven = false;

            PlayerMotor motor = go.AddComponent<PlayerMotor>();
            PlayerLook look = go.AddComponent<PlayerLook>();
            PlayerHealth health = go.AddComponent<PlayerHealth>();
            WeaponController weapon = go.AddComponent<WeaponController>();

            Transform headPivot = Lib.Node(go.transform, "HeadPivot", new Vector3(0f, 1.62f, 0f));
            Transform camPivot = Lib.Node(headPivot, "CameraPivot", Vector3.zero);
            Transform weaponRoot = Lib.Node(headPivot, "WeaponRoot", new Vector3(0.19f, -0.17f, 0.42f));

            look.BodyRoot = go.transform;
            look.HeadPivot = headPivot;
            look.CameraPivot = camPivot;

            GameObject headBox = new GameObject("HitHead");
            headBox.transform.SetParent(headPivot, false);
            headBox.transform.localPosition = new Vector3(0f, 0.07f, 0f);
            headBox.layer = Layers.Hitbox;
            SphereCollider sc = headBox.AddComponent<SphereCollider>();
            sc.radius = 0.17f;
            Hitbox hbHead = headBox.AddComponent<Hitbox>();
            hbHead.Owner = actor;
            hbHead.Part = BodyPart.Head;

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

            List<Renderer> visuals = new List<Renderer>();
            PlayerVisual visual = BuildBody(go.transform, team, visuals);
            visual.Owner = actor;

            if (isLocal)
            {
                GameObject camGo = new GameObject("FpsCamera");
                camGo.transform.SetParent(camPivot, false);
                Camera cam = camGo.AddComponent<Camera>();
                cam.nearClipPlane = 0.02f;
                cam.farClipPlane = 500f;
                cam.fieldOfView = look.BaseFov;
                cam.depth = 0f;
                cam.allowHDR = false;
                cam.allowMSAA = false;
                cam.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.52f, 0.6f, 0.7f);
                cam.cullingMask = ~0;
                camGo.AddComponent<AudioListener>();
                camGo.AddComponent<PostFx>();

                // 光学瞄具：第二相机渲染屏幕中心区域，FOV 更小 => 真实放大
                GameObject zoomGo = new GameObject("ZoomCam");
                zoomGo.transform.SetParent(camGo.transform, false);
                Camera zc = zoomGo.AddComponent<Camera>();
                zc.clearFlags = CameraClearFlags.SolidColor;
                zc.backgroundColor = new Color(0.02f, 0.02f, 0.025f);
                zc.cullingMask = ~(1 << Layers.ViewModel);
                zc.depth = 1f;
                zc.nearClipPlane = 0.02f;
                zc.farClipPlane = 600f;
                zc.fieldOfView = 18f;
                zc.rect = new Rect(0.16f, 0.14f, 0.68f, 0.72f);
                zc.enabled = false;
                zc.allowHDR = false;
                zc.allowMSAA = false;
                look.ZoomCam = zc;

                look.BindCamera(cam);
            }

            actor.Bind(motor, look, health, weapon, headPivot, weaponRoot, visuals.ToArray());
            actor.Visual = visual;
            look.Init(yaw, 0f);
            weapon.Init(actor, primary, secondary);

            actor.SetVisible(true);
            return actor;
        }

        // ==================================================================
        //  人物
        // ==================================================================
        static PlayerVisual BuildBody(Transform root, int team, List<Renderer> visuals)
        {
            Color uniform = team == 0 ? new Color(0.25f, 0.32f, 0.43f) : new Color(0.42f, 0.3f, 0.24f);
            Color pants = team == 0 ? new Color(0.2f, 0.26f, 0.35f) : new Color(0.34f, 0.25f, 0.2f);
            Color gear = new Color(0.17f, 0.19f, 0.21f);
            Color gear2 = new Color(0.23f, 0.24f, 0.22f);
            Color boot = new Color(0.1f, 0.1f, 0.11f);
            Color skinMat = new Color(0.62f, 0.49f, 0.4f);
            Color lensCol = new Color(0.14f, 0.3f, 0.34f);
            Color accent = team == 0 ? new Color(0.35f, 0.62f, 0.85f) : new Color(0.9f, 0.4f, 0.28f);

            Material mUni = Lib.Lit(uniform, 0.08f);
            Material mPants = Lib.Lit(pants, 0.06f);
            Material mGear = Lib.Lit(gear, 0.22f, 0.15f);
            Material mGear2 = Lib.Lit(gear2, 0.12f);
            Material mBoot = Lib.Lit(boot, 0.3f, 0.1f);
            Material mSkin = Lib.Lit(skinMat, 0.05f);
            Material mLens = Lib.Lit(lensCol, 0.85f, 0.6f);
            Material mAccent = Lib.Lit(accent, 0.3f);

            Transform visualRoot = Lib.Node(root, "Visual", Vector3.zero);
            PlayerVisual visual = visualRoot.gameObject.AddComponent<PlayerVisual>();

            Transform legL = Lib.Node(visualRoot, "LegL", new Vector3(-0.13f, 0.92f, 0f));
            Transform legR = Lib.Node(visualRoot, "LegR", new Vector3(0.13f, 0.92f, 0f));
            BuildLeg(legL, mPants, mGear2, mBoot, visuals, "L");
            BuildLeg(legR, mPants, mGear2, mBoot, visuals, "R");

            Transform torso = Lib.Node(visualRoot, "Torso", new Vector3(0f, 1.16f, 0f));

            Add(torso, "Chest", Vector3.zero, new Vector3(0.46f, 0.56f, 0.28f), mUni, visuals);
            Add(torso, "Vest", new Vector3(0f, 0.02f, 0.02f), new Vector3(0.5f, 0.4f, 0.33f), mGear, visuals);
            Add(torso, "PouchL", new Vector3(-0.13f, -0.1f, 0.18f), new Vector3(0.1f, 0.13f, 0.05f), mGear2, visuals);
            Add(torso, "PouchC", new Vector3(0f, -0.1f, 0.18f), new Vector3(0.1f, 0.13f, 0.05f), mGear2, visuals);
            Add(torso, "PouchR", new Vector3(0.13f, -0.1f, 0.18f), new Vector3(0.1f, 0.13f, 0.05f), mGear2, visuals);
            Add(torso, "StrapL", new Vector3(-0.14f, 0.16f, 0.15f), new Vector3(0.07f, 0.2f, 0.03f), mGear2, visuals);
            Add(torso, "StrapR", new Vector3(0.14f, 0.16f, 0.15f), new Vector3(0.07f, 0.2f, 0.03f), mGear2, visuals);
            Add(torso, "Pack", new Vector3(0f, 0.04f, -0.24f), new Vector3(0.34f, 0.4f, 0.16f), mGear2, visuals);
            Add(torso, "PackTop", new Vector3(0f, 0.26f, -0.23f), new Vector3(0.3f, 0.1f, 0.14f), mGear, visuals);
            Add(torso, "Belt", new Vector3(0f, -0.3f, 0f), new Vector3(0.48f, 0.08f, 0.3f), mGear, visuals);
            Add(torso, "Patch", new Vector3(-0.17f, 0.12f, 0.17f), new Vector3(0.09f, 0.07f, 0.02f), mAccent, visuals);

            Transform head = Lib.Node(torso, "Head", new Vector3(0f, 0.5f, 0f));
            Add(head, "Neck", new Vector3(0f, -0.12f, 0f), new Vector3(0.12f, 0.08f, 0.12f), mSkin, visuals);
            Add(head, "Skull", new Vector3(0f, 0.02f, 0f), new Vector3(0.23f, 0.25f, 0.24f), mSkin, visuals);
            Add(head, "Helmet", new Vector3(0f, 0.08f, -0.01f), new Vector3(0.27f, 0.2f, 0.28f), mGear2, visuals);
            Add(head, "Brim", new Vector3(0f, 0.05f, 0.14f), new Vector3(0.25f, 0.05f, 0.1f), mGear, visuals);
            Add(head, "Goggles", new Vector3(0f, 0.03f, 0.13f), new Vector3(0.21f, 0.08f, 0.04f), mLens, visuals);
            Add(head, "GoggleBand", new Vector3(0f, 0.03f, 0f), new Vector3(0.28f, 0.06f, 0.27f), mGear, visuals);
            Add(head, "Mask", new Vector3(0f, -0.08f, 0.1f), new Vector3(0.18f, 0.11f, 0.06f), mGear, visuals);
            Add(head, "EarL", new Vector3(-0.13f, 0.0f, 0f), new Vector3(0.04f, 0.1f, 0.1f), mGear, visuals);
            Add(head, "EarR", new Vector3(0.13f, 0.0f, 0f), new Vector3(0.04f, 0.1f, 0.1f), mGear, visuals);

            Transform armL = Lib.Node(torso, "ArmL", new Vector3(-0.3f, 0.42f, 0f));
            Transform armR = Lib.Node(torso, "ArmR", new Vector3(0.3f, 0.42f, 0f));
            BuildArm(armL, mUni, mGear, mSkin, visuals);
            BuildArm(armR, mUni, mGear, mSkin, visuals);

            visual.Bind(torso, head, legL, legR, armL, armR, armR);
            return visual;
        }

        static void BuildLeg(Transform pivot, Material pants, Material knee, Material boot,
                             List<Renderer> visuals, string side)
        {
            Add(pivot, "Thigh" + side, new Vector3(0f, -0.24f, 0f), new Vector3(0.17f, 0.44f, 0.2f), pants, visuals);
            Add(pivot, "Shin" + side, new Vector3(0f, -0.62f, 0f), new Vector3(0.145f, 0.38f, 0.17f), pants, visuals);
            Add(pivot, "Knee" + side, new Vector3(0f, -0.43f, 0.09f), new Vector3(0.16f, 0.13f, 0.07f), knee, visuals);
            Add(pivot, "Boot" + side, new Vector3(0f, -0.85f, 0.035f), new Vector3(0.165f, 0.15f, 0.26f), boot, visuals);
        }

        static void BuildArm(Transform pivot, Material sleeve, Material glove, Material skin,
                             List<Renderer> visuals)
        {
            Add(pivot, "Upper", new Vector3(0f, -0.18f, 0f), new Vector3(0.13f, 0.34f, 0.14f), sleeve, visuals);
            Add(pivot, "Lower", new Vector3(0f, -0.46f, 0.02f), new Vector3(0.115f, 0.26f, 0.12f), sleeve, visuals);
            Add(pivot, "Hand", new Vector3(0f, -0.62f, 0.03f), new Vector3(0.105f, 0.12f, 0.11f), glove, visuals);
        }

        static void Add(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
                        List<Renderer> visuals)
        {
            GameObject go = Lib.Box(parent, name, pos, size, mat, false);
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) visuals.Add(mr);
        }
    }
}
