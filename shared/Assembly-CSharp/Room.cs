using System.Collections.Generic;
using Facepunch;
using UnityEngine;

public class Room : IPooled
{
	public int CreationOrder;

	public RoomSolver Solver;

	public int SolverIndex;

	public int DebugId;

	public ulong Id;

	public int NetworkGroupIndex;

	public ulong ClaimedId;

	public bool IsExterior;

	public float Outwardness;

	public int OutwardFaces;

	public ListHashSet<BlockFace> Faces = new ListHashSet<BlockFace>();

	public List<RoomDoorway> Doorways = new List<RoomDoorway>();

	public int ClusterId;

	public bool OpenToExterior;

	public int Generation;

	public Bounds Bounds;

	void IPooled.EnterPool()
	{
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		CreationOrder = 0;
		Solver = null;
		SolverIndex = 0;
		DebugId = 0;
		Id = 0uL;
		NetworkGroupIndex = 0;
		ClaimedId = 0uL;
		IsExterior = false;
		Outwardness = 0f;
		OutwardFaces = 0;
		ClusterId = 0;
		OpenToExterior = false;
		Bounds = default;
		Faces.Clear();
		Doorways.Clear();
		Generation++;
	}

	void IPooled.LeavePool()
	{
	}
}
