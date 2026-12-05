using System;
using System.Collections.Generic;
using System.Linq;
using Facepunch;
using Rust;
using UnityEngine;

[CreateAssetMenu(fileName = "NewTechTree", menuName = "Rust/Tech Tree", order = 2)]
public class TechTreeData : ScriptableObject
{
	[Serializable]
	public class NodeInstance
	{
		public int id;

		public ItemDefinition itemDef;

		public Vector2 graphPosition;

		public List<int> outputs = new List<int>();

		public List<int> inputs = new List<int>();

		public string groupName;

		public int costOverride = -1;

		public bool IsGroup()
		{
			if ((Object)(object)itemDef == (Object)null && groupName != "Entry")
			{
				return !string.IsNullOrEmpty(groupName);
			}
			return false;
		}
	}

	public string shortname;

	public int nextID;

	public int techTreeLevel;

	public SoundDefinition openSound;

	public SoundDefinition closeSound;

	public List<Era> AllowedEras;

	[Tooltip("If true, this tech tree will only appear in a gamemode if it is assigned as allowed on the gamemode asset.")]
	public bool RequireGameMode;

	private Dictionary<int, NodeInstance> _idToNode;

	private NodeInstance _entryNode;

	public List<NodeInstance> nodes = new List<NodeInstance>();

	public NodeInstance GetByID(int id)
	{
		if (Application.isPlaying)
		{
			if (_idToNode == null)
			{
				_idToNode = nodes.ToDictionary((NodeInstance n) => n.id, (NodeInstance n) => n);
			}
			_idToNode.TryGetValue(id, out var value);
			return value;
		}
		_idToNode = null;
		foreach (NodeInstance node in nodes)
		{
			if (node.id == id)
			{
				return node;
			}
		}
		return null;
	}

	public NodeInstance GetEntryNode()
	{
		if (Application.isPlaying && _entryNode != null && _entryNode.groupName == "Entry")
		{
			return _entryNode;
		}
		_entryNode = null;
		foreach (NodeInstance node in nodes)
		{
			if (node.groupName == "Entry")
			{
				_entryNode = node;
				return node;
			}
		}
		Debug.LogError((object)"NO ENTRY NODE FOR TECH TREE, This will Fail hard");
		return null;
	}

	public void ClearInputs(NodeInstance node)
	{
		foreach (int output in node.outputs)
		{
			NodeInstance byID = GetByID(output);
			byID.inputs.Clear();
			ClearInputs(byID);
		}
	}

	public void SetupInputs(NodeInstance node)
	{
		foreach (int output in node.outputs)
		{
			NodeInstance byID = GetByID(output);
			if (!byID.inputs.Contains(node.id))
			{
				byID.inputs.Add(node.id);
			}
			SetupInputs(byID);
		}
	}

	public bool PlayerHasPathForUnlock(BasePlayer player, NodeInstance node)
	{
		NodeInstance entryNode = GetEntryNode();
		if (entryNode == null)
		{
			return false;
		}
		return CheckChainRecursive(player, entryNode, node);
	}

	public bool CheckChainRecursive(BasePlayer player, NodeInstance start, NodeInstance target)
	{
		HashSet<int> searched = Pool.Get<HashSet<int>>();
		bool result = CheckChainRecursive(player, start, target, searched);
		Pool.FreeUnmanaged<int>(ref searched);
		return result;
	}

	private bool CheckChainRecursive(BasePlayer player, NodeInstance start, NodeInstance target, HashSet<int> searched)
	{
		if (!searched.Add(start.id))
		{
			return false;
		}
		if (!IsPathOpenThrough(player, start))
		{
			return false;
		}
		foreach (int output in start.outputs)
		{
			if (output == target.id || CheckChainRecursive(player, GetByID(output), target, searched))
			{
				return true;
			}
		}
		return false;
	}

	public void GetNodesWithPathForUnlock(BasePlayer player, HashSet<int> result)
	{
		NodeInstance entryNode = GetEntryNode();
		if (entryNode == null)
		{
			return;
		}
		Queue<NodeInstance> queue = Pool.Get<Queue<NodeInstance>>();
		HashSet<int> hashSet = Pool.Get<HashSet<int>>();
		queue.Enqueue(entryNode);
		NodeInstance result2;
		while (queue.TryDequeue(out result2))
		{
			if (!hashSet.Add(result2.id) || !IsPathOpenThrough(player, result2))
			{
				continue;
			}
			foreach (int output in result2.outputs)
			{
				result.Add(output);
				NodeInstance byID = GetByID(output);
				if (byID != null)
				{
					queue.Enqueue(byID);
				}
			}
		}
		Pool.FreeUnmanaged<NodeInstance>(ref queue);
		Pool.FreeUnmanaged<int>(ref hashSet);
	}

