using System.Runtime.CompilerServices;
using System.Threading;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
internal interface ICancellableCommand
{
	int CommandId { get; }

	int CommandTimeout { get; }

	int? EffectiveCommandTimeout { get; set; }

	int CancelAttemptCount { get; set; }

	MySqlConnection Connection { get; }

	bool IsTimedOut { get; }

	CancellationTokenRegistration RegisterCancel(CancellationToken cancellationToken);

	void SetTimeout(int milliseconds);
}
