using System;
using System.Collections.Generic;
using System.Diagnostics;
using ConVar;
using Development.Attributes;
using Facepunch;
using Facepunch.Rust.Profiling;
using UnityEngine;

[ResetStaticFields]
public class RoomOcclusionManager
{
	private static RoomSolver solver;

	private static ListHashSet<BlockFace> dirty;

	private static bool subscribed;

	private static bool facesEnabled;

	private static bool bringUpFailed;

	private static RoomSpatialIndex roomIndex = new RoomSpatialIndex();

	private static RoomExteriorIndex exteriorIndex = new RoomExteriorIndex();

	private static ListHashSet<BaseEntity> doorHosts = new ListHashSet<BaseEntity>();

	public static int DoorwayStateVersion;

	private static ListHashSet<RoomDoorway> changedDoorways = new ListHashSet<RoomDoorway>();

	public static int PartitionVersion;

	private static int clustersDoorwayVersion;

	private static readonly Stopwatch timer = new Stopwatch();

	public static bool FailedOpen;

	private static bool partitionActive;

	private static Dictionary<ulong, int> debugRoomIds = new Dictionary<ulong, int>();

	private static int nextDebugRoomId = 1;

	public static bool FacesEnabled => facesEnabled;

	public static int BuildingsWithNoExterior => exteriorIndex.BuildingsWithNoExterior;

	public static RoomSolver Solver => solver;

	public static RoomSpatialIndex RoomIndex => roomIndex;

	public static bool PartitionIsLive => partitionActive;

	private static bool ShouldMaintainPartition => RoomOcclusion.occlusion != 0;

	public static void GatherDoorways(List<RoomDoorway> into)
	{
		if (solver == null)
		{
			return;
		}
		foreach (Room room in solver.Rooms)
		{
			foreach (RoomDoorway doorway in room.Doorways)
			{
				if (doorway.RoomA == room)
				{
					into.Add(doorway);
				}
			}
		}
	}

	public static void Initialize()
	{
		if (!subscribed)
		{
			solver = Pool.Get<RoomSolver>();
			dirty = Pool.Get<ListHashSet<BlockFace>>();
			BlockFace.OnConnectionsChanged -= OnFaceChanged;
			BlockFace.OnConnectionsChanged += OnFaceChanged;
			subscribed = true;
		}
	}

	public static void Shutdown()
	{
		TearDown();
		bringUpFailed = false;
		RoomNetworkGroups.Shutdown();
	}

	private static void OnFaceChanged(BlockFace face)
	{
		dirty.TryAdd(face);
	}

	public static void OnFacesRefreshed(BaseEntity entity)
	{
		if (entity.faces == null || !subscribed)
		{
			return;
		}
		foreach (BlockFace face in entity.faces)
		{
			dirty.TryAdd(face);
		}
		if (RoomLookup.RegisterBlock(entity) && RoomLookup.AddDoorways(entity))
		{
			doorHosts.TryAdd(entity);
		}
	}

	public static void OnSkinChanged(BaseEntity entity)
	{
		if (entity.faces != null && subscribed)
		{
			RoomDoorwayBuilder.RemoveHost(entity.faces);
			RoomLookup.UnregisterBlock(entity);
			OnFacesRefreshed(entity);
		}
	}

	public static void OnEntitySpawned(BaseEntity entity)
	{
		OnDoorChanged(entity);
	}

	public static void OnEntityUnlinking(BaseEntity entity)
	{
		OnDoorChanged(entity);
	}

	public static void OnEntityDestroyed(BaseEntity entity)
	{
		if (subscribed)
		{
			RoomLookup.UnregisterBlock(entity);
			RoomLookup.ForgetEntity(entity);
			RoomOcclusionDelivery.ForgetEntity(entity);
			if (entity is BasePlayer player)
			{
				RoomOcclusionDelivery.ForgetPlayer(player);
			}
		}
	}

