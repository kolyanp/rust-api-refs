using System;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace MySqlConnector.Logging;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
public static class MySqlConnectorLogManager
{
	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
	private sealed class MySqlConnectorLoggerFactory(IMySqlConnectorLoggerProvider loggerProvider) : ILoggerFactory, IDisposable
	{
		public void AddProvider(ILoggerProvider provider)
		{
			throw new NotSupportedException();
		}

		public ILogger CreateLogger(string categoryName)
		{
			return new MySqlConnectorLogger(loggerProvider.CreateLogger(categoryName.Substring(15, categoryName.Length - 15)));
		}

		public void Dispose()
		{
		}
	}

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
	private sealed class MySqlConnectorLogger(IMySqlConnectorLogger logger) : ILogger
	{
		public IDisposable BeginScope<TState>(TState state)
		{
			throw new NotSupportedException();
		}

		public bool IsEnabled(LogLevel logLevel)
		{
			return logger.IsEnabled(ConvertLogLevel(logLevel));
		}

		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
		public void Log<TState>(LogLevel logLevel, EventId eventId, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] TState state, Exception exception, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 1, 1, 2, 1 })] Func<TState, Exception, string> formatter)
		{
			logger.Log(ConvertLogLevel(logLevel), formatter(state, exception), null, exception);
		}

		private static MySqlConnectorLogLevel ConvertLogLevel(LogLevel logLevel)
		{
			return logLevel switch
			{
				LogLevel.Trace => MySqlConnectorLogLevel.Trace, 
				LogLevel.Debug => MySqlConnectorLogLevel.Debug, 
				LogLevel.Information => MySqlConnectorLogLevel.Info, 
				LogLevel.Warning => MySqlConnectorLogLevel.Warn, 
				LogLevel.Error => MySqlConnectorLogLevel.Error, 
				LogLevel.Critical => MySqlConnectorLogLevel.Fatal, 
				_ => MySqlConnectorLogLevel.Info, 
			};
		}
	}

	public static IMySqlConnectorLoggerProvider Provider
	{
		set
		{
			MySqlConnectorLoggingConfiguration.GlobalConfiguration = new MySqlConnectorLoggingConfiguration(new MySqlConnectorLoggerFactory(value));
		}
	}
}
