using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Sprint2.Multiplayer
{
    // Both peers run the same Windows build. Only value components without entity references cross the wire.
    internal static class ComponentStream
    {
        internal static void Put<T>(this BinaryWriter writer, T value) where T : unmanaged
        {
            Span<T> buffer = stackalloc T[1];
            buffer[0] = value;
            writer.Write(MemoryMarshal.AsBytes(buffer));
        }

        internal static T Take<T>(this BinaryReader reader) where T : unmanaged
        {
            Span<T> buffer = stackalloc T[1];
            var bytes = MemoryMarshal.AsBytes(buffer);
            while (!bytes.IsEmpty)
            {
                int count = reader.Read(bytes);
                if (count == 0) throw new EndOfStreamException();
                bytes = bytes.Slice(count);
            }
            return buffer[0];
        }
    }
}
