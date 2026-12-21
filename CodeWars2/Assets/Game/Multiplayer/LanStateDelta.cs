using System;
using System.IO;

namespace Sprint2.Multiplayer
{
    // Reliable ordered RPCs let each snapshot refer to the immediately preceding one.
    // The full length also handles shrinking arrays when robots or projectiles disappear.
    internal sealed class LanStateDelta
    {
        private readonly MemoryStream previous = new();

        internal void Encode(MemoryStream state, BinaryWriter delta)
        {
            var bytes = state.GetBuffer();
            var old = previous.GetBuffer();
            int length = (int)state.Length;
            int common = Math.Min(length, (int)previous.Length);
            delta.Write(length);

            int i = 0;
            while (i < common)
            {
                if (bytes[i] == old[i]) { i++; continue; }

                int start = i;
                int end = ++i;
                // Merge small gaps that cost less than another offset and length.
                while (i < common && i - end < 6 && i - start < ushort.MaxValue)
                {
                    if (bytes[i] != old[i]) end = i + 1;
                    i++;
                }
                delta.Write(start);
                delta.Write((ushort)(end - start));
                delta.Write(bytes, start, end - start);
            }

            // New bytes have no baseline and follow the changed ranges verbatim.
            delta.Write(bytes, common, length - common);
            previous.SetLength(0);
            previous.Write(bytes, 0, length);
        }

        internal static void Decode(BinaryReader delta, MemoryStream state, int limit)
        {
            int length = delta.ReadInt32();
            if ((uint)length > limit) throw new InvalidDataException();
            int common = Math.Min(length, (int)state.Length);
            state.SetLength(length);

            var stream = delta.BaseStream;
            long tail = stream.Length - (length - common);
            while (stream.Position < tail)
            {
                int start = delta.ReadInt32();
                int size = delta.ReadUInt16();
                if (start < 0 || start > common - size || stream.Read(state.GetBuffer(), start, size) != size)
                    throw new InvalidDataException();
            }
            if (stream.Position != tail || stream.Read(state.GetBuffer(), common, length - common) != length - common)
                throw new InvalidDataException();
            state.Position = 0;
        }
    }
}
