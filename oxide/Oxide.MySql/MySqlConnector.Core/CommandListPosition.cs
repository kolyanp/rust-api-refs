using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Core;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal struct CommandListPosition
{
	private readonly object m_commands;

	public readonly int CommandCount;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	public PreparedStatements PreparedStatements;

	public int CommandIndex;

	public int PreparedStatementIndex;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	public PreparedStatement LastUsedPreparedStatement;

	public CommandListPosition(object commands)
	{
		LastUsedPreparedStatement = null;
		m_commands = commands;
		int commandCount = ((commands is MySqlCommand) ? 1 : ((commands is IReadOnlyList<MySqlBatchCommand> readOnlyList) ? readOnlyList.Count : 0));
		CommandCount = commandCount;
		PreparedStatements = null;
		CommandIndex = 0;
		PreparedStatementIndex = 0;
	}

	public readonly IMySqlCommand CommandAt(int index)
	{
		object commands = m_commands;
		if (!(commands is MySqlCommand result))
		{
			if (commands is IReadOnlyList<MySqlBatchCommand> readOnlyList)
			{
				return readOnlyList[index];
			}
		}
		else if (index == 0)
		{
			return result;
		}
		throw new ArgumentOutOfRangeException("index");
	}
}
