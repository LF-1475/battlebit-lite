using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 人物动画：走路摆腿摆臂、呼吸起伏、死亡倒地。
    /// 纯脚本驱动，没有骨骼动画资产，开销几乎为零。
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        public Transform Torso;
        public Transform Head;
        public Transform LegL, LegR;
        public Transform ArmL, ArmR;
        public Transform HandR;

        public PlayerActor Owner;

        Vector3 _torsoBase;
        float _phase;
        float _bobT;
        float _deathT = -1f;
        Quaternion _baseRot;

        public void Bind(Transform torso, Transform head, Transform legL, Transform legR,
                         Transform armL, Transform armR, Transform handR)
        {
            Torso = torso; Head = head; LegL = legL; LegR = legR;
            ArmL = armL; ArmR = armR; HandR = handR;
            if (Torso != null) _torsoBase = Torso.localPosition;
            _baseRot = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
        }

        public void PlayDeath()
        {
            _deathT = 0f;
        }

        public void Revive()
        {
            _deathT = -1f;
            transform.localRotation = Quaternion.identity;   // ← 关键：不清这个就会一直“半躺”
            transform.localPosition = Vector3.zero;
            if (Torso != null) Torso.localPosition = _torsoBase;
            if (LegL != null) LegL.localRotation = Quaternion.identity;
            if (LegR != null) LegR.localRotation = Quaternion.identity;
            if (ArmL != null) ArmL.localRotation = Quaternion.Euler(ArmRestX, 0f, ArmRestZ);
            if (ArmR != null) ArmR.localRotation = Quaternion.Euler(-ArmRestX * 0.65f, 0f, -ArmRestZ);
        }

        public float ArmRestX = 72f;
        public float ArmRestZ = 8f;

        void Update()
        {
            if (Owner == null) return;
            float dt = Time.deltaTime;

            // 死亡：向侧面倒下
            if (_deathT >= 0f)
            {
                _deathT += dt;
                float k = Mathf.Clamp01(_deathT / 0.45f);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 84f, e));
                if (Torso != null)
                    Torso.localPosition = Vector3.Lerp(_torsoBase, _torsoBase + Vector3.down * 0.62f, e);
                return;
            }

            PlayerMotor m = Owner.Motor;
            float speed = m != null ? m.HorizontalSpeed : 0f;
            bool grounded = m != null && m.Grounded;
            bool sprint = m != null && m.Sprinting;

            float move01 = Mathf.Clamp01(speed / 6.9f);
            _phase += dt * Mathf.Lerp(1.4f, 11.5f, move01) * (sprint ? 1.12f : 1f);

            float amp = grounded ? Mathf.Lerp(0f, sprint ? 44f : 34f, move01) : 10f;
            float swing = Mathf.Sin(_phase) * amp;

            if (LegL != null) LegL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (LegR != null) LegR.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            // 手臂：基础是持枪姿势，走路时小幅摆动
            if (ArmL != null)
                ArmL.localRotation = Quaternion.Euler(ArmRestX + swing * 0.5f, 0f, ArmRestZ);
            if (ArmR != null)
                ArmR.localRotation = Quaternion.Euler(-ArmRestX * 0.65f - swing * 0.2f, 0f, -ArmRestZ);

            // 身体上下起伏 + 呼吸
            _bobT += dt;
            float bob = Mathf.Abs(Mathf.Cos(_phase)) * 0.045f * move01;
            float breath = Mathf.Sin(_bobT * 1.7f) * 0.008f;
            if (Torso != null)
                Torso.localPosition = _torsoBase + Vector3.up * (bob + breath);

            // 头部轻微跟随
            if (Head != null)
            {
                float nod = Mathf.Sin(_bobT * 1.25f) * 1.6f * (1f - move01);
                Head.localRotation = Quaternion.Euler(nod, 0f, 0f);
            }
        }
    }
}
