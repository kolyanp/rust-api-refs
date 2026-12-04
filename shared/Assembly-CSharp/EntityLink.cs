using System;
using System.Collections.Generic;
using Facepunch;
using UnityEngine;

public class EntityLink : IPooled
{
	public BaseEntity owner;

	public Socket_Base socket;

	private static readonly ArrayPool<EntityLink> ConnectionArrays = new ArrayPool<EntityLink>(65536);

	private EntityLink[] connectionArray;

	private int connectionCount;

	public int capacity = int.MaxValue;

	public List<EdgeLink> edges = new List<EdgeLink>();

	public string name => StringPool.Get(socket.socketID);

	public ReadOnlySpan<EntityLink> connections => new ReadOnlySpan<EntityLink>(connectionArray, 0, connectionCount);

	public void Setup(BaseEntity owner, Socket_Base socket)
	{
		this.owner = owner;
		this.socket = socket;
		if (socket.monogamous)
		{
			capacity = 1;
		}
	}

	public void EnterPool()
	{
		owner = null;
		socket = null;
		capacity = int.MaxValue;
		if (connectionArray != null)
		{
			ReturnArray(connectionArray, connectionCount);
			connectionArray = null;
			connectionCount = 0;
		}
		edges.Clear();
	}

	public void LeavePool()
	{
	}

	private static void ReturnArray(EntityLink[] array, int count)
	{
		Array.Clear(array, 0, count);
		ConnectionArrays.Return(array);
	}

	public bool Contains(EntityLink entity)
	{
		return IndexOf(entity) >= 0;
	}

	private int IndexOf(EntityLink entity)
	{
		if (connectionCount <= 0)
		{
			return -1;
		}
		return Array.IndexOf(connectionArray, entity, 0, connectionCount);
	}

	public void Add(EntityLink entity)
	{
		if (connectionArray == null)
		{
			connectionArray = ConnectionArrays.Rent(1);
		}
		else if (connectionCount == connectionArray.Length)
		{
			EntityLink[] destinationArray = ConnectionArrays.Rent(connectionCount * 2);
			Array.Copy(connectionArray, destinationArray, connectionCount);
			ReturnArray(connectionArray, connectionCount);
			connectionArray = destinationArray;
		}
		connectionArray[connectionCount++] = entity;
		OnConnectionsChanged();
	}

	public void Remove(EntityLink entity)
	{
		int num = IndexOf(entity);
		if (num >= 0)
		{
			connectionCount--;
			Array.Copy(connectionArray, num + 1, connectionArray, num, connectionCount - num);
			connectionArray[connectionCount] = null;
		}
		OnConnectionsChanged();
	}

	public void Clear()
	{
		for (int i = 0; i < connectionCount; i++)
		{
			connectionArray[i].Remove(this);
		}
		if (connectionCount > 0)
		{
			Array.Clear(connectionArray, 0, connectionCount);
		}
		connectionCount = 0;
		OnConnectionsChanged();
	}

	private void OnConnectionsChanged()
	{
		owner?.InvalidateSaveCache();
	}

	public bool IsEmpty()
	{
		return connectionCount == 0;
	}

	public bool IsOccupied()
	{
		return connectionCount >= capacity;
	}

	public bool IsMale()
	{
		return socket.male;
	}

	public bool IsFemale()
	{
		return socket.female;
	}

	public bool CanConnect(EntityLink link)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		if (IsOccupied())
		{
			return false;
		}
		if (link == null)
		{
			return false;
		}
		if (link.IsOccupied())
		{
			return false;
		}
		return socket.CanConnect(((Component)owner).transform.position, ((Component)owner).transform.rotation, link.socket, ((Component)link.owner).transform.position, ((Component)link.owner).transform.rotation);
	}
}
