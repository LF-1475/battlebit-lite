using UnityEngine;

namespace BBL
{
    public struct ShotHit
    {
        public bool Valid;
        public Vector3 Point;
        public Vector3 Normal;
        public PlayerActor Victim;
        public BodyPart Part;
        public int Damage;
        public float Distance;
    }

    /// <summary>
    /// 弹道与伤害结算。所有伤害只在服务端（单机或局域网主机）产生，
    /// 客户端只负责把方向报上去和播放表现。
    /// </summary>
    public static class Combat
    {
        static readonly RaycastHit[] _buf = new RaycastHit[32];

        /// <summary>单条弹道求交：跳过自己、跳过角色控制器，取最近的有效命中。</summary>
        public static ShotHit Cast(Vector3 origin, Vector3 dir, float maxDist, PlayerActor shooter)
        {
            ShotHit res = new ShotHit();
            res.Point = origin + dir * maxDist;
            res.Normal = -dir;
            res.Distance = maxDist;

            int n = Physics.RaycastNonAlloc(origin, dir, _buf, maxDist, Layers.ShootMask,
                                            QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = _buf[i];
                if (h.collider == null) continue;
                if (h.distance >= best) continue;
                if (h.collider.gameObject.layer == Layers.Body) continue;
                if (shooter != null && h.collider.transform.IsChildOf(shooter.transform)) continue;

                best = h.distance;
                res.Valid = true;
                res.Point = h.point;
                res.Normal = h.normal;
                res.Distance = h.distance;

                Hitbox hb = Hitbox.From(h.collider);
                if (hb != null && hb.Owner != null && hb.Owner != shooter)
                {
                    res.Victim = hb.Owner;
                    res.Part = hb.Part;
                }
                else
                {
                    res.Victim = null;
                }
            }
            return res;
        }

        /// <summary>
        /// 开一枪：处理散布、多弹丸、距离衰减、部位倍率，并播放曳光与命中特效。
        /// 只有 server 侧会真的掉血。
        /// </summary>
        public static ShotHit ResolveShot(PlayerActor shooter, Vector3 eyeOrigin, Vector3 dir,
                                          WeaponDef def, float spreadDeg)
        {
            bool server = GameRoot.I != null && GameRoot.I.IsServerSide;
            Vector3 muzzle = shooter != null ? shooter.MuzzlePoint : eyeOrigin;

            ShotHit primary = new ShotHit();
            int pellets = Mathf.Max(1, def.Pellets);

            for (int p = 0; p < pellets; p++)
            {
                Vector3 d = WeaponDef.ApplySpread(dir, spreadDeg, Random.value, Random.value);
                ShotHit hit = Cast(eyeOrigin, d, def.MaxRange, shooter);

                // 先算伤害，再拷贝到 primary（否则 primary.Damage 永远是 0）
                if (hit.Valid && hit.Victim != null)
                {
                    float dmg = def.DamageAtDistance(hit.Distance);
                    if (hit.Part == BodyPart.Head) dmg *= def.HeadshotMultiplier;
                    else if (hit.Part == BodyPart.Limb) dmg *= def.LimbMultiplier;
                    hit.Damage = Mathf.Max(1, Mathf.RoundToInt(dmg));
                }

                if (p == 0) primary = hit;

                if (hit.Valid)
                {
                    if (server && hit.Victim != null && hit.Victim.Health != null && hit.Victim.Health.Alive)
                    {
                        ApplyDamage(hit.Victim, hit.Damage, shooter, hit.Part, hit.Point);
                    }
                    else if (hit.Victim == null)
                    {
                        if (Fx.I != null) Fx.I.Impact(hit.Point, hit.Normal);
                        Sfx.HitWall(hit.Point);
                    }
                }
            }

            if (Fx.I != null)
            {
                Fx.I.Tracer(muzzle, primary.Point, def.IsSniper ? 5f : 7f);
                Fx.I.Muzzle(muzzle, dir);
            }

            // 本地玩家打到人：屏幕命中反馈
            if (shooter != null && shooter.IsLocal)
            {
                if (primary.Victim != null)
                {
                    bool head = primary.Part == BodyPart.Head;
                    if (head) Sfx.HitHead(primary.Point); else Sfx.HitBody(primary.Point);
                    if (Application.isMobilePlatform) Handheld.Vibrate();
                    if (GameRoot.I != null) GameRoot.I.NotifyLocalHit(primary.Damage, head);
                }
            }

            return primary;
        }

        public static void ApplyDamage(PlayerActor victim, int amount, PlayerActor attacker,
                                       BodyPart part, Vector3 at)
        {
            if (GameRoot.I == null || !GameRoot.I.IsServerSide) return;
            if (victim == null || victim.Health == null || !victim.Health.Alive) return;

            bool head = part == BodyPart.Head;
            int dealt = victim.Health.ServerDamage(amount, attacker, head);
            if (dealt <= 0) return;

            if (Fx.I != null) Fx.I.Blood(at, head ? 1.4f : 1f);
            GameRoot.I.OnDamageDealt(victim, attacker, dealt, part);
        }
    }
}
