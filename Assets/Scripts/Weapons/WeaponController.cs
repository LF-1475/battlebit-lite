using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 武器控制器：射速、弹匣、换弹、切枪、散布、后坐力、ADS。
    /// 结构对齐 BattleBit 的思路：数值全在 WeaponDef，逻辑只负责状态机。
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        class Slot
        {
            public WeaponDef Def;
            public int Mag;
            public int Reserve;
            public GameObject Model;
            public Transform Muzzle;
        }

        public PlayerActor Owner;

        Slot[] _slots = new Slot[2];
        int _active;

        Transform _weaponRoot;
        float _nextFire;
        float _reloadEnd;
        float _switchEnd;
        float _spread;
        float _kick;
        float _reloadAnim, _switchAnim;
        float _reloadRotX, _reloadRotZ, _boltAnim, _boltEnd;
        bool _prevFire;
        bool _prevReload;
        bool _prevSwitch;
        bool _reloading;
        bool _reloadEmpty;
        int _burstLeft;
        float _burstAt;

        public float AdsLerp { get; private set; }
        public bool IsReloading { get { return _reloading; } }
        public WeaponDef Def { get { return _slots[_active] == null ? WeaponCatalog.Get(WeaponCatalog.IdAR) : _slots[_active].Def; } }
        public int AmmoInMag { get { return _slots[_active] == null ? 0 : _slots[_active].Mag; } }
        public int ReserveAmmo { get { return _slots[_active] == null ? 0 : _slots[_active].Reserve; } }
        public int ActiveSlot { get { return _active; } }
        public float SwitchProgress01 { get { return Mathf.Clamp01(1f - (_switchEnd - Time.time) / Mathf.Max(0.01f, Def.SwitchTime)); } }

        public Vector3 MuzzlePosition
        {
            get
            {
                Slot s = _slots[_active];
                if (s != null && s.Muzzle != null) return s.Muzzle.position;
                return Owner != null ? Owner.transform.position + Vector3.up * 1.4f : transform.position;
            }
        }

        // ------------------------------------------------------------------
        public void Init(PlayerActor owner, byte primary, byte secondary)
        {
            Owner = owner;
            _weaponRoot = owner.WeaponRoot != null ? owner.WeaponRoot : transform;

            _slots[0] = new Slot();
            _slots[0].Def = WeaponCatalog.Get(primary);
            _slots[0].Mag = _slots[0].Def.Magazine;
            _slots[0].Reserve = _slots[0].Def.ReserveAmmo;

            _slots[1] = new Slot();
            _slots[1].Def = WeaponCatalog.Get(secondary);
            _slots[1].Mag = _slots[1].Def.Magazine;
            _slots[1].Reserve = _slots[1].Def.ReserveAmmo;

            _active = 0;
            for (int i = 0; i < 2; i++)
            {
                _slots[i].Model = BuildModel(_slots[i].Def, _weaponRoot);
                _slots[i].Model.SetActive(i == 0);
                Transform mz = _slots[i].Model.transform.Find("MuzzleTip");
                _slots[i].Muzzle = mz != null ? mz : _slots[i].Model.transform;
            }
            ApplyMoveSpeed();
        }

        void ApplyMoveSpeed()
        {
            if (Owner != null && Owner.Motor != null) Owner.Motor.MoveSpeedMul = Def.MoveSpeedMul;
        }

        // ------------------------------------------------------------------
        public void Tick(InputState inp, float dt, bool localControl)
        {
            if (_slots[0] == null) return;

            float adsTarget = localControl ? (inp.Has(InputState.BAds) ? 1f : 0f) : 0f;
            if (_reloading) adsTarget = 0f;
            if (Owner != null && Owner.Motor != null && Owner.Motor.Sprinting) adsTarget = 0f;

            float adsSpeed = 1f / Mathf.Max(0.05f, Def.AdsTime);
            AdsLerp = Mathf.MoveTowards(AdsLerp, adsTarget, adsSpeed * dt);

            if (Owner != null && Owner.Motor != null) Owner.Motor.Ads = AdsLerp > 0.5f;

            _kick = Mathf.MoveTowards(_kick, 0f, dt * 6f);
            UpdateViewModel();

            _spread = Mathf.MoveTowards(_spread, 0f, Def.SpreadRecover * dt);

            if (_reloading && Time.time >= _reloadEnd) FinishReload();

            if (!localControl)
            {
                _prevFire = inp.Has(InputState.BFire);
                _prevReload = inp.Has(InputState.BReload);
                _prevSwitch = inp.Has(InputState.BSwitch);
                return;
            }

            bool fireHeld = inp.Has(InputState.BFire);
            bool fireDown = fireHeld && !_prevFire;
            bool reloadDown = inp.Has(InputState.BReload) && !_prevReload;
            bool switchDown = inp.Has(InputState.BSwitch) && !_prevSwitch;

            if (switchDown && Time.time >= _switchEnd && !_reloading) SwitchTo(1 - _active);
            if (reloadDown && !_reloading && Time.time >= _switchEnd) StartReload(_slots[_active].Mag <= 0);

            // 三连发
            if (_burstLeft > 0 && Time.time >= _burstAt)
            {
                _burstAt = Time.time + Def.FireInterval;
                _burstLeft--;
                FireOnce();
            }

            HandleFire(fireHeld, fireDown);

            _prevFire = fireHeld;
            _prevReload = inp.Has(InputState.BReload);
            _prevSwitch = inp.Has(InputState.BSwitch);
        }

        void HandleFire(bool held, bool down)
        {
            if (Time.time < _boltEnd) return;          // 栓动未完成，不能开火
            if (Time.time < _nextFire || Time.time < _switchEnd) return;

            if (_reloading)
            {
                if (down && _slots[_active].Mag > 0) CancelReload();
                else return;
            }

            if (Def.Mode == FireMode.Semi && !down) return;
            if (Def.Mode == FireMode.Burst && !down) return;
            if (Def.Mode == FireMode.Auto && !held) return;

            if (_slots[_active].Mag <= 0)
            {
                if (down) Sfx.Empty(MuzzlePosition);
                StartReload(true);
                return;
            }

            if (Def.Mode == FireMode.Burst && _burstLeft <= 0)
            {
                _burstLeft = 3;
                _burstAt = Time.time;
                return;
            }

            FireOnce();
        }

        void FireOnce()
        {
            Slot s = _slots[_active];
            s.Mag--;
            _nextFire = Time.time + Def.FireInterval;

            Vector3 dir = Owner != null && Owner.Look != null ? Owner.Look.AimDirection : transform.forward;
            Vector3 eye = Owner != null && Owner.Look != null ? Owner.Look.EyePosition : transform.position;
            float spread = CurrentSpread();

            if (Owner != null && Owner.IsLocal && Application.isMobilePlatform)
                dir = AimAssist(eye, dir, Owner);

            Sfx.Shot(Def.Id, MuzzlePosition);
            Combat.ResolveShot(Owner, eye, dir, Def, spread);

            if (Owner != null && Owner.Look != null && !Owner.IsBot)
            {
                Owner.Look.ApplyRecoil(Def.RecoilUp, Random.Range(-Def.RecoilSide, Def.RecoilSide));
                if (Owner.IsLocal) Owner.Look.AddShake(Def.RecoilUp * 0.22f);
            }

            _spread = Mathf.Min(Def.SpreadMax, _spread + Def.SpreadPerShot);
            _kick = 1f;

            // 栓动武器：每发之后强制上膛
            if (Def.BoltTime > 0f)
            {
                _boltEnd = Time.time + Def.BoltTime;
                if (Owner != null && Owner.IsLocal) Sfx.ReloadIn(MuzzlePosition);
            }

            // 客户端：把射击意图上报给主机做权威结算
            if (GameRoot.I != null && !GameRoot.I.IsServerSide && Owner != null && Owner.IsLocal)
                GameRoot.I.SendFireIntent(_active, Def.Id, dir);
        }

        public float CurrentSpread()
        {
            float s = Mathf.Lerp(Def.HipSpread, Def.AdsSpread, AdsLerp);
            if (Owner != null && Owner.Motor != null)
            {
                if (!Owner.Motor.Grounded) s += Def.AirSpreadAdd;
                else
                {
                    float speed01 = Mathf.Clamp01(Owner.Motor.HorizontalSpeed / Mathf.Max(0.1f, Owner.Motor.SprintSpeed));
                    s += Def.MoveSpreadAdd * speed01;
                }
                if (Owner.Motor.Crouching) s *= 0.8f;
            }
            return s + _spread;
        }

        // ------------------------------------------------------------------
        public void StartReload(bool empty)
        {
            if (_reloading) return;
            Slot s = _slots[_active];
            if (s.Mag >= s.Def.Magazine) return;
            if (s.Reserve <= 0)
            {
                // 简化版的"弹药补给"：避免打空后整局没法玩
                s.Reserve = s.Def.Magazine;
            }

            if (!empty) Sfx.ReloadIn(MuzzlePosition);
            else Sfx.ReloadOut(MuzzlePosition);
            _reloading = true;
            _reloadEmpty = empty;
            float time = empty ? s.Def.ReloadEmptyTime : s.Def.ReloadTime;
            _reloadEnd = Time.time + time;
            _burstLeft = 0;
        }

        void CancelReload()
        {
            _reloading = false;
            _reloadEnd = 0f;
        }

        void FinishReload()
        {
            Slot s = _slots[_active];
            int need = s.Def.Magazine - s.Mag;
            int take = Mathf.Min(need, s.Reserve);
            s.Mag += take;
            s.Reserve -= take;
            _reloading = false;
            Sfx.ReloadIn(MuzzlePosition);
        }

        public void ForceReload() { StartReload(_slots[_active].Mag <= 0); }

        void SwitchTo(int slot)
        {
            if (slot < 0 || slot > 1 || slot == _active) return;
            _active = slot;
            Sfx.Switch(MuzzlePosition);
            _slots[0].Model.SetActive(false);
            _slots[1].Model.SetActive(false);
            _slots[_active].Model.SetActive(true);
            _slots[0].Model.transform.localScale = Vector3.one;
            _slots[1].Model.transform.localScale = Vector3.one;
            _switchEnd = Time.time + Def.SwitchTime;
            _reloading = false;
            _burstLeft = 0;
            _spread = 0f;
            AdsLerp = 0f;
            ApplyMoveSpeed();
        }

        /// <summary>重生或换装备时重置弹药。</summary>
        public void ResetAmmo()
        {
            for (int i = 0; i < 2; i++)
            {
                if (_slots[i] == null) continue;
                _slots[i].Mag = _slots[i].Def.Magazine;
                _slots[i].Reserve = _slots[i].Def.ReserveAmmo;
            }
            _reloading = false;
            _spread = 0f;
            _burstLeft = 0;
            _nextFire = 0f;
            _switchEnd = 0f;
            AdsLerp = 0f;
            ApplyMoveSpeed();
        }

        /// <summary>网络快照同步：主机告诉客户端对手在用什么枪、还有多少弹。</summary>
        public void NetSetWeaponState(byte weaponId, int mag)
        {
            bool found = false;
            for (int i = 0; i < 2; i++)
            {
                if (_slots[i] != null && _slots[i].Def.Id == weaponId)
                {
                    bool changed = _active != i;
                    _active = i;
                    _slots[i].Mag = mag;
                    if (changed)
                    {
                        _slots[0].Model.SetActive(i == 0);
                        _slots[1].Model.SetActive(i == 1);
                    }
                    found = true;
                    break;
                }
            }
            if (!found) return;
        }

        /// <summary>移动端辅助瞄准：视线附近 60m 内的敌人会被轻微吸附。</summary>
        static Vector3 AimAssist(Vector3 eye, Vector3 dir, PlayerActor shooter)
        {
            if (GameRoot.I == null) return dir;
            var actors = GameRoot.I.Actors;
            float bestAngle = 7.5f;
            Vector3 best = dir;
            for (int i = 0; i < actors.Count; i++)
            {
                PlayerActor a = actors[i];
                if (a == null || a == shooter || !a.IsAlive || a.Team == shooter.Team) continue;
                Vector3 to = a.transform.position + Vector3.up * 1.15f - eye;
                float dist = to.magnitude;
                if (dist > 60f || dist < 1.5f) continue;
                float ang = Vector3.Angle(dir, to);
                if (ang < bestAngle)
                {
                    bestAngle = ang;
                    best = to.normalized;
                }
            }
            if (bestAngle >= 7.5f) return dir;
            float strength = Mathf.Lerp(0.55f, 0.22f, bestAngle / 7.5f);
            return Vector3.Lerp(dir, best, strength).normalized;
        }

        // ------------------------------------------------------------------
        void UpdateViewModel()
        {
            if (_weaponRoot == null) return;

            // 换弹分三段：卸弹匣 → 装弹匣 → 拉栓回位
            float reloadTarget = 0f, rotXTarget = 0f, rotZTarget = 0f;
            if (_reloading)
            {
                float total = _reloadEmpty ? Def.ReloadEmptyTime : Def.ReloadTime;
                float t = 1f - Mathf.Clamp01((_reloadEnd - Time.time) / Mathf.Max(0.01f, total));

                if (t < 0.28f)                       // ① 卸弹匣：下沉、侧翻
                {
                    float k = t / 0.28f;
                    reloadTarget = k;
                    rotZTarget = -34f * k;
                    rotXTarget = 14f * k;
                }
                else if (t < 0.62f)                  // ② 装弹匣：抖动着回正
                {
                    float k = (t - 0.28f) / 0.34f;
                    reloadTarget = 1f - k * 0.34f;
                    rotZTarget = -34f + 30f * k;
                    rotXTarget = 14f - 10f * k;
                    reloadTarget += Mathf.Sin(k * 22f) * 0.04f;
                }
                else if (t < 0.86f)                  // ③ 拉栓：枪身前后抽动
                {
                    float k = (t - 0.62f) / 0.24f;
                    float pulse = Mathf.Sin(k * Mathf.PI);
                    reloadTarget = 0.66f - 0.3f * pulse;
                    rotZTarget = -4f;
                    rotXTarget = 4f - 6f * pulse;
                }
                else                                 // ④ 回位
                {
                    float k = (t - 0.86f) / 0.14f;
                    reloadTarget = 0.36f * (1f - k);
                    rotZTarget = -4f * (1f - k);
                    rotXTarget = 4f * (1f - k);
                }
            }
            _reloadAnim = Mathf.Lerp(_reloadAnim, reloadTarget, Time.deltaTime * 18f);
            _reloadRotX = Mathf.Lerp(_reloadRotX, rotXTarget, Time.deltaTime * 18f);
            _reloadRotZ = Mathf.Lerp(_reloadRotZ, rotZTarget, Time.deltaTime * 18f);

            // 栓动上膛动画
            float boltK = 0f;
            if (Time.time < _boltEnd)
            {
                float p = 1f - (_boltEnd - Time.time) / Mathf.Max(0.01f, Def.BoltTime);
                boltK = Mathf.Sin(Mathf.Clamp01(p) * Mathf.PI);
            }
            _boltAnim = Mathf.Lerp(_boltAnim, boltK, Time.deltaTime * 22f);

            // 切枪：新枪从下方抬起
            float switchTarget = 0f;
            if (Time.time < _switchEnd)
                switchTarget = Mathf.Clamp01((_switchEnd - Time.time) / Mathf.Max(0.05f, Def.SwitchTime));
            _switchAnim = Mathf.Lerp(_switchAnim, switchTarget, Time.deltaTime * 20f);

            Vector3 hip = new Vector3(0.19f, -0.17f, 0.42f);
            Vector3 ads = new Vector3(0f, -0.085f, 0.33f);
            Vector3 pos = Vector3.Lerp(hip, ads, AdsLerp);

            // 后坐
            pos += Vector3.back * (_kick * 0.045f);
            // 换弹位移
            pos += Vector3.down * (_reloadAnim * 0.2f) + Vector3.back * (_reloadAnim * 0.05f);
            // 栓动：轻微前后抽动
            pos += Vector3.back * (_boltAnim * 0.08f) + Vector3.down * (_boltAnim * 0.03f);
            // 切枪位移
            pos += Vector3.down * (_switchAnim * 0.34f) + Vector3.left * (_switchAnim * 0.12f);

            // 开镜时把枪身收掉：眼睛贴镜片，不能有建模挡视线
            float adsHide = Mathf.InverseLerp(0.72f, 0.96f, AdsLerp);
            float sc = Mathf.Lerp(1f, 0.02f, adsHide);
            for (int i = 0; i < 2; i++)
            {
                if (_slots[i] == null || _slots[i].Model == null) continue;
                Vector3 ls = _slots[i].Model.transform.localScale;
                float want = (i == _active) ? sc : ls.x;
                if (Mathf.Abs(ls.x - want) > 0.001f)
                    _slots[i].Model.transform.localScale = new Vector3(want, want, want);
            }

            _weaponRoot.localPosition = pos;
            _weaponRoot.localRotation = Quaternion.Euler(
                -_kick * 2.2f + _reloadRotX + _switchAnim * 18f + _boltAnim * -12f,
                _reloadAnim * 14f + _boltAnim * 16f,
                _reloadRotZ + _switchAnim * 10f);

            if (Owner != null && Owner.Look != null && Owner.Look.Cam != null)
            {
                float fov = Mathf.Lerp(Owner.Look.BaseFov, Def.AdsFov, AdsLerp);
                Owner.Look.Cam.fieldOfView = fov;
            }
        }

        // ------------------------------------------------------------------
        /// <summary>用方块拼一把枪，零资产方案。+Z 为枪口方向。</summary>
        GameObject BuildModel(WeaponDef def, Transform parent)
        {
            GameObject root = new GameObject("W_" + def.ShortName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;

            Material body = Lib.Lit(def.Tint, 0.32f, 0.15f);
            Material dark = Lib.Lit(new Color(0.09f, 0.09f, 0.1f), 0.25f, 0.1f);
            Material accent = Lib.Lit(new Color(0.75f, 0.66f, 0.3f), 0.4f, 0.3f);
            float L = def.ModelLength;

            Lib.Box(root.transform, "Receiver", new Vector3(0f, 0f, L * 0.12f),
                    new Vector3(0.07f, 0.1f, L * 0.55f), body, false);
            Lib.Box(root.transform, "Handguard", new Vector3(0f, 0.005f, L * 0.5f),
                    new Vector3(0.058f, 0.07f, L * 0.32f), dark, false);
            Lib.Box(root.transform, "Barrel", new Vector3(0f, 0.012f, L * 0.78f),
                    new Vector3(0.026f, 0.026f, L * 0.24f), dark, false);
            Lib.Box(root.transform, "Magazine", new Vector3(0f, -0.105f, L * 0.06f),
                    new Vector3(0.052f, 0.16f, 0.075f), dark, false);
            Lib.Box(root.transform, "Grip", new Vector3(0f, -0.095f, L * -0.08f),
                    new Vector3(0.048f, 0.13f, 0.06f), dark, false);
            Lib.Box(root.transform, "Stock", new Vector3(0f, 0.005f, L * -0.3f),
                    new Vector3(0.05f, 0.075f, L * 0.24f), body, false);

            // 瞄具
            if (def.IsSniper)
            {
                Lib.Box(root.transform, "Scope", new Vector3(0f, 0.085f, L * 0.16f),
                        new Vector3(0.035f, 0.045f, L * 0.34f), dark, false);
                Lib.Box(root.transform, "ScopeLens", new Vector3(0f, 0.085f, L * 0.33f),
                        new Vector3(0.03f, 0.03f, 0.01f), accent, false);
            }
            else
            {
                Lib.Box(root.transform, "Rail", new Vector3(0f, 0.065f, L * 0.2f),
                        new Vector3(0.02f, 0.014f, L * 0.3f), dark, false);
                Lib.Box(root.transform, "Sight", new Vector3(0f, 0.082f, L * 0.12f),
                        new Vector3(0.014f, 0.022f, 0.014f), accent, false);
            }

            Transform tip = Lib.Node(root.transform, "MuzzleTip", new Vector3(0f, 0.012f, L * 0.92f));
            return root;
        }
    }
}
