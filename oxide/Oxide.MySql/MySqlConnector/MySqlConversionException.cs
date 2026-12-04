using System;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;

namespace MySqlConnector;

[Serializable]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
public sealed class MySqlConversionException : Exception
{
	internal MySqlConversionException(string message)
		: base(message)
	{
	}

	private MySqlConversionException(SerializationInfo info, StreamingContext context)
		: base(info, context)
	{
	}
}
