using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Diagnostics;

[_003C8bf9ff9d_002D63f5_002D4d82_002D8a3a_002D3e736b0e265f_003EIsReadOnly]
internal struct ActivityLink(ActivityContext context, ActivityTagsCollection tags = null) : IEquatable<ActivityLink>
{
	private readonly Activity.TagsLinkedList _tags = ((tags != null && tags.Count > 0) ? new Activity.TagsLinkedList(tags) : null);

	public ActivityContext Context { get; } = context;

	[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 0, 1, 2 })]
	public IEnumerable<KeyValuePair<string, object>> Tags
	{
		[return: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 0, 1, 2 })]
		get
		{
			return _tags;
		}
	}

	[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(2)]
	public override bool Equals([_003Ccb97a7da_002D6682_002D4442_002D91b9_002Dcbc5e4154fce_003ENotNullWhen(true)] object obj)
	{
		if (obj is ActivityLink value)
		{
			return Equals(value);
		}
		return false;
	}

	public bool Equals(ActivityLink value)
	{
		if (Context == value.Context)
		{
			return value.Tags == Tags;
		}
		return false;
	}

	public static bool operator ==(ActivityLink left, ActivityLink right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(ActivityLink left, ActivityLink right)
	{
		return !left.Equals(right);
	}

	[return: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 0, 0, 1, 2 })]
	public Activity.Enumerator<KeyValuePair<string, object>> EnumerateTagObjects()
	{
		return new Activity.Enumerator<KeyValuePair<string, object>>(_tags?.First);
	}

	public override int GetHashCode()
	{
		if (this == default(ActivityLink))
		{
			return 0;
		}
		int num = 5381;
		num = (num << 5) + num + Context.GetHashCode();
		if (Tags != null)
		{
			foreach (KeyValuePair<string, object> tag in Tags)
			{
				num = (num << 5) + num + tag.Key.GetHashCode();
				if (tag.Value != null)
				{
					num = (num << 5) + num + tag.Value.GetHashCode();
				}
			}
		}
		return num;
	}
}
