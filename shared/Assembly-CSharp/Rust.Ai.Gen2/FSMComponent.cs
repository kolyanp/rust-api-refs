using System;
using System.Collections.Generic;
using System.Text;
using ConVar;
using Facepunch;
using UnityEngine;

namespace Rust.Ai.Gen2;

[SoftRequireComponent(typeof(RustNavMeshAgent), typeof(RootMotionPlayer), typeof(SenseComponent))]
[SoftRequireComponent(typeof(BlackboardComponent), typeof(NPCEncounterTimer))]
public class FSMComponent : EntityComponent<BaseEntity>
{
	protected struct AliveLayout
	{
		public FSMStateBase entry;

		public FSMStateBase idle;
	}

	public class TickFSMWorkQueue : PersistentObjectWorkQueue<FSMComponent>
	{
		protected override void RunJob(FSMComponent component)
		{
			if (((PersistentObjectWorkQueue<FSMComponent>)this).ShouldAdd(component))
			{
				TakeTurn(component);
			}
		}

		internal static void TakeTurn(FSMComponent component)
		{
			if (component.isRunning)
			{
				if (!component.turnComponentsFound)
				{
					component.turnComponentsFound = true;
					((Component)component).TryGetComponent<NPCEncounterTimer>(ref component.turnEncounterTimer);
					((Component)component).TryGetComponent<NPCNetworking>(ref component.turnNetworking);
				}
				component.Senses.Tick();
				if (component.turnEncounterTimer != null)
				{
					component.turnEncounterTimer.Tick();
				}
				component.Tick();
				if (component.turnNetworking != null)
				{
					component.turnNetworking.Tick();
				}
			}
		}

		protected override bool ShouldAdd(FSMComponent component)
		{
			if (base.ShouldAdd(component))
			{
				return component.baseEntity.IsValid();
			}
			return false;
		}
	}

	[Header("Mounting")]
	public State_MountVehicle mountVehicle = new State_MountVehicle();

	public State_Mounted mounted = new State_Mounted();

	public State_DismountVehicle dismountVehicle = new State_DismountVehicle();

	[NonSerialized]
	private Trans_Triggerable mountTrans;

	[NonSerialized]
	private Trans_Triggerable dismountTrans;

	[Header("Death")]
	public State_Dead dead = new State_Dead();

	[NonSerialized]
	protected State_Nothing root;

	[NonSerialized]
	protected State_Nothing alive;

	[NonSerialized]
	protected State_Nothing waitForNavMesh;

	[NonSerialized]
	protected State_Nothing onNavmesh;

	[NonSerialized]
	protected Trans_Triggerable_HitInfo DeathTrans;

	private bool isRunning;

	private SenseComponent _senses;

	private NPCEncounterTimer turnEncounterTimer;

	private NPCNetworking turnNetworking;

	private bool turnComponentsFound;

	public const float minRefreshIntervalSeconds = 0f;

	public const float maxRefreshIntervalSeconds = 0.5f;

	private double? _lastTickTime;

	private double nextRefreshTime;

	private const int maxStateChangesPerTick = 3;

	private List<FSMStateBase> sameFrameStateChangesHistory = new List<FSMStateBase>();

	private FSMStateBase pendingStateChange;

	private FSMPayload pendingStateChangePayload;

	private FSMTransitionBase pendingStateChangeTransition;

	public static TickFSMWorkQueue scientistWorkQueue = new TickFSMWorkQueue
	{
		Name = "FSM.Scientists"
	};

	public static TickFSMWorkQueue animalWorkQueue = new TickFSMWorkQueue
	{
		Name = "FSM.Animals"
	};

	public static TickFSMWorkQueue livestockWorkQueue = new TickFSMWorkQueue
	{
		Name = "FSM.Livestock"
	};

	private static readonly ListHashSet<FSMComponent> promisedTurns = new ListHashSet<FSMComponent>();

	private float mostSecondsBetweenTurns;

	[NonSerialized]
	private State_DebugMoveToPosition debugMoveTo;

