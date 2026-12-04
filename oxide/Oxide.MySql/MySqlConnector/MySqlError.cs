using System;
using System.Runtime.CompilerServices;

namespace MySqlConnector;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
public sealed class MySqlError
{
	public string Level { get; }

	[Obsolete("Use ErrorCode")]
	public int Code { get; }

	public MySqlErrorCode ErrorCode { get; }

	public string Message { get; }

	internal MySqlError(string level, int code, string message)
	{
		Level = level;
		Code = code;
		ErrorCode = (MySqlErrorCode)code;
		Message = message;
	}
}
