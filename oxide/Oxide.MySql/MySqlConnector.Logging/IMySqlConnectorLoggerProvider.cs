using System.Runtime.CompilerServices;

namespace MySqlConnector.Logging;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
public interface IMySqlConnectorLoggerProvider
{
	IMySqlConnectorLogger CreateLogger(string name);
}