	public static void OnDoorwayStateChanged(BaseEntity door, bool opened)
	{
		DoorwayStateVersion++;
		try
		{
			QueueHostDoorways(door);
			if (opened)
			{
				OnDoorwayOpened(door);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError((object)ex);
		}
	}

	public static void OnDoorwayChanged(RoomDoorway doorway)
	{
		DoorwayStateVersion++;
		changedDoorways.TryAdd(doorway);
	}

	private static void QueueHostDoorways(BaseEntity door)
	{
		if (!partitionActive)
		{
			return;
		}
		BaseEntity baseEntity = RoomLookup.FindDoorwayHost(door);
		if (baseEntity?.faces == null)
		{
			return;
		}
		foreach (BlockFace face in baseEntity.faces)
		{
			if (face.Doorway != null)
			{
				changedDoorways.TryAdd(face.Doorway);
			}
		}
	}

	private static void OnDoorwayOpened(BaseEntity door)
	{
		if (partitionActive && ShouldMaintainPartition && RoomOcclusion.occlusion_door_immediate && DoorwayStateVersion != clustersDoorwayVersion && !RoomOcclusionDelivery.InCycle)
		{
			timer.Restart();
			Repartition();
			RoomOcclusionDelivery.RefreshForOpenedDoorway(door);
			RuntimeProfiler.RoomOcclusion += timer.Elapsed;
		}
	}

	private static void OnDoorChanged(BaseEntity door)
	{
		if (subscribed && RoomLookup.IsVisionBlockingDoor(door))
		{
			BaseEntity baseEntity = RoomLookup.FindDoorwayHost(door);
			if (!((Object)(object)baseEntity == (Object)null))
			{
				doorHosts.TryAdd(baseEntity);
				DoorwayStateVersion++;
			}
		}
	}

	public static void RebuildForDebug()
	{
		if (!partitionActive)
		{
			BringUp();
		}
		else
		{
			RebuildEverything();
		}
	}

	public static void Cycle()
	{
		if (!ShouldMaintainPartition)
		{
			bringUpFailed = false;
			if (partitionActive)
			{
				timer.Restart();
				TearDown();
				RuntimeProfiler.RoomOcclusion += timer.Elapsed;
			}
			return;
		}
		timer.Restart();
		if (!partitionActive)
		{
			if (!bringUpFailed)
			{
				BringUp();
			}
		}
		else if (dirty.Count > 0 || solver.HasEmptiedRooms || doorHosts.Count > 0 || DoorwayStateVersion != clustersDoorwayVersion)
		{
			Repartition();
		}
		if (partitionActive)
		{
			RoomOcclusionDelivery.Cycle();
			RoomOcclusion.DrawLiveTick();
		}
		RuntimeProfiler.RoomOcclusion += timer.Elapsed;
	}

	private static void BringUp()
	{
		using (TimeWarning.New("RoomOcclusion.BringUp"))
		{
			Initialize();
			facesEnabled = true;
			try
			{
				CreateAllFaces();
				ConnectAllFaces();
			}
			catch (Exception arg)
			{
				Debug.LogError((object)$"Room occlusion could not build its face graph: disabling. {arg}");
				TearDown();
				bringUpFailed = true;
				return;
			}
			RebuildEverything();
			partitionActive = true;
		}
	}

	private static void TearDown()
	{
		using (TimeWarning.New("RoomOcclusion.TearDown"))
		{
			facesEnabled = false;
			partitionActive = false;
			RoomOcclusionDelivery.Shutdown();
			RoomLookup.ReleaseAllDoorways();
			RoomLookup.Clear();
			roomIndex.Clear();
			exteriorIndex.Clear();
			RoomClusters.Clear();
			if (subscribed)
			{
				BlockFace.OnConnectionsChanged -= OnFaceChanged;
				subscribed = false;
			}
			if (solver != null)
			{
				Pool.Free<RoomSolver>(ref solver);
			}
			if (dirty != null)
			{
				Pool.FreeUnmanaged<BlockFace>(ref dirty);
			}
			ReleaseAllFaces();
			changedDoorways.Clear();
			doorHosts.Clear();
			DoorwayStateVersion = 0;
			clustersDoorwayVersion = 0;
			FailedOpen = false;
			debugRoomIds.Clear();
			nextDebugRoomId = 1;
			RoomNetworkGroups.Changed();
		}
	}

	private static void CreateAllFaces()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<BaseNetworkable> enumerator = BaseNetworkable.serverEntities.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				if (enumerator.Current is BaseEntity { IsDestroyed: false } baseEntity)
				{
					baseEntity.InitFaces();
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
	}

	private static void ConnectAllFaces()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		List<BlockFace> list = Pool.Get<List<BlockFace>>();
		try
		{
			Enumerator<BaseNetworkable> enumerator = BaseNetworkable.serverEntities.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					if (enumerator.Current is BaseEntity { IsDestroyed: false, faces: not null } baseEntity)
					{
						baseEntity.GetEntityLinks();
						list.AddRange(baseEntity.faces);
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
			BlockFace.RefreshFaceLinks(list);
		}
		finally
		{
			Pool.FreeUnmanaged<BlockFace>(ref list);
		}
	}

	private static void ReleaseAllFaces()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<BaseNetworkable> enumerator = BaseNetworkable.serverEntities.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				if (enumerator.Current is BaseEntity baseEntity)
				{
					baseEntity.ReleaseFaces();
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
	}

	private static void Repartition()
	{
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("RoomOcclusion.Repartition"))
		{
			List<Room> list = Pool.Get<List<Room>>();
			try
			{
				if (!exteriorIndex.IsBuilt)
				{
					RebuildEverything();
					return;
				}
				bool num = dirty.Count > 0 || solver.HasEmptiedRooms;
				int nextCreationOrder = solver.NextCreationOrder;
				if (num)
				{
					for (int num2 = dirty.Count - 1; num2 >= 0; num2--)
					{
						if (dirty[num2].Edges.Count == 0)
						{
							dirty.RemoveAt(num2);
						}
					}
					solver.Repair(dirty);
					RoomDoorwayBuilder.Sync((IList<BlockFace>)solver.Moved);
					OnRoomsChanging(solver.Changed);
					exteriorIndex.Repair(solver.Created, solver.Dissolved, solver.Changed, list);
					list.AddRange(solver.Dissolved);
					UpdateRoomMetadata(solver.Created);
					UpdateRoomMetadata(solver.Changed);
					PartitionVersion++;
					OnRoomsDissolved();
					OnRoomsReflooded(solver.Created);
					OnRoomsReflooded(solver.Changed);
					foreach (Room item in solver.Created)
					{
						OnRegionChanged(item.Bounds);
					}
					foreach (Room item2 in solver.Changed)
					{
						OnRegionChanged(item2.Bounds);
					}
				}
				if (doorHosts.Count > 0)
				{
					RoomLookup.RefreshDoors(doorHosts);
				}
				RefreshClusters(list, nextCreationOrder);
			}
			catch (Exception e)
			{
				FailOpen(e);
			}
			finally
			{
				dirty.Clear();
				changedDoorways.Clear();
				doorHosts.Clear();
				Pool.FreeUnmanaged<Room>(ref list);
			}
		}
	}

