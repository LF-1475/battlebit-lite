using System;
using System.Text;

namespace BBL
{
    /// <summary>
    /// 极简二进制读写。协议里刻意只传整数（定点数压缩），
    /// 避免 float 序列化带来的 GC 与跨平台字节序问题。
    /// </summary>
    public class ByteWriter
    {
        byte[] _b;
        int _p;

        public ByteWriter(int cap)
        {
            _b = new byte[cap];
            _p = 0;
        }

        public int Length { get { return _p; } }
        public byte[] Data { get { return _b; } }

        public void Reset() { _p = 0; }

        public void U8(byte v) { _b[_p++] = v; }

        public void I8(sbyte v) { _b[_p++] = (byte)v; }

        public void U16(ushort v)
        {
            _b[_p++] = (byte)(v & 0xFF);
            _b[_p++] = (byte)((v >> 8) & 0xFF);
        }

        public void I16(short v)
        {
            _b[_p++] = (byte)(v & 0xFF);
            _b[_p++] = (byte)((v >> 8) & 0xFF);
        }

        public void I32(int v)
        {
            _b[_p++] = (byte)(v & 0xFF);
            _b[_p++] = (byte)((v >> 8) & 0xFF);
            _b[_p++] = (byte)((v >> 16) & 0xFF);
            _b[_p++] = (byte)((v >> 24) & 0xFF);
        }

        public void Str(string s, int max)
        {
            if (s == null) s = "";
            byte[] raw = Encoding.UTF8.GetBytes(s);
            int n = Math.Min(raw.Length, Math.Min(max, 255));
            U8((byte)n);
            for (int i = 0; i < n; i++) _b[_p++] = raw[i];
        }

        /// <summary>位置压缩：厘米精度，范围 ±327m。</summary>
        public void Pos(UnityEngine.Vector3 v)
        {
            I16(ClampShort(v.x * 100f));
            I16(ClampShort(v.y * 100f));
            I16(ClampShort(v.z * 100f));
        }

        /// <summary>方向压缩：1/10000 精度。</summary>
        public void Dir(UnityEngine.Vector3 v)
        {
            I16(ClampShort(v.x * 10000f));
            I16(ClampShort(v.y * 10000f));
            I16(ClampShort(v.z * 10000f));
        }

        public void Angle(float deg)
        {
            float d = deg % 360f;
            if (d < 0f) d += 360f;
            U16((ushort)(d * 100f));
        }

        public void Pitch(float deg)
        {
            float d = UnityEngine.Mathf.Clamp(deg, -90f, 90f);
            U16((ushort)((d + 90f) * 364f)); // 0..65520
        }

        public static short ClampShort(float v)
        {
            if (v > 32767f) return 32767;
            if (v < -32767f) return -32767;
            return (short)Math.Round(v);
        }

        public byte[] ToArray()
        {
            byte[] outb = new byte[_p];
            System.Buffer.BlockCopy(_b, 0, outb, 0, _p);
            return outb;
        }
    }

    public class ByteReader
    {
        byte[] _b;
        int _p;
        int _end;

        public ByteReader(byte[] data, int offset, int length)
        {
            _b = data;
            _p = offset;
            _end = offset + length;
        }

        public bool Remaining { get { return _p < _end; } }
        public int Position { get { return _p; } }

        public byte U8() { if (_p >= _end) return 0; return _b[_p++]; }
        public sbyte I8() { if (_p >= _end) return 0; return (sbyte)_b[_p++]; }

        public ushort U16()
        {
            if (_p + 1 >= _end) { _p = _end; return 0; }
            ushort v = (ushort)(_b[_p] | (_b[_p + 1] << 8));
            _p += 2;
            return v;
        }

        public short I16() { return (short)U16(); }

        public int I32()
        {
            if (_p + 3 >= _end) { _p = _end; return 0; }
            int v = _b[_p] | (_b[_p + 1] << 8) | (_b[_p + 2] << 16) | (_b[_p + 3] << 24);
            _p += 4;
            return v;
        }

        public string Str()
        {
            int n = U8();
            if (_p + n > _end) n = Math.Max(0, _end - _p);
            string s = Encoding.UTF8.GetString(_b, _p, n);
            _p += n;
            return s;
        }

        public UnityEngine.Vector3 Pos()
        {
            float x = I16() * 0.01f;
            float y = I16() * 0.01f;
            float z = I16() * 0.01f;
            return new UnityEngine.Vector3(x, y, z);
        }

        public UnityEngine.Vector3 Dir()
        {
            float x = I16() * 0.0001f;
            float y = I16() * 0.0001f;
            float z = I16() * 0.0001f;
            UnityEngine.Vector3 v = new UnityEngine.Vector3(x, y, z);
            if (v.sqrMagnitude < 0.0001f) v = UnityEngine.Vector3.forward;
            return v.normalized;
        }

        public float Angle() { return U16() * 0.01f; }
        public float Pitch() { return U16() / 364f - 90f; }
    }
}
