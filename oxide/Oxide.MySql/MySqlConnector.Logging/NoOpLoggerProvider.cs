using System.Runtime.CompilerServices;

namespace MySqlConnector.Logging;

public sealed class NoOpLoggerProvider : IMySqlConnectorLoggerProvider
{
	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public IMySqlConnectorLogger CreateLogger(string name)
	{
		return NoOpLogger.Instance;
	}
}
