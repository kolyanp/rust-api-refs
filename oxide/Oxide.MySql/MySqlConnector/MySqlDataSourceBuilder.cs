using System;
using System.Net.Security;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using MySqlConnector.Logging;

namespace MySqlConnector;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
public sealed class MySqlDataSourceBuilder
{
	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	private ILoggerFactory m_loggerFactory;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	private string m_name;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
	private Func<X509CertificateCollection, ValueTask> m_clientCertificatesCallback;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	private RemoteCertificateValidationCallback m_remoteCertificateValidationCallback;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1, 0, 1 })]
	private Func<MySqlProvidePasswordContext, CancellationToken, ValueTask<string>> m_periodicPasswordProvider;

	private TimeSpan m_periodicPasswordProviderSuccessRefreshInterval;

	private TimeSpan m_periodicPasswordProviderFailureRefreshInterval;

	public MySqlConnectionStringBuilder ConnectionStringBuilder { get; }

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
	public MySqlDataSourceBuilder(string connectionString = null)
	{
		ConnectionStringBuilder = new MySqlConnectionStringBuilder(connectionString ?? "");
	}

	public MySqlDataSourceBuilder UseLoggerFactory([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] ILoggerFactory loggerFactory)
	{
		m_loggerFactory = loggerFactory;
		return this;
	}

	public MySqlDataSourceBuilder UseName([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] string name)
	{
		m_name = name;
		return this;
	}

	public MySqlDataSourceBuilder UseClientCertificatesCallback([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })] Func<X509CertificateCollection, ValueTask> callback)
	{
		m_clientCertificatesCallback = callback;
		return this;
	}

	public MySqlDataSourceBuilder UsePeriodicPasswordProvider([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1, 0, 1 })] Func<MySqlProvidePasswordContext, CancellationToken, ValueTask<string>> passwordProvider, TimeSpan successRefreshInterval, TimeSpan failureRefreshInterval)
	{
		m_periodicPasswordProvider = passwordProvider;
		m_periodicPasswordProviderSuccessRefreshInterval = successRefreshInterval;
		m_periodicPasswordProviderFailureRefreshInterval = failureRefreshInterval;
		return this;
	}

	public MySqlDataSourceBuilder UseRemoteCertificateValidationCallback(RemoteCertificateValidationCallback callback)
	{
		m_remoteCertificateValidationCallback = callback;
		return this;
	}

	public MySqlDataSource Build()
	{
		MySqlConnectorLoggingConfiguration loggingConfiguration = ((m_loggerFactory == null) ? MySqlConnectorLoggingConfiguration.NullConfiguration : new MySqlConnectorLoggingConfiguration(m_loggerFactory));
		return new MySqlDataSource(ConnectionStringBuilder.ConnectionString, loggingConfiguration, m_name, m_clientCertificatesCallback, m_remoteCertificateValidationCallback, m_periodicPasswordProvider, m_periodicPasswordProviderSuccessRefreshInterval, m_periodicPasswordProviderFailureRefreshInterval);
	}
}
