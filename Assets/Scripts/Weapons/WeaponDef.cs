using UnityEngine;

namespace BBL
{
    public enum FireMode { Semi, Burst, Auto }
    public enum WeaponClass { Assault, Carbine, SMG, DMR, Sniper, LMG, Shotgun, Pistol }
    /// <summary>开镜时的光学类型。</summary>
    public enum ScopeType { Iron = 0, RedDot = 1, Scope4x = 2, Scope8x = 3 }

    /// <summary>
    /// 一把枪的全部数值。纯数据类（不用 ScriptableObject），
    /// 这样零资产依赖、可在代码里批量定义和热调。
    /// </summary>
    [System.Serializable]
    public class WeaponDef
    {
        public byte Id;
        public string Name = "Weapon";
        public string ShortName = "WPN";
        public WeaponClass Class = WeaponClass.Assault;
        public FireMode Mode = FireMode.Auto;

        // 弹道
        public int Damage = 30;
        public float HeadshotMultiplier = 1.7f;
        public float LimbMultiplier = 0.85f;
        public int Pellets = 1;
        public float MaxRange = 250f;
        public float FalloffStart = 30f;   // 超过这个距离开始衰减
        public float FalloffEnd = 120f;    // 到这个距离到达最低伤害
        public float MinDamageMul = 0.55f;

        // 射速与弹药
        public int Rpm = 700;
        public int Magazine = 30;
        public int ReserveAmmo = 150;
        public float ReloadTime = 2.2f;
        public float ReloadEmptyTime = 2.7f;

        // 精度
        public float HipSpread = 1.6f;      // 度
        public float AdsSpread = 0.25f;
        public float MoveSpreadAdd = 1.1f;
        public float AirSpreadAdd = 2.2f;
        public float SpreadPerShot = 0.32f;
        public float SpreadMax = 4.5f;
        public float SpreadRecover = 4.5f;  // 度/秒

        // 后坐力
        public float RecoilUp = 0.55f;
        public float RecoilSide = 0.25f;
        public float RecoilRecover = 9f;

        // 姿态
        public float AdsTime = 0.22f;
        public float AdsFov = 50f;
        public float SwitchTime = 0.5f;
        public float MoveSpeedMul = 1f;

        // 表现
        public Color Tint = new Color(0.15f, 0.16f, 0.18f);
        public float ModelLength = 0.72f;
        public float TracerSpeed = 260f;

        /// <summary>开镜光学类型（红点 / 4 倍 / 8 倍）。</summary>
        public ScopeType Scope = ScopeType.RedDot;
        /// <summary>栓动上膛时间（秒）。大于 0 表示每发后必须拉栓。</summary>
        public float BoltTime = 0f;
        /// <summary>开镜时的视野放大倍率（用于 HUD 显示）。</summary>
        public float ZoomFactor = 1f;

        public float FireInterval { get { return 60f / Mathf.Max(1, Rpm); } }
        public bool IsSniper { get { return Class == WeaponClass.Sniper || Class == WeaponClass.DMR; } }

        public float DamageAtDistance(float dist)
        {
            float mul = 1f;
            if (dist > FalloffStart)
            {
                float t = Mathf.InverseLerp(FalloffStart, FalloffEnd, dist);
                mul = Mathf.Lerp(1f, MinDamageMul, t);
            }
            return Damage * mul;
        }

        const float Deg2Rad = Mathf.Deg2Rad;
        public static Vector3 ApplySpread(Vector3 dir, float spreadDeg, float randA, float randB)
        {
            if (spreadDeg <= 0.0001f) return dir;
            float radius = Mathf.Tan(spreadDeg * Deg2Rad);
            float r = Mathf.Sqrt(randA) * radius;
            float theta = randB * Mathf.PI * 2f;
            Vector3 up = Vector3.Cross(dir, Vector3.right);
            if (up.sqrMagnitude < 0.01f) up = Vector3.Cross(dir, Vector3.forward);
            up.Normalize();
            Vector3 right = Vector3.Cross(dir, up).normalized;
            return (dir + right * (Mathf.Cos(theta) * r) + up * (Mathf.Sin(theta) * r)).normalized;
        }
    }

    /// <summary>
    /// 武器库。局域网联机时双方靠 Id 对齐，不传完整数值。
    /// </summary>
    public static class WeaponCatalog
    {
        static WeaponDef[] _all;

        public static WeaponDef[] All
        {
            get { if (_all == null) Build(); return _all; }
        }

        public static WeaponDef Get(byte id)
        {
            WeaponDef[] all = All;
            for (int i = 0; i < all.Length; i++)
                if (all[i].Id == id) return all[i];
            return all[0];
        }

        public const byte IdAR = 1;
        public const byte IdMP7 = 2;
        public const byte IdSVD = 3;
        public const byte IdAWM = 4;
        public const byte IdM249 = 5;
        public const byte IdShotgun = 6;
        public const byte IdG17 = 7;
        public const byte IdSCAR = 8;

