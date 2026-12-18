using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace Sprint2.Multiplayer
{
    internal enum Message : byte { Hello, Welcome, Ready, State, Order, Ack, Clock }

    internal struct LanPacket : IRpcCommand
    {
        public int Sequence;
        public byte Kind;
        public byte Last;
        public FixedString512Bytes Data;
    }

    // RPCs are reliable. Entity query order after structural changes is unspecified.
    internal sealed class LanPackets
    {
        private int outgoing, incoming;
        private readonly SortedDictionary<int, LanPacket> pending = new();
        private readonly StringBuilder frame = new();
        private readonly MemoryStream compressed = new();

        internal void Send(Entity peer, Message kind, Action<BinaryWriter> write = null)
        {
            var manager = LanSession.Network.EntityManager;
            string data = "";
            if (write != null)
            {
                compressed.SetLength(0);
                using (var stream = new DeflateStream(compressed, CompressionLevel.Fastest, true))
                using (var writer = new BinaryWriter(stream)) write(writer);
                data = Convert.ToBase64String(compressed.GetBuffer(), 0, (int)compressed.Length);
            }

            const int size = 500;
            int offset = 0;
            do
            {
                var rpc = manager.CreateEntity(typeof(LanPacket), typeof(SendRpcCommandRequest));
                manager.SetComponentData(rpc, new SendRpcCommandRequest { TargetConnection = peer });
                manager.SetComponentData(rpc, new LanPacket
                {
                    Sequence = outgoing++, Kind = (byte)kind,
                    Last = (byte)(offset + size >= data.Length ? 1 : 0),
                    Data = new FixedString512Bytes(data.Substring(offset, Math.Min(size, data.Length - offset)))
                });
                offset += size;
            } while (offset < data.Length);
        }

        internal void Receive(LanPacket packet, Action<Message, BinaryReader> read)
        {
            if (packet.Sequence < incoming || packet.Sequence > incoming + 1024) throw new InvalidDataException();
            pending[packet.Sequence] = packet;
            while (pending.TryGetValue(incoming, out var part))
            {
                pending.Remove(incoming++);
                frame.Append(part.Data.ToString());
                if (frame.Length > 512000) throw new InvalidDataException();
                if (part.Last == 0) continue;

                var data = Convert.FromBase64String(frame.ToString());
                frame.Clear();
                using var stream = new MemoryStream(data);
                using var inflate = new DeflateStream(stream, CompressionMode.Decompress);
                using var reader = new BinaryReader(inflate);
                read((Message)part.Kind, reader);
            }
        }
    }
}
