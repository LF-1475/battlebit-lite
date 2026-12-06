using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 一帧的输入快照。键鼠、触屏、机器人、网络上行全部统一成这个结构，
    /// 保证「谁是操作者」对物理和武器逻辑完全透明。
    /// </summary>
    public struct InputState
    {
        public sbyte MoveX;      // -127..127
        public sbyte MoveY;      // -127..127
        public short LookX;      // 0.01 度累积量
        public short LookY;
        public byte Buttons;

        public const byte BJump = 1;
        public const byte BCrouch = 2;
        public const byte BSprint = 4;
        public const byte BFire = 8;
        public const byte BReload = 16;
        public const byte BSwitch = 32;
        public const byte BAds = 64;

        public float MX { get { return MoveX * (1f / 127f); } }
        public float MY { get { return MoveY * (1f / 127f); } }
        public float LX { get { return LookX * 0.01f; } }
        public float LY { get { return LookY * 0.01f; } }

        public bool Has(byte b) { return (Buttons & b) != 0; }

        public void Set(byte b, bool on)
        {
            if (on) Buttons |= b;
            else Buttons = (byte)(Buttons & ~b);
        }

        public void AddLook(float dx, float dy)
        {
            int x = LookX + Mathf.RoundToInt(dx * 100f);
            int y = LookY + Mathf.RoundToInt(dy * 100f);
            LookX = (short)Mathf.Clamp(x, -32000, 32000);
            LookY = (short)Mathf.Clamp(y, -32000, 32000);
        }

        public void SetMove(float x, float y)
        {
            MoveX = (sbyte)Mathf.Clamp(Mathf.RoundToInt(x * 127f), -127, 127);
            MoveY = (sbyte)Mathf.Clamp(Mathf.RoundToInt(y * 127f), -127, 127);
        }

        public void AddButtons(byte b) { Buttons |= b; }
        public void ClearLook() { LookX = 0; LookY = 0; }
        public void ClearAll() { MoveX = 0; MoveY = 0; LookX = 0; LookY = 0; Buttons = 0; }

        public static InputState Empty { get { return default(InputState); } }

        /// <summary>取走并清空本帧累积的视角增量（消费式，避免重复应用）。</summary>
        public Vector2 ConsumeLook()
        {
            Vector2 v = new Vector2(LX, LY);
            LookX = 0;
            LookY = 0;
            return v;
        }

        public InputState Clone() { return this; }
    }
}
