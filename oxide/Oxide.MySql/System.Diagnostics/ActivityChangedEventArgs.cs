using System.Runtime.CompilerServices;
using System.Security;

namespace System.Diagnostics;

[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(0)]
[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(2)]
[_003C8bf9ff9d_002D63f5_002D4d82_002D8a3a_002D3e736b0e265f_003EIsReadOnly]
[SecuritySafeCritical]
internal struct ActivityChangedEventArgs
{
	public Activity Previous { get; init; }

	public Activity Current { get; init; }

	internal ActivityChangedEventArgs(Activity previous, Activity current)
	{
		Previous = previous;
		Current = current;
	}
}
