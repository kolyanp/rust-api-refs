using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Authentication;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
public static class AuthenticationPlugins
{
	private static readonly object s_lock = new object();

	private static readonly Dictionary<string, IAuthenticationPlugin> s_plugins = new Dictionary<string, IAuthenticationPlugin>();

	public static void Register(IAuthenticationPlugin plugin)
	{
		if (plugin == null)
		{
			throw new ArgumentNullException("plugin");
		}
		if (string.IsNullOrEmpty(plugin.Name))
		{
			throw new ArgumentException("Invalid plugin name.", "plugin");
		}
		lock (s_lock)
		{
			s_plugins.Add(plugin.Name, plugin);
		}
	}

	internal static bool TryGetPlugin(string name, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)][_003Ce5dd0393_002D5a3a_002D419d_002D80bb_002D0a28e4cac813_003ENotNullWhen(true)] out IAuthenticationPlugin plugin)
	{
		lock (s_lock)
		{
			return s_plugins.TryGetValue(name, out plugin);
		}
	}
}
