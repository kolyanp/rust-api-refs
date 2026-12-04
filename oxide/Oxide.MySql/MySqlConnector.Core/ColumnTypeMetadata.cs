using System.Runtime.CompilerServices;

namespace MySqlConnector.Core;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal sealed class ColumnTypeMetadata(string dataTypeName, DbTypeMapping dbTypeMapping, MySqlDbType mySqlDbType, bool isUnsigned = false, bool binary = false, int length = 0, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] string simpleDataTypeName = null, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] string createFormat = null, long columnSize = 0L)
{
	public string DataTypeName { get; } = dataTypeName;

	public string SimpleDataTypeName { get; } = simpleDataTypeName ?? dataTypeName;

	public string CreateFormat { get; } = createFormat ?? (dataTypeName + (isUnsigned ? " UNSIGNED" : ""));

	public DbTypeMapping DbTypeMapping { get; } = dbTypeMapping;

	public MySqlDbType MySqlDbType { get; } = mySqlDbType;

	public bool Binary { get; } = binary;

	public long ColumnSize { get; } = columnSize;

	public bool IsUnsigned { get; } = isUnsigned;

	public int Length { get; } = length;

	public static string CreateLookupKey(string columnTypeName, bool isUnsigned, int length)
	{
		return string.Format("{0}|{1}|{2}", columnTypeName, isUnsigned ? "u" : "s", length);
	}

	public string CreateLookupKey()
	{
		return CreateLookupKey(DataTypeName, IsUnsigned, Length);
	}
}
