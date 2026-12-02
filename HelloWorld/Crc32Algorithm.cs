using System.Buffers.Binary;
using System.IO.Hashing;
using System.Text;

namespace HelloWorld;

public static class Crc32Algorithm
{
	private static uint HashData(ReadOnlySpan<byte> data)
	{
		Span<byte> buffer = stackalloc byte[sizeof(uint)];
		Crc32.Hash(data, buffer);
		return BinaryPrimitives.ReadUInt32LittleEndian(buffer);
	}

	public static uint HashUtf8(string data)
	{
		uint result = HashData(Encoding.UTF8.GetBytes(data));
		return result;
	}
}
