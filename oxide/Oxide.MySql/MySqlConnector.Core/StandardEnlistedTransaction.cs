using System;
using System.Runtime.CompilerServices;
using System.Transactions;

namespace MySqlConnector.Core;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal sealed class StandardEnlistedTransaction : EnlistedTransactionBase
{
	public StandardEnlistedTransaction(Transaction transaction, MySqlConnection connection)
		: base(transaction, connection)
	{
	}

	protected override void OnStart()
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("set session transaction isolation level " + Transaction.IsolationLevel switch
		{
			IsolationLevel.Serializable => "serializable", 
			IsolationLevel.ReadCommitted => "read committed", 
			IsolationLevel.ReadUncommitted => "read uncommitted", 
			IsolationLevel.RepeatableRead => "repeatable read", 
			IsolationLevel.Snapshot => "repeatable read", 
			IsolationLevel.Chaos => throw new NotSupportedException($"IsolationLevel.{Transaction.IsolationLevel} is not supported."), 
			IsolationLevel.Unspecified => "repeatable read", 
			_ => "repeatable read", 
		} + ";", Connection);
		mySqlCommand.ExecuteNonQuery();
		string text = ((Transaction.IsolationLevel == IsolationLevel.Snapshot) ? " with consistent snapshot" : "");
		mySqlCommand.CommandText = "start transaction" + text + ";";
		mySqlCommand.ExecuteNonQuery();
	}

	protected override void OnPrepare(PreparingEnlistment enlistment)
	{
	}

	protected override void OnCommit(Enlistment enlistment)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("commit;", Connection);
		mySqlCommand.ExecuteNonQuery();
	}

	protected override void OnRollback(Enlistment enlistment)
	{
		using MySqlCommand mySqlCommand = new MySqlCommand("rollback;", Connection);
		mySqlCommand.ExecuteNonQuery();
	}
}
