using Development.Attributes;
using UnityEngine;

[ResetStaticFields]
public abstract class BaseMonoBehaviour : FacepunchBehaviour
{
	public virtual bool IsDebugging()
	{
		return false;
	}

	public virtual string GetLogColor()
	{
		return "yellow";
	}

	public void LogEntry(RustLog.EntryType log, int level, string fmtString)
	{
		if (IsDebugging() || RustLog.GetLevel(log) >= level)
		{
			LogImpl(log, level, fmtString);
		}
	}

	public void LogEntry<T1>(RustLog.EntryType log, int level, string fmtString, T1 arg1)
	{
		if (IsDebugging() || RustLog.GetLevel(log) >= level)
		{
			string message = string.Format(fmtString, arg1);
			LogImpl(log, level, message);
		}
	}

	public void LogEntry<T1, T2>(RustLog.EntryType log, int level, string fmtString, T1 arg1, T2 arg2)
	{
		if (IsDebugging() || RustLog.GetLevel(log) >= level)
		{
			string message = string.Format(fmtString, arg1, arg2);
			LogImpl(log, level, message);
		}
	}

	public void LogEntry<T1, T2, T3>(RustLog.EntryType log, int level, string fmtString, T1 arg1, T2 arg2, T3 arg3)
	{
		if (IsDebugging() || RustLog.GetLevel(log) >= level)
		{
			string message = string.Format(fmtString, arg1, arg2, arg3);
			LogImpl(log, level, message);
		}
	}

	protected virtual string GetLogIdentity()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		EntityId entityId = ((Object)((Component)this).gameObject).GetEntityId();
		return string.Format("{0} (InstID: {1})", this, entityId.ToString("x"));
	}

	private void LogImpl(RustLog.EntryType entryType, int level, string message)
	{
		string msgFormat = "<color={0}>{1}</color>: {2}";
		RustLog.Log(entryType, level, ((Component)this).gameObject, msgFormat, GetLogColor(), GetLogIdentity(), message);
	}
}
