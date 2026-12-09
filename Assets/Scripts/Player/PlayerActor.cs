using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 一个"人"：本地玩家、局域网对手、单机机器人共用同一个类。
    /// Simulated 决定物理是否在本机跑；IsLocal 决定输入从哪来。
    /// </summary>
    public class PlayerActor : MonoBehaviour
    {
        public ushort Id;
        public string PlayerName = "Player";
        public int Team;
        public bool IsLocal;
        public bool IsBot;
        public bool Simulated = true;
        public bool HideOwnBody;
        /// <summary>由网络驱动（远端玩家）：本地只做移动模拟与表现，不做射击结算。</summary>
        public bool NetDriven;

        public PlayerMotor Motor;
        public PlayerLook Look;
        public PlayerHealth Health;
        public WeaponController Weapon;

        public Transform HeadPivot;
        public Transform WeaponRoot;
        public Renderer[] Visuals;
        public BotBrain Brain;
        public PlayerVisual Visual;

        public InputState Input;
        public int Kills;
        public int Deaths;

        // 网络插值
        Vector3 _fromPos, _toPos;
        float _lerpT, _lerpDur = 1f / GameConfig.SnapshotHz;
        bool _hasNet;

        public bool IsAlive { get { return Health != null && Health.Alive; } }
        public float Health01 { get { return Health == null ? 0f : (float)Health.Hp / Health.MaxHp; } }
        public Vector3 MuzzlePoint { get { return Weapon != null ? Weapon.MuzzlePosition : transform.position + Vector3.up * 1.5f; } }
        public Vector3 EyePosition { get { return Look != null ? Look.EyePosition : transform.position + Vector3.up * 1.6f; } }
        public Vector3 AimDirection { get { return Look != null ? Look.AimDirection : transform.forward; } }

        public void Bind(PlayerMotor motor, PlayerLook look, PlayerHealth health, WeaponController weapon,
                         Transform headPivot, Transform weaponRoot, Renderer[] visuals)
        {
            Motor = motor; Look = look; Health = health; Weapon = weapon;
            HeadPivot = headPivot; WeaponRoot = weaponRoot; Visuals = visuals;
        }

        // ------------------------------------------------------------------
        public void TickActor(float dt)
        {
            if (!IsAlive)
            {
                Input.ClearAll();
                return;
            }

            if (Look != null)
            {
                if (IsLocal && !IsBot)
                {
                    Vector2 look = Input.ConsumeLook();
                    if (look.sqrMagnitude > 0.00001f) Look.AddLookDelta(look.x, look.y);
                }
                float ads = Weapon != null ? Weapon.AdsLerp : 0f;
                Look.Tick(dt, ads);
            }

            if (Simulated && Motor != null) Motor.Tick(Input, dt);
            bool localWeaponControl = !NetDriven;
            if (Weapon != null) Weapon.Tick(Input, dt, localWeaponControl);
        }

        // ------------------------------------------------------------------
        public void ApplyRemote(Vector3 pos, float yaw, float pitch, bool snap)
        {
            if (Look != null) Look.SetRemote(yaw, pitch);

            // 阈值放宽到 10m，避免网络抖动时频繁硬跳
            if (snap || !_hasNet || (pos - transform.position).sqrMagnitude > 100f)
            {
                transform.position = pos;
                _fromPos = pos;
                _toPos = pos;
                _lerpT = _lerpDur;
                _hasNet = true;
                return;
            }

            _fromPos = transform.position;
            _toPos = pos;
            _lerpT = 0f;
            _hasNet = true;
        }

        public void TickInterp(float dt)
        {
            if (!_hasNet || Simulated) return;
            if (_lerpT >= _lerpDur) return;
            _lerpT += dt;
            float k = Mathf.Clamp01(_lerpT / _lerpDur);
            k = k * k * (3f - 2f * k);   // 平滑曲线，减少匀速插值的生硬感
            transform.position = Vector3.Lerp(_fromPos, _toPos, k);
        }

        // ------------------------------------------------------------------
        public void RespawnAt(Vector3 pos, float yaw)
        {
            SetVisible(true);
            CharacterController cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;

            if (Motor != null) Motor.Respawn(pos, yaw);
            if (Look != null) Look.Init(yaw, 0f);
            if (Health != null)
            {
                Health.ResetFull();
                Health.SpawnProtectUntil = Time.time + GameConfig.SpawnProtection;
            }
            if (Weapon != null) Weapon.ResetAmmo();
            if (Visual != null) Visual.Revive();

            _hasNet = false;
            transform.position = pos;
        }

        public void SetVisible(bool v)
        {
            SetRenderers(v);
            SetColliders(v);
        }

        public void SetRenderers(bool v)
        {
            bool showBody = v && !HideOwnBody;
            if (Visuals != null)
            {
                for (int i = 0; i < Visuals.Length; i++)
                    if (Visuals[i] != null) Visuals[i].enabled = showBody;
            }
        }

        public void SetColliders(bool v)
        {
            CharacterController cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = v;

            Collider[] cols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] is CharacterController) continue;
                cols[i].enabled = v;
            }
        }

        /// <summary>死亡表现：保留模型、播放倒地动画，只关碰撞与命中盒。</summary>
        public void PlayDeath()
        {
            SetColliders(false);
            SetRenderers(true);
            if (Visual != null) Visual.PlayDeath();
            Sfx.Hurt(transform.position);
        }
    }
}
