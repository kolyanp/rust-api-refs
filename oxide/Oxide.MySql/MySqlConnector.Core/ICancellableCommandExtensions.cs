using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace MySqlConnector.Core;

internal static class ICancellableCommandExtensions
{
	private static int s_id = 1;

	public static int GetNextId()
	{
		return Interlocked.Increment(ref s_id);
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public static void ResetCommandTimeout(this ICancellableCommand command)
	{
		int? num = command.EffectiveCommandTimeout;
		if (num == int.MaxValue)
		{
			return;
		}
		ServerSession serverSession = command.Connection?.Session;
		if (serverSession != null)
		{
			if (!num.HasValue)
			{
				int commandTimeout = command.CommandTimeout;
				int cancellationTimeout = serverSession.CancellationTimeout;
				num = (command.EffectiveCommandTimeout = ((commandTimeout != 0 && cancellationTimeout != 0) ? new int?(Math.Min(commandTimeout, Math.Max(1, 2147483 - Math.Max(0, serverSession.CancellationTimeout))) * 1000) : new int?(int.MaxValue)));
			}
			if (num == int.MaxValue)
			{
				serverSession.SetTimeout(int.MaxValue);
			}
			else if (serverSession.CancellationTimeout > 0)
			{
				command.SetTimeout(num.Value);
				serverSession.SetTimeout(num.Value + serverSession.CancellationTimeout * 1000);
			}
			else
			{
				serverSession.SetTimeout(num.Value);
			}
		}
	}
}
