using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal interface ILoadBalancer
{
	IReadOnlyList<string> LoadBalance(IReadOnlyList<string> hosts);
}
