using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace MySqlConnector.Core;

internal interface IValuesEnumerator
{
	int FieldCount { get; }

	ValueTask<bool> MoveNextAsync();

	bool MoveNext();

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	void GetValues(object[] values);
}
