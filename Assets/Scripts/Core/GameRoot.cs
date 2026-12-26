using System.Collections.Generic;
using System.Net;
using UnityEngine;

namespace BBL
{
    public enum GameMode { Menu, Solo, Host, Client }

    /// <summary>
    /// 总控：模式切换、玩家生成、计分、网络收发、胜负。
    /// 三个模式共用同一套 tick 流程，只有"谁来结算"不同。
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot I;

        // ---------------- 状态 ----------------
        public GameMode Mode = GameMode.Menu;
        public int MapSeed = 20240101;
        public ushort LocalId = 200;
        public PlayerActor LocalPlayer;
        public readonly List<PlayerActor> Actors = new List<PlayerActor>();
        public readonly int[] TeamKills = new int[2];

        public int LocalKills;
        public int LocalDeaths;
        public int KillsToWin = 25;
        public float MatchLeft = GameConfig.MatchSeconds;
        public bool MatchOver;
        public bool Victory;
        public string Banner = "";
        public float BannerUntil;
        public string StatusText = "";
        public string LastError = "";
        /// <summary>网络诊断文本，直接显示在 HUD 顶部。</summary>
        public string NetStatus = "";
        NetSocket _scanSock;
        NetSocket _roomSock;
        public readonly List<string> FoundRooms = new List<string>();
        public readonly List<string> FoundIps = new List<string>();
        public bool Scanning;
        float _scanUntil;
        public float ClientConnectStart = -1f;
        public int HostConnCount;
        public bool WaitingForOpponent;
        public int Port = GameConfig.DefaultPort;
        public string RoomName = "Duel";

        public PlayerActor EnemyPlayer
        {
            get
            {
                for (int i = 0; i < Actors.Count; i++)
                {
                    PlayerActor a = Actors[i];
                    if (a != null && !a.IsLocal && LocalPlayer != null && a.Team != LocalPlayer.Team) return a;
                }
                return null;
            }
        }

        public System.Action OnMatchEnded;
        public System.Action<string, float> OnBanner;
        public System.Action OnRosterChanged;

        public MainMenuUI Menu;
        public HudUI Hud;
        public MobileControls Controls;
        public PauseMenu Pause;
        public bool Paused { get; private set; }

        NetHost _host;
        NetClient _client;
        LocalInput _input;
        MapGenerator _map;
        readonly Dictionary<ushort, PlayerActor> _byId = new Dictionary<ushort, PlayerActor>();

        class PendingRespawn { public PlayerActor a; public float at; }
        readonly List<PendingRespawn> _respawns = new List<PendingRespawn>();

        float _snapTimer, _inputTimer, _stateTimer;
        GameObject _menuCam;
        float _fpsAccum;
        int _fpsFrames;
        public float Fps { get; private set; }

        public bool IsServerSide { get { return Mode == GameMode.Solo || Mode == GameMode.Host; } }
        public bool InMatch { get { return Mode != GameMode.Menu; } }
        public bool IsHost { get { return Mode == GameMode.Host; } }
        public bool IsClient { get { return Mode == GameMode.Client; } }
        public int MyTeam { get { return LocalPlayer != null ? LocalPlayer.Team : 0; } }

        // ==================================================================
        void Awake()
        {
            I = this;
            Application.targetFrameRate = GameConfig.TargetFps;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            GameConfig.Load();
            ApplyQuality();

            _map = GetComponent<MapGenerator>();
            if (_map == null) _map = gameObject.AddComponent<MapGenerator>();
            if (GetComponent<Fx>() == null) gameObject.AddComponent<Fx>();
            Sfx.Init(gameObject);
            if (GetComponent<Updater>() == null) gameObject.AddComponent<Updater>();

            _input = GetComponent<LocalInput>();
            if (_input == null) _input = gameObject.AddComponent<LocalInput>();

            SetupLighting();
        }

        void Start()
        {
            Menu = MainMenuUI.Create();
            Hud = HudUI.Create();
            Controls = MobileControls.Create();
            Pause = PauseMenu.Create();

            _input.Mobile = Controls;
            Controls.SetActive(false);
            Hud.SetVisible(false);
            Menu.Show();
            CreateMenuCamera();
            if (Updater.I != null) Updater.I.Check();
        }

