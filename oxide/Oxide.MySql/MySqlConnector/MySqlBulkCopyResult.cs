using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace MySqlConnector;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
public sealed class MySqlBulkCopyResult
{
	public IReadOnlyList<MySqlError> Warnings { get; }

	public int RowsInserted { get; }

	internal MySqlBulkCopyResult(IReadOnlyList<MySqlError> warnings, int rowsInserted)
	{
		Warnings = warnings;
		RowsInserted = rowsInserted;
	}
}
