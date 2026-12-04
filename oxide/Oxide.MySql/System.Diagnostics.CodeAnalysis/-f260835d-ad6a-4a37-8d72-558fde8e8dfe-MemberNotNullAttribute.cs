namespace System.Diagnostics.CodeAnalysis;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, Inherited = false, AllowMultiple = true)]
internal sealed class _003Cf260835d_002Dad6a_002D4a37_002D8d72_002D558fde8e8dfe_003EMemberNotNullAttribute : Attribute
{
	public string[] Members { get; }

	public _003Cf260835d_002Dad6a_002D4a37_002D8d72_002D558fde8e8dfe_003EMemberNotNullAttribute(string member)
	{
		Members = new string[1] { member };
	}

	public _003Cf260835d_002Dad6a_002D4a37_002D8d72_002D558fde8e8dfe_003EMemberNotNullAttribute(params string[] members)
	{
		Members = members;
	}
}
