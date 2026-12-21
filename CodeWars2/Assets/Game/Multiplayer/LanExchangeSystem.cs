using System;
using Sprint2.Composition;
using Sprint2.Match;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;
using UnityEngine;

namespace Sprint2.Multiplayer
{
    [DisableAutoCreation]
    internal partial class LanExchangeSystem : SystemBase
    {
        private World network;
        private LanPackets packets;
        private Entity peer, match;
        private bool ready;
        private double nextFrame;
        private int outstanding;
        private bool sentPause;
        private string sentMarkers;
        private ArenaReplica arena;
        private RemoteOrders orders;

        protected override void OnUpdate()
        {
            if (!LanSession.Active || LanSession.Error != null) return;
            try { Exchange(); }
            catch (Exception error)
            {
                Debug.LogException(error);
                LanSession.Error = "Ошибка обмена. Проверьте версии игры.";
            }
        }

        private void Exchange()
        {
            if (network != LanSession.Network)
            {
                network = LanSession.Network;
                packets = new LanPackets();
                peer = match = Entity.Null;
                ready = false;
                outstanding = 0;
                sentPause = false;
                sentMarkers = null;
                nextFrame = 0;
            }

            var manager = network.EntityManager;
            using var connections = manager.CreateEntityQuery(typeof(NetworkId), typeof(NetworkStreamConnection));
            using var ids = connections.ToEntityArray(Allocator.Temp);
            foreach (var id in ids)
            {
                if (peer == Entity.Null)
                {
                    peer = id;
                    LanSession.Started = UnityEngine.Time.realtimeSinceStartup;
                    if (LanSession.Client) Send(Message.Hello);
                }
                else if (id != peer && !manager.HasComponent<NetworkStreamRequestDisconnect>(id))
                    manager.AddComponent<NetworkStreamRequestDisconnect>(id);
            }

            if (peer != Entity.Null && !manager.HasComponent<NetworkId>(peer))
                LanSession.Error = "Соединение потеряно";
            if (!LanSession.Joined && (LanSession.Client || peer != Entity.Null) &&
                UnityEngine.Time.realtimeSinceStartup - LanSession.Started > 15)
                LanSession.Error = "Нет ответа. Проверьте IP и доступ к сети.";
            if (LanSession.Error != null) return;

            using var received = manager.CreateEntityQuery(typeof(LanPacket), typeof(ReceiveRpcCommandRequest));
            using var rpcs = received.ToEntityArray(Allocator.Temp);
            foreach (var rpc in rpcs)
            {
                if (manager.GetComponentData<ReceiveRpcCommandRequest>(rpc).SourceConnection == peer)
                    packets.Receive(manager.GetComponentData<LanPacket>(rpc), Read);
                manager.DestroyEntity(rpc);
            }

            if (!LanSession.Joined || !SystemAPI.TryGetSingletonEntity<MatchState>(out var entity) ||
                !EntityManager.HasComponent<SessionWorldSnapshot>(entity)) return;

            if (match == Entity.Null)
            {
                match = entity;
                EntityManager.SetComponentData(match, new LocalMatchSettings { Player = LanSession.Host ? 0 : 1 });
                arena = new ArenaReplica(World, match);
                orders = new RemoteOrders(World);
                if (LanSession.Client) Send(Message.Ready);
            }
            if (LanSession.Client)
            {
                arena.Interpolate();
                return;
            }

            if (!ready) return;
            World.GetExistingSystemManaged<RobotSimulationGroup>().Enabled = true;
            if (SystemAPI.Time.ElapsedTime < nextFrame || outstanding >= 2) return;
            var clock = EntityManager.GetComponentData<RoundClock>(match);
            // Only the clock changes on the frozen field. Keep the reliable queue short on slow links.
            if (sentPause && clock.Coding.Active)
                packets.Send(peer, Message.Clock, writer => writer.Put(clock));
            else packets.Send(peer, Message.State, arena.Write);
            sentPause = clock.Coding.Active;
            nextFrame = SystemAPI.Time.ElapsedTime + (outstanding == 0 ? 0.05 : 0.08);
            outstanding++;
        }

        private void Send(Message kind) => packets.Send(peer, kind);

        private void Read(Message kind, System.IO.BinaryReader reader)
        {
            if (LanSession.Host)
            {
                if (kind == Message.Hello && !LanSession.Joined)
                {
                    LanSession.Joined = true;
                    Send(Message.Welcome);
                }
                else if (kind == Message.Ready && LanSession.Joined) ready = true;
                else if (kind == Message.Ack && outstanding > 0) outstanding--;
                else if (kind == Message.Order && match != Entity.Null)
                    orders.Apply(reader, EntityManager.GetComponentData<MatchState>(match),
                        EntityManager.GetComponentData<RoundClock>(match).Coding.Active);
            }
            else if (kind == Message.Welcome) LanSession.Joined = true;
            else if (kind == Message.Clock && match != Entity.Null)
            {
                arena.ReadClock(reader);
                Send(Message.Ack);
            }
            else if (kind == Message.State && match != Entity.Null)
            {
                arena.Read(reader);
                Send(Message.Ack);
            }
        }

        internal void Submit(PlayerOrder order)
        {
            if (match == Entity.Null || !LanSession.Joined || LanSession.Error != null ||
                !network.EntityManager.HasComponent<NetworkId>(peer)) return;
            order.Round = EntityManager.GetComponentData<MatchState>(match).RoundNumber;
            string payload = JsonUtility.ToJson(order);
            if (order.Action == ActionType.Markers)
            {
                if (payload == sentMarkers) return;
                sentMarkers = payload;
            }
            else if (order.Points != null) sentMarkers = null;
            packets.Send(peer, Message.Order, writer => writer.Write(payload));
        }
    }
}
