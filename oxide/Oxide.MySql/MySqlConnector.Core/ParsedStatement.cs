using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Core;

internal sealed class ParsedStatement
{
	public ArraySegment<byte> StatementBytes { get; set; }

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 1, 2 })]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 1, 2 })]
	public List<string> ParameterNames
	{
		[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 1, 2 })]
		get;
	} = new List<string>();

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 1, 2 })]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 1, 2 })]
	public List<string> NormalizedParameterNames
	{
		[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 1, 2 })]
		get;
	} = new List<string>();

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	public List<int> ParameterIndexes
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		get;
	} = new List<int>();
}