        // ==================================================================
        void Update()
        {
            PollScan();
            PollRoomList();
            float raw = Time.deltaTime;
            if (raw <= 0f) raw = 0.016f;
            _fpsAccum += raw;
            _fpsFrames++;
            if (_fpsAccum >= 0.5f)
            {
                Fps = _fpsFrames / _fpsAccum;
                _fpsAccum = 0f;
                _fpsFrames = 0;
            }

            if (!InMatch) return;

            if (Input.GetKeyDown(KeyCode.Escape) && Pause != null && !Pause.IsOpen)
            {
                if (Paused) HidePause();
                else ShowPause();
            }

            float dt = Mathf.Min(raw, 0.1f);

            if (!Paused) _input.Collect();

            if (_host != null) _host.Poll(Time.time);
            if (_client != null) _client.Poll(Time.time);

            if (Mode == GameMode.Client && LocalPlayer == null) return;

            if (!Paused)
            {
                // 机器人思考
                for (int i = 0; i < Actors.Count; i++)
                {
                    PlayerActor a = Actors[i];
                    if (a != null && a.Brain != null && a.IsAlive) a.Brain.Tick(dt);
                }

                // 统一 tick（本地玩家、机器人、远程插值）
                for (int i = 0; i < Actors.Count; i++)
                    if (Actors[i] != null) Actors[i].TickActor(dt);

                for (int i = 0; i < Actors.Count; i++)
                {
                    PlayerActor a = Actors[i];
                    if (a != null && !a.Simulated) a.TickInterp(dt);
                }
            }

            // 客户端上报输入（暂停时也发，避免主机超时踢人）
            if (Mode == GameMode.Client) CaptureInput(dt);

            if (IsServerSide)
            {
                _snapTimer += dt;
                if (_snapTimer >= 1f / GameConfig.SnapshotHz)
                {
                    _snapTimer = 0f;
                    SendSnapshot();
                }

                if (!Paused) ProcessRespawns();

                _stateTimer += dt;
                if (_stateTimer >= 0.5f && _host != null)
                {
                    _stateTimer = 0f;
                    SendMatchState();
                }
            }

            // 客户端连接中：显示秒数，超时给明确提示
            if (Mode == GameMode.Client && _client != null && _client != null && LocalPlayer == null)
            {
                float el = Time.time - ClientConnectStart;
                NetStatus = "正在连接… " + el.ToString("0.0") + "s  （目标 " + Port + "）";
                if (el > 4f && !_client.Connected)
                    NetStatus = "正在连接… " + el.ToString("0.0") + "s  未收到主机回应";
            }

            if (!MatchOver && !Paused)
            {
                MatchLeft -= dt;
                if (MatchLeft <= 0f)
                {
                    MatchLeft = 0f;
                    EndMatch(TeamKills[MyTeam] >= TeamKills[1 - MyTeam], "时间到");
                }
            }

            if (Banner.Length > 0 && Time.time > BannerUntil) Banner = "";
        }

        // ==================================================================
        // 模式入口
        // ==================================================================
        public void StartSolo()
        {
            CleanupWorld();
            Mode = GameMode.Solo;
            MapSeed = Random.Range(1, 999999);
            _map.Build(MapSeed);
            KillsToWin = GameConfig.KillsToWinSolo;
            MatchLeft = GameConfig.MatchSeconds;
            LocalId = 200;

            LocalPlayer = SpawnPlayer(LocalId, GameConfig.PlayerName, 0, true, false, true,
                                      GameConfig.SelectedPrimary, GameConfig.SelectedSecondary);

            for (int i = 0; i < GameConfig.BotAllies; i++)
                SpawnPlayer((ushort)(i + 1), "ALLY-" + (i + 1), 0, false, true, true,
                            RandomPrimary(), WeaponCatalog.DefaultSecondary);

            for (int i = 0; i < GameConfig.BotEnemies; i++)
                SpawnPlayer((ushort)(i + 30), "HOSTILE-" + (i + 1), 1, false, true, true,
                            RandomPrimary(), WeaponCatalog.DefaultSecondary);

            EnterMatchUI();
            BannerMsg("单人战役开始：先拿到 " + KillsToWin + " 个人头", 3f);
            if (OnRosterChanged != null) OnRosterChanged();
        }

