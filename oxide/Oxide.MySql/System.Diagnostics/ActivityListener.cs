using System.Runtime.CompilerServices;

namespace System.Diagnostics;

[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(2)]
[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(0)]
internal sealed class ActivityListener : IDisposable
{
	[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
	public Action<Activity> ActivityStarted
	{
		[return: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
		get;
		[param: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
		set;
	}

	[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
	public Action<Activity> ActivityStopped
	{
		[return: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
		get;
		[param: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
		set;
	}

	[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
	public Func<ActivitySource, bool> ShouldListenTo
	{
		[return: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
		get;
		[param: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
		set;
	}

	[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
	public SampleActivity<string> SampleUsingParentId
	{
		[return: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
		get;
		[param: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 1 })]
		set;
	}

	public SampleActivity<ActivityContext> Sample { get; set; }

	public void Dispose()
	{
		ActivitySource.DetachListener(this);
	}
}
