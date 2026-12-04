using System;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal sealed class NormalizedSchema
{
	private const string ReQuoted = "`((?:[^`]|``)+)`";

	private const string ReUnQuoted = "([^\\.`]+)";

	private const string ReEither = "(?:`((?:[^`]|``)+)`|([^\\.`]+))";

	private const string ReName = "^\\s*(?:`((?:[^`]|``)+)`|([^\\.`]+))\\s*(?:\\.\\s*(?:`((?:[^`]|``)+)`|([^\\.`]+))\\s*)?$";

	private static readonly Regex s_nameRegex = new Regex("^\\s*(?:`((?:[^`]|``)+)`|([^\\.`]+))\\s*(?:\\.\\s*(?:`((?:[^`]|``)+)`|([^\\.`]+))\\s*)?$", RegexOptions.Compiled);

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	public string Schema
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
		get;
	}

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	public string Component
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
		get;
	}

	public string FullyQualified => "`" + Schema + "`.`" + Component + "`";

	private static Regex NameRegex()
	{
		return s_nameRegex;
	}

	public static NormalizedSchema MustNormalize(string name, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] string defaultSchema = null)
	{
		NormalizedSchema normalizedSchema = new NormalizedSchema(name, defaultSchema);
		if (normalizedSchema != null)
		{
			if (normalizedSchema.Component != null)
			{
				if (normalizedSchema.Schema == null)
				{
					throw new ArgumentException("Could not determine schema", "defaultSchema");
				}
				return normalizedSchema;
			}
			throw new ArgumentException("Could not determine function/procedure name", "name");
		}
		_003Ce12aef1d_002D05bf_002D4a49_002D9ec2_002Dae8339d5a859_003E_003CPrivateImplementationDetails_003E.ThrowInvalidOperationException();
		NormalizedSchema result = default;
		return result;
	}

	public NormalizedSchema(string name, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] string defaultSchema = null)
	{
		Match match = NameRegex().Match(name);
		if (match.Success)
		{
			if (match.Groups[3].Success)
			{
				Component = match.Groups[3].Value.Replace("``", "`").Trim();
			}
			else if (match.Groups[4].Success)
			{
				Component = match.Groups[4].Value.Trim();
			}
			string text = "";
			if (match.Groups[1].Success)
			{
				text = match.Groups[1].Value.Replace("``", "`").Trim();
			}
			else if (match.Groups[2].Success)
			{
				text = match.Groups[2].Value.Trim();
			}
			if (Component == null)
			{
				Component = text.Trim();
			}
			else
			{
				Schema = text.Trim();
			}
			if (Schema == null)
			{
				Schema = defaultSchema;
			}
		}
	}
}