        public void StartHost()
        {
            CleanupWorld();
            Mode = GameMode.Host;
            MapSeed = Random.Range(1, 999999);
            _map.Build(MapSeed);
            KillsToWin = GameConfig.KillsToWinDuel;
            MatchLeft = GameConfig.MatchSeconds;
            LocalId = 200;

            LocalPlayer = SpawnPlayer(LocalId, GameConfig.PlayerName, 0, true, false, true,
                                      GameConfig.SelectedPrimary, GameConfig.SelectedSecondary);

            _host = new NetHost();
            _host.MapSeed = MapSeed;
            _host.RoomName = RoomName;
            _host.OnJoin = OnHostJoin;
            _host.OnLeave = OnHostLeave;
            _host.OnMessage = OnHostMessage;

            string err;
            if (!_host.Start(Port, RoomName, out err))
            {
                LastError = err;
                StopNetwork();
                CleanupWorld();
                Mode = GameMode.Menu;
                if (Menu != null) Menu.Show();
                return;
            }

            if (!string.IsNullOrEmpty(GameConfig.ServerIP))
                _host.RegisterTo(GameConfig.ServerIP, Port, RoomName);

            WaitingForOpponent = true;
            EnterMatchUI();
            BannerMsg("房间已开启（端口 " + Port + "），等待对手…", 4f);
            string[] ips = NetSocket.LocalIPv4().ToArray();
            var v6 = NetSocket.LocalIPv6();
            NetStatus = !string.IsNullOrEmpty(GameConfig.ServerIP)
                ? "公网中继：" + GameConfig.ServerIP + " : " + Port + "  （对手填这个地址加入）"
                : "IPv4：" + string.Join(" / ", ips) + " : " + Port +
                  (v6.Count > 0 ? "   IPv6：" + v6[0] + " : " + Port : "");
        }

        public void StartClient(string ip)
        {
            CleanupWorld();
            Mode = GameMode.Client;
            MapSeed = 20240101;
            _map.Build(MapSeed);
            KillsToWin = GameConfig.KillsToWinDuel;
            MatchLeft = GameConfig.MatchSeconds;
            LocalId = 1;

            _client = new NetClient();
            _client.OnMessage = OnClientMessage;
            _client.OnDisconnected = OnClientDisconnected;

            string err;
            if (!_client.Start(ip, Port, GameConfig.PlayerName, out err))
            {
                LastError = err;
                StopNetwork();
                Mode = GameMode.Menu;
                if (Menu != null) Menu.Show();
                return;
            }

            StatusText = "连接中…";
            NetStatus = "正在连接 " + ip + ":" + Port + " …";
            ClientConnectStart = Time.time;
            Hud.SetVisible(true);
            if (Menu != null) Menu.Hide();
            Controls.SetActive(true);
            if (_menuCam != null) { Destroy(_menuCam); _menuCam = null; }
        }

        /// <summary>广播搜索局域网房间。</summary>
        public void StartScan()
        {
            if (_scanSock == null)
            {
                _scanSock = new NetSocket();
                string err;
                if (!_scanSock.Open(0, true, out err)) { NetStatus = "搜索失败：" + err; return; }
            }
            FoundRooms.Clear();
            FoundIps.Clear();
            Scanning = true;
            _scanUntil = Time.time + 4f;
            NetStatus = "正在搜索局域网房间…";

            byte[] pkt = new byte[NetChannel.HeaderSize + 1];
            pkt[NetChannel.HeaderSize] = (byte)MsgType.Discover;
            try
            {
                _scanSock.Send(pkt, pkt.Length, new IPEndPoint(IPAddress.Broadcast, Port));
            }
            catch (System.Exception) { }
        }

        void PollScan()
        {
            if (_scanSock == null) return;
            byte[] d;
            IPEndPoint from;
            while (_scanSock.TryRecv(out d, out from))
            {
                if (d.Length <= NetChannel.HeaderSize) continue;
                if (d[NetChannel.HeaderSize] != (byte)MsgType.DiscoverReply) continue;
                ByteReader r = new ByteReader(d, NetChannel.HeaderSize + 1, d.Length - NetChannel.HeaderSize - 1);
                string nm = r.Str();
                byte players = r.U8();
                byte max = r.U8();
                ushort port = r.U16();
                string ip = from.Address.ToString();
                string label = ip + "  " + nm + "  " + players + "/" + max;
                if (!FoundRooms.Contains(label))
                {
                    FoundRooms.Add(label);
                    FoundIps.Add(ip);
                }
            }
            if (Scanning && Time.time > _scanUntil)
            {
                Scanning = false;
                NetStatus = FoundRooms.Count > 0 ? ("找到 " + FoundRooms.Count + " 个房间") : "没搜到房间（确认主机已建房且同 Wi-Fi）";
            }
        }

