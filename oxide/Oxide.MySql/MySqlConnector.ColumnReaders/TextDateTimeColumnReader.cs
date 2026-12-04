using System;
using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Text;
using MySqlConnector.Protocol.Payloads;
using MySqlConnector.Utilities;

namespace MySqlConnector.ColumnReaders;

internal sealed class TextDateTimeColumnReader : ColumnReader
{
	private readonly bool m_allowZeroDateTime;

	private readonly bool m_convertZeroDateTime;

	private readonly DateTimeKind m_dateTimeKind;

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public TextDateTimeColumnReader(MySqlConnection connection)
	{
		m_allowZeroDateTime = connection.AllowZeroDateTime;
		m_convertZeroDateTime = connection.ConvertZeroDateTime;
		m_dateTimeKind = connection.DateTimeKind;
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public override object ReadValue([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)] ReadOnlySpan<byte> data, ColumnDefinitionPayload columnDefinition)
	{
		return ParseDateTime(data, m_convertZeroDateTime, m_allowZeroDateTime, m_dateTimeKind);
	}

	[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	public static object ParseDateTime(ReadOnlySpan<byte> data, bool convertZeroDateTime, bool allowZeroDateTime, DateTimeKind dateTimeKind)
	{
		Exception innerException = null;
		int value2;
		int value3;
		int value4;
		int value5;
		int value6;
		int value7;
		if (Utf8Parser.TryParse(data, out int value, out int i, '\0') && i == 4 && data.Length >= 5 && data[4] == 45)
		{
			ref ReadOnlySpan<byte> reference = ref data;
			if (Utf8Parser.TryParse(reference.Slice(5, reference.Length - 5), out value2, out i, '\0') && i == 2 && data.Length >= 8 && data[7] == 45)
			{
				reference = ref data;
				if (Utf8Parser.TryParse(reference.Slice(8, reference.Length - 8), out value3, out i, '\0') && i == 2)
				{
					if (value == 0 && value2 == 0 && value3 == 0)
					{
						if (convertZeroDateTime)
						{
							return DateTime.MinValue;
						}
						if (allowZeroDateTime)
						{
							return default(MySqlDateTime);
						}
						throw new InvalidCastException("Unable to convert MySQL date/time to System.DateTime, set AllowZeroDateTime=True or ConvertZeroDateTime=True in the connection string. See https://mysqlconnector.net/connection-options/");
					}
					if (data.Length == 10)
					{
						value4 = 0;
						value5 = 0;
						value6 = 0;
						value7 = 0;
						goto IL_0238;
					}
					if (data[10] == 32)
					{
						reference = ref data;
						if (Utf8Parser.TryParse(reference.Slice(11, reference.Length - 11), out value4, out i, '\0') && i == 2 && data.Length >= 14 && data[13] == 58)
						{
							reference = ref data;
							if (Utf8Parser.TryParse(reference.Slice(14, reference.Length - 14), out value5, out i, '\0') && i == 2 && data.Length >= 17 && data[16] == 58)
							{
								reference = ref data;
								if (Utf8Parser.TryParse(reference.Slice(17, reference.Length - 17), out value6, out i, '\0') && i == 2)
								{
									if (data.Length == 19)
									{
										value7 = 0;
										goto IL_0238;
									}
									if (data[19] == 46)
									{
										reference = ref data;
										if (Utf8Parser.TryParse(reference.Slice(20, reference.Length - 20), out value7, out i, '\0') && i == data.Length - 20 && i <= 7)
										{
											for (; i < 7; i++)
											{
												value7 *= 10;
											}
											goto IL_0238;
										}
									}
								}
							}
						}
					}
				}
			}
		}
		goto IL_0290;
		IL_0238:
		try
		{
			object result;
			if (!allowZeroDateTime)
			{
				result = new DateTime(value, value2, value3, value4, value5, value6, dateTimeKind).AddTicks(value7);
			}
			else
			{
				if (value7 % 10 != 0)
				{
					throw new NotSupportedException("MySqlDateTime does not support sub-microsecond precision");
				}
				result = new MySqlDateTime(value, value2, value3, value4, value5, value6, value7 / 10);
			}
			return result;
		}
		catch (Exception ex)
		{
			innerException = ex;
		}
		goto IL_0290;
		IL_0290:
		throw new FormatException("Couldn't interpret value as a valid DateTime: " + Utility.GetString(Encoding.UTF8, data), innerException);
	}
}
