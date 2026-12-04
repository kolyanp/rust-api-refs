using System.Data.Common;
using System.Runtime.CompilerServices;

namespace MySqlConnector;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
public sealed class MySqlConnectorFactory : DbProviderFactory
{
	public static readonly MySqlConnectorFactory Instance = new MySqlConnectorFactory();

	public override bool CanCreateDataSourceEnumerator => false;

	public bool CanCreateBatch => true;

	public override DbCommand CreateCommand()
	{
		return new MySqlCommand();
	}

	public override DbConnection CreateConnection()
	{
		return new MySqlConnection();
	}

	public override DbConnectionStringBuilder CreateConnectionStringBuilder()
	{
		return new MySqlConnectionStringBuilder();
	}

	public override DbParameter CreateParameter()
	{
		return new MySqlParameter();
	}

	public override DbCommandBuilder CreateCommandBuilder()
	{
		return new MySqlCommandBuilder();
	}

	public override DbDataAdapter CreateDataAdapter()
	{
		return new MySqlDataAdapter();
	}

	public MySqlBatch CreateBatch()
	{
		return new MySqlBatch();
	}

	public MySqlBatchCommand CreateBatchCommand()
	{
		return new MySqlBatchCommand();
	}

	public DbDataSource CreateDataSource(string connectionString)
	{
		return new MySqlDataSource(connectionString);
	}

	private MySqlConnectorFactory()
	{
	}
}
