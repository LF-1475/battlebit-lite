using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 单机模式的机器人。不用 NavMesh（免烘焙、免运行时导航网格），
    /// 用「朝向目标 + 侧移绕障 + 卡住检测」的行为，移动端开销极低。
    /// </summary>
    public class BotBrain : MonoBehaviour
    {
        PlayerActor _a;
        PlayerActor _target;
        bool _visible;

        float _scanTimer;
        float _shotClock;
        float _strafeTimer;
        int _strafeDir = 1;

        Vector3 _wanderTarget;
        float _wanderTimer;
        float _lastSeenTime = -99f;
        Vector3 _lastSeenPos;

        Vector3 _stuckProbe;
        float _stuckTimer;
        int _stuckStreak;

        float _skill; // 0..1

        public void Init(PlayerActor actor)
        {
            _a = actor;
            _skill = Mathf.Clamp01(GameConfig.BotDifficulty + Random.Range(-0.12f, 0.12f));
            _wanderTarget = actor.transform.position;
            _wanderTimer = Random.Range(0f, 2f);
            _stuckProbe = actor.transform.position;
            _scanTimer = Random.Range(0f, 0.15f);
        }

        // ------------------------------------------------------------------
        public void Tick(float dt)
        {
            if (_a == null || !_a.IsAlive) return;

            _scanTimer -= dt;
            if (_scanTimer <= 0f)
            {
                _scanTimer = 0.15f;
                Scan();
            }

            _a.Input.ClearAll();

            bool engaged = _visible && _target != null && _target.IsAlive;
            Vector3 wish;

            if (engaged)
            {
                _lastSeenPos = _target.transform.position;
                _lastSeenTime = Time.time;
                wish = EngageMotion(dt);
                AimAt(_target.transform.position + Vector3.up * 1.1f, dt);
                HandleFire(dt, true);
            }
            else if (Time.time - _lastSeenTime < 5f)
            {
                wish = MoveTowards(_lastSeenPos, dt);
                HandleFire(dt, false);
                // 没有目标时换个方向警戒
                Vector3 look = _lastSeenPos - _a.transform.position;
                if (look.sqrMagnitude > 0.01f) AimAt(_lastSeenPos, dt, 0.5f);
            }
            else
            {
                wish = Wander(dt);
                HandleFire(dt, false);
            }

            ApplyMove(wish);
            CheckStuck(dt);
        }

        // ------------------------------------------------------------------
        void Scan()
        {
            PlayerActor prev = _target;
            _visible = false;
            _target = null;

            if (GameRoot.I == null) return;
            var actors = GameRoot.I.Actors;
            float best = float.MaxValue;
            Vector3 eye = _a.EyePosition;

            for (int i = 0; i < actors.Count; i++)
            {
                PlayerActor o = actors[i];
                if (o == null || o == _a || !o.IsAlive || o.Team == _a.Team) continue;

                Vector3 to = o.EyePosition - eye;
                float d = to.magnitude;
                if (d > 80f) continue;
                if (d > 10f && Vector3.Dot(_a.transform.forward, to / d) < -0.2f) continue;

                RaycastHit hit;
                if (Physics.Linecast(eye, o.EyePosition, out hit, Layers.GroundMask,
                                     QueryTriggerInteraction.Ignore)) continue;

                if (d < best)
                {
                    best = d;
                    _target = o;
                    _visible = true;
                }
            }

            if (_target != prev)
            {
                _reactionGate = _target == null ? 0f : Mathf.Lerp(0.55f, 0.12f, _skill);
                _shotClock = 0f;
            }
        }

        // ------------------------------------------------------------------
        Vector3 EngageMotion(float dt)
        {
            Vector3 to = _target.transform.position - _a.transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            Vector3 dir = dist > 0.01f ? to / dist : Vector3.forward;

            Vector3 wish = Vector3.zero;
            float ideal = Mathf.Lerp(18f, 9f, _skill);

            if (dist > ideal + 3f) wish += dir;
            else if (dist < ideal - 4f) wish -= dir;

            _strafeTimer -= dt;
            if (_strafeTimer <= 0f)
            {
                _strafeTimer = Random.Range(0.7f, 1.7f);
                _strafeDir = Random.value > 0.5f ? 1 : -1;
            }
            Vector3 side = Vector3.Cross(Vector3.up, dir) * _strafeDir;
            wish += side * 0.85f;

            // 前方有墙就换边
            RaycastHit h;
            if (Physics.SphereCast(_a.transform.position + Vector3.up * 0.9f, 0.45f, wish.normalized,
                                   out h, 2.2f, Layers.GroundMask, QueryTriggerInteraction.Ignore))
            {
                wish = Vector3.Cross(Vector3.up, wish.normalized) * _strafeDir + dir * 0.3f;
            }

            return wish.sqrMagnitude > 0.001f ? wish.normalized : Vector3.zero;
        }

        Vector3 MoveTowards(Vector3 dest, float dt)
        {
            Vector3 to = dest - _a.transform.position;
            to.y = 0f;
            if (to.magnitude < 1.5f) return Vector3.zero;

            Vector3 wish = to.normalized;
            RaycastHit h;
            if (Physics.SphereCast(_a.transform.position + Vector3.up * 0.9f, 0.45f, wish,
                                   out h, 2.0f, Layers.GroundMask, QueryTriggerInteraction.Ignore))
            {
                Vector3 side = Vector3.Cross(Vector3.up, wish);
                wish = (side * (_strafeDir) + wish * 0.35f).normalized;
            }
            return wish;
        }

        Vector3 Wander(float dt)
        {
            _wanderTimer -= dt;
            Vector3 to = _wanderTarget - _a.transform.position;
            to.y = 0f;

            if (_wanderTimer <= 0f || to.magnitude < 3f)
            {
                _wanderTimer = Random.Range(4f, 8f);
                float x = Random.Range(-48f, 48f);
                float z = Random.Range(-48f, 48f);
                _wanderTarget = new Vector3(x, _a.transform.position.y, z);
            }

            Vector3 wish = MoveTowards(_wanderTarget, dt);
            if (wish.sqrMagnitude > 0.01f)
            {
                Vector3 look = wish;
                AimAt(_a.transform.position + look * 10f, dt, 0.35f);
            }
            return wish;
        }

        // ------------------------------------------------------------------
        void AimAt(Vector3 worldPoint, float dt, float agility = 1f)
        {
            float err = Mathf.Lerp(3.2f, 0.55f, _skill);

            Vector3 jitter = new Vector3(
                (Mathf.PerlinNoise(Time.time * 1.7f, _a.Id * 0.3f) - 0.5f) * 2f,
                (Mathf.PerlinNoise(_a.Id * 0.7f, Time.time * 1.3f) - 0.5f) * 2f,
                (Mathf.PerlinNoise(Time.time * 0.9f, Time.time * 1.1f) - 0.5f) * 2f);

            Vector3 aim = worldPoint + jitter * err * 0.35f;
            Vector3 to = aim - _a.EyePosition;
            if (to.sqrMagnitude < 0.01f) return;

            Vector3 n = to.normalized;
            float targetYaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
            float targetPitch = -Mathf.Asin(Mathf.Clamp(n.y, -1f, 1f)) * Mathf.Rad2Deg;

            float turn = Mathf.Lerp(190f, 720f, _skill) * agility;
            float step = turn * dt;

            float yaw = Mathf.MoveTowardsAngle(_a.Look.Yaw, targetYaw, step);
            float pitch = Mathf.MoveTowards(_a.Look.Pitch, targetPitch, step);
            _a.Look.SetRemote(yaw, pitch);
        }

        float _reactionGate;

        void HandleFire(float dt, bool hasTarget)
        {
            if (_a.Weapon == null) return;

            if (_a.Weapon.AmmoInMag <= 0)
            {
                if (!_a.Weapon.IsReloading) _a.Weapon.ForceReload();
                return;
            }

            if (!hasTarget) { _shotClock = 0f; return; }

            // 反应延迟：刚看到目标时不开火
            if (_reactionGate > 0f)
            {
                _reactionGate -= dt;
                return;
            }

            float aimError = Mathf.Abs(Mathf.DeltaAngle(_a.Look.Yaw, YawTo(_target))) +
                             Mathf.Abs(PitchTo(_target) - _a.Look.Pitch);
            if (aimError > 6f) return;

            _shotClock += dt;
            WeaponDef def = _a.Weapon.Def;
            bool auto = def.Mode == FireMode.Auto;
            float period = auto ? 0.85f : 0.62f;
            float onTime = auto ? 0.55f : 0.1f;
            float phase = _shotClock % period;

            _a.Input.Set(InputState.BFire, phase < onTime);
        }

        float YawTo(PlayerActor t)
        {
            if (t == null) return _a.Look.Yaw;
            Vector3 to = t.transform.position + Vector3.up * 1.1f - _a.EyePosition;
            return Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        }

        float PitchTo(PlayerActor t)
        {
            if (t == null) return _a.Look.Pitch;
            Vector3 to = t.transform.position + Vector3.up * 1.1f - _a.EyePosition;
            return -Mathf.Asin(Mathf.Clamp(to.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        // ------------------------------------------------------------------
        void ApplyMove(Vector3 worldWish)
        {
            if (worldWish.sqrMagnitude < 0.0001f)
            {
                _a.Input.SetMove(0f, 0f);
                return;
            }

            Vector3 fwd = Vector3.ProjectOnPlane(_a.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            float x = Vector3.Dot(worldWish, right);
            float y = Vector3.Dot(worldWish, fwd);
            _a.Input.SetMove(x, y);

            if (y > 0.6f && _target != null && Vector3.Distance(_a.transform.position, _target.transform.position) > 22f)
                _a.Input.Set(InputState.BSprint, true);
        }

        void CheckStuck(float dt)
        {
            _stuckTimer += dt;
            if (_stuckTimer < 0.6f) return;

            float moved = Vector3.Distance(_a.transform.position, _stuckProbe);
            _stuckProbe = _a.transform.position;
            _stuckTimer = 0f;

            if (moved < 0.35f) _stuckStreak++;
            else _stuckStreak = 0;

            if (_stuckStreak >= 2)
            {
                _stuckStreak = 0;
                _strafeDir = -_strafeDir;
                Vector3 rnd = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
                if (rnd.sqrMagnitude < 0.01f) rnd = Vector3.forward;
                _wanderTarget = _a.transform.position + rnd.normalized * Random.Range(6f, 14f);
                _wanderTimer = 2.5f;
                _a.Input.Set(InputState.BJump, true);
            }
        }
    }
}
