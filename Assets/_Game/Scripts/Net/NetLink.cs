using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace BayBay
{
    /// Đường truyền gói tin (Unity Transport). Máy chủ phòng nối với từng khách; khách chỉ nối với chủ phòng.
    public class NetLink : IDisposable
    {
        class Peer { public int id; public NetworkConnection con; public readonly Queue<byte[]> queue = new(); }

        public Action<int> Connected, Disconnected;       // id của máy bên kia (với khách, chủ phòng là 0)
        public Action<int, byte[]> Received;
        public readonly bool isHost;
        /// Giả lập mạng xấu khi kiểm thử: độ trễ mỗi chiều (ms) và phần trăm mất gói.
        public static int TestLag, TestLoss;
        /// Kiểm thử: coi như đứt mạng.
        public bool TestCut;

        NetworkDriver driver;
        NetworkPipeline reliable, fast;
        readonly List<Peer> peers = new();
        int nextId = 1;
        bool disposed;

        NetLink(bool host, bool webSocket, RelayServerData? relay)
        {
            isHost = host;
            var s = new NetworkSettings();
            s.WithNetworkConfigParameters(connectTimeoutMS: 1000, maxConnectAttempts: 12, disconnectTimeoutMS: 15000);
            if (TestLag > 0) s.WithSimulatorStageParameters(maxPacketCount: 200, mode: ApplyMode.SentPacketsOnly, packetDelayMs: TestLag, packetJitterMs: TestLag / 4, packetDropPercentage: TestLoss);
            if (relay.HasValue) { var r = relay.Value; s.WithRelayParameters(ref r); }
#if UNITY_WEBGL && !UNITY_EDITOR
            driver = NetworkDriver.Create(new WebSocketNetworkInterface(), s);
#else
            driver = webSocket ? NetworkDriver.Create(new WebSocketNetworkInterface(), s) : NetworkDriver.Create(new UDPNetworkInterface(), s);
#endif
            if (TestLag > 0)
            {
                reliable = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage), typeof(SimulatorPipelineStage));
                fast = driver.CreatePipeline(typeof(UnreliableSequencedPipelineStage), typeof(SimulatorPipelineStage));
                return;
            }
            reliable = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            fast = driver.CreatePipeline(typeof(UnreliableSequencedPipelineStage));
        }

        public static NetLink HostRelay(RelayServerData d) => Listen(new NetLink(true, false, d), NetworkEndpoint.AnyIpv4);
        public static NetLink JoinRelay(RelayServerData d) => Dial(new NetLink(false, false, d), d.Endpoint);
        /// Nối thẳng trong máy, chỉ dùng để kiểm thử khi chưa có dịch vụ phòng.
        public static NetLink HostLocal(ushort port) => Listen(new NetLink(true, true, null), NetworkEndpoint.LoopbackIpv4.WithPort(port));
        public static NetLink JoinLocal(ushort port) => Dial(new NetLink(false, true, null), NetworkEndpoint.LoopbackIpv4.WithPort(port));

        static NetLink Listen(NetLink l, NetworkEndpoint e)
        {
            if (l.driver.Bind(e) != 0 || l.driver.Listen() != 0) { l.Dispose(); throw new Exception("Không mở được phòng trên máy này."); }
            return l;
        }
        static NetLink Dial(NetLink l, NetworkEndpoint e) { l.peers.Add(new Peer { id = 0, con = l.driver.Connect(e) }); return l; }

        public void Send(int id, byte[] data, bool sure)
        {
            foreach (var p in peers)
            {
                if (p.id != id) continue;
                if (sure) p.queue.Enqueue(data); else Push(p, fast, data);
            }
        }
        public void Broadcast(byte[] data, bool sure, int except = -1) { foreach (var p in peers) if (p.id != except) { if (sure) p.queue.Enqueue(data); else Push(p, fast, data); } }

        /// Bỏ một khách mà không báo sự kiện (họ đã nối lại bằng đường khác).
        public void Drop(int id) { int i = peers.FindIndex(p => p.id == id); if (i < 0) return; peers[i].con.Disconnect(driver); peers.RemoveAt(i); }

        bool Push(Peer p, NetworkPipeline pipe, byte[] data)
        {
            if (driver.GetConnectionState(p.con) != NetworkConnection.State.Connected) return false;
            if (driver.BeginSend(pipe, p.con, out var w) != 0) return false;
            using var a = new NativeArray<byte>(data, Allocator.Temp);
            if (!w.WriteBytes(a)) { driver.AbortSend(w); Debug.LogError($"Gói tin quá lớn: {data.Length}"); return true; }
            return driver.EndSend(w) >= 0;
        }

        // Kênh chắc chắn chỉ giữ được 32 gói đang bay, phần dư chờ ở hàng đợi.
        void Flush(Peer p) { while (p.queue.Count > 0 && Push(p, reliable, p.queue.Peek())) p.queue.Dequeue(); }

        public void Tick()
        {
            if (disposed || TestCut) return;
            driver.ScheduleUpdate().Complete();
            if (isHost)
                for (NetworkConnection c; (c = driver.Accept()) != default;)
                {
                    var p = new Peer { id = nextId++, con = c }; peers.Add(p); Connected?.Invoke(p.id);
                }
            for (int i = peers.Count - 1; i >= 0; i--)
            {
                if (disposed) return;
                if (i >= peers.Count) continue;
                var p = peers[i]; NetworkEvent.Type e;
                while (!disposed && (e = driver.PopEventForConnection(p.con, out var r)) != NetworkEvent.Type.Empty)
                {
                    if (e == NetworkEvent.Type.Connect) Connected?.Invoke(p.id);
                    else if (e == NetworkEvent.Type.Data)
                    {
                        using var a = new NativeArray<byte>(r.Length, Allocator.Temp); r.ReadBytes(a);
                        Received?.Invoke(p.id, a.ToArray());
                    }
                    else if (e == NetworkEvent.Type.Disconnect) { peers.Remove(p); Disconnected?.Invoke(p.id); break; }
                }
                if (disposed) return;
                Flush(p);
            }
            driver.ScheduleFlushSend(default).Complete();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (!driver.IsCreated) return;
            foreach (var p in peers) { Flush(p); }
            driver.ScheduleFlushSend(default).Complete();
            foreach (var p in peers) p.con.Disconnect(driver);
            driver.ScheduleUpdate().Complete();
            driver.Dispose();
        }
    }
}
