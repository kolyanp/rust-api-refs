using System;
using System.Collections;
using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;

namespace MySqlConnector;

[Serializable]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
public sealed class MySqlException : DbException
{
	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	private IDictionary m_data;

	public int Number { get; }

	public new MySqlErrorCode ErrorCode { get; }

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	public string SqlState
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
		get;
	}

	public bool IsTransient => IsErrorTransient(ErrorCode);

	public override IDictionary Data
	{
		get
		{
			if (m_data == null)
			{
				m_data = base.Data;
				m_data["Server Error Code"] = Number;
				m_data["SqlState"] = SqlState;
			}
			return m_data;
		}
	}

	private MySqlException(SerializationInfo info, StreamingContext context)
		: base(info, context)
	{
		Number = info.GetInt32("Number");
		ErrorCode = (MySqlErrorCode)Number;
		SqlState = info.GetString("SqlState");
	}

	public override void GetObjectData(SerializationInfo info, StreamingContext context)
	{
		base.GetObjectData(info, context);
		info.AddValue("Number", Number);
		info.AddValue("SqlState", SqlState);
	}

	internal MySqlException(string message)
		: this(message, null)
	{
	}

	internal MySqlException(string message, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] Exception innerException)
		: this(MySqlErrorCode.None, null, message, innerException)
	{
	}

	internal MySqlException(MySqlErrorCode errorCode, string message)
		: this(errorCode, null, message, null)
	{
	}

	internal MySqlException(MySqlErrorCode errorCode, string message, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] Exception innerException)
		: this(errorCode, null, message, innerException)
	{
	}

	internal MySqlException(MySqlErrorCode errorCode, string sqlState, string message)
		: this(errorCode, sqlState, message, null)
	{
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
	internal MySqlException(MySqlErrorCode errorCode, string sqlState, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] string message, Exception innerException)
		: base(message, innerException)
	{
		ErrorCode = errorCode;
		Number = (int)errorCode;
		SqlState = sqlState;
	}

	internal static MySqlException CreateForTimeout()
	{
		return CreateForTimeout(null);
	}

	internal static MySqlException CreateForTimeout([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] Exception innerException)
	{
		return new MySqlException(MySqlErrorCode.CommandTimeoutExpired, "The Command Timeout expired before the operation completed.", innerException);
	}

	private static bool IsErrorTransient(MySqlErrorCode errorCode)
	{
		switch (errorCode)
		{
		case MySqlErrorCode.ConnectionCountError:
		case MySqlErrorCode.UnableToConnectToHost:
		case MySqlErrorCode.LockWaitTimeout:
		case MySqlErrorCode.LockDeadlock:
		case MySqlErrorCode.XARBDeadlock:
			return true;
		default:
			return false;
		}
	}
}
