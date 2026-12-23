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
            bool dual = false;

            // 先试 IPv6 双栈（同时收 IPv4 与 IPv6），失败再退回纯 IPv4
            try
            {
                _sock = new Socket(AddressFamily.InterNetworkV6, SocketType.Dgram, ProtocolType.Udp);
                _sock.DualMode = true;
                _sock.EnableBroadcast = broadcast;
                _sock.ReceiveBufferSize = 128 * 1024;
                _sock.SendBufferSize = 128 * 1024;
                _sock.Blocking = true;
                _sock.Bind(new IPEndPoint(IPAddress.IPv6Any, port));
                dual = true;
            }
            catch (Exception)
            {
                if (_sock != null) { try { _sock.Close(); } catch { } _sock = null; }
            }

            if (!dual)
            {
                try
                {
                    _sock = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                    _sock.EnableBroadcast = broadcast;
                    _sock.ReceiveBufferSize = 128 * 1024;
                    _sock.SendBufferSize = 128 * 1024;
                    _sock.Blocking = true;
                    _sock.Bind(new IPEndPoint(IPAddress.Any, port));
                }
                catch (Exception e)
                {
                    error = e.Message;
                    if (_sock != null) { try { _sock.Close(); } catch { } _sock = null; }
                    return false;
                }
            }

            LocalPort = ((IPEndPoint)_sock.LocalEndPoint).Port;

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
                    IPAddress src = ((IPEndPoint)any).Address;
                    if (src.IsIPv4MappedToIPv6) src = src.MapToIPv4();
                    p.from = new IPEndPoint(src, ((IPEndPoint)any).Port);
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
            try
            {
                IPEndPoint target = to;
                if (_sock.AddressFamily == AddressFamily.InterNetworkV6 && to.AddressFamily == AddressFamily.InterNetwork)
                    target = new IPEndPoint(to.Address.MapToIPv6(), to.Port);
                _sock.SendTo(data, len, SocketFlags.None, target);
            }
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

        /// <summary>本机全局 IPv6 地址（用于公网直连）。</summary>
        public static List<string> LocalIPv6()
        {
            List<string> list = new List<string>();
            try
            {
                IPHostEntry host = Dns.GetHostEntry(Dns.GetHostName());
                for (int i = 0; i < host.AddressList.Length; i++)
                {
                    IPAddress a = host.AddressList[i];
                    if (a.AddressFamily != AddressFamily.InterNetworkV6) continue;
                    if (a.IsIPv6LinkLocal || a.IsIPv6SiteLocal || IPAddress.IsLoopback(a)) continue;
                    list.Add(a.ToString());
                }
            }
            catch (Exception) { }
            return list;
        }
    }
}
