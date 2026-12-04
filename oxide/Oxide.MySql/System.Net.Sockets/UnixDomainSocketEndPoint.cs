using System.Runtime.CompilerServices;
using System.Text;

namespace System.Net.Sockets;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal sealed class UnixDomainSocketEndPoint : EndPoint
{
	public string Filename { get; }

	public override AddressFamily AddressFamily => AddressFamily.Unix;

	public UnixDomainSocketEndPoint(string filename)
	{
		if (filename == null)
		{
			throw new ArgumentNullException("filename");
		}
		if (filename.Length == 0)
		{
			throw new ArgumentException("Cannot be empty.", "filename");
		}
		Filename = filename;
	}

	private UnixDomainSocketEndPoint()
	{
		Filename = "";
	}

	public override EndPoint Create(SocketAddress socketAddress)
	{
		if (socketAddress.Size == 2)
		{
			return new UnixDomainSocketEndPoint();
		}
		int num = socketAddress.Size - 2;
		byte[] array = new byte[num];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = socketAddress[i + 2];
			if (array[i] == 0)
			{
				num = i;
				break;
			}
		}
		return new UnixDomainSocketEndPoint(Encoding.UTF8.GetString(array, 0, num));
	}

	public override SocketAddress Serialize()
	{
		byte[] bytes = Encoding.UTF8.GetBytes(Filename);
		SocketAddress socketAddress = new SocketAddress(AddressFamily, 2 + bytes.Length + 1);
		for (int i = 0; i < bytes.Length; i++)
		{
			socketAddress[2 + i] = bytes[i];
		}
		socketAddress[2 + bytes.Length] = 0;
		return socketAddress;
	}

	public override string ToString()
	{
		return Filename;
	}

	public override int GetHashCode()
	{
		return Filename.GetHashCode();
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
	public override bool Equals(object obj)
	{
		if (obj is UnixDomainSocketEndPoint unixDomainSocketEndPoint)
		{
			return Filename == unixDomainSocketEndPoint.Filename;
		}
		return false;
	}
}
