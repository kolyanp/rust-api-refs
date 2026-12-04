using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Transactions;

namespace MySqlConnector.Core;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal sealed class XaEnlistedTransaction : EnlistedTransactionBase
{
	private static int s_currentId;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	private string m_xid;

	public XaEnlistedTransaction(Transaction transaction, MySqlConnection connection)
		: base(transaction, connection)
	{
	}

	protected override void OnStart()
	{
		int num = Interlocked.Increment(ref s_currentId);
		m_xid = "'" + Transaction.TransactionInformation.LocalIdentifier + "', '" + num.ToString(CultureInfo.InvariantCulture) + "'";
		ExecuteXaCommand("START");
	}

	protected override void OnPrepare(PreparingEnlistment enlistment)
	{
		ExecuteXaCommand("END");
		ExecuteXaCommand("PREPARE");
	}

	protected override void OnCommit(Enlistment enlistment)
	{
		ExecuteXaCommand("COMMIT");
	}

	protected override void OnRollback(Enlistment enlistment)
	{
		try
		{
			if (!IsPrepared)
			{
				ExecuteXaCommand("END");
			}
			ExecuteXaCommand("ROLLBACK");
		}
		catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.XARBDeadlock)
		{
		}
	}

	private void ExecuteXaCommand(string statement)
	{
		using MySqlCommand mySqlCommand = Connection.CreateCommand();
		mySqlCommand.CommandText = "XA " + statement + " " + m_xid;
		mySqlCommand.ExecuteNonQuery();
	}
}