        /// <summary>向公网中继查询当前房间列表。</summary>
        public void QueryRooms()
        {
            string ip = GameConfig.ServerIP;
            if (string.IsNullOrEmpty(ip)) { NetStatus = "先在设置里填公网中继服务器地址"; return; }
            IPAddress addr;
            if (!IPAddress.TryParse(ip, out addr)) { NetStatus = "服务器地址格式不对"; return; }

            if (_roomSock == null)
            {
                _roomSock = new NetSocket();
                string err;
                if (!_roomSock.Open(0, true, out err)) { NetStatus = "查询失败：" + err; return; }
            }

            byte[] pkt = new byte[10];
            pkt[9] = 251;
            _roomSock.Send(pkt, pkt.Length, new IPEndPoint(addr, Port));

            FoundRooms.Clear();
            Scanning = true;
            _scanUntil = Time.time + 3f;
            NetStatus = "正在查询房间列表…";
        }

        void PollRoomList()
        {
            if (_roomSock == null) return;
            byte[] d;
            IPEndPoint from;
            while (_roomSock.TryRecv(out d, out from))
            {
                if (d.Length <= 10 || d[9] != 252) continue;
                int count = d[10];
                int pos = 11;
                for (int i = 0; i < count && pos + 1 < d.Length; i++)
                {
                    int nl = d[pos++];
                    if (pos + nl + 2 > d.Length) break;
                    string name = System.Text.Encoding.UTF8.GetString(d, pos, nl);
                    pos += nl;
                    int port = d[pos] | (d[pos + 1] << 8);
                    pos += 2;
                    FoundRooms.Add(name + "  ·  " + from.Address + " : " + port);
                    FoundIps.Add(from.Address.ToString());
                }
                Scanning = false;
                NetStatus = FoundRooms.Count > 0 ? ("找到 " + FoundRooms.Count + " 个房间") : "当前没有房间";
            }
        }

        public void ShowPause()
        {
            if (Paused) return;
            Paused = true;
            if (Pause != null) Pause.Show();
        }

        public void HidePause()
        {
            Paused = false;
            if (Pause != null) Pause.Hide();
        }

        public void LeaveToMenu()
        {
            Paused = false;
            if (Pause != null) Pause.Hide();
            CleanupWorld();
            Mode = GameMode.Menu;
            if (Hud != null) Hud.SetVisible(false);
            if (Controls != null) Controls.SetActive(false);
            if (Menu != null) Menu.Show();
            CreateMenuCamera();
        }

        void EnterMatchUI()
        {
            Hud.SetVisible(true);
            if (Menu != null) Menu.Hide();
            Controls.SetActive(true);
            if (_menuCam != null) { Destroy(_menuCam); _menuCam = null; }
            _input.Target = LocalPlayer;
        }

        // ==================================================================
        // 生成与清理
        // ==================================================================
        PlayerActor SpawnPlayer(ushort id, string name, int team, bool isLocal, bool isBot,
                                bool simulated, byte primary, byte secondary, bool netDriven = false)
        {
            float yaw;
            Vector3 pos = _map.GetSpawn(team, _byId.Count + (int)id, out yaw);

            PlayerActor a = PlayerFactory.Create(id, name, team, isLocal, isBot, simulated,
                                                 primary, secondary, pos, yaw);
            a.transform.SetParent(transform, true);

            a.NetDriven = netDriven;
            Actors.Add(a);
            _byId[id] = a;

            if (isBot)
            {
                BotBrain brain = a.gameObject.AddComponent<BotBrain>();
                brain.Init(a);
                a.Brain = brain;
            }

            if (isLocal)
            {
                LocalPlayer = a;
                _input.Target = a;
            }
            return a;
        }

        public PlayerActor Find(ushort id)
        {
            PlayerActor a;
            return _byId.TryGetValue(id, out a) ? a : null;
        }

        void CleanupWorld()
        {
            StopNetwork();

            for (int i = 0; i < Actors.Count; i++)
                if (Actors[i] != null) Destroy(Actors[i].gameObject);
            Actors.Clear();
            _byId.Clear();
            _respawns.Clear();

            if (_map != null) _map.Clear();

            LocalPlayer = null;
            LocalKills = 0;
            LocalDeaths = 0;
            TeamKills[0] = 0;
            TeamKills[1] = 0;
            MatchOver = false;
            Victory = false;
            WaitingForOpponent = false;
            StatusText = "";
            MatchLeft = GameConfig.MatchSeconds;
            _snapTimer = _inputTimer = _stateTimer = 0f;
            if (_input != null) _input.Target = null;
        }

        void StopNetwork()
        {
            if (_host != null) { _host.Stop(); _host = null; }
            if (_client != null) { _client.Stop(); _client = null; }
        }

