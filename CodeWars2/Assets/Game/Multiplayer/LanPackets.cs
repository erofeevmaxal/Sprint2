using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace Sprint2.Multiplayer
{
    internal enum Message : byte { Hello, Welcome, Ready, State, Order, Ack }

    internal struct LanPacket : IRpcCommand
    {
        public int Sequence;
        public byte Kind;
        public byte Last;
        // NetCode serializes this as length + bytes. Never convert binary data to text.
        public FixedString512Bytes Data;
    }

    internal sealed class LanPackets
    {
        private const int Limit = 512000;
        private const byte Compressed = 128;
        private int outgoing, incoming;
        private readonly Dictionary<int, LanPacket> pending = new();
        private readonly LanStateDelta delta = new();
        private readonly MemoryStream snapshot = new(), payload = new(), compressed = new();
        private readonly MemoryStream frame = new(), inflated = new(), receivedState = new();
        private readonly BinaryWriter snapshotWriter, payloadWriter;
        private readonly BinaryReader frameReader, inflatedReader, stateReader;
        private readonly byte[] scratch = new byte[8192];
        private EntityArchetype rpcType;

        public LanPackets()
        {
            snapshotWriter = new BinaryWriter(snapshot);
            payloadWriter = new BinaryWriter(payload);
            frameReader = new BinaryReader(frame);
            inflatedReader = new BinaryReader(inflated);
            stateReader = new BinaryReader(receivedState);
        }

        internal void Send(Entity peer, Message kind, Action<BinaryWriter> write = null)
        {
            payload.SetLength(0);
            if (kind == Message.State)
            {
                snapshot.SetLength(0);
                write(snapshotWriter);
                delta.Encode(snapshot, payloadWriter);
            }
            else write?.Invoke(payloadWriter);

            byte tag = (byte)kind;
            int capacity = FixedString512Bytes.UTF8MaxLengthInBytes;
            var data = payload;
            if (payload.Length > capacity * 2 || (kind == Message.Order && payload.Length > 256))
            {
                compressed.SetLength(0);
                using (var stream = new DeflateStream(compressed, CompressionLevel.Fastest, true))
                    payload.WriteTo(stream);
                if (compressed.Length < payload.Length)
                {
                    tag |= Compressed;
                    data = compressed;
                }
            }

            var manager = LanSession.Network.EntityManager;
            if (!rpcType.Valid) rpcType = manager.CreateArchetype(typeof(LanPacket), typeof(SendRpcCommandRequest));
            int length = (int)data.Length;
            int offset = 0;
            do
            {
                int count = Math.Min(capacity, length - offset);
                var part = new LanPacket
                {
                    Sequence = outgoing++, Kind = tag, Last = (byte)(offset + count == length ? 1 : 0)
                };
                part.Data.Length = count;
                if (count > 0)
                    data.GetBuffer().AsSpan(offset, count).CopyTo(MemoryMarshal.CreateSpan(ref part.Data.ElementAt(0), count));

                var rpc = manager.CreateEntity(rpcType);
                manager.SetComponentData(rpc, new SendRpcCommandRequest { TargetConnection = peer });
                manager.SetComponentData(rpc, part);
                offset += count;
            } while (offset < length);
        }

        internal void Receive(LanPacket packet, Action<Message, BinaryReader> read)
        {
            if (packet.Sequence < incoming || packet.Sequence > incoming + 1024) throw new InvalidDataException();
            // The RPC stream is ordered, but structural changes can reorder an ECS query.
            if (packet.Sequence != incoming)
            {
                pending.Add(packet.Sequence, packet);
                return;
            }

            do
            {
                incoming++;
                int count = packet.Data.Length;
                if (frame.Length + count > Limit) throw new InvalidDataException();
                if (count > 0)
                    frame.Write(MemoryMarshal.CreateReadOnlySpan(ref packet.Data.ElementAt(0), count));
                if (packet.Last == 0) continue;

                frame.Position = 0;
                var reader = frameReader;
                if ((packet.Kind & Compressed) != 0)
                {
                    inflated.SetLength(0);
                    using var inflate = new DeflateStream(frame, CompressionMode.Decompress, true);
                    int size;
                    while ((size = inflate.Read(scratch, 0, scratch.Length)) > 0)
                    {
                        if (inflated.Length + size > Limit) throw new InvalidDataException();
                        inflated.Write(scratch, 0, size);
                    }
                    inflated.Position = 0;
                    reader = inflatedReader;
                }

                var kind = (Message)(packet.Kind & ~Compressed);
                if (kind == Message.State)
                {
                    LanStateDelta.Decode(reader, receivedState, Limit);
                    reader = stateReader;
                }
                read(kind, reader);
                frame.SetLength(0);
            } while (pending.Remove(incoming, out packet));
        }
    }
}
