using System;
using System.Collections.Generic;
using System.Net;
using UnityEngine;

namespace BBL
{
    public enum MsgType : byte
    {
        Hello = 1,
        Welcome = 2,
        Reject = 3,
        PlayerJoin = 4,
        PlayerLeave = 5,
        Snapshot = 6,
        Input = 7,
        Fire = 8,
        FireResult = 9,
        Kill = 10,
        Respawn = 11,
        MatchState = 12,
        Ping = 13,
        Pong = 14,
        Bye = 15,
        SetLoadout = 16,
        Discover = 17,
        DiscoverReply = 18
    }

    /// <summary>
    /// 自定义 UDP 可靠层。每个包 9 字节头：flags / seq / ackSeq / ackBits。
    /// 允许丢包重传、乱序重组、重复丢弃；不实现分片（单包 &lt; 1200 字节）。
    /// </summary>
    public class NetChannel
    {
        public const int HeaderSize = 9;
        public const byte FlagReliable = 1;

        struct Pending
        {
            public byte[] data;
            public float nextRetry;
            public int retries;
        }

        ushort _outSeq;
        ushort _ackSeq;
        uint _ackBits;
        bool _ackValid;

        readonly Dictionary<ushort, Pending> _pending = new Dictionary<ushort, Pending>();
        readonly List<ushort> _expired = new List<ushort>();

        public int PendingCount { get { return _pending.Count; } }

        public void ClearPending()
        {
            _pending.Clear();
            Broken = false;
        }
        public bool Broken { get; private set; }

        // ------------------------------------------------------------------
        /// <summary>把上层 payload 包成网络包。reliable=true 时进入重传队列。</summary>
        public byte[] Wrap(byte[] payload, int len, bool reliable, float now)
        {
            _outSeq++;
            byte[] packet = new byte[HeaderSize + len];
            packet[0] = reliable ? FlagReliable : (byte)0;
            packet[1] = (byte)(_outSeq & 0xFF);
            packet[2] = (byte)((_outSeq >> 8) & 0xFF);
            packet[3] = (byte)(_ackSeq & 0xFF);
            packet[4] = (byte)((_ackSeq >> 8) & 0xFF);
            packet[5] = (byte)(_ackBits & 0xFF);
            packet[6] = (byte)((_ackBits >> 8) & 0xFF);
            packet[7] = (byte)((_ackBits >> 16) & 0xFF);
            packet[8] = (byte)((_ackBits >> 24) & 0xFF);
            Buffer.BlockCopy(payload, 0, packet, HeaderSize, len);

            if (reliable)
            {
                Pending p = new Pending();
                p.data = packet;
                p.nextRetry = now + GameConfig.NetRetryInterval;
                p.retries = 0;
                _pending[_outSeq] = p;
            }
            return packet;
        }

        /// <summary>解析收到的包，返回 payload（无重复时），null 表示重复包。</summary>
        public byte[] Unwrap(byte[] packet, int len, float now, out bool reliable)
        {
            reliable = false;
            if (len < HeaderSize) return null;

            byte flags = packet[0];
            reliable = (flags & FlagReliable) != 0;
            ushort seq = (ushort)(packet[1] | (packet[2] << 8));
            ushort ackSeq = (ushort)(packet[3] | (packet[4] << 8));
            uint bits = (uint)(packet[5] | (packet[6] << 8) | (packet[7] << 16) | (packet[8] << 24));

            ApplyAck(ackSeq, bits);
            bool isNew = MarkReceived(seq);
            if (reliable && !isNew) return null;

            byte[] payload = new byte[len - HeaderSize];
            Buffer.BlockCopy(packet, HeaderSize, payload, 0, payload.Length);
            return payload;
        }

        void ApplyAck(ushort ackSeq, uint bits)
        {
            if (_pending.Count == 0) return;
            _expired.Clear();
            foreach (KeyValuePair<ushort, Pending> kv in _pending)
            {
                short d = (short)(ackSeq - kv.Key);
                if (d >= 0 && d < 32 && (bits & (1u << d)) != 0) _expired.Add(kv.Key);
            }
            for (int i = 0; i < _expired.Count; i++) _pending.Remove(_expired[i]);
        }

        bool MarkReceived(ushort seq)
        {
            if (!_ackValid)
            {
                _ackValid = true;
                _ackSeq = seq;
                _ackBits = 1u;
                return true;
            }

            short diff = (short)(seq - _ackSeq);
            if (diff > 0)
            {
                if (diff >= 32) _ackBits = 0u;
                else _ackBits = _ackBits << diff;
                _ackBits |= 1u;
                _ackSeq = seq;
                return true;
            }

            int back = -diff;
            if (back >= 32) return true;
            if ((_ackBits & (1u << back)) != 0) return false;
            _ackBits |= 1u << back;
            return true;
        }

        /// <summary>重传超时的可靠包，返回需要重发的包列表。</summary>
        public void CollectResends(float now, List<byte[]> outList)
        {
            if (_pending.Count == 0) return;
            _expired.Clear();
            foreach (KeyValuePair<ushort, Pending> kv in _pending)
            {
                if (now < kv.Value.nextRetry) continue;
                Pending p = kv.Value;
                p.retries++;
                p.nextRetry = now + GameConfig.NetRetryInterval * (1f + p.retries * 0.35f);
                if (p.retries > GameConfig.NetMaxRetries)
                {
                    _expired.Add(kv.Key);
                    Broken = true;
                    continue;
                }
                _pending[kv.Key] = p;
                outList.Add(p.data);
            }
            for (int i = 0; i < _expired.Count; i++) _pending.Remove(_expired[i]);
        }
    }
}
