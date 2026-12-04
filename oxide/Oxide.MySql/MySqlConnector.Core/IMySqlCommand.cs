using System.Data;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
internal interface IMySqlCommand
{
	string CommandText { get; }

	CommandType CommandType { get; }

	bool AllowUserVariables { get; }

	CommandBehavior CommandBehavior { get; }

	MySqlParameterCollection RawParameters { get; }

	MySqlAttributeCollection RawAttributes { get; }

	MySqlConnection Connection { get; }

	long LastInsertedId { get; }

	MySqlParameterCollection OutParameters { get; set; }

	MySqlParameter ReturnParameter { get; set; }

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	ICancellableCommand CancellableCommand
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		get;
	}

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	ILogger Logger
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		get;
	}

	PreparedStatements TryGetPreparedStatements();

	void SetLastInsertedId(long lastInsertedId);
}
