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
        private EntityQuery connections, received;
        private LanPackets packets;
        private Entity peer, match;
        private bool ready;
        private double nextFrame;
        private int outstanding;
        private string sentMarkers;
        private ArenaReplica arena;
        private RemoteOrders orders;
        private Action<System.IO.BinaryWriter> writeState;
        private Action<Message, System.IO.BinaryReader> readPacket;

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
                readPacket = Read;
                connections = network.EntityManager.CreateEntityQuery(typeof(NetworkId), typeof(NetworkStreamConnection));
                received = network.EntityManager.CreateEntityQuery(typeof(LanPacket), typeof(ReceiveRpcCommandRequest));
                peer = match = Entity.Null;
                ready = false;
                outstanding = 0;
                sentMarkers = null;
                nextFrame = 0;
            }

            var manager = network.EntityManager;
            if (peer == Entity.Null || connections.CalculateEntityCount() > 1)
            {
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
            }

            if (peer != Entity.Null && !manager.HasComponent<NetworkId>(peer))
                LanSession.Error = "Соединение потеряно";
            if (!LanSession.Joined && (LanSession.Client || peer != Entity.Null) &&
                UnityEngine.Time.realtimeSinceStartup - LanSession.Started > 15)
                LanSession.Error = "Нет ответа. Проверьте IP и доступ к сети.";
            if (LanSession.Error != null) return;

            if (!received.IsEmptyIgnoreFilter)
            {
                using var rpcs = received.ToEntityArray(Allocator.Temp);
                foreach (var rpc in rpcs)
                    if (manager.GetComponentData<ReceiveRpcCommandRequest>(rpc).SourceConnection == peer)
                        packets.Receive(manager.GetComponentData<LanPacket>(rpc), readPacket);
                manager.DestroyEntity(received);
            }

            if (!LanSession.Joined || !SystemAPI.TryGetSingletonEntity<MatchState>(out var entity) ||
                !EntityManager.HasComponent<SessionWorldSnapshot>(entity)) return;

            if (match == Entity.Null)
            {
                match = entity;
                EntityManager.SetComponentData(match, new LocalMatchSettings { Player = LanSession.Host ? 0 : 1 });
                arena = new ArenaReplica(World, match);
                writeState = arena.Write;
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
            // Allow several round trips in flight, but never queue a burst of missed frames.
            double now = SystemAPI.Time.ElapsedTime;
            if (now + 0.0005 < nextFrame || outstanding >= 6) return;
            packets.Send(peer, Message.State, writeState);
            const double interval = 1.0 / 30;
            nextFrame = nextFrame + interval > now ? nextFrame + interval : now + interval;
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
                    orders.Apply(reader, EntityManager.GetComponentData<MatchState>(match));
            }
            else if (kind == Message.Welcome) LanSession.Joined = true;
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
