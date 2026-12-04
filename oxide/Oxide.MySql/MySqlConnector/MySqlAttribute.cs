using System;
using System.Runtime.CompilerServices;

namespace MySqlConnector;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
public sealed class MySqlAttribute(string attributeName, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] object value) : ICloneable
{
	public string AttributeName { get; set; } = attributeName ?? "";

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	public object Value
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
		get;
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
		set;
	} = value;

	public MySqlAttribute()
		: this("", null)
	{
	}

	public MySqlAttribute Clone()
	{
		return new MySqlAttribute(AttributeName, Value);
	}

	object ICloneable.Clone()
	{
		return Clone();
	}

	internal MySqlParameter ToParameter()
	{
		if (string.IsNullOrEmpty(AttributeName))
		{
			throw new InvalidOperationException("AttributeName must not be null or empty");
		}
		return new MySqlParameter(AttributeName, Value);
	}
}
