using System;
using System.Data.Common;
using System.Globalization;
using System.Runtime.CompilerServices;
using MySqlConnector.Core;
using MySqlConnector.Protocol;
using MySqlConnector.Protocol.Payloads;
using MySqlConnector.Protocol.Serialization;

namespace MySqlConnector;

public sealed class MySqlDbColumn : DbColumn
{
	public MySqlDbType ProviderType { get; }

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	internal MySqlDbColumn(int ordinal, ColumnDefinitionPayload column, bool allowZeroDateTime, MySqlDbType mySqlDbType)
	{
		ColumnTypeMetadata columnTypeMetadata = TypeMapper.Instance.GetColumnTypeMetadata(mySqlDbType);
		Type clrType = columnTypeMetadata.DbTypeMapping.ClrType;
		long num = ((clrType == typeof(string) || clrType == typeof(Guid)) ? (column.ColumnLength / ProtocolUtility.GetBytesPerCharacter(column.CharacterSet)) : column.ColumnLength);
		AllowDBNull = (column.ColumnFlags & ColumnFlags.NotNull) == 0;
		BaseCatalogName = null;
		BaseColumnName = column.PhysicalName;
		BaseSchemaName = column.SchemaName;
		BaseTableName = column.PhysicalTable;
		ColumnName = column.Name;
		ColumnOrdinal = ordinal;
		ColumnSize = (int)((num > int.MaxValue) ? int.MaxValue : num);
		DataType = ((allowZeroDateTime && clrType == typeof(DateTime)) ? typeof(MySqlDateTime) : clrType);
		DataTypeName = columnTypeMetadata.SimpleDataTypeName;
		if (mySqlDbType == MySqlDbType.String)
		{
			DataTypeName += string.Format(CultureInfo.InvariantCulture, "({0})", num);
		}
		IsAliased = column.PhysicalName != column.Name;
		IsAutoIncrement = (column.ColumnFlags & ColumnFlags.AutoIncrement) != 0;
		IsExpression = false;
		IsHidden = false;
		IsKey = (column.ColumnFlags & ColumnFlags.PrimaryKey) != 0;
		bool flag = column.ColumnLength > 255;
		ColumnType columnType;
		if (flag)
		{
			bool flag2 = (column.ColumnFlags & ColumnFlags.Blob) != 0;
			if (!flag2)
			{
				columnType = column.ColumnType;
				flag2 = (uint)(columnType - 249) <= 3u;
			}
			flag = flag2;
		}
		IsLong = flag;
		IsReadOnly = false;
		IsUnique = (column.ColumnFlags & ColumnFlags.UniqueKey) != 0;
		columnType = column.ColumnType;
		if ((columnType == ColumnType.Decimal || columnType == ColumnType.NewDecimal) ? true : false)
		{
			NumericPrecision = (int)column.ColumnLength;
			if ((column.ColumnFlags & ColumnFlags.Unsigned) == 0)
			{
				NumericPrecision--;
			}
			if (column.Decimals > 0)
			{
				NumericPrecision--;
			}
		}
		NumericScale = column.Decimals;
		ProviderType = mySqlDbType;
	}
}