        // ==================================================================
        // 主机侧：客户端连线
        // ==================================================================
        void OnHostJoin(ushort id, string name)
        {
            if (Mode != GameMode.Host) return;
            if (Find(id) != null) return;

            // simulated=false：主机不跑这个玩家的物理，位置由客户端上报驱动
            SpawnPlayer(id, name, 1, false, false, false,
                        GameConfig.SelectedPrimary, GameConfig.SelectedSecondary, true);

            WaitingForOpponent = false;
            HostConnCount = _host != null ? _host.ConnCount : 1;
            NetStatus = "对手已连接：" + name;
            BannerMsg(name + " 已加入", 2.5f);
            if (OnRosterChanged != null) OnRosterChanged();

            _host.Broadcast(MsgType.PlayerJoin, w =>
            {
                w.U16(id);
                w.Str(name, GameConfig.MaxNameLength);
            }, true, id);
        }

        void OnHostLeave(ushort id)
        {
            PlayerActor a = Find(id);
            if (a != null)
            {
                Actors.Remove(a);
                _byId.Remove(id);
                Destroy(a.gameObject);
            }
            WaitingForOpponent = true;
            BannerMsg("对手离开，等待新连接…", 3f);
            if (OnRosterChanged != null) OnRosterChanged();
        }

        void OnHostMessage(ushort id, MsgType type, ByteReader r)
        {
            PlayerActor a = Find(id);
            if (a == null) return;

            switch (type)
            {
                case MsgType.Input: ApplyClientInput(a, r); break;
                case MsgType.Fire: ApplyClientFire(a, r); break;
                case MsgType.Ping: break;
                default: break;
            }
        }

        void ApplyClientInput(PlayerActor a, ByteReader r)
        {
            InputState s = new InputState();
            s.MoveX = r.I8();
            s.MoveY = r.I8();
            s.LookX = 0;
            s.LookY = 0;
            s.Buttons = r.U8();
            Vector3 cpos = r.Pos();
            float yaw = r.Angle();
            float pitch = r.Pitch();

            a.Input = s;
            if (a.Look != null) a.Look.SetRemote(yaw, pitch);

            // 直接跟随客户端位置（带插值，避免 30Hz 跳变）
            a.ApplyRemote(cpos, yaw, pitch, false);
        }

        void ApplyClientFire(PlayerActor a, ByteReader r)
        {
            byte wpn = r.U8();
            Vector3 dir = r.Dir();
            float spread = r.U8() * 0.1f;

            WeaponDef def = WeaponCatalog.Get(wpn);
            if (a.Look == null) return;
            if (Vector3.Angle(a.AimDirection, dir) > 80f) return;

            Combat.ResolveShot(a, a.EyePosition, dir, def, spread);
        }

        // ==================================================================
        // 客户端侧：主机消息
        // ==================================================================
        void OnClientMessage(MsgType type, ByteReader r)
        {
            if (Mode != GameMode.Client) return;

            switch (type)
            {
                case MsgType.Welcome:
                    OnWelcome();
                    break;

                case MsgType.Reject:
                    LastError = r.Str();
                    StopNetwork();
                    Mode = GameMode.Menu;
                    if (Pause != null) Pause.Hide();
                    if (Hud != null) Hud.SetVisible(false);
                    if (Controls != null) Controls.SetActive(false);
                    if (Menu != null) Menu.Show();
                    break;

                case MsgType.Snapshot:
                    ApplySnapshot(r);
                    break;

                case MsgType.Kill:
                    OnKillMsg(r);
                    break;

                case MsgType.Respawn:
                    OnRespawnMsg(r);
                    break;

                case MsgType.MatchState:
                    TeamKills[0] = r.U8();
                    TeamKills[1] = r.U8();
                    MatchLeft = r.U16();
                    if (r.U8() == 1 && !MatchOver) EndMatch(TeamKills[MyTeam] >= TeamKills[1 - MyTeam], "对局结束");
                    break;

                case MsgType.Bye:
                    OnClientDisconnected();
                    break;

                default: break;
            }
        }

        void OnWelcome()
        {
            if (_client == null) return;

            if (_client.MapSeed != MapSeed)
            {
                MapSeed = _client.MapSeed;
                _map.Build(MapSeed);
            }

            LocalId = _client.MyId;
            StatusText = "已连接";
            NetStatus = "已连接主机 " + LocalId;

            PlayerActor a = Find(LocalId);
            if (a == null)
            {
                a = SpawnPlayer(LocalId, GameConfig.PlayerName, 1, true, false, true,
                                GameConfig.SelectedPrimary, GameConfig.SelectedSecondary);
            }

            EnterMatchUI();
            BannerMsg("已加入房间", 2f);
            if (OnRosterChanged != null) OnRosterChanged();
        }

