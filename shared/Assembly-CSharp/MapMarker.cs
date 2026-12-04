using System.Collections.Generic;
using CompanionServer;
using CompanionServer.Handlers;
using Development.Attributes;
using Facepunch;
using ProtoBuf;
using UnityEngine;

public class MapMarker : BaseEntity
{
	public enum ClusterType
	{
		None,
		Vending
	}

	public AppMarkerType appType;

	public GameObjectRef markerObj;

	public static readonly List<MapMarker> serverMapMarkers = new List<MapMarker>();

	private uint _appMarkerId;

	public override void InitShared()
	{
		_appMarkerId = 0u;
		if (isServer && !serverMapMarkers.Contains(this))
		{
			serverMapMarkers.Add(this);
		}
		base.InitShared();
	}

	public override void DestroyShared()
	{
		if (isServer)
		{
			serverMapMarkers.Remove(this);
		}
		base.DestroyShared();
	}

	public override bool ShouldIgnoreNetworkLod()
	{
		if (!globalBroadcast)
		{
			return base.ShouldIgnoreNetworkLod();
		}
		return true;
	}

	[PoolAnalyzerGetWrapper]
	public virtual AppMarker GetAppMarkerData()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		AppMarker val = Pool.Get<AppMarker>();
		Vector2 val2 = CompanionServer.Util.WorldToMap(((Component)this).transform.position);
		if (_appMarkerId == 0)
		{
			_appMarkerId = MapMarkers.NewMarkerId();
		}
		val.id = _appMarkerId;
		val.type = appType;
		val.x = val2.x;
		val.y = val2.y;
		return val;
	}
}
