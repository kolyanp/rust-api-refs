using System;
using System.Runtime.CompilerServices;
using System.Transactions;

namespace MySqlConnector.Core;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal abstract class EnlistedTransactionBase(Transaction transaction, MySqlConnection connection) : IEnlistmentNotification
{
	public MySqlConnection Connection { get; set; } = connection;

	public bool IsIdle { get; set; }

	public bool IsPrepared { get; private set; }

	public Transaction Transaction { get; private set; } = transaction;

	public void Start()
	{
		OnStart();
		Transaction.EnlistVolatile(this, EnlistmentOptions.None);
	}

	void IEnlistmentNotification.Prepare(PreparingEnlistment preparingEnlistment)
	{
		try
		{
			OnPrepare(preparingEnlistment);
			IsPrepared = true;
			preparingEnlistment.Prepared();
		}
		catch (Exception e)
		{
			preparingEnlistment.ForceRollback(e);
		}
	}

	void IEnlistmentNotification.Commit(Enlistment enlistment)
	{
		OnCommit(enlistment);
		enlistment.Done();
		Connection.UnenlistTransaction();
	}

	void IEnlistmentNotification.Rollback(Enlistment enlistment)
	{
		OnRollback(enlistment);
		enlistment.Done();
		Connection.UnenlistTransaction();
	}

	public void InDoubt(Enlistment enlistment)
	{
		throw new NotImplementedException();
	}

	protected abstract void OnStart();

	protected abstract void OnPrepare(PreparingEnlistment enlistment);

	protected abstract void OnCommit(Enlistment enlistment);

	protected abstract void OnRollback(Enlistment enlistment);
}