        void OnClientDisconnected()
        {
            LastError = "未找到房主：先让另一台设备点「创建房间」，再点「一键连接」";
            NetStatus = LastError;
            StopNetwork();
            Paused = false;
            if (Pause != null) Pause.Hide();
            CleanupWorld();
            Mode = GameMode.Menu;
            if (Hud != null) Hud.SetVisible(false);
            if (Controls != null) Controls.SetActive(false);
            if (Menu != null) Menu.Show();
            CreateMenuCamera();
        }

        void CaptureInput(float dt)
        {
            if (_client == null || !_client.Connected || LocalPlayer == null) return;

            _inputTimer += dt;
            if (_inputTimer < 1f / GameConfig.InputHz) return;
            _inputTimer = 0f;

            InputState s = LocalPlayer.Input;
            Vector3 pos = LocalPlayer.transform.position;
            float yaw = LocalPlayer.Look != null ? LocalPlayer.Look.Yaw : 0f;
            float pitch = LocalPlayer.Look != null ? LocalPlayer.Look.Pitch : 0f;

            _client.Send(MsgType.Input, w =>
            {
                w.I8(s.MoveX);
                w.I8(s.MoveY);
                w.I16(s.LookX);
                w.I16(s.LookY);
                w.U8(s.Buttons);
                w.Pos(pos);
                w.Angle(yaw);
                w.Pitch(pitch);
            }, false);
        }

        // ==================================================================
        // 快照
        // ==================================================================
        void SendSnapshot()
        {
            if (_host == null) return;

            int n = 0;
            for (int i = 0; i < Actors.Count; i++) if (Actors[i] != null) n++;

            _host.Broadcast(MsgType.Snapshot, w =>
            {
                w.U16((ushort)n);
                for (int i = 0; i < Actors.Count; i++)
                {
                    PlayerActor a = Actors[i];
                    if (a == null) continue;
                    w.U16(a.Id);
                    w.Pos(a.transform.position);
                    w.Angle(a.Look != null ? a.Look.Yaw : 0f);
                    w.Pitch(a.Look != null ? a.Look.Pitch : 0f);
                    w.U8((byte)(a.Health != null && a.Health.Alive ? a.Health.Hp : 0));
                    w.U8(a.Weapon != null ? a.Weapon.Def.Id : WeaponCatalog.DefaultPrimary);
                    w.U16((ushort)(a.Weapon != null ? a.Weapon.AmmoInMag : 0));
                    w.U8((byte)(a.Weapon != null ? a.Weapon.ActiveSlot : 0));
                }
            }, false, 65535);
        }

        void ApplySnapshot(ByteReader r)
        {
            int n = r.U16();
            for (int i = 0; i < n; i++)
            {
                ushort id = r.U16();
                Vector3 pos = r.Pos();
                float yaw = r.Angle();
                float pitch = r.Pitch();
                int hp = r.U8();
                byte wpn = r.U8();
                int mag = r.U16();
                int slot = r.U8();

                if (id == LocalId)
                {
                    if (LocalPlayer == null) continue;
                    bool was = LocalPlayer.IsAlive;
                    LocalPlayer.Health.SetHp(hp);
                    if (!was && LocalPlayer.IsAlive) LocalPlayer.SetVisible(true);
                    if (was && !LocalPlayer.IsAlive) LocalPlayer.PlayDeath();

                    // 只做位移校正，绝不能调用 RespawnAt（那会重置血量/弹药/视角）
                    if (LocalPlayer.IsAlive && (LocalPlayer.transform.position - pos).sqrMagnitude > 9f)
                    {
                        if (LocalPlayer.Motor != null) LocalPlayer.Motor.Teleport(pos);
                        else LocalPlayer.transform.position = pos;
                    }
                    continue;
                }

                PlayerActor a = Find(id);
                if (a == null) a = SpawnRemote(id, pos, yaw, wpn);

                bool wasAlive = a.IsAlive;
                a.ApplyRemote(pos, yaw, pitch, false);
                a.Health.SetHp(hp);
                if (a.Weapon != null) a.Weapon.NetSetWeaponState(wpn, mag);

                if (wasAlive && !a.IsAlive) a.PlayDeath();
                else if (!wasAlive && a.IsAlive) a.SetVisible(true);
            }
        }

