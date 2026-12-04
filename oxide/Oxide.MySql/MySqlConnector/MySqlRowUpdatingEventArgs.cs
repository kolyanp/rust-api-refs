using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;

namespace MySqlConnector;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
public sealed class MySqlRowUpdatingEventArgs : RowUpdatingEventArgs
{
	public new MySqlCommand Command => (MySqlCommand)base.Command;

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public MySqlRowUpdatingEventArgs(DataRow row, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] IDbCommand command, StatementType statementType, DataTableMapping tableMapping)
		: base(row, command, statementType, tableMapping)
	{
	}
}
