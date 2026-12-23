using System;
using System.Collections.Generic;
using System.Net;
using UnityEngine;

namespace BBL
{
    /// <summary>局域网主机端。只负责收发与连接管理，游戏逻辑回调给 GameRoot。</summary>
    public class NetHost
    {
        public class Conn
        {
            public IPEndPoint ep;
            public NetChannel ch = new NetChannel();
            public ushort playerId;
            public string name = "Player";
            public float lastRecv;
            public bool welcomed;
        }

        NetSocket _sock;
        readonly Dictionary<string, Conn> _conns = new Dictionary<string, Conn>();
        readonly ByteWriter _w = new ByteWriter(GameConfig.MaxPacketSize);
        readonly List<byte[]> _resend = new List<byte[]>();
        ushort _nextId = 1;

        public bool Running { get; private set; }
        public int Port { get; private set; }
        public string RoomName = "LAN Duel";
        public int MapSeed = 20240101;
        public int ConnCount { get { return _conns.Count; } }

        public Action<ushort, string> OnJoin;
        public Action<ushort> OnLeave;
        public Action<ushort, MsgType, ByteReader> OnMessage;

        public bool Start(int port, string roomName, out string error)
        {
            Port = port;
            RoomName = roomName;
            _sock = new NetSocket();
            if (!_sock.Open(port, true, out error)) return false;
            Running = true;
            return true;
        }

        /// <summary>向公网中继声明自己是房主（用监听端口发出，源地址才一致）。</summary>
        public void RegisterTo(string serverIp, int port, string roomName)
        {
            IPAddress addr;
            if (!IPAddress.TryParse(serverIp, out addr)) return;
            try
            {
                string nm = string.IsNullOrEmpty(roomName) ? "房主" : roomName;
                byte[] nb = System.Text.Encoding.UTF8.GetBytes(nm);
                int nl = Mathf.Min(nb.Length, 32);

                byte[] pkt = new byte[NetChannel.HeaderSize + 1 + 1 + nl + 2];
                pkt[NetChannel.HeaderSize] = 250;          // REGISTER
                pkt[NetChannel.HeaderSize + 1] = (byte)nl;
                for (int i = 0; i < nl; i++) pkt[NetChannel.HeaderSize + 2 + i] = nb[i];
                pkt[pkt.Length - 2] = (byte)(port & 0xFF);
                pkt[pkt.Length - 1] = (byte)((port >> 8) & 0xFF);

                _sock.Send(pkt, pkt.Length, new IPEndPoint(addr, port));
                UnityEngine.Debug.Log("[BBL] 已向中继注册房间: " + nm + " → " + serverIp + ":" + port);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[BBL] 中继注册失败: " + e.Message);
            }
        }

        public void Stop()
        {
            if (!Running) return;
            Running = false;
            Broadcast(MsgType.Bye, null, false, 65535);
            _sock.Close();
            _conns.Clear();
        }

        public ushort IdOf(Conn c) { return c == null ? (ushort)0 : c.playerId; }

        Conn Find(ushort id)
        {
            foreach (KeyValuePair<string, Conn> kv in _conns)
                if (kv.Value.playerId == id) return kv.Value;
            return null;
        }

        // ------------------------------------------------------------------
        public void Poll(float now)
        {
            if (!Running) return;

            byte[] data;
            IPEndPoint from;
            while (_sock.TryRecv(out data, out from))
                HandlePacket(data, from, now);

            // 超时踢人
            List<string> dead = null;
            foreach (KeyValuePair<string, Conn> kv in _conns)
            {
                if (now - kv.Value.lastRecv <= GameConfig.NetTimeout) continue;
                if (dead == null) dead = new List<string>();
                dead.Add(kv.Key);
            }
            if (dead != null)
            {
                for (int i = 0; i < dead.Count; i++)
                {
                    Conn c = _conns[dead[i]];
                    _conns.Remove(dead[i]);
                    if (OnLeave != null) OnLeave(c.playerId);
                }
            }

            // 可靠包重传
            if (_conns.Count > 0)
            {
                foreach (KeyValuePair<string, Conn> kv in _conns)
                {
                    _resend.Clear();
                    kv.Value.ch.CollectResends(now, _resend);
                    for (int i = 0; i < _resend.Count; i++)
                        _sock.Send(_resend[i], _resend[i].Length, kv.Value.ep);
                }
            }
        }

