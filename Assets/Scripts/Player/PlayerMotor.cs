using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 基于 CharacterController 的角色移动。主机与客户端使用同一份代码：
    /// 客户端本地预测、主机权威模拟，输入统一来自 InputState。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        public const float StandHeight = 1.8f;
        public const float CrouchHeight = 1.2f;
        public const float Radius = 0.35f;

        public float WalkSpeed = 4.8f;
        public float SprintSpeed = 6.9f;
        public float CrouchSpeed = 2.2f;
        public float AdsSpeed = 3.1f;
        public float JumpHeight = 1.15f;
        public float Gravity = -22f;
        public float GroundAccel = 42f;
        public float AirAccel = 9f;
        public float GroundFriction = 14f;
        public float MoveSpeedMul = 1f;      // 由当前武器决定

        public bool Grounded { get; private set; }
        public bool Crouching { get; private set; }
        public bool Sprinting { get; private set; }
        public bool Ads { get; set; }
        public float HorizontalSpeed { get { return new Vector2(_vel.x, _vel.z).magnitude; } }
        public Vector3 Velocity { get { return _vel + Vector3.up * _vy; } }

        CharacterController _cc;
        Vector3 _vel;
        float _vy;
        float _curHeight = StandHeight;
        float _jumpBuffer;
        float _stepAccum;

        /// <summary>落地事件（用于脚步声/摄像机下沉）。</summary>
        public System.Action<float> OnLanded;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _cc.radius = Radius;
            _cc.height = StandHeight;
            _cc.center = new Vector3(0f, StandHeight * 0.5f, 0f);
            _cc.slopeLimit = 50f;
            _cc.stepOffset = 0.42f;
            _cc.skinWidth = 0.03f;
            _cc.minMoveDistance = 0f;
        }

        public void Respawn(Vector3 pos, float yaw)
        {
            _cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _cc.enabled = true;
            _vel = Vector3.zero;
            _vy = 0f;
            _curHeight = StandHeight;
            _cc.height = StandHeight;
            _cc.center = new Vector3(0f, StandHeight * 0.5f, 0f);
            Crouching = false;
            Sprinting = false;
            Ads = false;
        }

        public void Teleport(Vector3 pos)
        {
            _cc.enabled = false;
            transform.position = pos;
            _cc.enabled = true;
            _vel = Vector3.zero;
            _vy = 0f;
        }

        public void Tick(InputState inp, float dt)
        {
            if (dt <= 0f) return;

            // ---- 姿态 ----
            bool wantCrouch = inp.Has(InputState.BCrouch);
            if (wantCrouch && !Crouching) TrySetCrouch(true);
            else if (!wantCrouch && Crouching && CanStand()) TrySetCrouch(false);

            float wishX = inp.MX;
            float wishY = inp.MY;
            if (Crouching) { wishX *= 0.75f; wishY *= 0.75f; }

            Sprinting = inp.Has(InputState.BSprint) && !Crouching && !Ads && inp.MY > 0.35f;

            // ---- 目标水平速度 ----
            float targetSpeed;
            if (Ads) targetSpeed = AdsSpeed;
            else if (Crouching) targetSpeed = CrouchSpeed;
            else if (Sprinting) targetSpeed = SprintSpeed;
            else targetSpeed = WalkSpeed;
            targetSpeed *= MoveSpeedMul;

            Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);

            Vector3 wishDir = (fwd * wishY + right * wishX);
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

            Vector3 targetVel = wishDir * targetSpeed;
            float accel = Grounded ? GroundAccel : AirAccel;

            Vector3 flat = new Vector3(_vel.x, 0f, _vel.z);
            flat = Vector3.MoveTowards(flat, targetVel, accel * dt);

            if (Grounded && wishDir.sqrMagnitude < 0.0001f)
            {
                // 摩擦：松开方向键后快速停下，但受击/爆炸的额外速度保留一点
                flat = Vector3.MoveTowards(flat, Vector3.zero, GroundFriction * dt);
            }

            _vel.x = flat.x;
            _vel.z = flat.z;

            // ---- 跳跃 ----
            if (inp.Has(InputState.BJump)) _jumpBuffer = 0.12f;
            else _jumpBuffer -= dt;

            if (_jumpBuffer > 0f && Grounded)
            {
                _vy = Mathf.Sqrt(2f * Mathf.Abs(Gravity) * JumpHeight);
                _jumpBuffer = 0f;
                Grounded = false;
            }

            // ---- 重力 ----
            if (Grounded && _vy < 0f) _vy = -2f;
            _vy += Gravity * dt;
            if (_vy < -60f) _vy = -60f;

            // ---- 位移 ----
            bool wasGrounded = Grounded;
            Vector3 motion = new Vector3(_vel.x, 0f, _vel.z) * dt + Vector3.up * (_vy * dt);
            CollisionFlags flags = _cc.Move(motion);

            if ((flags & CollisionFlags.Above) != 0 && _vy > 0f) _vy = 0f;

            Grounded = _cc.isGrounded;
            if (!Grounded && _vy <= 0f)
            {
                // CharacterController 在斜坡上偶尔漏报，补一次脚下射线
                Grounded = Physics.Raycast(transform.position + Vector3.up * 0.25f, Vector3.down,
                                           0.45f, ~0, QueryTriggerInteraction.Ignore);
            }
            if (Grounded && _vy < 0f) _vy = 0f;

            if (!wasGrounded && Grounded)
            {
                if (OnLanded != null) OnLanded(-_vy);
                Sfx.Land(transform.position);
            }

            // 脚步声：按走过的距离触发
            if (Grounded && HorizontalSpeed > 1.2f)
            {
                _stepAccum += HorizontalSpeed * dt;
                float stride = Sprinting ? 2.0f : (Crouching ? 2.6f : 1.7f);
                if (_stepAccum >= stride)
                {
                    _stepAccum = 0f;
                    Sfx.Step(transform.position, Crouching ? 0.22f : (Sprinting ? 0.5f : 0.36f));
                }
            }
            else _stepAccum = 0f;
        }

        void TrySetCrouch(bool on)
        {
            if (!on && !CanStand()) return;
            Crouching = on;
            float target = on ? CrouchHeight : StandHeight;
            _curHeight = Mathf.MoveTowards(_curHeight, target, 6f * Time.deltaTime);
            _cc.height = _curHeight;
            _cc.center = new Vector3(0f, _curHeight * 0.5f, 0f);
        }

        public void SmoothHeightStep(float dt)
        {
            float target = Crouching ? CrouchHeight : StandHeight;
            if (Mathf.Abs(_curHeight - target) > 0.001f)
            {
                _curHeight = Mathf.MoveTowards(_curHeight, target, 6f * dt);
                _cc.height = _curHeight;
                _cc.center = new Vector3(0f, _curHeight * 0.5f, 0f);
            }
        }

        bool CanStand()
        {
            Vector3 origin = transform.position + Vector3.up * (CrouchHeight - Radius + 0.05f);
            float dist = StandHeight - CrouchHeight + 0.1f;
            return !Physics.SphereCast(origin, Radius * 0.95f, Vector3.up, out _, dist,
                                       ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>消耗并返回本帧剩余速度大小（供脚步声与 HUD 使用）。</summary>
        public float StepDistance(float dt) { return HorizontalSpeed * dt; }
    }
}
