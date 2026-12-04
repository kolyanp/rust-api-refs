using System;
using System.Collections.Generic;
using ConVar;
using Facepunch.Sqlite;

public class UgcUploadDatabase : Database
{
	public void Open()
	{
		Open(string.Format("{0}/{1}.{2}.db", Server.filesStorageFolder, "sv.ugc_moderation", 291));
		if (!TableExists("awaiting_result"))
		{
			Execute("CREATE TABLE awaiting_result ( uploadid TEXT PRIMARY KEY, crc INTEGER, uploaded INTEGER )");
		}
		if (!TableExists("flagged"))
		{
			Execute("CREATE TABLE flagged ( crc INTEGER PRIMARY KEY )");
		}
	}

	public void AddAwaitingResult(string uploadId, uint crc, long uploadedAt)
	{
		Execute("INSERT OR REPLACE INTO awaiting_result ( uploadid, crc, uploaded ) VALUES ( ?, ?, ? )", uploadId, crc, uploadedAt);
	}

	public void RemoveAwaitingResult(string uploadId)
	{
		Execute("DELETE FROM awaiting_result WHERE uploadid = ?", uploadId);
	}

	public void RemoveAllAwaitingResult()
	{
		Execute("DELETE FROM awaiting_result");
	}

	public IEnumerable<(string UploadId, uint Crc, long UploadedAt)> ReadAwaitingResult()
	{
		IntPtr stmHandle = Prepare("SELECT uploadid, crc, uploaded FROM awaiting_result");
		return ExecuteAndReadQueryResults(stmHandle, (IntPtr stmHandle2) => (Database.GetColumnValue<string>(stmHandle2, 0), Database.GetColumnValue<uint>(stmHandle2, 1), Database.GetColumnValue<long>(stmHandle2, 2)));
	}

	public void AddFlagged(uint crc)
	{
		Execute("INSERT OR IGNORE INTO flagged ( crc ) VALUES ( ? )", crc);
	}

	public void RemoveFlagged(uint crc)
	{
		Execute("DELETE FROM flagged WHERE crc = ?", crc);
	}

	public IEnumerable<uint> ReadFlagged()
	{
		IntPtr stmHandle = Prepare("SELECT crc FROM flagged");
		return ExecuteAndReadQueryResults(stmHandle, (IntPtr stmHandle2) => Database.GetColumnValue<uint>(stmHandle2, 0));
	}
}
