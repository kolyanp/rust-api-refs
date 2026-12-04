using System.Collections.Generic;
using System.Runtime.CompilerServices;
using MySqlConnector.Logging;
using MySqlConnector.Protocol.Serialization;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal sealed class ConcatenatedCommandPayloadCreator : ICommandPayloadCreator
{
	public static ICommandPayloadCreator Instance { get; } = new ConcatenatedCommandPayloadCreator();

	public bool WriteQueryCommand(ref CommandListPosition commandListPosition, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 1, 1, 2 })] IDictionary<string, CachedProcedure> cachedProcedures, ByteBufferWriter writer, bool appendSemicolon)
	{
		if (commandListPosition.CommandIndex == commandListPosition.CommandCount)
		{
			return false;
		}
		writer.Write((byte)3);
		if (commandListPosition.CommandAt(commandListPosition.CommandIndex).Connection.Session.SupportsQueryAttributes)
		{
			writer.WriteLengthEncodedInteger(0uL);
			writer.Write((byte)1);
		}
		bool flag;
		do
		{
			IMySqlCommand mySqlCommand = commandListPosition.CommandAt(commandListPosition.CommandIndex);
			Log.PreparingCommandPayload(mySqlCommand.Logger, mySqlCommand.Connection.Session.Id, mySqlCommand.CommandText);
			flag = SingleCommandPayloadCreator.WriteQueryPayload(mySqlCommand, cachedProcedures, writer, (commandListPosition.CommandIndex < commandListPosition.CommandCount - 1) | appendSemicolon, commandListPosition.CommandIndex == 0, commandListPosition.CommandIndex == commandListPosition.CommandCount - 1);
			commandListPosition.CommandIndex++;
		}
		while ((commandListPosition.CommandIndex < commandListPosition.CommandCount) & flag);
		return true;
	}
}
