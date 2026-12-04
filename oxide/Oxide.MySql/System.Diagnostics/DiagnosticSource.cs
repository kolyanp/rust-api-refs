using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Diagnostics;

[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(1)]
[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(0)]
internal abstract class DiagnosticSource
{
	internal const string WriteRequiresUnreferencedCode = "The type of object being written to DiagnosticSource cannot be discovered statically.";

	[RequiresUnreferencedCode("The type of object being written to DiagnosticSource cannot be discovered statically.")]
	public abstract void Write(string name, [_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)] object value);

	public abstract bool IsEnabled(string name);

	[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(2)]
	public virtual bool IsEnabled([_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(1)] string name, object arg1, object arg2 = null)
	{
		return IsEnabled(name);
	}

	[RequiresUnreferencedCode("The type of object being written to DiagnosticSource cannot be discovered statically.")]
	public Activity StartActivity(Activity activity, [_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)] object args)
	{
		activity.Start();
		Write(activity.OperationName + ".Start", args);
		return activity;
	}

	[RequiresUnreferencedCode("The type of object being written to DiagnosticSource cannot be discovered statically.")]
	public void StopActivity(Activity activity, [_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)] object args)
	{
		if (activity.Duration == TimeSpan.Zero)
		{
			activity.SetEndTime(Activity.GetUtcNow());
		}
		Write(activity.OperationName + ".Stop", args);
		activity.Stop();
	}

	public virtual void OnActivityImport(Activity activity, [_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)] object payload)
	{
	}

	public virtual void OnActivityExport(Activity activity, [_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)] object payload)
	{
	}
}