	[NonSerialized]
	private Trans_Triggerable debugMoveToTrans;

	[NonSerialized]
	private FSMStateBase debugMoveToReturnState;

	public bool SupportsMounting => mountTrans != null;

	public bool IsMounting => CurrentState == mountVehicle;

	public bool IsMounted => CurrentState == mounted;

	public bool IsDismounting => CurrentState == dismountVehicle;

	protected virtual bool WantsMounting => false;

	public FSMStateBase CurrentState { get; private set; }

	protected SenseComponent Senses => _senses ?? (_senses = ((Component)baseEntity).GetComponent<SenseComponent>());

	protected NpcRandom Rng => NpcRandom.Of(baseEntity);

	private float RefreshInterval
	{
		get
		{
			if (!Senses.ShouldRefreshFast)
			{
				return 0.5f;
			}
			return 0f;
		}
	}

	private double LastTickTime
	{
		get
		{
			double valueOrDefault = _lastTickTime.GetValueOrDefault();
			if (!_lastTickTime.HasValue)
			{
				valueOrDefault = Time.timeAsDouble;
				_lastTickTime = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
		set
		{
			_lastTickTime = value;
		}
	}

	public IReadOnlyList<FSMStateBase> StatesEnteredThisTick => sameFrameStateChangesHistory;

	public static float scientistBudgetMs => AI.fsm_frametime_scientists;

	public static float animalBudgetMs => AI.fsm_frametime_animals;

	public static float livestockBudgetMs => AI.fsm_frametime_livestock;

	protected virtual TickFSMWorkQueue workQueue
	{
		get
		{
			if (!(baseEntity is BaseNPC2 { IsAnimal: not false }))
			{
				return scientistWorkQueue;
			}
			return animalWorkQueue;
		}
	}

	public bool SupportsDebugMove => debugMoveTo != null;

	public bool IsDebugMoving
	{
		get
		{
			if (debugMoveTo != null)
			{
				return CurrentState == debugMoveTo;
			}
			return false;
		}
	}

	protected void RegisterMounting(FSMStateBase attachTo, FSMStateBase returnTo)
	{
		if (attachTo != null && returnTo != null)
		{
			mountTrans = new Trans_Triggerable();
			dismountTrans = new Trans_Triggerable();
			attachTo.AddChildren(mountVehicle, mounted, dismountVehicle);
			attachTo.AddTickTransition(mountVehicle, mountTrans);
			mountVehicle.AddFailureTransition(returnTo);
			mountVehicle.AddEndTransition(mounted);
			mounted.AddTickTransition(dismountVehicle, dismountTrans);
			mounted.AddEndTransition(returnTo);
			dismountVehicle.AddFailureTransition(mounted);
			dismountVehicle.AddEndTransition(returnTo);
		}
	}

	public bool StartMount()
	{
		if (mountTrans == null || CurrentState == null || !isRunning)
		{
			return false;
		}
		mountTrans.Trigger();
		ForceTickOnTheNextUpdate();
		return true;
	}

	public bool StartDismount()
	{
		if (dismountTrans == null || !IsMounted)
		{
			return false;
		}
		dismountTrans.Trigger();
		ForceTickOnTheNextUpdate();
		return true;
	}

	public bool ResumeMounted()
	{
		if (mountTrans == null)
		{
			return false;
		}
		SetState(mounted);
		return true;
	}

	protected virtual AliveLayout BuildAlive(State_Nothing onNavmesh)
	{
		return default;
	}

	protected virtual FSMTransitionBase NewNavmeshReadyTransition()
	{
		return new Trans_IsNavmeshReady();
	}

	public override void InitShared()
	{
		base.InitShared();
		if (!baseEntity.isServer)
		{
			return;
		}
		root = new State_Nothing
		{
			Name = "Root"
		};
		alive = new State_Nothing
		{
			Name = "Alive"
		};
		waitForNavMesh = new State_Nothing
		{
			Name = "WaitForNavMesh"
		};
		onNavmesh = new State_Nothing
		{
			Name = "OnNavmesh"
		};
		DeathTrans = new Trans_Triggerable_HitInfo();
		root.AddChildren(alive.AddTickTransition(dead, DeathTrans).AddChildren(waitForNavMesh, onNavmesh.AddTickTransition(waitForNavMesh, ~NewNavmeshReadyTransition())), dead);
		AliveLayout layout = BuildAlive(onNavmesh);
		if (ValidateLayout(layout))
		{
			waitForNavMesh.AddTickTransition(layout.entry, NewNavmeshReadyTransition());
			RegisterDebugMoveTo(alive);
			if (WantsMounting)
			{
				RegisterMounting(alive, layout.idle);
			}
			SetState(waitForNavMesh);
			SetFsmActive(newActive: true);
		}
	}

	private bool ValidateLayout(AliveLayout layout)
	{
		if (!IsUnderAlive(layout.entry))
		{
			return Reject("entry state is missing or does not hang under alive");
		}
		if (layout.idle == null && WantsMounting)
		{
			return Reject("idle state is missing, mounting needs somewhere to hand back to");
		}
		if (layout.idle != null && !IsUnderAlive(layout.idle))
		{
			return Reject("idle state does not hang under alive");
		}
		return true;
	}

	private bool IsUnderAlive(FSMStateBase state)
	{
		for (FSMStateBase fSMStateBase = state; fSMStateBase != null; fSMStateBase = fSMStateBase.parent)
		{
			if (fSMStateBase == alive)
			{
				return true;
			}
		}
		return false;
	}

	private bool Reject(string reason)
	{
		Debug.LogError((object)("[FSM] " + baseEntity.ShortPrefabName + ": " + reason + ", FSM left unstarted"), (Object)(object)baseEntity);
		return false;
	}

	public override bool OnDied(HitInfo hitInfo)
	{
		DeathTrans.Trigger(hitInfo);
		return false;
	}

	public void SetFsmActive(bool newActive)
	{
		if (newActive != isRunning)
		{
			isRunning = newActive;
			if (isRunning)
			{
				_lastTickTime = null;
				((PersistentObjectWorkQueue<FSMComponent>)workQueue).Add(this);
			}
			else
			{
				((PersistentObjectWorkQueue<FSMComponent>)workQueue).Remove(this);
				TakeATurnAtLeastEvery(0f);
			}
		}
	}

	public override void DestroyShared()
	{
		if (baseEntity.isServer)
		{
			SetFsmActive(newActive: false);
			base.DestroyShared();
		}
	}

	public static void ShowDebugInfoAroundLocation(BasePlayer player, float radius = 100f)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		if (!player.IsValid())
		{
			return;
		}
		PooledList<BaseEntity> val = Pool.Get<PooledList<BaseEntity>>();
		try
		{
			BaseEntity.Query.Server.GetBrainsInSphere(((Component)player).transform.position, radius, (List<BaseEntity>)(object)val);
			foreach (BaseEntity item in (List<BaseEntity>)(object)val)
			{
				FSMComponent component = ((Component)item).GetComponent<FSMComponent>();
				if (!((Object)(object)component == (Object)null) && component.CurrentState != null && component.isRunning)
				{
					string arg = ((item is IFSMDebugInfo iFSMDebugInfo) ? (component.CurrentState.Name + "\n" + iFSMDebugInfo.GetDebugInfo()) : component.CurrentState.Name);
					player.ClientRPC(RpcTarget.Player("CL_ShowStateDebugInfo", player), component.baseEntity.net.ID, arg);
				}
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	protected void ForceTickOnTheNextUpdate()
	{
		nextRefreshTime = 0.0;
	}

	protected virtual void OnTicked(float deltaTime)
	{
	}

	public void Tick()
	{
		using (TimeWarning.New("FSMComponent.Tick"))
		{
			if (Time.timeAsDouble < nextRefreshTime)
			{
				return;
			}
			nextRefreshTime = Time.timeAsDouble + (double)RefreshInterval;
			float deltaTime = (float)(Time.timeAsDouble - LastTickTime);
			LastTickTime = Time.timeAsDouble;
			OnTicked(deltaTime);
			sameFrameStateChangesHistory.Clear();
			if (pendingStateChange != null)
			{
				SetState(pendingStateChange, pendingStateChangePayload, pendingStateChangeTransition);
			}
			else
			{
				if (CurrentState == null)
				{
					return;
				}
				FSMPayload payload = default;
				using (TimeWarning.New("NormalTransitions"))
				{
					FSMStateBase[] ancestry = CurrentState.Ancestry;
					foreach (FSMStateBase fSMStateBase in ancestry)
					{
						(FSMTransitionBase, FSMStateBase)[] tickTransitions = fSMStateBase.TickTransitions;
						for (int j = 0; j < tickTransitions.Length; j++)
						{
							var (fSMTransitionBase, dstState) = tickTransitions[j];
							if (fSMTransitionBase.Evaluate(ref payload) && !IsInheritedSelfTransition(fSMStateBase, dstState))
							{
								TakeTransition(fSMTransitionBase, dstState, payload);
								return;
							}
						}
					}
				}
				EFSMStateStatus currentStateStatus = EFSMStateStatus.None;
				using (TimeWarning.New("StateTick"))
				{
					using (TimeWarning.New(CurrentState.Name))
					{
						currentStateStatus = CurrentState.OnStateUpdate(deltaTime);
					}
				}
				EvaluateEndTransitions(currentStateStatus);
			}
		}
	}

	private void EvaluateEndTransitions(EFSMStateStatus currentStateStatus)
	{
		using (TimeWarning.New("EndTransitions"))
		{
			if (currentStateStatus == EFSMStateStatus.None)
			{
				return;
			}
			FSMPayload payload = default;
			FSMStateBase[] ancestry = CurrentState.Ancestry;
			foreach (FSMStateBase fSMStateBase in ancestry)
			{
				(FSMTransitionBase, FSMStateBase, EFSMStateStatus)[] endTransitions = fSMStateBase.EndTransitions;
				for (int j = 0; j < endTransitions.Length; j++)
				{
					var (fSMTransitionBase, dstState, eFSMStateStatus) = endTransitions[j];
					if (eFSMStateStatus == (EFSMStateStatus.Success | EFSMStateStatus.Failure) || eFSMStateStatus == currentStateStatus)
					{
						bool flag = true;
						if (fSMTransitionBase != null)
						{
							flag = fSMTransitionBase.Evaluate(ref payload);
						}
						if (flag && !IsInheritedSelfTransition(fSMStateBase, dstState))
						{
							TakeTransition(fSMTransitionBase, dstState, payload);
							ForceTickOnTheNextUpdate();
							return;
						}
					}
				}
			}
		}
	}

	private bool IsInheritedSelfTransition(FSMStateBase declaringState, FSMStateBase dstState)
	{
		if (dstState == CurrentState)
		{
			return declaringState != dstState;
		}
		return false;
	}

	protected virtual FSMStateBase RedirectStateChange(FSMStateBase newState)
	{
		return newState;
	}

	private void TakeTransition(FSMTransitionBase transition, FSMStateBase dstState, FSMPayload payload)
	{
		FSMStateBase fSMStateBase = RedirectStateChange(dstState);
		if (fSMStateBase != dstState)
		{
			SetState(fSMStateBase, payload);
			return;
		}
		transition?.OnTransitionTaken(CurrentState, dstState);
		SetState(dstState, payload, transition);
	}

	private void BindToOwner(FSMStateBase state)
	{
		if (state == null || (Object)(object)state.Owner == (Object)(object)baseEntity)
		{
			return;
		}
		state.Owner = baseEntity;
		BindToOwner(state.parent);
		foreach (FSMStateBase child in state.children)
		{
			BindToOwner(child);
		}
		foreach (var (transition, state2) in state.transitions)
		{
			BindToOwner(transition);
			BindToOwner(state2);
		}
		foreach (var (transition2, state3, _) in state.endTransitions)
		{
			BindToOwner(transition2);
			BindToOwner(state3);
		}
	}

	private void BindToOwner(FSMTransitionBase transition)
	{
		if (transition != null && (Object)(object)transition.Owner != (Object)(object)baseEntity)
		{
			transition.Init(baseEntity);
		}
	}

	public void SetState(FSMStateBase newState, FSMPayload payload = default(FSMPayload), FSMTransitionBase takenBy = null)
	{
		using (TimeWarning.New("SetState"))
		{
			BindToOwner(newState);
			newState = RedirectStateChange(newState);
			pendingStateChange = null;
			pendingStateChangePayload = default;
			pendingStateChangeTransition = null;
			sameFrameStateChangesHistory.Add(newState);
			if (sameFrameStateChangesHistory.Count > 3)
			{
				pendingStateChange = newState;
				pendingStateChangePayload = payload;
				pendingStateChangeTransition = takenBy;
				if (!AI.logIssues)
				{
					return;
				}
				StringBuilder stringBuilder = Pool.Get<StringBuilder>();
				stringBuilder.AppendFormat("[FSM] Possible endless recursion detected from {0} to {1} on {2}\n", CurrentState?.Name, newState.Name, baseEntity);
				foreach (FSMStateBase item in sameFrameStateChangesHistory)
				{
					stringBuilder.AppendFormat("{0} -> ", item.Name);
				}
				Debug.LogWarning((object)stringBuilder);
				Pool.FreeUnmanaged(ref stringBuilder);
				return;
			}
			if (CurrentState != null)
			{
				using (TimeWarning.New("Transitions OnStateExit"))
				{
					FSMStateBase[] ancestry = CurrentState.Ancestry;
					foreach (FSMStateBase fSMStateBase in ancestry)
					{
						for (int j = 0; j < fSMStateBase.EndTransitions.Length; j++)
						{
							fSMStateBase.EndTransitions[j].transition?.OnStateExit();
						}
						for (int k = 0; k < fSMStateBase.TickTransitions.Length; k++)
						{
							fSMStateBase.TickTransitions[k].transition.OnStateExit();
						}
					}
				}
				using (TimeWarning.New("OnStateExit"))
				{
					using (TimeWarning.New(CurrentState.Name))
					{
						CurrentState.OnStateExit();
					}
				}
			}
			CurrentState = newState;
			using (TimeWarning.New("Transitions OnStateEnter"))
			{
				FSMStateBase[] ancestry2 = CurrentState.Ancestry;
				foreach (FSMStateBase fSMStateBase2 in ancestry2)
				{
					for (int m = 0; m < fSMStateBase2.EndTransitions.Length; m++)
					{
						fSMStateBase2.EndTransitions[m].transition?.OnStateEnter();
					}
					for (int n = 0; n < fSMStateBase2.TickTransitions.Length; n++)
					{
						fSMStateBase2.TickTransitions[n].transition.OnStateEnter();
					}
				}
			}
			using (TimeWarning.New("OnStateEnter"))
			{
				using (TimeWarning.New(CurrentState.Name))
				{
					EFSMStateStatus eFSMStateStatus = CurrentState.OnStateEnter(payload);
					payload.Dispose();
					if (eFSMStateStatus != EFSMStateStatus.Failure)
					{
						takenBy?.OnTransitionConfirmed(CurrentState);
					}
					EvaluateEndTransitions(eFSMStateStatus);
				}
			}
		}
	}

	public static void RunBudgetedQueues()
	{
		double num = RunReturningUnusedMs(scientistWorkQueue, scientistBudgetMs);
		num = RunReturningUnusedMs(animalWorkQueue, (double)animalBudgetMs + num);
		RunReturningUnusedMs(livestockWorkQueue, (double)livestockBudgetMs + num);
		TakeOverdueTurns();
	}

	public void TakeATurnAtLeastEvery(float seconds)
	{
		mostSecondsBetweenTurns = seconds;
		if (seconds <= 0f)
		{
			promisedTurns.Remove(this);
		}
		else if (!promisedTurns.Contains(this))
		{
			promisedTurns.Add(this);
		}
	}

	private static void TakeOverdueTurns()
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		if (promisedTurns.Count == 0)
		{
			return;
		}
		PooledList<FSMComponent> val = Pool.Get<PooledList<FSMComponent>>();
		try
		{
			PooledList<FSMComponent> val2 = Pool.Get<PooledList<FSMComponent>>();
			try
			{
				double timeAsDouble = Time.timeAsDouble;
				Enumerator<FSMComponent> enumerator = promisedTurns.GetEnumerator();
				try
				{
					while (enumerator.MoveNext())
					{
						FSMComponent current = enumerator.Current;
						if ((Object)(object)current == (Object)null || !current.isRunning || !current.baseEntity.IsValid())
						{
							((List<FSMComponent>)(object)val2).Add(current);
						}
						else if (timeAsDouble - current.LastTickTime >= (double)current.mostSecondsBetweenTurns)
						{
							((List<FSMComponent>)(object)val).Add(current);
						}
					}
				}
				finally
				{
					((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
				}
				for (int i = 0; i < ((List<FSMComponent>)(object)val2).Count; i++)
				{
					promisedTurns.Remove(((List<FSMComponent>)(object)val2)[i]);
				}
				for (int j = 0; j < ((List<FSMComponent>)(object)val).Count; j++)
				{
					((List<FSMComponent>)(object)val)[j].nextRefreshTime = 0.0;
					TickFSMWorkQueue.TakeTurn(((List<FSMComponent>)(object)val)[j]);
				}
			}
			finally
			{
				((IDisposable)val2)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	private static double RunReturningUnusedMs(TickFSMWorkQueue queue, double budgetMs)
	{
		((PersistentObjectWorkQueue<FSMComponent>)queue).RunList(budgetMs);
		return Math.Max(0.0, budgetMs - ((PersistentObjectWorkQueue)queue).Stats.ExecutionTime.TotalMilliseconds);
	}

	protected void RegisterDebugMoveTo(FSMStateBase attachTo)
	{
		if (attachTo != null)
		{
			debugMoveTo = new State_DebugMoveToPosition
			{
				Name = "DebugMoveTo"
			};
			debugMoveToTrans = new Trans_Triggerable();
			attachTo.AddChild(debugMoveTo);
			attachTo.AddTickTransition(debugMoveTo, debugMoveToTrans);
		}
	}

	public bool DebugMoveTo(Vector3 worldPosition, RustNavMeshAgent.Speeds gait, out string error)
	{
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		error = null;
		if (debugMoveTo == null)
		{
			error = baseEntity.ShortPrefabName + "'s FSM has no debug move state registered";
			return false;
		}
		if (CurrentState == null || !isRunning)
		{
			error = baseEntity.ShortPrefabName + "'s FSM is not running - it may be asleep, try ai.sleepwake 0";
			return false;
		}
		RustNavMeshAgent rustNavMeshAgent = default;
		if (!((Component)baseEntity).TryGetComponent<RustNavMeshAgent>(ref rustNavMeshAgent))
		{
			error = baseEntity.ShortPrefabName + " has no RustNavMeshAgent";
			return false;
		}
		Matrix4x4 worldToNavMeshSpace = baseEntity.WorldToNavMeshSpace;
		Vector3 positionWS = worldToNavMeshSpace.MultiplyPoint(worldPosition);
		if (!rustNavMeshAgent.SamplePosition(positionWS, out var _, 5f))
		{
			error = $"No navmesh within {5f}m of that position";
			return false;
		}
		debugMoveTo.destinationWS = worldPosition;
		debugMoveTo.speed = gait;
		if (!IsDebugMoving)
		{
			debugMoveToReturnState = CurrentState;
		}
		debugMoveTo.endTransitions.Clear();
		debugMoveTo.AddEndTransition(debugMoveToReturnState);
		debugMoveToTrans.Trigger();
		ForceTickOnTheNextUpdate();
		return true;
	}

	public bool DebugRelease()
	{
		if (!IsDebugMoving)
		{
			return false;
		}
		SetState(debugMoveToReturnState);
		return true;
	}
}
