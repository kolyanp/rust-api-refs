using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using MySqlConnector.Core;

namespace MySqlConnector;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
public sealed class MySqlBatchCommand : IMySqlCommand
{
	private MySqlParameterCollection m_parameterCollection;

	private long m_lastInsertedId;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	public string CommandText
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		get;
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		set;
	}

	public CommandType CommandType { get; set; }

	public int RecordsAffected => 0;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	public MySqlParameterCollection Parameters
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		get
		{
			return m_parameterCollection ?? (m_parameterCollection = new MySqlParameterCollection());
		}
	}

	public bool CanCreateParameter => true;

	bool IMySqlCommand.AllowUserVariables => false;

	CommandBehavior IMySqlCommand.CommandBehavior => Batch.CurrentCommandBehavior;

	MySqlParameterCollection IMySqlCommand.RawParameters => m_parameterCollection;

	MySqlAttributeCollection IMySqlCommand.RawAttributes => null;

	MySqlConnection IMySqlCommand.Connection => Batch?.Connection;

	long IMySqlCommand.LastInsertedId => m_lastInsertedId;

	MySqlParameterCollection IMySqlCommand.OutParameters { get; set; }

	MySqlParameter IMySqlCommand.ReturnParameter { get; set; }

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	ICancellableCommand IMySqlCommand.CancellableCommand
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		get
		{
			return Batch;
		}
	}

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	ILogger IMySqlCommand.Logger
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		get
		{
			return Batch.Connection.LoggingConfiguration.CommandLogger;
		}
	}

	internal MySqlBatch Batch { get; set; }

	public MySqlBatchCommand()
		: this(null)
	{
	}

	public MySqlBatchCommand(string commandText)
	{
		CommandText = commandText ?? "";
		CommandType = CommandType.Text;
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public DbParameter CreateParameter()
	{
		return new MySqlParameter();
	}

	PreparedStatements IMySqlCommand.TryGetPreparedStatements()
	{
		return null;
	}

	void IMySqlCommand.SetLastInsertedId(long lastInsertedId)
	{
		m_lastInsertedId = lastInsertedId;
	}
}
