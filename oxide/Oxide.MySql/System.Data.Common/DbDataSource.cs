using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace System.Data.Common;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal abstract class DbDataSource : IDisposable
{
	public abstract string ConnectionString { get; }

	public DbConnection CreateConnection()
	{
		return CreateDbConnection();
	}

	public DbConnection OpenConnection()
	{
		return OpenDbConnection();
	}

	[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 0, 1 })]
	public ValueTask<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		return OpenDbConnectionAsync(cancellationToken);
	}

	public DbCommand CreateCommand([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] string commandText = null)
	{
		return CreateDbCommand(commandText);
	}

	public void Dispose()
	{
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

	public async ValueTask DisposeAsync()
	{
		await DisposeAsyncCore().ConfigureAwait(continueOnCapturedContext: false);
		Dispose(disposing: false);
		GC.SuppressFinalize(this);
	}

	protected abstract DbConnection CreateDbConnection();

	protected virtual DbConnection OpenDbConnection()
	{
		DbConnection dbConnection = CreateDbConnection();
		try
		{
			dbConnection.Open();
			return dbConnection;
		}
		catch
		{
			dbConnection.Dispose();
			throw;
		}
	}

	[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 0, 1 })]
	protected virtual async ValueTask<DbConnection> OpenDbConnectionAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		DbConnection connection = CreateDbConnection();
		try
		{
			await connection.OpenAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			return connection;
		}
		catch
		{
			connection.Dispose();
			throw;
		}
	}

	protected virtual DbCommand CreateDbCommand([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] string commandText = null)
	{
		throw new NotSupportedException();
	}

	protected virtual void Dispose(bool disposing)
	{
	}

	protected virtual ValueTask DisposeAsyncCore()
	{
		return default;
	}
}
