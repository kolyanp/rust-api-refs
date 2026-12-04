using System;
using System.Net;
using System.Net.Security;
using System.Runtime.CompilerServices;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector.Core;
using MySqlConnector.Utilities;

namespace MySqlConnector.Protocol.Serialization;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal static class AuthGSSAPI
{
	private static string GetServicePrincipalName(byte[] switchRequest)
	{
		ByteArrayReader byteArrayReader = new ByteArrayReader(MemoryExtensions.AsSpan(switchRequest));
		return Utility.GetString(Encoding.UTF8, byteArrayReader.ReadNullOrEofTerminatedByteString());
	}

	public static async Task<PayloadData> AuthenticateAsync(ConnectionSettings cs, byte[] switchRequestPayloadData, ServerSession session, IOBehavior ioBehavior, CancellationToken cancellationToken)
	{
		using NegotiateToMySqlConverterStream innerStream = new NegotiateToMySqlConverterStream(session, ioBehavior, cancellationToken);
		using NegotiateStream negotiateStream = new NegotiateStream(innerStream);
		string targetName = ((cs.ServerSPN.Length == 0) ? GetServicePrincipalName(switchRequestPayloadData) : cs.ServerSPN);
		if (ioBehavior != IOBehavior.Synchronous)
		{
			await negotiateStream.AuthenticateAsClientAsync(CredentialCache.DefaultNetworkCredentials, targetName).ConfigureAwait(continueOnCapturedContext: false);
		}
		else
		{
			negotiateStream.AuthenticateAsClient(CredentialCache.DefaultNetworkCredentials, targetName);
		}
		if (cs.ServerSPN.Length != 0 && !negotiateStream.IsMutuallyAuthenticated)
		{
			throw new AuthenticationException("GSSAPI : Unable to verify server principal name using authentication type " + negotiateStream.RemoteIdentity?.AuthenticationType);
		}
		return innerStream.MySQLProtocolPayload ?? (await session.ReceiveReplyAsync(ioBehavior, cancellationToken).ConfigureAwait(continueOnCapturedContext: false));
	}
}
