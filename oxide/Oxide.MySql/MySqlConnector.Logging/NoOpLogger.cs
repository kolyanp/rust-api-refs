using System;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Logging;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
public sealed class NoOpLogger : IMySqlConnectorLogger
{
	public static IMySqlConnectorLogger Instance { get; } = new NoOpLogger();

	public bool IsEnabled(MySqlConnectorLogLevel level)
	{
		return false;
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
	public void Log(MySqlConnectorLogLevel level, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] string message, object[] args = null, Exception exception = null)
	{
	}
}
