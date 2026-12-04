using System.Collections.Generic;
using System.Runtime.CompilerServices;
using MySqlConnector.Protocol.Serialization;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal interface ICommandPayloadCreator
{
	bool WriteQueryCommand(ref CommandListPosition commandListPosition, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 1, 1, 2 })] IDictionary<string, CachedProcedure> cachedProcedures, ByteBufferWriter writer, bool appendSemicolon);
}
