using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace MySqlConnector.Core;

internal sealed class DbDataReaderValuesEnumerator([field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] DbDataReader dataReader) : IValuesEnumerator
{
	public int FieldCount => dataReader.FieldCount;

	public ValueTask<bool> MoveNextAsync()
	{
		return new ValueTask<bool>(dataReader.ReadAsync());
	}

	public bool MoveNext()
	{
		return dataReader.Read();
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public void GetValues(object[] values)
	{
		dataReader.GetValues(values);
	}
}
