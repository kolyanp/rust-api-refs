using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace MySqlConnector.Logging;

public class ConsoleLoggerProvider : IMySqlConnectorLoggerProvider
{
	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	private sealed class ConsoleLogger(ConsoleLoggerProvider provider, string name) : IMySqlConnectorLogger
	{
		private static readonly string[] s_levels = new string[7] { "", "[TRACE]", "[DEBUG]", "[INFO]", "[WARN]", "[ERROR]", "[FATAL]" };

		private static readonly ConsoleColor[] s_colors = new ConsoleColor[7]
		{
			ConsoleColor.Black,
			ConsoleColor.DarkGray,
			ConsoleColor.Gray,
			ConsoleColor.White,
			ConsoleColor.Yellow,
			ConsoleColor.Red,
			ConsoleColor.Red
		};

		private ConsoleLoggerProvider Provider { get; } = provider;

		private string Name { get; } = name;

		public bool IsEnabled(MySqlConnectorLogLevel level)
		{
			if (level >= Provider.m_minimumLevel)
			{
				return level <= MySqlConnectorLogLevel.Fatal;
			}
			return false;
		}

		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
		public void Log(MySqlConnectorLogLevel level, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] string message, object[] args = null, Exception exception = null)
		{
			if (!IsEnabled(level))
			{
				return;
			}
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append(s_levels[(int)level]);
			stringBuilder.Append('\t');
			stringBuilder.Append(Name);
			stringBuilder.Append('\t');
			if (args == null || args.Length == 0)
			{
				stringBuilder.Append(message);
			}
			else
			{
				stringBuilder.AppendFormat(CultureInfo.InvariantCulture, message, args);
			}
			stringBuilder.AppendLine();
			if (exception != null)
			{
				stringBuilder.AppendLine(exception.ToString());
			}
			if (Provider.m_isColored)
			{
				lock (Provider)
				{
					ConsoleColor foregroundColor = Console.ForegroundColor;
					Console.ForegroundColor = s_colors[(int)level];
					Console.Error.Write(stringBuilder.ToString());
					Console.ForegroundColor = foregroundColor;
					return;
				}
			}
			Console.Error.Write(stringBuilder.ToString());
		}
	}

	private readonly MySqlConnectorLogLevel m_minimumLevel;

	private readonly bool m_isColored;

	public ConsoleLoggerProvider(MySqlConnectorLogLevel minimumLevel = MySqlConnectorLogLevel.Info, bool isColored = true)
	{
		if ((minimumLevel < MySqlConnectorLogLevel.Trace || minimumLevel > MySqlConnectorLogLevel.Fatal) ? true : false)
		{
			throw new ArgumentOutOfRangeException("minimumLevel", "minimumLevel must be between Trace and Fatal");
		}
		m_minimumLevel = minimumLevel;
		m_isColored = isColored;
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public IMySqlConnectorLogger CreateLogger(string name)
	{
		return new ConsoleLogger(this, name);
	}
}
