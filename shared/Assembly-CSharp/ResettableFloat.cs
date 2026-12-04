using System;
using UnityEngine;

[Serializable]
public class ResettableFloat : ISerializationCallbackReceiver
{
	public interface IOwner
	{
		void OnValueChanged(ResettableFloat changed);
	}

	[SerializeField]
	private float defaultValue;

	[NonSerialized]
	private float currentValue;

	[NonSerialized]
	private IOwner owner;

	public float Value
	{
		get
		{
			return currentValue;
		}
		set
		{
			if (currentValue != value)
			{
				currentValue = value;
				owner?.OnValueChanged(this);
			}
		}
	}

	public float DefaultValue => defaultValue;

	public ResettableFloat(float value)
	{
		defaultValue = value;
		currentValue = value;
	}

	public void OnBeforeSerialize()
	{
	}

	public void OnAfterDeserialize()
	{
		currentValue = defaultValue;
	}

	public void SetOwner(IOwner owner)
	{
		this.owner = owner;
	}

	public void Reset()
	{
		Value = defaultValue;
	}
}
