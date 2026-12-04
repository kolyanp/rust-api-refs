namespace System.Diagnostics.CodeAnalysis;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = true, Inherited = false)]
internal sealed class _003C89ae57a2_002D369a_002D42fb_002D8005_002D7e86e634e4d0_003ENotNullIfNotNullAttribute : Attribute
{
	public string ParameterName { get; }

	public _003C89ae57a2_002D369a_002D42fb_002D8005_002D7e86e634e4d0_003ENotNullIfNotNullAttribute(string parameterName)
	{
		ParameterName = parameterName;
	}
}
