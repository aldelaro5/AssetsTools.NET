using System.Buffers.Binary;
using System.IO.Hashing;
using System.Text;

namespace HelloWorld;

internal static class Crc32Algorithm
{
	private static uint HashData(ReadOnlySpan<byte> data)
	{
		Span<byte> buffer = stackalloc byte[sizeof(uint)];
		Crc32.Hash(data, buffer);
		return BinaryPrimitives.ReadUInt32LittleEndian(buffer);
	}

	internal static uint HashUtf8(string data)
	{
		uint result = HashData(Encoding.UTF8.GetBytes(data));
		return result;
	}
}
