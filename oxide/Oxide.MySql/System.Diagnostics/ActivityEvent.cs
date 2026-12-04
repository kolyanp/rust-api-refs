using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace System.Diagnostics;

[_003C8bf9ff9d_002D63f5_002D4d82_002D8a3a_002D3e736b0e265f_003EIsReadOnly]
[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(0)]
[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(1)]
internal struct ActivityEvent
{
	private static readonly IEnumerable<KeyValuePair<string, object>> s_emptyTags = Array.Empty<KeyValuePair<string, object>>();

	private readonly Activity.TagsLinkedList _tags;

	public string Name { get; }

	public DateTimeOffset Timestamp { get; }

	[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 1, 0, 1, 2 })]
	public IEnumerable<KeyValuePair<string, object>> Tags
	{
		[return: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 1, 0, 1, 2 })]
		get
		{
			IEnumerable<KeyValuePair<string, object>> tags = _tags;
			return tags ?? s_emptyTags;
		}
	}

	public ActivityEvent(string name)
		: this(name, DateTimeOffset.UtcNow)
	{
	}

	public ActivityEvent(string name, DateTimeOffset timestamp = default(DateTimeOffset), [_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)] ActivityTagsCollection tags = null)
	{
		Name = name ?? string.Empty;
		Timestamp = ((timestamp != default(DateTimeOffset)) ? timestamp : DateTimeOffset.UtcNow);
		_tags = ((tags != null && tags.Count > 0) ? new Activity.TagsLinkedList(tags) : null);
	}

	[return: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 0, 0, 1, 2 })]
	public Activity.Enumerator<KeyValuePair<string, object>> EnumerateTagObjects()
	{
		return new Activity.Enumerator<KeyValuePair<string, object>>(_tags?.First);
	}
}
