using System.Runtime.CompilerServices;
using MySqlConnector.Protocol.Payloads;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal sealed class PreparedStatement(int statementId, ParsedStatement statement, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })] ColumnDefinitionPayload[] columns, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })] ColumnDefinitionPayload[] parameters)
{
	public int StatementId { get; } = statementId;

	public ParsedStatement Statement { get; } = statement;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
	public ColumnDefinitionPayload[] Columns
	{
		[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
		get;
		[param: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
		set;
	} = columns;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
	public ColumnDefinitionPayload[] Parameters
	{
		[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
		get;
	} = parameters;
}
