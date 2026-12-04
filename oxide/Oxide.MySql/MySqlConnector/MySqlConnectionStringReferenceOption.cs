using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace MySqlConnector;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal sealed class MySqlConnectionStringReferenceOption<T> : MySqlConnectionStringOption where T : class
{
	private readonly T m_defaultValue;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 2, 1 })]
	private readonly Func<T, T> m_coerce;

	public MySqlConnectionStringReferenceOption(IReadOnlyList<string> keys, T defaultValue, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 2, 1 })] Func<T, T> coerce = null)
		: base(keys)
	{
		m_defaultValue = defaultValue;
		m_coerce = coerce;
	}

	public T GetValue(MySqlConnectionStringBuilder builder)
	{
		if (!builder.TryGetValue(Key, out var value))
		{
			return m_defaultValue;
		}
		return ChangeType(value);
	}

	public void SetValue(MySqlConnectionStringBuilder builder, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] T value)
	{
		builder.DoSetValue(Key, (m_coerce == null) ? value : m_coerce(value));
	}

	public override object GetObject(MySqlConnectionStringBuilder builder)
	{
		return GetValue(builder);
	}

	public override void SetObject(MySqlConnectionStringBuilder builder, object value)
	{
		SetValue(builder, ChangeType(value));
	}

	private static T ChangeType(object objectValue)
	{
		return (T)Convert.ChangeType(objectValue, typeof(T), CultureInfo.InvariantCulture);
	}
}
