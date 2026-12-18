using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using ConVar;
using Epic.OnlineServices;
using Epic.OnlineServices.AntiCheatCommon;
using Epic.OnlineServices.AntiCheatServer;
using Epic.OnlineServices.Connect;
using Epic.OnlineServices.Reports;
using Facepunch.Rust;
using Network;
using Oxide.Core;
using Unity.Collections;
using UnityEngine;

public static class EACServer
{
	private class PendingClient
	{
		public Connection Connection;

		public string ProductUserId;

		public EAC.SystemConfig RequiredSystemConfig;

		public float Deadline;
	}

	private static AntiCheatServerInterface Interface = null;

	private static ReportsInterface Reports = null;

	private static ConcurrentDictionary<uint, Connection> client2connection = new ConcurrentDictionary<uint, Connection>();

	private static ConcurrentDictionary<Connection, uint> connection2client = new ConcurrentDictionary<Connection, uint>();

	private static ConcurrentDictionary<Connection, AntiCheatCommonClientAuthStatus> connection2status = new ConcurrentDictionary<Connection, AntiCheatCommonClientAuthStatus>();

	private const float TokenVerifyTimeoutSeconds = 20f;

	private static ConcurrentDictionary<uint, PendingClient> pendingClients = new ConcurrentDictionary<uint, PendingClient>();

	private static uint clientHandleCounter = 0u;

	private static bool CanEnableGameplayData => ConVar.Server.eac_gameplay_data;

	public static bool CanSendAnalytics
	{
		get
		{
			if (CanEnableGameplayData)
			{
				return (Handle)(object)Interface != (Handle)null;
			}
			return false;
		}
	}

	private static bool CanSendReports => (Handle)(object)Reports != (Handle)null;

	public static bool ValidInterface => (Handle)(object)Interface != (Handle)null;

	private static IntPtr GenerateCompatibilityClient()
	{
		return (IntPtr)(++clientHandleCounter);
	}

