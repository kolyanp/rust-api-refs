using System;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Logging;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
public interface IMySqlConnectorLogger
{
	bool IsEnabled(MySqlConnectorLogLevel level);

	void Log(MySqlConnectorLogLevel level, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] string message, object[] args = null, Exception exception = null);
}
