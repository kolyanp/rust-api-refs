using System.Collections.Generic;
using System.Threading.Tasks;
using ConVar;
using Development.Attributes;
using Facepunch;
using ProtoBuf;
using UnityEngine;

namespace CompanionServer.Handlers;

public class MapMarkers : BasePlayerHandler<AppEmpty>
{
	private static readonly Dictionary<ulong, uint> _playerMarkerIds = new Dictionary<ulong, uint>();

	private static uint _lastMarkerId;

	public static uint NewMarkerId()
	{
		return ++_lastMarkerId;
	}

	public override ValueTask Execute()
	{
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		if (!ConVar.Server.mapenabled || ConVar.Server.fogofwar)
		{
			SendError("no_map");
			return default;
		}
		AppMapMarkers val = Pool.Get<AppMapMarkers>();
		val.markers = Pool.Get<List<AppMarker>>();
		RelationshipManager.PlayerTeam playerTeam = RelationshipManager.ServerInstance.FindPlayersTeam(UserId);
		if (playerTeam != null)
		{
			foreach (ulong member in playerTeam.members)
			{
				BasePlayer basePlayer = RelationshipManager.FindByID(member);
				if (!((Object)(object)basePlayer == (Object)null))
				{
					val.markers.Add(GetPlayerMarker(basePlayer));
				}
			}
		}
		else if ((Object)(object)Player != (Object)null)
		{
			val.markers.Add(GetPlayerMarker(Player));
		}
		foreach (MapMarker serverMapMarker in MapMarker.serverMapMarkers)
		{
			if ((int)serverMapMarker.appType != 0)
			{
				val.markers.Add(serverMapMarker.GetAppMarkerData());
			}
		}
		AppResponse val2 = Pool.Get<AppResponse>();
		val2.mapMarkers = val;
		Send(val2);
		return default;
	}

	[PoolAnalyzerGetWrapper]
	private static AppMarker GetPlayerMarker(BasePlayer player)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		AppMarker val = Pool.Get<AppMarker>();
		Vector2 val2 = Util.WorldToMap(((Component)player).transform.position);
		ulong userID = player.userID;
		if (!_playerMarkerIds.TryGetValue(userID, out var value))
		{
			value = NewMarkerId();
			_playerMarkerIds.Add(userID, value);
		}
		val.id = value;
		val.type = (AppMarkerType)1;
		val.x = val2.x;
		val.y = val2.y;
		val.steamId = player.userID;
		return val;
	}
}
