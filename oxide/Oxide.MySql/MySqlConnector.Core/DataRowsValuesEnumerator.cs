using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal sealed class DataRowsValuesEnumerator(IEnumerable<DataRow> dataRows, int columnCount) : IValuesEnumerator
{
	private readonly IEnumerator<DataRow> m_dataRows = dataRows.GetEnumerator();

	public int FieldCount { get; } = columnCount;

	public static IValuesEnumerator Create(DataTable dataTable)
	{
		return new DataRowsValuesEnumerator(from DataRow x in dataTable.Rows
			where x != null
			select (x), dataTable.Columns.Count);
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	public ValueTask<bool> MoveNextAsync()
	{
		return new ValueTask<bool>(MoveNext());
	}

	public bool MoveNext()
	{
		if (m_dataRows.MoveNext())
		{
			return true;
		}
		m_dataRows.Dispose();
		return false;
	}

	public void GetValues(object[] values)
	{
		DataRow current = m_dataRows.Current;
		for (int i = 0; i < FieldCount; i++)
		{
			values[i] = current[i];
		}
	}
}