        PlayerActor SpawnRemote(ushort id, Vector3 pos, float yaw, byte weapon)
        {
            int team = LocalPlayer != null ? 1 - LocalPlayer.Team : 0;
            PlayerActor a = PlayerFactory.Create(id, "Opponent", team, false, false, false,
                                                 weapon, WeaponCatalog.DefaultSecondary, pos, yaw);
            a.NetDriven = true;
            a.transform.SetParent(transform, true);
            Actors.Add(a);
            _byId[id] = a;
            if (Hud != null) Hud.FlashEvent("对手进入视野");
            return a;
        }

        // ==================================================================
        // 伤害 / 击杀 / 重生
        // ==================================================================
        public void OnDamageDealt(PlayerActor victim, PlayerActor attacker, int amount, BodyPart part)
        {
            if (victim == null) return;
            if (victim.Health.Alive) return;
            HandleKill(victim, attacker);
        }

        void HandleKill(PlayerActor victim, PlayerActor killer)
        {
            victim.PlayDeath();
            victim.Deaths++;

            if (killer != null)
            {
                killer.Kills++;
                TeamKills[killer.Team]++;
                if (killer == LocalPlayer) LocalKills++;
            }

            if (victim == LocalPlayer) LocalDeaths++;

            if (_host != null)
            {
                ushort vid = victim.Id;
                ushort kid = killer != null ? killer.Id : (ushort)0;
                _host.Broadcast(MsgType.Kill, w =>
                {
                    w.U16(vid);
                    w.U16(kid);
                }, true, 65535);
            }

            PendingRespawn p = new PendingRespawn();
            p.a = victim;
            p.at = Time.time + GameConfig.RespawnDelay;
            _respawns.Add(p);

            if (victim == LocalPlayer && Hud != null)
                Hud.FlashEvent("你被 " + (killer != null ? killer.PlayerName : "环境") + " 击杀");

            CheckWin();
        }

        void OnKillMsg(ByteReader r)
        {
            ushort vid = r.U16();
            ushort kid = r.U16();

            PlayerActor v = Find(vid);
            PlayerActor k = kid != 0 ? Find(kid) : null;

            if (v != null)
            {
                v.PlayDeath();
                v.Deaths++;
            }

            if (k != null)
            {
                k.Kills++;
                TeamKills[k.Team]++;
                if (k == LocalPlayer) LocalKills++;
            }

            if (v == LocalPlayer) LocalDeaths++;

            if (Hud != null)
            {
                if (k == LocalPlayer) Hud.FlashEvent("击杀 " + (v != null ? "对手" : "") + " +1");
                else if (v == LocalPlayer) Hud.FlashEvent("你被击杀");
            }

            CheckWin();
        }

        void ProcessRespawns()
        {
            float now = Time.time;
            for (int i = _respawns.Count - 1; i >= 0; i--)
            {
                PendingRespawn p = _respawns[i];
                if (p.a == null) { _respawns.RemoveAt(i); continue; }
                if (now < p.at) continue;
                _respawns.RemoveAt(i);
                RespawnActor(p.a);
            }
        }

        void RespawnActor(PlayerActor a)
        {
            float yaw;
            Vector3 pos = _map.GetSpawn(a.Team, Random.Range(0, 5), out yaw);

            a.RespawnAt(pos, yaw);
            if (a.Weapon != null) a.Weapon.ResetAmmo();

            if (_host != null)
            {
                ushort id = a.Id;
                _host.Broadcast(MsgType.Respawn, w =>
                {
                    w.U16(id);
                    w.Pos(pos);
                    w.Angle(yaw);
                }, true, 65535);
            }
        }

        void OnRespawnMsg(ByteReader r)
        {
            ushort id = r.U16();
            Vector3 pos = r.Pos();
            float yaw = r.Angle();

            PlayerActor a = Find(id);
            if (a == null) return;
            a.RespawnAt(pos, yaw);
        }

        // ==================================================================
        // 计分 / 胜负
        // ==================================================================
        void CheckWin()
        {
            if (MatchOver) return;
            int my = TeamKills[MyTeam];
            int other = TeamKills[1 - MyTeam];

            if (my >= KillsToWin) EndMatch(true, "目标达成");
            else if (other >= KillsToWin) EndMatch(false, "对手达成目标");
        }

        public void EndMatch(bool win, string reason)
        {
            if (MatchOver) return;
            MatchOver = true;
            Victory = win;

            if (_host != null) SendMatchState();

            if (OnMatchEnded != null) OnMatchEnded();
        }