	private bool IsPathOpenThrough(BasePlayer player, NodeInstance node)
	{
		if (node.groupName == "Entry")
		{
			return true;
		}
		if (node.IsGroup())
		{
			foreach (int input in node.inputs)
			{
				if (!PlayerHasPathForUnlock(player, GetByID(input)))
				{
					return false;
				}
			}
			return true;
		}
		if (node.itemDef.IsAllowed((EraRestriction)4))
		{
			return HasPlayerUnlocked(player, node);
		}
		return true;
	}

	public bool PlayerCanUnlock(BasePlayer player, NodeInstance node)
	{
		return !HasPlayerUnlocked(player, node);
	}

	public bool HasPlayerUnlocked(BasePlayer player, NodeInstance node)
	{
		if (node.IsGroup())
		{
			bool result = true;
			{
				foreach (int output in node.outputs)
				{
					NodeInstance byID = GetByID(output);
					if (!HasPlayerUnlocked(player, byID))
					{
						result = false;
					}
				}
				return result;
			}
		}
		return player.blueprints.HasUnlocked(node.itemDef);
	}

	public void GetNodesRequiredToUnlock(BasePlayer player, NodeInstance node, List<NodeInstance> foundNodes)
	{
		Dictionary<int, List<NodeInstance>> dictionary = Pool.Get<Dictionary<int, List<NodeInstance>>>();
		foundNodes.AddRange(GetNodesRequiredToUnlock(player, node, dictionary));
		foreach (List<NodeInstance> value in dictionary.Values)
		{
			List<NodeInstance> current = value;
			Pool.FreeUnmanaged<NodeInstance>(ref current);
		}
		Pool.FreeUnmanaged<int, List<NodeInstance>>(ref dictionary);
	}

	private List<NodeInstance> GetNodesRequiredToUnlock(BasePlayer player, NodeInstance node, Dictionary<int, List<NodeInstance>> known)
	{
		if (known.TryGetValue(node.id, out var value))
		{
			return value;
		}
		value = Pool.Get<List<NodeInstance>>();
		known[node.id] = value;
		if ((Object)(object)node.itemDef != (Object)null && node.itemDef.IsAllowed((EraRestriction)4))
		{
			value.Add(node);
		}
		if (node == GetEntryNode())
		{
			value.Add(node);
			return value;
		}
		if (node.inputs.Count == 1)
		{
			value.AddRange(GetNodesRequiredToUnlock(player, GetByID(node.inputs[0]), known));
		}
		else
		{
			List<NodeInstance> list = null;
			int num = int.MaxValue;
			foreach (int input in node.inputs)
			{
				List<NodeInstance> nodesRequiredToUnlock = GetNodesRequiredToUnlock(player, GetByID(input), known);
				int num2 = 0;
				foreach (NodeInstance item in nodesRequiredToUnlock)
				{
					if (!((Object)(object)item.itemDef == (Object)null) && !HasPlayerUnlocked(player, item) && item.itemDef.IsAllowed((EraRestriction)4))
					{
						num2 += Workbench.FragmentsForResearch(item.itemDef, 0, out var _);
					}
				}
				if (num2 < num)
				{
					list = nodesRequiredToUnlock;
					num = num2;
				}
			}
			if (list != null)
			{
				value.AddRange(list);
			}
		}
		return value;
	}

	public bool IsAllowedInEra(Era era)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (AllowedEras == null || AllowedEras.Count == 0)
		{
			return true;
		}
		return AllowedEras.Contains(era);
	}

	public bool IsAllowedInGameMode(bool isServer)
	{
		BaseGameMode activeGameMode = BaseGameMode.GetActiveGameMode(isServer);
		if ((Object)(object)activeGameMode == (Object)null)
		{
			return !RequireGameMode;
		}
		return activeGameMode.IsAllowed(this);
	}
}
