using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rust.Ai.Gen2;

[Serializable]
public abstract class FSMStateBase
{
	[NonSerialized]
	public BaseEntity Owner;

	[SerializeField]
	private string _Name;

	[NonSerialized]
	public FSMStateBase parent;

	[NonSerialized]
	public List<FSMStateBase> children = new List<FSMStateBase>();

	[NonSerialized]
	public List<(FSMTransitionBase transition, FSMStateBase dstState)> transitions = new List<(FSMTransitionBase, FSMStateBase)>();

	[NonSerialized]
	public List<(FSMTransitionBase transition, FSMStateBase dstState, EFSMStateStatus status)> endTransitions = new List<(FSMTransitionBase, FSMStateBase, EFSMStateStatus)>();

	private (FSMTransitionBase transition, FSMStateBase dstState)[] tickTransitionArray;

	private (FSMTransitionBase transition, FSMStateBase dstState, EFSMStateStatus status)[] endTransitionArray;

	private FSMComponent fsm;

	private SenseComponent _senses;

	private RustNavMeshAgent _agent;

	private RootMotionPlayer _animPlayer;

	private BlackboardComponent _blackboard;

	private FSMStateBase[] ancestry;

	public string Name
	{
		get
		{
			if (string.IsNullOrEmpty(_Name))
			{
				_Name = GetType().Name.Replace("State_", "");
			}
			return _Name;
		}
		set
		{
			_Name = value;
		}
	}

	public (FSMTransitionBase transition, FSMStateBase dstState)[] TickTransitions => tickTransitionArray ?? (tickTransitionArray = transitions.ToArray());

	public (FSMTransitionBase transition, FSMStateBase dstState, EFSMStateStatus status)[] EndTransitions => endTransitionArray ?? (endTransitionArray = endTransitions.ToArray());

	protected FSMComponent Fsm => fsm ?? (fsm = ((Component)Owner).GetComponent<FSMComponent>());

	protected SenseComponent Senses => _senses ?? (_senses = ((Component)Owner).GetComponent<SenseComponent>());

	protected RustNavMeshAgent Agent => _agent ?? (_agent = ((Component)Owner).GetComponent<RustNavMeshAgent>());

	protected NpcRandom Rng => NpcRandom.Of(Owner);

	protected RootMotionPlayer AnimPlayer => _animPlayer ?? (_animPlayer = ((Component)Owner).GetComponent<RootMotionPlayer>());

	protected BlackboardComponent Blackboard => _blackboard ?? (_blackboard = ((Component)Owner).GetComponent<BlackboardComponent>());

	public FSMStateBase[] Ancestry => ancestry ?? (ancestry = BuildAncestry());

	public virtual EFSMStateStatus OnStateEnter(FSMPayload payload)
	{
		return EFSMStateStatus.None;
	}

	public virtual EFSMStateStatus OnStateUpdate(float deltaTime)
	{
		return EFSMStateStatus.None;
	}

	public virtual void OnStateExit()
	{
	}

	protected T GetRootFSM<T>() where T : FSMComponent
	{
		return (Fsm as T) ?? ((Component)Owner).GetComponent<T>();
	}

	public virtual FSMStateBase Clone()
	{
		FSMStateBase fSMStateBase = (FSMStateBase)MemberwiseClone();
		fSMStateBase.transitions = new List<(FSMTransitionBase, FSMStateBase)>();
		fSMStateBase.endTransitions = new List<(FSMTransitionBase, FSMStateBase, EFSMStateStatus)>();
		fSMStateBase.children = new List<FSMStateBase>();
		fSMStateBase.ancestry = null;
		fSMStateBase.fsm = null;
		fSMStateBase.tickTransitionArray = null;
		fSMStateBase.endTransitionArray = null;
		return fSMStateBase;
	}

	private FSMStateBase[] BuildAncestry()
	{
		int num = 0;
		for (FSMStateBase fSMStateBase = this; fSMStateBase != null; fSMStateBase = fSMStateBase.parent)
		{
			num++;
		}
		FSMStateBase[] array = new FSMStateBase[num];
		FSMStateBase fSMStateBase2 = this;
		for (int num2 = num - 1; num2 >= 0; num2--)
		{
			array[num2] = fSMStateBase2;
			fSMStateBase2 = fSMStateBase2.parent;
		}
		return array;
	}

	public FSMStateBase AddEndTransition(FSMStateBase dstState, FSMTransitionBase transition = null)
	{
		if (endTransitions == null)
		{
			endTransitions = new List<(FSMTransitionBase, FSMStateBase, EFSMStateStatus)>();
		}
		endTransitions.Add((transition, dstState, EFSMStateStatus.Success | EFSMStateStatus.Failure));
		endTransitionArray = null;
		return this;
	}

	public FSMStateBase AddFailureTransition(FSMStateBase dstState, FSMTransitionBase transition = null)
	{
		if (endTransitions == null)
		{
			endTransitions = new List<(FSMTransitionBase, FSMStateBase, EFSMStateStatus)>();
		}
		endTransitions.Add((transition, dstState, EFSMStateStatus.Failure));
		endTransitionArray = null;
		return this;
	}

	public FSMStateBase AddSuccessTransition(FSMStateBase dstState, FSMTransitionBase transition = null)
	{
		if (endTransitions == null)
		{
			endTransitions = new List<(FSMTransitionBase, FSMStateBase, EFSMStateStatus)>();
		}
		endTransitions.Add((transition, dstState, EFSMStateStatus.Success));
		endTransitionArray = null;
		return this;
	}

	public FSMStateBase AddTickTransition(FSMStateBase dstState, FSMTransitionBase transition)
	{
		if (transitions == null)
		{
			transitions = new List<(FSMTransitionBase, FSMStateBase)>();
		}
		transitions.Add((transition, dstState));
		tickTransitionArray = null;
		return this;
	}

	public FSMStateBase AddTickBranchingTrans(FSMStateBase dstState1, FSMTransitionBase sharedTransition, FSMStateBase dstState2, FSMTransitionBase dstState2Trans)
	{
		if (transitions == null)
		{
			transitions = new List<(FSMTransitionBase, FSMStateBase)>();
		}
		transitions.Add((new Trans_And { sharedTransition, dstState2Trans }, dstState2));
		transitions.Add((sharedTransition, dstState1));
		tickTransitionArray = null;
		return this;
	}

	public FSMStateBase AddChild(FSMStateBase child)
	{
		child.parent = this;
		children.Add(child);
		return child;
	}

	public FSMStateBase AddChildren(FSMStateBase child1, FSMStateBase child2 = null, FSMStateBase child3 = null, FSMStateBase child4 = null, FSMStateBase child5 = null, FSMStateBase child6 = null, FSMStateBase child7 = null, FSMStateBase child8 = null, FSMStateBase child9 = null, FSMStateBase child10 = null)
	{
		AddChild(child1);
		if (child2 != null)
		{
			AddChild(child2);
		}
		if (child3 != null)
		{
			AddChild(child3);
		}
		if (child4 != null)
		{
			AddChild(child4);
		}
		if (child5 != null)
		{
			AddChild(child5);
		}
		if (child6 != null)
		{
			AddChild(child6);
		}
		if (child7 != null)
		{
			AddChild(child7);
		}
		if (child8 != null)
		{
			AddChild(child8);
		}
		if (child9 != null)
		{
			AddChild(child9);
		}
		if (child10 != null)
		{
			AddChild(child10);
		}
		return this;
	}

	public static FSMStateBase operator +(FSMStateBase parent, FSMStateBase child)
	{
		parent.AddChild(child);
		return parent;
	}
}