	private static void OnRoomsChanging(List<Room> rooms)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		foreach (Room room in rooms)
		{
			roomIndex.Remove(room);
			OnRegionChanged(room.Bounds);
			if (!room.IsExterior)
			{
				RoomOcclusionDelivery.InvalidateRegion(room.Bounds);
			}
		}
	}

	private static void OnRoomsDissolved()
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		foreach (Room item in solver.Dissolved)
		{
			roomIndex.Remove(item);
			OnRegionChanged(item.Bounds);
			if (!item.IsExterior)
			{
				RoomOcclusionDelivery.InvalidateRegion(item.Bounds);
			}
		}
	}

	private static void OnRoomsReflooded(List<Room> rooms)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		foreach (Room room in rooms)
		{
			roomIndex.Add(room);
			RoomOcclusionDelivery.InvalidateRoom(room);
			if (!room.IsExterior)
			{
				RoomOcclusionDelivery.InvalidateRegion(room.Bounds);
			}
		}
	}

	private static void RebuildClusters()
	{
		using (TimeWarning.New("RoomOcclusion.RebuildClusters"))
		{
			RoomClusters.Rebuild(solver.Rooms);
			clustersDoorwayVersion = DoorwayStateVersion;
			FailedOpen = false;
			RoomNetworkGroups.AssignGroups(solver.Rooms);
		}
	}

	private static void RefreshClusters(List<Room> seeds, int firstNewCreationOrder)
	{
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("RoomOcclusion.RefreshClusters"))
		{
			List<Room> list = Pool.Get<List<Room>>();
			try
			{
				RoomClusters.Refresh(seeds, (IList<RoomDoorway>)changedDoorways, list);
				clustersDoorwayVersion = DoorwayStateVersion;
				FailedOpen = false;
				RoomNetworkGroups.ReassignGroups(seeds);
				RoomNetworkGroups.ReassignGroups(list);
				foreach (Room item in list)
				{
					if (item.CreationOrder < firstNewCreationOrder)
					{
						RoomOcclusionDelivery.InvalidateRoom(item);
						RoomOcclusionDelivery.InvalidateRegion(item.Bounds);
					}
				}
			}
			finally
			{
				Pool.FreeUnmanaged<Room>(ref list);
			}
		}
	}

	private static void OnRegionChanged(Bounds bounds)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		RoomLookup.OnRegionChanged(bounds);
		RoomNetworkGroups.OnRegionChanged(bounds);
	}

	private static void FailOpen(Exception e)
	{
		Debug.LogError((object)$"Room occlusion failed and is failing open (everything visible): {e}");
		FailedOpen = true;
		RoomNetworkGroups.Changed();
		exteriorIndex.Clear();
		RoomClusters.FailOpen(solver?.Rooms);
		clustersDoorwayVersion = DoorwayStateVersion;
		RoomNetworkGroups.ReleaseAll(solver?.Rooms);
	}

	private static void RebuildEverything()
	{
		if (!subscribed)
		{
			return;
		}
		using (TimeWarning.New("RoomOcclusion.RebuildEverything"))
		{
			List<BlockFace> faces = Pool.Get<List<BlockFace>>();
			try
			{
				RoomLookup.ReleaseAllDoorways();
				GatherLiveFaces(faces);
				roomIndex.Clear();
				exteriorIndex.Clear();
				solver.Solve(faces);
				exteriorIndex.Rebuild(solver.Rooms);
				UpdateRoomMetadata(solver.Rooms);
				PartitionVersion++;
				RoomLookup.ForgetRooms();
				OnRoomsReflooded(solver.Rooms);
				RoomLookup.CreateAllDoorways();
				RebuildClusters();
			}
			catch (Exception e)
			{
				FailOpen(e);
			}
			finally
			{
				dirty.Clear();
				changedDoorways.Clear();
				doorHosts.Clear();
				Pool.FreeUnmanaged<BlockFace>(ref faces);
				RoomNetworkGroups.Changed();
			}
		}
	}

	private static void GatherLiveFaces(List<BlockFace> faces)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<BaseNetworkable> enumerator = BaseNetworkable.serverEntities.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				if (enumerator.Current is BaseEntity { faces: not null } baseEntity)
				{
					faces.AddRange(baseEntity.faces);
					RoomLookup.RegisterBlock(baseEntity);
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
	}

	public static void AssignIds(List<Room> rooms)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		foreach (Room room in rooms)
		{
			ulong num = 0uL;
			Enumerator<BlockFace> enumerator2 = room.Faces.GetEnumerator();
			try
			{
				while (enumerator2.MoveNext())
				{
					BlockFace current2 = enumerator2.Current;
					if (current2.Key != 0L && (num == 0L || current2.Key < num))
					{
						num = current2.Key;
					}
				}
			}
			finally
			{
				((IDisposable)enumerator2/*cast due to constrained. prefix*/).Dispose();
			}
			room.Id = num;
		}
	}

	private static void AssignDebugIds(List<Room> rooms)
	{
		foreach (Room room in rooms)
		{
			if (room.Id == 0L)
			{
				room.DebugId = 0;
				continue;
			}
			if (!debugRoomIds.TryGetValue(room.Id, out var value))
			{
				value = nextDebugRoomId++;
				debugRoomIds[room.Id] = value;
			}
			room.DebugId = value;
		}
		if (debugRoomIds.Count > 4096)
		{
			debugRoomIds.Clear();
		}
	}

	private static void UpdateRoomMetadata(List<Room> rooms)
	{
		AssignIds(rooms);
		AssignDebugIds(rooms);
		UpdateBounds(rooms);
	}

	public static void UpdateBounds(List<Room> rooms)
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		foreach (Room room in rooms)
		{
			if (room.Faces.Count == 0)
			{
				room.Bounds = default;
				continue;
			}
			Bounds bounds = new Bounds(room.Faces[0].WorldCenter, Vector3.zero);
			for (int i = 1; i < room.Faces.Count; i++)
			{
				bounds.Encapsulate(room.Faces[i].WorldCenter);
			}
			bounds.Expand(3f);
			room.Bounds = bounds;
		}
	}
}
