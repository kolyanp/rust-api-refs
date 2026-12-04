using System;
using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Text;
using MySqlConnector.Utilities;

namespace MySqlConnector.Core;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal sealed class ServerVersion
{
	public string OriginalString { get; }

	public Version Version { get; }

	public bool IsMariaDb { get; }

	public static ServerVersion Empty { get; } = new ServerVersion();

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	public ServerVersion(ReadOnlySpan<byte> versionString)
	{
		OriginalString = Utility.GetString(Encoding.ASCII, versionString);
		if (versionString.StartsWith("5.5.5-"u8))
		{
			ref ReadOnlySpan<byte> reference = ref versionString;
			versionString = reference.Slice(6, reference.Length - 6);
			IsMariaDb = true;
		}
		else if (versionString.IndexOf("MariaDB"u8) != -1)
		{
			IsMariaDb = true;
		}
		int value = 0;
		int value2 = 0;
		if (Utf8Parser.TryParse(versionString, out int value3, out int bytesConsumed, '\0'))
		{
			ref ReadOnlySpan<byte> reference = ref versionString;
			int num = bytesConsumed;
			versionString = reference.Slice(num, reference.Length - num);
			if (versionString.Length >= 1 && versionString[0] == 46)
			{
				reference = ref versionString;
				versionString = reference.Slice(1, reference.Length - 1);
				if (Utf8Parser.TryParse(versionString, out value, out bytesConsumed, '\0'))
				{
					reference = ref versionString;
					num = bytesConsumed;
					versionString = reference.Slice(num, reference.Length - num);
					if (versionString.Length >= 1 && versionString[0] == 46)
					{
						reference = ref versionString;
						versionString = reference.Slice(1, reference.Length - 1);
						if (Utf8Parser.TryParse(versionString, out value2, out bytesConsumed, '\0'))
						{
							reference = ref versionString;
							num = bytesConsumed;
							versionString = reference.Slice(num, reference.Length - num);
						}
					}
				}
			}
		}
		Version = new Version(value3, value, value2);
	}

	private ServerVersion()
	{
		OriginalString = "";
		Version = new Version();
	}
}
