using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal sealed class DataReaderValuesEnumerator(IDataReader dataReader) : IValuesEnumerator
{
	public int FieldCount => dataReader.FieldCount;

	public static IValuesEnumerator Create(IDataReader dataReader)
	{
		if (!(dataReader is DbDataReader dbDataReader))
		{
			return new DataReaderValuesEnumerator(dataReader);
		}
		return new DbDataReaderValuesEnumerator(dbDataReader);
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	public ValueTask<bool> MoveNextAsync()
	{
		return new ValueTask<bool>(MoveNext());
	}

	public bool MoveNext()
	{
		return dataReader.Read();
	}

	public void GetValues(object[] values)
	{
		dataReader.GetValues(values);
	}
}
