using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Core;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal sealed class RandomLoadBalancer : ILoadBalancer
{
	private readonly Random m_random;

	public static ILoadBalancer Instance { get; } = new RandomLoadBalancer();

	public IReadOnlyList<string> LoadBalance(IReadOnlyList<string> hosts)
	{
		List<string> list = new List<string>(hosts);
		for (int num = hosts.Count - 1; num >= 1; num--)
		{
			int num2;
			lock (m_random)
			{
				num2 = m_random.Next(num + 1);
			}
			if (num != num2)
			{
				List<string> list2 = list;
				int index = num2;
				List<string> list3 = list;
				int index2 = num;
				string value = list[num];
				string value2 = list[num2];
				list2[index] = value;
				list3[index2] = value2;
			}
		}
		return list;
	}

	private RandomLoadBalancer()
	{
		m_random = new Random();
	}
}
