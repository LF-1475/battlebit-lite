using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

namespace BBL
{
    /// <summary>
    /// UDP 套接字包装：独立接收线程 + 主线程排队取包。
    /// 只在主线程做游戏逻辑，避免 Unity API 跨线程调用。
    /// </summary>
    public class NetSocket : IDisposable
    {
        class InPacket
        {
            public byte[] data;
            public IPEndPoint from;
        }

        Socket _sock;
        Thread _thread;
        volatile bool _run;
        readonly Queue<InPacket> _inbox = new Queue<InPacket>();
        readonly object _lock = new object();

        public int LocalPort { get; private set; }
        public bool IsOpen { get { return _sock != null; } }

        public bool Open(int port, bool broadcast, out string error)
        {
            error = null;
            try
            {
                _sock = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                _sock.EnableBroadcast = broadcast;
                _sock.ReceiveBufferSize = 64 * 1024;
                _sock.SendBufferSize = 64 * 1024;
                _sock.Blocking = true;
                _sock.Bind(new IPEndPoint(IPAddress.Any, port));
                LocalPort = ((IPEndPoint)_sock.LocalEndPoint).Port;
            }
            catch (Exception e)
            {
                error = e.Message;
                if (_sock != null) { try { _sock.Close(); } catch { } _sock = null; }
                return false;
            }

            _run = true;
            _thread = new Thread(RxLoop);
            _thread.IsBackground = true;
            _thread.Name = "BBL-NetRx";
            _thread.Start();
            return true;
        }

        void RxLoop()
        {
            byte[] buf = new byte[2048];
            EndPoint any = new IPEndPoint(IPAddress.Any, 0);

            while (_run)
            {
                try
                {
                    int n = _sock.ReceiveFrom(buf, ref any);
                    if (n <= 0) continue;
                    byte[] copy = new byte[n];
                    Buffer.BlockCopy(buf, 0, copy, 0, n);
                    InPacket p = new InPacket();
                    p.data = copy;
                    p.from = new IPEndPoint(((IPEndPoint)any).Address, ((IPEndPoint)any).Port);
                    lock (_lock) { _inbox.Enqueue(p); }
                }
                catch (SocketException)
                {
                    if (!_run) break;
                }
                catch (ObjectDisposedException) { break; }
                catch (Exception) { break; }
            }
        }

        public void Send(byte[] data, int len, IPEndPoint to)
        {
            if (_sock == null) return;
            try { _sock.SendTo(data, len, SocketFlags.None, to); }
            catch (Exception) { }
        }

        public bool TryRecv(out byte[] data, out IPEndPoint from)
        {
            data = null;
            from = null;
            lock (_lock)
            {
                if (_inbox.Count == 0) return false;
                InPacket p = _inbox.Dequeue();
                data = p.data;
                from = p.from;
                return true;
            }
        }

        public void Close()
        {
            _run = false;
            if (_sock != null)
            {
                try { _sock.Close(); } catch { }
                _sock = null;
            }
            _thread = null;
            lock (_lock) { _inbox.Clear(); }
        }

        public void Dispose() { Close(); }

        // ------------------------------------------------------------------
        /// <summary>取本机所有 IPv4 地址，给 UI 显示"我该让别人连哪个 IP"。</summary>
        public static List<string> LocalIPv4()
        {
            List<string> list = new List<string>();
            try
            {
                IPHostEntry host = Dns.GetHostEntry(Dns.GetHostName());
                for (int i = 0; i < host.AddressList.Length; i++)
                {
                    IPAddress a = host.AddressList[i];
                    if (a.AddressFamily != AddressFamily.InterNetwork) continue;
                    string s = a.ToString();
                    if (s.StartsWith("127.")) continue;
                    list.Add(s);
                }
            }
            catch (Exception) { }
            if (list.Count == 0) list.Add("127.0.0.1");
            return list;
        }
    }
}
