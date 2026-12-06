using System;
using System.Collections.Generic;
using System.Net;
using UnityEngine;

namespace BBL
{
    /// <summary>局域网客户端。负责连接、心跳、上下行消息分发。</summary>
    public class NetClient
    {
        NetSocket _sock;
        public readonly NetChannel Ch = new NetChannel();
        IPEndPoint _server;
        readonly ByteWriter _w = new ByteWriter(GameConfig.MaxPacketSize);
        readonly List<byte[]> _resend = new List<byte[]>();

        public bool Running { get; private set; }
        public bool Connected { get; private set; }
        public ushort MyId { get; private set; }
        public string RoomName = "";
        public int MapSeed = 20240101;
        public float LastRecv { get; private set; }
        public int Ping { get; private set; }

        public Action<MsgType, ByteReader> OnMessage;
        public Action OnDisconnected;

        public bool Start(string ip, int port, string playerName, out string error)
        {
            error = null;
            _sock = new NetSocket();
            if (!_sock.Open(0, true, out error)) return false;

            IPAddress addr;
            if (!IPAddress.TryParse(ip, out addr))
            {
                try
                {
                    IPAddress[] all = Dns.GetHostAddresses(ip);
                    addr = null;
                    for (int i = 0; i < all.Length; i++)
                        if (all[i].AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) { addr = all[i]; break; }
                }
                catch (Exception e)
                {
                    error = e.Message;
                    addr = null;
                }
            }
            if (addr == null)
            {
                error = "地址无效 / bad address";
                _sock.Close();
                return false;
            }

            _server = new IPEndPoint(addr, port);
            Running = true;
            LastRecv = Time.time;

            // Hello 用可靠包，主机没回就自动重传
            Send(MsgType.Hello, w =>
            {
                w.U8(GameConfig.Protocol);
                w.Str(playerName, GameConfig.MaxNameLength);
            }, true);
            return true;
        }

        public void Stop()
        {
            if (!Running) return;
            if (Connected) Send(MsgType.Bye, null, false);
            Running = false;
            Connected = false;
            _sock.Close();
        }

        public void Poll(float now)
        {
            if (!Running) return;

            byte[] data;
            IPEndPoint from;
            while (_sock.TryRecv(out data, out from))
                Handle(data, now);

            if (Connected && now - LastRecv > GameConfig.NetTimeout)
            {
                Running = false;
                Connected = false;
                _sock.Close();
                if (OnDisconnected != null) OnDisconnected();
                return;
            }

            if (!Connected && now - LastRecv > 6f)
            {
                Running = false;
                _sock.Close();
                if (OnDisconnected != null) OnDisconnected();
                return;
            }

            _resend.Clear();
            Ch.CollectResends(now, _resend);
            for (int i = 0; i < _resend.Count; i++)
                _sock.Send(_resend[i], _resend[i].Length, _server);
        }

        void Handle(byte[] data, float now)
        {
            bool reliable;
            byte[] payload = Ch.Unwrap(data, data.Length, now, out reliable);
            if (payload == null || payload.Length < 1) return;

            LastRecv = now;
            MsgType t = (MsgType)payload[0];
            ByteReader r = new ByteReader(payload, 1, payload.Length - 1);

            if (t == MsgType.Welcome)
            {
                MyId = r.U16();
                RoomName = r.Str();
                MapSeed = r.I32();
                Connected = true;
                Ch.ClearPending();
            }
            else if (t == MsgType.Pong) { /* 心跳 */ }

            if (OnMessage != null) OnMessage(t, r);
        }

        public void Send(MsgType t, Action<ByteWriter> body, bool reliable)
        {
            if (!Running || _sock == null) return;
            _w.Reset();
            _w.U8((byte)t);
            if (body != null) body(_w);
            byte[] pkt = Ch.Wrap(_w.Data, _w.Length, reliable, Time.time);
            _sock.Send(pkt, pkt.Length, _server);
        }

        /// <summary>主机广播给所有客户端的消息也走这里解析。</summary>
        public static byte[] WrapBare(byte[] payload)
        {
            byte[] pkt = new byte[NetChannel.HeaderSize + payload.Length];
            Buffer.BlockCopy(payload, 0, pkt, NetChannel.HeaderSize, payload.Length);
            return pkt;
        }
    }
}
