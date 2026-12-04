using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Core;

internal sealed class RoundRobinLoadBalancer : ILoadBalancer
{
	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	private readonly object m_lock;

	private uint m_counter;

	public RoundRobinLoadBalancer()
	{
		m_lock = new object();
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public IReadOnlyList<string> LoadBalance(IReadOnlyList<string> hosts)
	{
		int num;
		lock (m_lock)
		{
			num = (int)(m_counter++ % hosts.Count);
		}
		List<string> list = new List<string>(hosts.Count);
		for (int i = num; i < hosts.Count; i++)
		{
			list.Add(hosts[i]);
		}
		for (int j = 0; j < num; j++)
		{
			list.Add(hosts[j]);
		}
		return list;
	}
}