        void SendMatchState()
        {
            if (_host == null) return;
            _host.Broadcast(MsgType.MatchState, w =>
            {
                w.U8((byte)Mathf.Clamp(TeamKills[0], 0, 255));
                w.U8((byte)Mathf.Clamp(TeamKills[1], 0, 255));
                w.U16((ushort)Mathf.Clamp(Mathf.CeilToInt(MatchLeft), 0, 65535));
                w.U8((byte)(MatchOver ? 1 : 0));
            }, false, 65535);
        }

        // ==================================================================
        // 客户端上报射击
        // ==================================================================
        public void SendFireIntent(int slot, byte weaponId, Vector3 dir)
        {
            if (_client == null || !_client.Connected || LocalPlayer == null) return;

            float spread = LocalPlayer.Weapon != null ? LocalPlayer.Weapon.CurrentSpread() : 0f;
            int sp = Mathf.Clamp(Mathf.RoundToInt(spread * 10f), 0, 255);
            byte spb = (byte)sp;

            _client.Send(MsgType.Fire, w =>
            {
                w.U8(weaponId);
                w.Dir(dir);
                w.U8(spb);
            }, false);
        }

        public void NotifyLocalHit(int damage, bool headshot)
        {
            if (Hud != null)
            {
                Hud.ShowHitMarker(headshot);
                if (damage > 0) Hud.ShowDamage(damage, headshot);
            }
        }

        // ==================================================================
        // UI 辅助
        // ==================================================================
        public void BannerMsg(string text, float seconds)
        {
            Banner = text;
            BannerUntil = Time.time + seconds;
            if (OnBanner != null) OnBanner(text, seconds);
        }

        byte RandomPrimary()
        {
            byte[] pool = WeaponCatalog.PrimaryPool;
            return pool[Random.Range(0, pool.Length)];
        }

        // ==================================================================
        // 画质 / 光照
        // ==================================================================
        public void ApplyQuality()
        {
            int tier = Mathf.Clamp(GameConfig.QualityTier, 0, 2);
            QualitySettings.shadows = tier >= 2 ? ShadowQuality.HardOnly : ShadowQuality.Disable;
            QualitySettings.shadowDistance = tier >= 2 ? 30f : 0f;
            QualitySettings.antiAliasing = tier >= 1 ? 2 : 0;
            QualitySettings.pixelLightCount = tier >= 2 ? 2 : 1;
            QualitySettings.anisotropicFiltering = tier >= 1 ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;

            float scale = Mathf.Clamp(GameConfig.RenderScale, 0.5f, 1f);
            int h = Mathf.RoundToInt(Screen.height * scale);
            int w = Mathf.RoundToInt(Screen.width * scale);
            if (scale < 0.99f) Screen.SetResolution(w, h, true);

            Application.targetFrameRate = GameConfig.TargetFps;
        }

        void SetupLighting()
        {
            Light[] lights = FindObjectsOfType<Light>();
            bool hasSun = false;
            for (int i = 0; i < lights.Length; i++)
                if (lights[i].type == LightType.Directional) hasSun = true;

            if (!hasSun)
            {
                GameObject go = new GameObject("Sun");
                go.transform.SetParent(transform, false);
                go.transform.rotation = Quaternion.Euler(46f, 32f, 0f);
                Light l = go.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.15f;
                l.color = new Color(1f, 0.96f, 0.88f);
                l.shadows = GameConfig.QualityTier >= 1 ? LightShadows.Hard : LightShadows.None;
                l.shadowStrength = 0.55f;
                l.shadowBias = 0.04f;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.52f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 280f;
            RenderSettings.fogColor = new Color(0.62f, 0.68f, 0.75f);

            // 程序化天空盒（内置 shader，无需资源）
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                Material sky = new Material(skyShader);
                sky.SetFloat("_SunSize", 0.045f);
                sky.SetFloat("_SunSizeConvergence", 4f);
                sky.SetFloat("_AtmosphereThickness", 0.9f);
                sky.SetColor("_SkyTint", new Color(0.48f, 0.6f, 0.82f));
                sky.SetColor("_GroundColor", new Color(0.34f, 0.33f, 0.3f));
                sky.SetFloat("_Exposure", 1.2f);
                RenderSettings.skybox = sky;
            }
            else RenderSettings.skybox = null;
        }

        void CreateMenuCamera()
        {
            if (_menuCam != null) return;
            _menuCam = new GameObject("MenuCamera");
            _menuCam.transform.SetParent(transform, false);
            Camera c = _menuCam.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.09f, 0.1f, 0.12f);
            c.cullingMask = 0;
            c.depth = -10f;
            c.allowHDR = false;
            c.allowMSAA = false;
        }

        public void QuitGame()
        {
            StopNetwork();
            Application.Quit();
        }
    }
}
