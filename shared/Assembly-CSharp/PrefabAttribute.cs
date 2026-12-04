using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Development.Attributes;
using UnityEngine;
using UnityEngine.Assertions;

[ResetStaticFields]
public abstract class PrefabAttribute : MonoBehaviour, IPrefabPreProcess
{
	public class AttributeCollection
	{
		private Dictionary<Type, List<PrefabAttribute>> attributes = new Dictionary<Type, List<PrefabAttribute>>();

		private Dictionary<Type, object> cache = new Dictionary<Type, object>();

		internal List<PrefabAttribute> Find(Type t)
		{
			if (attributes.TryGetValue(t, out var value))
			{
				return value;
			}
			value = new List<PrefabAttribute>();
			attributes.Add(t, value);
			return value;
		}

		public T[] Find<T>()
		{
			if (cache == null)
			{
				cache = new Dictionary<Type, object>();
			}
			if (cache.TryGetValue(typeof(T), out var value))
			{
				return (T[])value;
			}
			value = Find(typeof(T)).Cast<T>().ToArray();
			cache.Add(typeof(T), value);
			return (T[])value;
		}

		public void Add(PrefabAttribute attribute)
		{
			List<PrefabAttribute> list = Find(attribute.GetIndexedType());
			Assert.IsTrue(!list.Contains(attribute), "AttributeCollection.Add: Adding twice to list");
			list.Add(attribute);
			cache = null;
		}
	}

	public class Library
	{
		private PrefabKey prefabKey = new PrefabKey();

		public Dictionary<ulong, AttributeCollection> prefabs = new Dictionary<ulong, AttributeCollection>();

		public bool clientside;

		public bool serverside;

		public Library(bool clientside, bool serverside)
		{
			this.clientside = clientside;
			this.serverside = serverside;
		}

		public AttributeCollection Find(uint prefabID, bool warmup = true)
		{
			ulong key = prefabKey.Get(prefabID);
			if (prefabs.TryGetValue(key, out var value))
			{
				return value;
			}
			value = new AttributeCollection();
			prefabs.Add(key, value);
			if (warmup && (!clientside || serverside))
			{
				if (!clientside && serverside)
				{
					GameManager.server.FindPrefab(prefabID);
				}
				else if (clientside)
				{
					_ = serverside;
				}
			}
			return value;
		}

		public T Find<T>(uint prefabID) where T : PrefabAttribute
		{
			T[] array = Find(prefabID).Find<T>();
			if (array.Length == 0)
			{
				return null;
			}
			return array[0];
		}

		public bool Find<T>(uint prefabID, out T result) where T : PrefabAttribute
		{
			result = null;
			T[] array = Find(prefabID).Find<T>();
			if (array.Length == 0)
			{
				return false;
			}
			result = array[0];
			return true;
		}

		public T[] FindAll<T>(uint prefabID) where T : PrefabAttribute
		{
			return Find(prefabID).Find<T>();
		}

		public void Add(uint prefabID, PrefabAttribute attribute)
		{
			Find(prefabID, warmup: false).Add(attribute);
		}

		public void Invalidate(uint prefabID)
		{
			prefabs.Remove(prefabKey.Get(prefabID));
		}

		public void InvalidateAll()
		{
			prefabs.Clear();
		}
	}

	[NonSerialized]
	public Vector3 worldPosition;

	[NonSerialized]
	public Quaternion worldRotation;

	[NonSerialized]
	public Vector3 worldForward;

	[NonSerialized]
	public Vector3 localPosition;

	[NonSerialized]
	public Vector3 localScale;

	[NonSerialized]
	public Quaternion localRotation;

	[NonSerialized]
	public string fullName;

	[NonSerialized]
	public string hierachyName;

	[NonSerialized]
	public string localName;

	[NonSerialized]
	private EncryptedValue<uint> prefabIDValue = 0u;

	[NonSerialized]
	public EntityId instanceID;

	[NonSerialized]
	public Library prefabAttribute;

	[NonSerialized]
	public GameManager gameManager;

	[NonSerialized]
	public bool isServer;

