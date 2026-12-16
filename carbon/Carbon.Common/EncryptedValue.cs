using System;

[Obsolete("[Oxide] EncryptedValue<T> was removed from Rust, use the plain value instead. This shim will be removed on 2027-07-01")]
public struct EncryptedValue<T>
{
	private T _value;

	public T Get()
	{
		return _value;
	}

	public void Set(T newValue)
	{
		_value = newValue;
	}

	public override string ToString()
	{
		return _value?.ToString();
	}

	public static implicit operator T(EncryptedValue<T> encrypted)
	{
		return encrypted._value;
	}

	public static implicit operator EncryptedValue<T>(T value)
	{
		return new EncryptedValue<T>
		{
			_value = value
		};
	}
}