	public static void Encrypt(Connection connection, ArraySegment<byte> src, ref ArraySegment<byte> dst)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		uint count = (uint)dst.Count;
		dst = new ArraySegment<byte>(dst.Array, dst.Offset, 0);
		if (!((Handle)(object)Interface != (Handle)null))
		{
			return;
		}
		IntPtr client = GetClient(connection);
		if (client != IntPtr.Zero)
		{
			ProtectMessageOptions val = default;
			val.ClientHandle = client;
			val.Data = src;
			val.OutBufferSizeBytes = count;
			ProtectMessageOptions val2 = val;
			uint count2 = default;
			Result val3 = Interface.ProtectMessage(ref val2, dst, ref count2);
			if ((int)val3 == 0)
			{
				dst = new ArraySegment<byte>(dst.Array, dst.Offset, (int)count2);
			}
			else
			{
				Debug.LogWarning((object)("[EAC] ProtectMessage failed: " + ((object)val3/*cast due to constrained. prefix*/).ToString()));
			}
		}
	}

	public static void Decrypt(Connection connection, ArraySegment<byte> src, ref ArraySegment<byte> dst)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		uint count = (uint)dst.Count;
		dst = new ArraySegment<byte>(dst.Array, dst.Offset, 0);
		if (!((Handle)(object)Interface != (Handle)null))
		{
			return;
		}
		IntPtr client = GetClient(connection);
		if (client != IntPtr.Zero)
		{
			UnprotectMessageOptions val = default;
			val.ClientHandle = client;
			val.Data = src;
			val.OutBufferSizeBytes = count;
			UnprotectMessageOptions val2 = val;
			uint count2 = default;
			Result val3 = Interface.UnprotectMessage(ref val2, dst, ref count2);
			if ((int)val3 == 0)
			{
				dst = new ArraySegment<byte>(dst.Array, dst.Offset, (int)count2);
			}
			else
			{
				Debug.LogWarning((object)("[EAC] UnprotectMessage failed: " + ((object)val3/*cast due to constrained. prefix*/).ToString()));
			}
		}
	}

	public static IntPtr GetClient(Connection connection)
	{
		connection2client.TryGetValue(connection, out var value);
		return (IntPtr)value;
	}

	private static Connection GetConnection(IntPtr client)
	{
		client2connection.TryGetValue((uint)(int)client, out var value);
		return value;
	}

	public static bool IsAuthenticated(Connection connection)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Invalid comparison between Unknown and I4
		connection2status.TryGetValue(connection, out var value);
		return (int)value == 2;
	}

	private static void OnAuthenticatedLocal(Connection connection)
	{
		if (!ConVar.Server.strictauth_eac && connection.authStatusEAC == string.Empty)
		{
			connection.authStatusEAC = "ok";
		}
		connection2status[connection] = (AntiCheatCommonClientAuthStatus)1;
	}

	private static void OnAuthenticatedRemote(Connection connection)
	{
		if (ConVar.Server.strictauth_eac && connection.authStatusEAC == string.Empty)
		{
			connection.authStatusEAC = "ok";
		}
		connection2status[connection] = (AntiCheatCommonClientAuthStatus)2;
	}

	private static void KickForToken(Connection connection, string reason)
	{
		Debug.Log((object)$"[EAC] Kicking {connection.userid} / {connection.username} ({reason})");
		connection.authStatusEAC = "eactoken";
		Net.sv.Kick(connection, "EAC: " + reason);
	}

	private static void OnVerifyIdToken(ref VerifyIdTokenCallbackInfo data)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Invalid comparison between Unknown and I4
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Invalid comparison between Unknown and I4
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		if ((int)data.ResultCode == 19)
		{
			return;
		}
		IntPtr intPtr = (IntPtr)data.ClientData;
		if (!pendingClients.TryRemove((uint)(int)intPtr, out var value))
		{
			Debug.LogWarning((object)("[EAC] Verify ID token result for a client that left or timed out: " + intPtr));
			return;
		}
		Connection connection = value.Connection;
		if ((int)data.ResultCode != 0)
		{
			KickForToken(connection, "Verify ID token " + ((object)data.ResultCode/*cast due to constrained. prefix*/).ToString());
			return;
		}
		if (!data.IsAccountInfoPresent || (int)data.AccountIdType != 1 || data.AccountId == (Utf8String)null)
		{
			KickForToken(connection, "Verify ID token missing Steam account (" + (data.IsAccountInfoPresent ? ((object)data.AccountIdType/*cast due to constrained. prefix*/).ToString() : "none") + ")");
			return;
		}
		string text = ((object)data.AccountId).ToString();
		string text2 = connection.userid.ToString();
		if (text != text2)
		{
			KickForToken(connection, "Verify ID token account mismatch with " + text + " != " + text2);
		}
		else
		{
			RegisterClient(connection, intPtr, value.ProductUserId, unprotected: false, tokenVerified: true, value.RequiredSystemConfig);
		}
	}

	private static void OnClientAuthStatusChanged(ref OnClientAuthStatusChangedCallbackInfo data)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Invalid comparison between Unknown and I4
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Invalid comparison between Unknown and I4
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("AntiCheatKickPlayer", 10))
		{
			IntPtr clientHandle = data.ClientHandle;
			Connection connection = GetConnection(clientHandle);
			if (connection == null)
			{
				Debug.LogError((object)("[EAC] Status update for invalid client: " + clientHandle));
			}
			else if ((int)data.ClientAuthStatus == 1)
			{
				OnAuthenticatedLocal(connection);
				SetClientNetworkStateOptions val = default;
				val.ClientHandle = clientHandle;
				val.IsNetworkActive = false;
				SetClientNetworkStateOptions val2 = val;
				Interface.SetClientNetworkState(ref val2);
			}
			else if ((int)data.ClientAuthStatus == 2)
			{
				OnAuthenticatedRemote(connection);
			}
		}
	}

	private static void OnClientActionRequired(ref OnClientActionRequiredCallbackInfo data)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Invalid comparison between Unknown and I4
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Invalid comparison between Unknown and I4
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Invalid comparison between Unknown and I4
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Invalid comparison between Unknown and I4
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("OnClientActionRequired", 10))
		{
			IntPtr clientHandle = data.ClientHandle;
			Connection connection = GetConnection(clientHandle);
			if (connection == null)
			{
				Debug.LogError((object)("[EAC] Status update for invalid client: " + clientHandle));
			}
			else
			{
				if ((int)data.ClientAction != 1)
				{
					return;
				}
				Utf8String actionReasonDetailsString = data.ActionReasonDetailsString;
				if (connection.IsDevelopmentBuild())
				{
					Debug.LogWarning((object)("[EAC] Remove player action skipped for unprotected client: " + connection.ToString()));
					return;
				}
				Debug.Log((object)$"[EAC] Kicking {connection.userid} / {connection.username} ({actionReasonDetailsString})");
				connection.authStatusEAC = "eac";
				Net.sv.Kick(connection, Utf8String.op_Implicit(Utf8String.op_Implicit("EAC: ") + actionReasonDetailsString));
				Oxide.Core.Interface.CallHook("OnPlayerKicked", connection, actionReasonDetailsString.ToString());
				if ((int)data.ActionReasonCode == 10 || (int)data.ActionReasonCode == 9)
				{
					connection.authStatusEAC = "eacbanned";
					ServerMgr.BroadcastAnticheatBan(connection);
					Oxide.Core.Interface.CallHook("OnPlayerBanned", connection, actionReasonDetailsString.ToString());
					if ((int)data.ActionReasonCode == 10)
					{
						Entity.DeleteBy(connection.userid);
					}
				}
				UnregisterClientOptions val = default;
				val.ClientHandle = clientHandle;
				UnregisterClientOptions val2 = val;
				Interface.UnregisterClient(ref val2);
				client2connection.TryRemove((uint)(int)clientHandle, out var _);
				connection2client.TryRemove(connection, out var _);
				connection2status.TryRemove(connection, out var _);
			}
		}
	}

	private static void SendToClient(ref OnMessageToClientCallbackInfo data)
	{
		IntPtr clientHandle = data.ClientHandle;
		Connection connection = GetConnection(clientHandle);
		if (connection == null)
		{
			Debug.LogError((object)("[EAC] Network packet for invalid client: " + clientHandle));
			return;
		}
		NetWrite netWrite = Net.sv.StartWrite();
		netWrite.PacketID(Message.Type.EAC);
		netWrite.UInt32((uint)data.MessageData.Count);
		netWrite.Write(data.MessageData.Array, data.MessageData.Offset, data.MessageData.Count);
		netWrite.Send(new SendInfo(connection));
	}

	public static void DoStartup()
	{
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Expected Obj, but got Unknown
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Expected Obj, but got Unknown
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Expected Obj, but got Unknown
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		if (Net.sv.secure && !Application.isEditor)
		{
			client2connection.Clear();
			connection2client.Clear();
			connection2status.Clear();
			pendingClients.Clear();
			AddNotifyClientActionRequiredOptions val = default;
			AddNotifyClientAuthStatusChangedOptions val2 = default;
			AddNotifyMessageToClientOptions val3 = default;
			BeginSessionOptions val4 = default;
			val4.LocalUserId = null;
			val4.EnableGameplayData = CanEnableGameplayData;
			val4.RegisterTimeoutSeconds = 20u;
			val4.ServerName = Utf8String.op_Implicit(ConVar.Server.hostname);
			BeginSessionOptions val5 = val4;
			LogGameRoundStartOptions val6 = default;
			val6.LevelName = Utf8String.op_Implicit(World.Name);
			LogGameRoundStartOptions val7 = val6;
			EOS.Initialize(true, ConVar.Server.anticheatid, ConVar.Server.anticheatkey, ConVar.Server.rootFolder + "/Log.EAC.txt");
			Interface = EOS.Interface.GetAntiCheatServerInterface();
			Interface.AddNotifyClientActionRequired(ref val, (object)null, (OnClientActionRequiredCallback)OnClientActionRequired);
			Interface.AddNotifyClientAuthStatusChanged(ref val2, (object)null, (OnClientAuthStatusChangedCallback)OnClientAuthStatusChanged);
			Interface.AddNotifyMessageToClient(ref val3, (object)null, (OnMessageToClientCallback)SendToClient);
			Interface.BeginSession(ref val5);
			Interface.LogGameRoundStart(ref val7);
			if (CanSendAnalytics)
			{
				BasePlayer.EACTickStates = new NativeArray<BasePlayer.EACTickState>(32, (Allocator)4, (NativeArrayOptions)1);
			}
			if (ValidInterface)
			{
				BasePlayer.ClientHandles = new NativeArray<IntPtr>(32, (Allocator)4, (NativeArrayOptions)0);
			}
		}
		else
		{
			client2connection.Clear();
			connection2client.Clear();
			connection2status.Clear();
		}
	}

	public static void DoUpdate()
	{
		if (!Net.sv.secure || Application.isEditor)
		{
			return;
		}
		EOS.Tick();
		if (pendingClients.IsEmpty)
		{
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		foreach (KeyValuePair<uint, PendingClient> pendingClient in pendingClients)
		{
			if (realtimeSinceStartup > pendingClient.Value.Deadline && pendingClients.TryRemove(pendingClient.Key, out var value))
			{
				KickForToken(value.Connection, "Verify ID token timed out");
			}
		}
	}

	public static void DoShutdown()
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		if (Net.sv.secure && !Application.isEditor)
		{
			client2connection.Clear();
			connection2client.Clear();
			connection2status.Clear();
			pendingClients.Clear();
			if ((Handle)(object)Interface != (Handle)null)
			{
				Debug.Log((object)"EasyAntiCheat Server Shutting Down");
				EndSessionOptions val = default;
				Interface.EndSession(ref val);
				Interface = null;
				EOS.Shutdown();
			}
		}
		else
		{
			client2connection.Clear();
			connection2client.Clear();
			connection2status.Clear();
		}
	}

	public static void OnLeaveGame(Connection connection)
	{
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		AntiCheatCommonClientAuthStatus value4;
		if (Net.sv.secure && !Application.isEditor)
		{
			if (!((Handle)(object)Interface != (Handle)null))
			{
				return;
			}
			foreach (KeyValuePair<uint, PendingClient> pendingClient in pendingClients)
			{
				if (pendingClient.Value.Connection == connection)
				{
					pendingClients.TryRemove(pendingClient.Key, out var _);
				}
			}
			IntPtr client = GetClient(connection);
			if (client != IntPtr.Zero)
			{
				UnregisterClientOptions val = default;
				val.ClientHandle = client;
				UnregisterClientOptions val2 = val;
				Interface.UnregisterClient(ref val2);
				client2connection.TryRemove((uint)(int)client, out var _);
			}
			connection2client.TryRemove(connection, out var _);
			connection2status.TryRemove(connection, out value4);
		}
		else
		{
			connection2status.TryRemove(connection, out value4);
		}
	}

	public static void OnJoinGame(Connection connection, EAC.SystemConfig requiredSystemConfig)
	{
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Expected Obj, but got Unknown
		if (Net.sv.secure && !Application.isEditor)
		{
			if ((Handle)(object)Interface != (Handle)null)
			{
				IntPtr intPtr = GenerateCompatibilityClient();
				if (intPtr == IntPtr.Zero)
				{
					Debug.LogError((object)("[EAC] GenerateCompatibilityClient returned invalid client: " + intPtr));
					return;
				}
				if (connection.IsDevelopmentBuild())
				{
					RegisterClient(connection, intPtr, connection.anticheatId, unprotected: true, tokenVerified: false, requiredSystemConfig);
					return;
				}
				if (!ConVar.Server.anticheattoken)
				{
					Debug.LogWarning((object)"[EAC] Verify ID token skipped: server.anticheattoken == false");
					RegisterClient(connection, intPtr, connection.anticheatId, unprotected: false, tokenVerified: false, requiredSystemConfig);
					return;
				}
				string anticheatId = connection.anticheatId;
				pendingClients[(uint)(int)intPtr] = new PendingClient
				{
					Connection = connection,
					ProductUserId = anticheatId,
					RequiredSystemConfig = requiredSystemConfig,
					Deadline = Time.realtimeSinceStartup + 20f
				};
				IdToken val = default;
				val.ProductUserId = ProductUserId.FromString(Utf8String.op_Implicit(anticheatId));
				val.JsonWebToken = Utf8String.op_Implicit(connection.anticheatToken);
				IdToken val2 = val;
				EOS.VerifyIdToken(intPtr, val2, (OnVerifyIdTokenCallback)OnVerifyIdToken);
			}
		}
		else
		{
			connection2status.TryAdd(connection, (AntiCheatCommonClientAuthStatus)0);
			OnAuthenticatedLocal(connection);
			OnAuthenticatedRemote(connection);
		}
	}

	private static void RegisterClient(Connection connection, IntPtr client, string productUserId, bool unprotected, bool tokenVerified, EAC.SystemConfig requiredSystemConfig)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Invalid comparison between Unknown and I4
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		if (!((Handle)(object)Interface == (Handle)null))
		{
			RegisterClientOptions val = default;
			val.ClientHandle = client;
			val.UserId = ProductUserId.FromString(Utf8String.op_Implicit(productUserId));
			val.IpAddress = Utf8String.op_Implicit(connection.IPAddressWithoutPort());
			val.ClientType = (AntiCheatCommonClientType)(unprotected ? 1 : 0);
			val.ClientPlatform = (AntiCheatCommonClientPlatform)((connection.os == "windows") ? 1 : ((connection.os == "linux") ? 3 : ((connection.os == "mac") ? 2 : 0)));
			val.Reserved01 = (int)((!unprotected) ? requiredSystemConfig : EAC.SystemConfig.None);
			RegisterClientOptions val2 = val;
			if ((int)val2.ClientType == 1)
			{
				Debug.LogWarning((object)("[EAC] Joining game as unprotected client: " + connection.ToString()));
			}
			SetClientDetailsOptions val3 = default;
			val3.ClientHandle = client;
			val3.ClientFlags = (AntiCheatCommonClientFlags)(connection.authLevel != 0);
			SetClientDetailsOptions val4 = val3;
			Result val5 = Interface.RegisterClient(ref val2);
			Interface.SetClientDetails(ref val4);
			Facepunch.Rust.Analytics.Azure.OnEACRegister(connection, productUserId, ((object)val2.ClientType/*cast due to constrained. prefix*/).ToString(), ((object)val5/*cast due to constrained. prefix*/).ToString(), tokenVerified);
			client2connection.TryAdd((uint)(int)client, connection);
			connection2client.TryAdd(connection, (uint)(int)client);
			connection2status.TryAdd(connection, (AntiCheatCommonClientAuthStatus)0);
		}
	}

	public static void OnStartLoading(Connection connection)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		if ((Handle)(object)Interface != (Handle)null)
		{
			IntPtr client = GetClient(connection);
			if (client != IntPtr.Zero)
			{
				SetClientNetworkStateOptions val = default;
				val.ClientHandle = client;
				val.IsNetworkActive = false;
				SetClientNetworkStateOptions val2 = val;
				Interface.SetClientNetworkState(ref val2);
			}
		}
	}

	public static void OnFinishLoading(Connection connection)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		if ((Handle)(object)Interface != (Handle)null)
		{
			IntPtr client = GetClient(connection);
			if (client != IntPtr.Zero)
			{
				SetClientNetworkStateOptions val = default;
				val.ClientHandle = client;
				val.IsNetworkActive = true;
				SetClientNetworkStateOptions val2 = val;
				Interface.SetClientNetworkState(ref val2);
			}
		}
	}

	public static void OnMessageReceived(Message message)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		IntPtr client = GetClient(message.connection);
		byte[] buffer;
		int size;
		if (client == IntPtr.Zero)
		{
			Debug.LogWarning((object)("EAC network packet from invalid connection: " + message.connection.userid));
		}
		else if (message.read.TemporaryBytesWithSize(out buffer, out size))
		{
			ReceiveMessageFromClientOptions val = default;
			val.ClientHandle = client;
			val.Data = new ArraySegment<byte>(buffer, 0, size);
			ReceiveMessageFromClientOptions val2 = val;
			Interface.ReceiveMessageFromClient(ref val2);
		}
	}

	public static void LogPlayerUseWeapon(BasePlayer player, BaseProjectile weapon)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		if (CanSendAnalytics && player.net.connection != null)
		{
			using (TimeWarning.New("EAC.LogPlayerShooting"))
			{
				Vector3 position = player.eyes.position;
				Quaternion rotation = player.eyes.rotation;
				Item item = weapon.GetItem();
				string text = ((item != null) ? item.info.shortname : "unknown");
				LogPlayerUseWeaponOptions val = default;
				LogPlayerUseWeaponData value = default;
				value.PlayerHandle = GetClient(player.net.connection);
				Vec3f value2 = default;
				value2.x = position.x;
				value2.y = position.y;
				value2.z = position.z;
				value.PlayerPosition = value2;
				Quat value3 = default;
				value3.w = rotation.w;
				value3.x = rotation.x;
				value3.y = rotation.y;
				value3.z = rotation.z;
				value.PlayerViewRotation = value3;
				value.WeaponName = Utf8String.op_Implicit(text);
				val.UseWeaponData = value;
				Interface.LogPlayerUseWeapon(ref val);
			}
		}
	}

	public static void LogPlayerSpawn(BasePlayer player)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		if (CanSendAnalytics && player.net.connection != null)
		{
			using (TimeWarning.New("EAC.LogPlayerSpawn"))
			{
				LogPlayerSpawnOptions val = default;
				val.SpawnedPlayerHandle = GetClient(player.net.connection);
				Interface.LogPlayerSpawn(ref val);
			}
		}
	}

	public static void LogPlayerDespawn(BasePlayer player)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		if (CanSendAnalytics && player.net.connection != null)
		{
			using (TimeWarning.New("EAC.LogPlayerDespawn"))
			{
				LogPlayerDespawnOptions val = default;
				val.DespawnedPlayerHandle = GetClient(player.net.connection);
				Interface.LogPlayerDespawn(ref val);
			}
		}
	}

	public static void LogPlayerTakeDamage(BasePlayer player, HitInfo info, bool wasWounded)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0209: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_027b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_0297: Unknown result type (might be due to invalid IL or missing references)
		//IL_029f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f5: Unknown result type (might be due to invalid IL or missing references)
		if (!CanSendAnalytics || !((Object)(object)info.Initiator != (Object)null) || !(info.Initiator is BasePlayer))
		{
			return;
		}
		BasePlayer basePlayer = info.Initiator.ToPlayer();
		if (player.net.connection == null || basePlayer.net.connection == null)
		{
			return;
		}
		using (TimeWarning.New("EAC.LogPlayerTakeDamage"))
		{
			LogPlayerTakeDamageOptions val = default;
			LogPlayerUseWeaponData value = default;
			val.AttackerPlayerHandle = GetClient(basePlayer.net.connection);
			val.VictimPlayerHandle = GetClient(player.net.connection);
			val.DamageTaken = info.damageTypes.Total();
			Vec3f value2 = default;
			value2.x = info.HitPositionWorld.x;
			value2.y = info.HitPositionWorld.y;
			value2.z = info.HitPositionWorld.z;
			val.DamagePosition = value2;
			val.IsCriticalHit = info.isHeadshot;
			if (player.IsDead())
			{
				val.DamageResult = (AntiCheatCommonPlayerTakeDamageResult)(wasWounded ? 5 : 4);
			}
			else if (player.IsWounded())
			{
				val.DamageResult = (AntiCheatCommonPlayerTakeDamageResult)3;
			}
			if ((Object)(object)info.Weapon != (Object)null)
			{
				Item item = info.Weapon.GetItem();
				if (item != null)
				{
					value.WeaponName = Utf8String.op_Implicit(item.info.shortname);
				}
				else
				{
					value.WeaponName = Utf8String.op_Implicit("unknown");
				}
			}
			else
			{
				value.WeaponName = Utf8String.op_Implicit("unknown");
			}
			Vector3 position = basePlayer.eyes.position;
			Quaternion rotation = basePlayer.eyes.rotation;
			Vector3 position2 = player.eyes.position;
			Quaternion rotation2 = player.eyes.rotation;
			value2 = default;
			value2.x = position.x;
			value2.y = position.y;
			value2.z = position.z;
			val.AttackerPlayerPosition = value2;
			Quat value3 = default;
			value3.w = rotation.w;
			value3.x = rotation.x;
			value3.y = rotation.y;
			value3.z = rotation.z;
			val.AttackerPlayerViewRotation = value3;
			value2 = default;
			value2.x = position2.x;
			value2.y = position2.y;
			value2.z = position2.z;
			val.VictimPlayerPosition = value2;
			value3 = default;
			value3.w = rotation2.w;
			value3.x = rotation2.x;
			value3.y = rotation2.y;
			value3.z = rotation2.z;
			val.VictimPlayerViewRotation = value3;
			val.PlayerUseWeaponData = value;
			Interface.LogPlayerTakeDamage(ref val);
		}
	}

	internal static void LogPlayerTick(Networkable playerNet, BasePlayer.EACTickState tickState)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		if (playerNet != null && playerNet.connection != null)
		{
			using (TimeWarning.New("EAC.LogPlayerTick"))
			{
				Interface.LogPlayerTick(ref tickState.TickOptions);
			}
		}
	}

	public static void LogPlayerRevive(BasePlayer source, BasePlayer target)
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		if (CanSendAnalytics && target.net.connection != null && (Object)(object)source != (Object)null && source.net.connection != null)
		{
			using (TimeWarning.New("EAC.LogPlayerRevive"))
			{
				LogPlayerReviveOptions val = default;
				val.RevivedPlayerHandle = GetClient(target.net.connection);
				val.ReviverPlayerHandle = GetClient(source.net.connection);
				Interface.LogPlayerRevive(ref val);
			}
		}
	}

	public static void SendPlayerBehaviorReport(BasePlayer reporter, PlayerReportsCategory reportCategory, string reportedID, string reportText)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		if (CanSendReports)
		{
			SendPlayerBehaviorReportOptions val = default;
			val.ReportedUserId = ProductUserId.FromString(Utf8String.op_Implicit(reportedID));
			val.ReporterUserId = ProductUserId.FromString(Utf8String.op_Implicit(reporter.UserIDString));
			val.Category = reportCategory;
			val.Message = Utf8String.op_Implicit(reportText);
			SendPlayerBehaviorReportOptions val2 = val;
			Reports.SendPlayerBehaviorReport(ref val2, (object)null, (OnSendPlayerBehaviorReportCompleteCallback)null);
		}
	}

	public static void SendPlayerBehaviorReport(PlayerReportsCategory reportCategory, string reportedID, string reportText)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		if (CanSendReports)
		{
			SendPlayerBehaviorReportOptions val = default;
			val.ReportedUserId = ProductUserId.FromString(Utf8String.op_Implicit(reportedID));
			val.Category = reportCategory;
			val.Message = Utf8String.op_Implicit(reportText);
			SendPlayerBehaviorReportOptions val2 = val;
			Reports.SendPlayerBehaviorReport(ref val2, (object)null, (OnSendPlayerBehaviorReportCompleteCallback)null);
		}
	}
}