	[SerializeField]
	[HideInInspector]
	private Vector3 authoredLocalPosition;

	[SerializeField]
	[HideInInspector]
	private Quaternion authoredLocalRotation;

	[SerializeField]
	[HideInInspector]
	private Vector3 authoredLocalScale;

	[SerializeField]
	[HideInInspector]
	[FlattenIgnoreReference]
	private Transform flattenedParent;

	[SerializeField]
	[HideInInspector]
	private Vector3 flattenedLocalPosition;

	[SerializeField]
	[HideInInspector]
	private Quaternion flattenedLocalRotation;

	[SerializeField]
	[HideInInspector]
	private Vector3 flattenedLocalScale;

	public static Library server = new Library(clientside: false, serverside: true);

	public uint prefabID
	{
		get
		{
			return prefabIDValue.Get();
		}
		set
		{
			prefabIDValue.Set(value);
		}
	}

	public bool isClient => !isServer;

	bool IPrefabPreProcess.CanPreProcessDuringBundling => true;

	public virtual void PreProcess(IPrefabProcessor preProcess, GameObject rootObj, string name, bool serverside, bool clientside, bool bundling)
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		fullName = name;
		hierachyName = TransformEx.GetRecursiveName(((Component)this).transform);
		localName = ((Object)((Component)this).gameObject).name;
		prefabID = StringPool.Get(name);
		instanceID = ((Object)this).GetEntityId();
		worldPosition = ((Component)this).transform.position;
		worldRotation = ((Component)this).transform.rotation;
		worldForward = ((Component)this).transform.forward;
		localPosition = ((Component)this).transform.localPosition;
		localScale = ((Component)this).transform.localScale;
		localRotation = ((Component)this).transform.localRotation;
		if (IsWhereFlatteningPutIt())
		{
			localPosition = authoredLocalPosition;
			localRotation = authoredLocalRotation;
			localScale = authoredLocalScale;
		}
		if (serverside)
		{
			prefabAttribute = server;
			gameManager = GameManager.server;
			isServer = true;
		}
		AttributeSetup(rootObj, name, serverside, clientside, bundling);
		if (!bundling)
		{
			if (serverside)
			{
				server.Add(prefabID, this);
			}
			preProcess.RemoveComponent((Component)(object)this);
			preProcess.NominateForDeletion(((Component)this).gameObject);
		}
	}

	protected virtual void AttributeSetup(GameObject rootObj, string name, bool serverside, bool clientside, bool bundling)
	{
	}

	private bool IsWhereFlatteningPutIt()
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)flattenedParent != (Object)null && (Object)(object)((Component)this).transform.parent == (Object)(object)flattenedParent && ((Component)this).transform.localPosition == flattenedLocalPosition && ((Component)this).transform.localRotation == flattenedLocalRotation)
		{
			return ((Component)this).transform.localScale == flattenedLocalScale;
		}
		return false;
	}

	protected abstract Type GetIndexedType();

	public static bool operator ==(PrefabAttribute x, PrefabAttribute y)
	{
		return ComparePrefabAttribute(x, y);
	}

	public static bool operator !=(PrefabAttribute x, PrefabAttribute y)
	{
		return !ComparePrefabAttribute(x, y);
	}

	public override bool Equals(object o)
	{
		if (o is PrefabAttribute y)
		{
			return ComparePrefabAttribute(this, y);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return ((object)instanceID/*cast due to constrained. prefix*/).GetHashCode();
	}

	public static implicit operator bool(PrefabAttribute exists)
	{
		return (object)exists != null;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static bool ComparePrefabAttribute(PrefabAttribute x, PrefabAttribute y)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		bool flag = (object)x == null;
		bool flag2 = (object)y == null;
		if (flag & flag2)
		{
			return true;
		}
		if (flag | flag2)
		{
			return false;
		}
		if (x.instanceID == y.instanceID)
		{
			return true;
		}
		return false;
	}

	public override string ToString()
	{
		if ((object)this == null)
		{
			return "null";
		}
		return hierachyName;
	}
}
