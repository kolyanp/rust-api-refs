using UnityEngine;

public class DoorAnimEvents : MonoBehaviour
{
	public GameObjectRef openStart;

	public GameObjectRef openEnd;

	public GameObjectRef closeStart;

	public GameObjectRef closeEnd;

	public GameObject soundTarget;

	public bool checkAnimSpeed;

	private Animator _animator;

	public Animator animator
	{
		get
		{
			if (_animator == null)
			{
				_animator = ((Component)this).GetComponent<Animator>();
			}
			return _animator;
		}
	}

	public void DoorOpenStart()
	{
	}

	public void DoorOpenEnd()
	{
	}

	public void DoorCloseStart()
	{
	}

	public void DoorCloseEnd()
	{
	}
}