        void HandlePacket(byte[] data, IPEndPoint from, float now)
        {
            string key = from.ToString();
            Conn c;
            bool known = _conns.TryGetValue(key, out c);

            if (!known)
            {
                // 只能是 Hello / Discover
                if (data.Length < NetChannel.HeaderSize + 1) return;
                byte t = data[NetChannel.HeaderSize];
                if (t == (byte)MsgType.Discover)
                {
                    ReplyDiscover(from, now);
                    return;
                }
                if (t != (byte)MsgType.Hello) return;

                ByteReader r0 = new ByteReader(data, NetChannel.HeaderSize + 1, data.Length - NetChannel.HeaderSize - 1);
                byte proto = r0.U8();
                string nm = r0.Str();
                if (proto != GameConfig.Protocol)
                {
                    SendRaw(from, MsgType.Reject, w => w.Str("版本不一致 / protocol mismatch", 48), true, now);
                    return;
                }

                if (_conns.Count >= GameConfig.MaxDuelPlayers - 1)
                {
                    SendRaw(from, MsgType.Reject, w => w.Str("房间已满 / room full", 48), true, now);
                    return;
                }

                c = new Conn();
                c.ep = from;
                c.playerId = _nextId++;
                c.name = string.IsNullOrEmpty(nm) ? "Enemy" : nm;
                c.lastRecv = now;
                _conns[key] = c;

                // Welcome 用可靠包，确保对端拿到自己的 id
                SendTo(c.playerId, MsgType.Welcome, w =>
                {
                    w.U16(c.playerId);
                    w.Str(RoomName, 32);
                    w.I32(MapSeed);
                }, true);
                c.welcomed = true;

                if (OnJoin != null) OnJoin(c.playerId, c.name);
                return;
            }

            c.lastRecv = now;
            bool reliable;
            byte[] payload = c.ch.Unwrap(data, data.Length, now, out reliable);
            if (payload == null) return;
            if (payload.Length < 1) return;

            MsgType type = (MsgType)payload[0];
            ByteReader r = new ByteReader(payload, 1, payload.Length - 1);

            if (type == MsgType.Ping)
            {
                SendTo(c.playerId, MsgType.Pong, null, false);
                return;
            }
            if (type == MsgType.Bye)
            {
                _conns.Remove(key);
                if (OnLeave != null) OnLeave(c.playerId);
                return;
            }

            if (OnMessage != null) OnMessage(c.playerId, type, r);
        }

        void ReplyDiscover(IPEndPoint from, float now)
        {
            ByteWriter w = new ByteWriter(128);
            w.U8((byte)MsgType.DiscoverReply);
            w.Str(RoomName, 32);
            w.U8((byte)(1 + _conns.Count));
            w.U8((byte)GameConfig.MaxDuelPlayers);
            w.U16((ushort)Port);
            SendRawBytes(from, w.ToArray(), false, now);
        }

        // ------------------------------------------------------------------
        public void SendTo(ushort playerId, MsgType type, Action<ByteWriter> body, bool reliable)
        {
            Conn c = Find(playerId);
            if (c == null) return;
            SendMsg(c, type, body, reliable);
        }

        public void SendMsg(Conn c, MsgType type, Action<ByteWriter> body, bool reliable)
        {
            _w.Reset();
            _w.U8((byte)type);
            if (body != null) body(_w);
            byte[] pkt = c.ch.Wrap(_w.Data, _w.Length, reliable, Time.time);
            _sock.Send(pkt, pkt.Length, c.ep);
        }

        public void Broadcast(MsgType type, Action<ByteWriter> body, bool reliable, ushort excludeId)
        {
            _w.Reset();
            _w.U8((byte)type);
            if (body != null) body(_w);

            foreach (KeyValuePair<string, Conn> kv in _conns)
            {
                if (excludeId != 65535 && kv.Value.playerId == excludeId) continue;
                byte[] pkt = kv.Value.ch.Wrap(_w.Data, _w.Length, reliable, Time.time);
                _sock.Send(pkt, pkt.Length, kv.Value.ep);
            }
        }

        void SendRaw(IPEndPoint ep, MsgType type, Action<ByteWriter> body, bool reliable, float now)
        {
            _w.Reset();
            _w.U8((byte)type);
            if (body != null) body(_w);
            byte[] pkt = NetClient.WrapBare(_w.ToArray());
            _sock.Send(pkt, pkt.Length, ep);
        }

        void SendRawBytes(IPEndPoint ep, byte[] payload, bool reliable, float now)
        {
            byte[] pkt = NetClient.WrapBare(payload);
            _sock.Send(pkt, pkt.Length, ep);
        }
    }
}
