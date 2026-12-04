using System;
using System.Data;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Core;

internal static class IMySqlCommandExtensions
{
	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public static StatementPreparerOptions CreateStatementPreparerOptions(this IMySqlCommand command)
	{
		MySqlConnection connection = command.Connection;
		StatementPreparerOptions statementPreparerOptions = StatementPreparerOptions.None;
		if (connection.AllowUserVariables || command.CommandType == CommandType.StoredProcedure || command.AllowUserVariables)
		{
			statementPreparerOptions |= StatementPreparerOptions.AllowUserVariables;
		}
		if (connection.DateTimeKind == DateTimeKind.Utc)
		{
			statementPreparerOptions |= StatementPreparerOptions.DateTimeUtc;
		}
		else if (connection.DateTimeKind == DateTimeKind.Local)
		{
			statementPreparerOptions |= StatementPreparerOptions.DateTimeLocal;
		}
		if (command.CommandType == CommandType.StoredProcedure)
		{
			statementPreparerOptions |= StatementPreparerOptions.AllowOutputParameters;
		}
		if (connection.NoBackslashEscapes)
		{
			statementPreparerOptions |= StatementPreparerOptions.NoBackslashEscapes;
		}
		StatementPreparerOptions statementPreparerOptions2 = statementPreparerOptions;
		return statementPreparerOptions2 | (connection.GuidFormat switch
		{
			MySqlGuidFormat.Char36 => StatementPreparerOptions.GuidFormatChar36, 
			MySqlGuidFormat.Char32 => StatementPreparerOptions.GuidFormatChar32, 
			MySqlGuidFormat.Binary16 => StatementPreparerOptions.GuidFormatBinary16, 
			MySqlGuidFormat.TimeSwapBinary16 => StatementPreparerOptions.GuidFormatTimeSwapBinary16, 
			MySqlGuidFormat.LittleEndianBinary16 => StatementPreparerOptions.GuidFormatLittleEndianBinary16, 
			_ => StatementPreparerOptions.None, 
		});
	}
}
