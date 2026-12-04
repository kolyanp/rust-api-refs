using System;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal static class ServerVersions
{
	public static readonly Version SupportsUtf8Mb4 = new Version(5, 5, 3);

	public static readonly Version SupportsResetConnection = new Version(5, 7, 3);

	public static readonly Version MariaDbSupportsResetConnection = new Version(10, 2, 4);

	public static readonly Version SupportsProcedureCache = new Version(5, 5, 3);

	public static readonly Version RemovesMySqlProcTable = new Version(8, 0, 0);

	public static readonly Version MariaDbSupportsPerQueryVariables = new Version(10, 1, 2);
}
