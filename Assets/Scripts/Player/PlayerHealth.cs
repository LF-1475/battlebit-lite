using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 生命值。只有服务端（单机或局域网主机）会调用 ServerDamage，
    /// 客户端收到快照后直接 SetHp，不做本地结算。
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        public int MaxHp = 100;
        public int Hp { get; private set; }
        public bool Alive { get; private set; }
        public float LastDamageTime { get; private set; }
        public PlayerActor LastAttacker { get; private set; }
        public float SpawnProtectUntil;

        public System.Action<PlayerActor, int, PlayerActor, bool> OnDamagedServer; // victim, amount, attacker, headshot
        public System.Action<int> OnHpChanged;

        void Awake()
        {
            Hp = MaxHp;
            Alive = true;
        }

        public void ResetFull()
        {
            Hp = MaxHp;
            Alive = true;
            LastAttacker = null;
            if (OnHpChanged != null) OnHpChanged(Hp);
        }

        public bool IsProtected { get { return Time.time < SpawnProtectUntil; } }

        /// <summary>服务端结算入口，返回实际扣除量。</summary>
        public int ServerDamage(int amount, PlayerActor attacker, bool headshot)
        {
            if (!Alive || amount <= 0) return 0;
            if (IsProtected && attacker != null && attacker != GetComponent<PlayerActor>()) return 0;

            Hp -= amount;
            LastDamageTime = Time.time;
            LastAttacker = attacker;
            if (OnDamagedServer != null) OnDamagedServer(GetComponent<PlayerActor>(), amount, attacker, headshot);

            if (Hp <= 0)
            {
                Hp = 0;
                Alive = false;
            }
            if (OnHpChanged != null) OnHpChanged(Hp);
            return amount;
        }

        public void SetHp(int hp)
        {
            hp = Mathf.Clamp(hp, 0, MaxHp);
            bool damaged = hp < Hp;
            bool changed = hp != Hp || (hp > 0) != Alive;
            Hp = hp;
            Alive = hp > 0;

            if (damaged)
            {
                PlayerActor self = GetComponent<PlayerActor>();
                if (self != null && self.IsLocal)
                {
                    if (PostFx.I != null) PostFx.I.FlashHurt(Mathf.Clamp01((Hp <= 0 ? 0.9f : 0.55f)));
                    if (self.Look != null) self.Look.AddShake(0.55f);
                    Sfx.Hurt(transform.position);
                }
            }

            if (changed && OnHpChanged != null) OnHpChanged(Hp);
        }
    }
}