        static void Build()
        {
            _all = new WeaponDef[]
            {
                new WeaponDef {
                    Id = IdAR, Name = "K4 Assault Rifle", ShortName = "K4",
                    Class = WeaponClass.Assault, Mode = FireMode.Auto,
                    Damage = 32, HeadshotMultiplier = 1.65f, Rpm = 720,
                    Magazine = 30, ReserveAmmo = 150, ReloadTime = 2.15f, ReloadEmptyTime = 2.65f,
                    MaxRange = 250f, FalloffStart = 45f, FalloffEnd = 140f, MinDamageMul = 0.6f,
                    HipSpread = 1.7f, AdsSpread = 0.25f, MoveSpreadAdd = 1.1f, AirSpreadAdd = 2.2f,
                    SpreadPerShot = 0.3f, SpreadMax = 4.2f, SpreadRecover = 4.6f,
                    RecoilUp = 0.52f, RecoilSide = 0.22f,
                    AdsTime = 0.21f, AdsFov = 50f, SwitchTime = 0.5f, MoveSpeedMul = 1f,
                    Tint = new Color(0.17f, 0.18f, 0.2f), ModelLength = 0.78f,
                    Scope = ScopeType.RedDot, ZoomFactor = 1.45f
                },
                new WeaponDef {
                    Id = IdSCAR, Name = "SCAR Battle Rifle", ShortName = "SCAR",
                    Class = WeaponClass.Carbine, Mode = FireMode.Auto,
                    Damage = 38, HeadshotMultiplier = 1.6f, Rpm = 600,
                    Magazine = 25, ReserveAmmo = 125, ReloadTime = 2.35f, ReloadEmptyTime = 2.9f,
                    MaxRange = 260f, FalloffStart = 50f, FalloffEnd = 150f, MinDamageMul = 0.62f,
                    HipSpread = 1.9f, AdsSpread = 0.26f, MoveSpreadAdd = 1.2f, AirSpreadAdd = 2.4f,
                    SpreadPerShot = 0.42f, SpreadMax = 4.8f, SpreadRecover = 4.4f,
                    RecoilUp = 0.78f, RecoilSide = 0.32f,
                    AdsTime = 0.25f, AdsFov = 48f, SwitchTime = 0.55f, MoveSpeedMul = 0.97f,
                    Tint = new Color(0.28f, 0.25f, 0.2f), ModelLength = 0.82f,
                    Scope = ScopeType.RedDot, ZoomFactor = 1.5f
                },
                new WeaponDef {
                    Id = IdMP7, Name = "MP7 SMG", ShortName = "MP7",
                    Class = WeaponClass.SMG, Mode = FireMode.Auto,
                    Damage = 22, HeadshotMultiplier = 1.5f, Rpm = 950,
                    Magazine = 40, ReserveAmmo = 200, ReloadTime = 1.85f, ReloadEmptyTime = 2.3f,
                    MaxRange = 120f, FalloffStart = 18f, FalloffEnd = 55f, MinDamageMul = 0.45f,
                    HipSpread = 1.15f, AdsSpread = 0.42f, MoveSpreadAdd = 0.55f, AirSpreadAdd = 1.5f,
                    SpreadPerShot = 0.24f, SpreadMax = 3.6f, SpreadRecover = 5.2f,
                    RecoilUp = 0.3f, RecoilSide = 0.24f,
                    AdsTime = 0.16f, AdsFov = 58f, SwitchTime = 0.36f, MoveSpeedMul = 1.05f,
                    Tint = new Color(0.13f, 0.14f, 0.15f), ModelLength = 0.5f,
                    Scope = ScopeType.RedDot, ZoomFactor = 1.4f
                },
                new WeaponDef {
                    Id = IdSVD, Name = "SVD Marksman", ShortName = "SVD",
                    Class = WeaponClass.DMR, Mode = FireMode.Semi,
                    Damage = 58, HeadshotMultiplier = 1.85f, Rpm = 240,
                    Magazine = 10, ReserveAmmo = 60, ReloadTime = 2.6f, ReloadEmptyTime = 3.1f,
                    MaxRange = 400f, FalloffStart = 90f, FalloffEnd = 260f, MinDamageMul = 0.75f,
                    HipSpread = 2.7f, AdsSpread = 0.07f, MoveSpreadAdd = 1.8f, AirSpreadAdd = 3.2f,
                    SpreadPerShot = 0.6f, SpreadMax = 5f, SpreadRecover = 3.6f,
                    RecoilUp = 1.25f, RecoilSide = 0.45f,
                    AdsTime = 0.33f, AdsFov = 34f, SwitchTime = 0.62f, MoveSpeedMul = 0.94f,
                    Tint = new Color(0.22f, 0.19f, 0.15f), ModelLength = 1.05f, TracerSpeed = 420f,
                    Scope = ScopeType.Scope4x, ZoomFactor = 4f, BoltTime = 0f
                },
                new WeaponDef {
                    Id = IdAWM, Name = "AWM Sniper", ShortName = "AWM",
                    Class = WeaponClass.Sniper, Mode = FireMode.Semi,
                    Damage = 110, HeadshotMultiplier = 2.2f, Rpm = 45,
                    Magazine = 5, ReserveAmmo = 25, ReloadTime = 3.2f, ReloadEmptyTime = 3.7f,
                    MaxRange = 600f, FalloffStart = 150f, FalloffEnd = 400f, MinDamageMul = 0.9f,
                    HipSpread = 4.6f, AdsSpread = 0.02f, MoveSpreadAdd = 2.6f, AirSpreadAdd = 5f,
                    SpreadPerShot = 0.9f, SpreadMax = 6f, SpreadRecover = 3f,
                    RecoilUp = 2.9f, RecoilSide = 0.7f,
                    AdsTime = 0.45f, AdsFov = 18f, SwitchTime = 0.75f, MoveSpeedMul = 0.9f,
                    Tint = new Color(0.16f, 0.2f, 0.17f), ModelLength = 1.15f, TracerSpeed = 700f,
                    Scope = ScopeType.Scope8x, ZoomFactor = 8f, BoltTime = 0.78f
                },
                new WeaponDef {
                    Id = IdM249, Name = "M249 LMG", ShortName = "M249",
                    Class = WeaponClass.LMG, Mode = FireMode.Auto,
                    Damage = 29, HeadshotMultiplier = 1.55f, Rpm = 700,
                    Magazine = 100, ReserveAmmo = 200, ReloadTime = 5.4f, ReloadEmptyTime = 6f,
                    MaxRange = 220f, FalloffStart = 40f, FalloffEnd = 130f, MinDamageMul = 0.58f,
                    HipSpread = 2.5f, AdsSpread = 0.5f, MoveSpreadAdd = 1.6f, AirSpreadAdd = 3f,
                    SpreadPerShot = 0.26f, SpreadMax = 5.2f, SpreadRecover = 3.4f,
                    RecoilUp = 0.6f, RecoilSide = 0.45f,
                    AdsTime = 0.42f, AdsFov = 55f, SwitchTime = 0.85f, MoveSpeedMul = 0.85f,
                    Tint = new Color(0.2f, 0.21f, 0.17f), ModelLength = 1.0f,
                    Scope = ScopeType.RedDot, ZoomFactor = 1.45f
                },
                new WeaponDef {
                    Id = IdShotgun, Name = "M4 Pump Shotgun", ShortName = "M4SG",
                    Class = WeaponClass.Shotgun, Mode = FireMode.Semi,
                    Damage = 13, HeadshotMultiplier = 1.5f, Pellets = 9, Rpm = 90,
                    Magazine = 6, ReserveAmmo = 30, ReloadTime = 3.4f, ReloadEmptyTime = 3.9f,
                    MaxRange = 60f, FalloffStart = 8f, FalloffEnd = 28f, MinDamageMul = 0.25f,
                    HipSpread = 3.4f, AdsSpread = 2.4f, MoveSpreadAdd = 0.8f, AirSpreadAdd = 2f,
                    SpreadPerShot = 0f, SpreadMax = 3.4f, SpreadRecover = 6f,
                    RecoilUp = 2.2f, RecoilSide = 0.5f,
                    AdsTime = 0.28f, AdsFov = 62f, SwitchTime = 0.6f, MoveSpeedMul = 1f,
                    Tint = new Color(0.19f, 0.19f, 0.2f), ModelLength = 0.9f,
                    Scope = ScopeType.RedDot, ZoomFactor = 1.25f
                },
                new WeaponDef {
                    Id = IdG17, Name = "G17 Pistol", ShortName = "G17",
                    Class = WeaponClass.Pistol, Mode = FireMode.Semi,
                    Damage = 26, HeadshotMultiplier = 1.6f, Rpm = 400,
                    Magazine = 17, ReserveAmmo = 68, ReloadTime = 1.6f, ReloadEmptyTime = 2f,
                    MaxRange = 80f, FalloffStart = 20f, FalloffEnd = 60f, MinDamageMul = 0.5f,
                    HipSpread = 1.4f, AdsSpread = 0.45f, MoveSpreadAdd = 0.7f, AirSpreadAdd = 1.4f,
                    SpreadPerShot = 0.3f, SpreadMax = 3.2f, SpreadRecover = 5.5f,
                    RecoilUp = 0.55f, RecoilSide = 0.2f,
                    AdsTime = 0.12f, AdsFov = 62f, SwitchTime = 0.3f, MoveSpeedMul = 1.02f,
                    Tint = new Color(0.11f, 0.11f, 0.12f), ModelLength = 0.34f,
                    Scope = ScopeType.Iron, ZoomFactor = 1.2f
                }
            };
        }

        /// <summary>主武器池：单人模式机器人随机取，联机双方默认都拿步枪。</summary>
        public static byte[] PrimaryPool { get { return new byte[] { IdAR, IdSCAR, IdMP7, IdSVD, IdM249, IdShotgun }; } }
        public static byte DefaultPrimary { get { return IdAR; } }
        public static byte DefaultSecondary { get { return IdG17; } }
    }
}
