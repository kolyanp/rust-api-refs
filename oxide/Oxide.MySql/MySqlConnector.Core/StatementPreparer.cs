using System.Collections.Generic;
using System.Data;
using System.Runtime.CompilerServices;
using MySqlConnector.Protocol.Serialization;
using MySqlConnector.Utilities;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal sealed class StatementPreparer(string commandText, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)][field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] MySqlParameterCollection parameters, StatementPreparerOptions options)
{
	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
	private sealed class ParameterSqlParser(StatementPreparer preparer, ByteBufferWriter writer) : SqlParser(preparer)
	{
		private int m_currentParameterIndex;

		private int m_lastIndex;

		public bool IsComplete { get; private set; }

		private ByteBufferWriter Writer { get; } = writer;

		protected override void OnNamedParameter(int index, int length)
		{
			int parameterIndex = Preparer.GetParameterIndex(Preparer.CommandText.Substring(index, length));
			if (parameterIndex != -1)
			{
				DoAppendParameter(parameterIndex, index, length);
			}
		}

		protected override void OnPositionalParameter(int index)
		{
			DoAppendParameter(m_currentParameterIndex, index, 1);
			m_currentParameterIndex++;
		}

		private void DoAppendParameter(int parameterIndex, int textIndex, int textLength)
		{
			Writer.Write(Preparer.CommandText, m_lastIndex, textIndex - m_lastIndex);
			Preparer.GetInputParameter(parameterIndex).AppendSqlString(Writer, Preparer.Options);
			m_lastIndex = textIndex + textLength;
		}

		protected override void OnParsed(FinalParseStates states)
		{
			Writer.Write(Preparer.CommandText, m_lastIndex, Preparer.CommandText.Length - m_lastIndex);
			if ((states & FinalParseStates.NeedsNewline) == FinalParseStates.NeedsNewline)
			{
				Writer.Write((byte)10);
			}
			if ((states & FinalParseStates.NeedsSemicolon) == FinalParseStates.NeedsSemicolon && (Preparer.Options & StatementPreparerOptions.AppendSemicolon) == StatementPreparerOptions.AppendSemicolon)
			{
				Writer.Write((byte)59);
			}
			IsComplete = (states & FinalParseStates.Complete) == FinalParseStates.Complete;
		}
	}

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
	private sealed class PreparedCommandSqlParser(StatementPreparer preparer, List<ParsedStatement> statements, List<int> statementStartEndIndexes, ByteBufferWriter writer) : SqlParser(preparer)
	{
		private int m_currentParameterIndex;

		private int m_lastIndex;

		private List<ParsedStatement> Statements { get; } = statements;

		private List<int> StatementStartEndIndexes { get; } = statementStartEndIndexes;

		private ByteBufferWriter Writer { get; } = writer;

		protected override void OnStatementBegin(int index)
		{
			Statements.Add(new ParsedStatement());
			StatementStartEndIndexes.Add(Writer.Position);
			Writer.Write((byte)22);
			m_lastIndex = index;
		}

		protected override void OnNamedParameter(int index, int length)
		{
			string parameterName = Preparer.CommandText.Substring(index, length);
			DoAppendParameter(parameterName, -1, index, length);
		}

		protected override void OnPositionalParameter(int index)
		{
			DoAppendParameter(null, m_currentParameterIndex, index, 1);
			m_currentParameterIndex++;
		}

		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
		private void DoAppendParameter(string parameterName, int parameterIndex, int textIndex, int textLength)
		{
			Writer.Write(Preparer.CommandText, m_lastIndex, textIndex - m_lastIndex);
			m_lastIndex = textIndex + textLength;
			Writer.Write((byte)63);
			List<ParsedStatement> statements = Statements;
			statements[statements.Count - 1].ParameterNames.Add(parameterName);
			List<ParsedStatement> statements2 = Statements;
			statements2[statements2.Count - 1].NormalizedParameterNames.Add((parameterName == null) ? null : MySqlParameter.NormalizeParameterName(parameterName));
			List<ParsedStatement> statements3 = Statements;
			statements3[statements3.Count - 1].ParameterIndexes.Add(parameterIndex);
		}

		protected override void OnStatementEnd(int index)
		{
			Writer.Write(Preparer.CommandText, m_lastIndex, index - m_lastIndex);
			m_lastIndex = index;
			StatementStartEndIndexes.Add(Writer.Position);
		}
	}

	public StatementPreparerOptions Options { get; } = options;

	private string CommandText { get; } = commandText;

	public ParsedStatements SplitStatements()
	{
		List<ParsedStatement> list = new List<ParsedStatement>();
		List<int> list2 = new List<int>();
		ByteBufferWriter byteBufferWriter = new ByteBufferWriter(CommandText.Length + 1);
		new PreparedCommandSqlParser(this, list, list2, byteBufferWriter).Parse(CommandText);
		for (int i = 0; i < list.Count; i++)
		{
			list[i].StatementBytes = Utility.Slice(byteBufferWriter.ArraySegment, list2[i * 2], list2[i * 2 + 1] - list2[i * 2]);
		}
		return new ParsedStatements(list, byteBufferWriter.ToPayloadData());
	}

	public bool ParseAndBindParameters(ByteBufferWriter writer)
	{
		if (!string.IsNullOrWhiteSpace(CommandText))
		{
			ParameterSqlParser parameterSqlParser = new ParameterSqlParser(this, writer);
			parameterSqlParser.Parse(CommandText);
			return parameterSqlParser.IsComplete;
		}
		return true;
	}

	private int GetParameterIndex(string name)
	{
		int num = parameters?.NormalizedIndexOf(name) ?? (-1);
		if (num == -1 && (Options & StatementPreparerOptions.AllowUserVariables) == 0)
		{
			throw new MySqlException("Parameter '" + name + "' must be defined. To use this as a variable, set 'Allow User Variables=true' in the connection string.");
		}
		return num;
	}

	private MySqlParameter GetInputParameter(int index)
	{
		if (index >= (parameters?.Count ?? 0))
		{
			object arg = index;
			object arg2 = parameters?.Count ?? 0;
			MySqlParameterCollection mySqlParameterCollection = parameters;
			throw new MySqlException(string.Format("Parameter index {0} is invalid when only {1} parameter{2} defined.", arg, arg2, (mySqlParameterCollection != null && mySqlParameterCollection.Count == 1) ? " is" : "s are"));
		}
		MySqlParameter mySqlParameter = parameters[index];
		if (mySqlParameter.Direction != ParameterDirection.Input && (Options & StatementPreparerOptions.AllowOutputParameters) == 0)
		{
			throw new MySqlException("Only ParameterDirection.Input is supported when CommandType is Text (parameter name: " + mySqlParameter.ParameterName + ")");
		}
		return mySqlParameter;
	}
}
