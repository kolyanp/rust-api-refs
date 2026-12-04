using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Security;

namespace System.Diagnostics;

[_003C8bf9ff9d_002D63f5_002D4d82_002D8a3a_002D3e736b0e265f_003EIsReadOnly]
[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(0)]
[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(1)]
internal struct ActivityCreationOptions<[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)] T>
{
	private readonly ActivityTagsCollection _samplerTags;

	private readonly ActivityContext _context;

	private readonly string _traceState;

	public ActivitySource Source { get; }

	public string Name { get; }

	public ActivityKind Kind { get; }

	public T Parent { get; }

	[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 0, 1, 2 })]
	public IEnumerable<KeyValuePair<string, object>> Tags
	{
		[return: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 2, 0, 1, 2 })]
		get;
	}

	[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)]
	public IEnumerable<ActivityLink> Links
	{
		[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(2)]
		get;
	}

	public ActivityTagsCollection SamplingTags
	{
		[SecuritySafeCritical]
		get
		{
			if (_samplerTags == null)
			{
				Unsafe.AsRef(ref _samplerTags) = new ActivityTagsCollection();
			}
			return _samplerTags;
		}
	}

	public ActivityTraceId TraceId
	{
		[SecuritySafeCritical]
		get
		{
			if (Parent is ActivityContext && IdFormat == ActivityIdFormat.W3C && _context == default(ActivityContext))
			{
				ActivityTraceId traceId = Activity.TraceIdGenerator?.Invoke() ?? ActivityTraceId.CreateRandom();
				Unsafe.AsRef(ref _context) = new ActivityContext(traceId, default, ActivityTraceFlags.None);
			}
			return _context.TraceId;
		}
	}

	[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)]
	public string TraceState
	{
		[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(2)]
		[SecuritySafeCritical]
		get
		{
			return _traceState;
		}
		[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(2)]
		[SecuritySafeCritical]
		init
		{
			_traceState = value;
		}
	}

	internal ActivityIdFormat IdFormat { get; }

	internal ActivityCreationOptions(ActivitySource source, string name, T parent, ActivityKind kind, IEnumerable<KeyValuePair<string, object>> tags, IEnumerable<ActivityLink> links, ActivityIdFormat idFormat)
	{
		Source = source;
		Name = name;
		Kind = kind;
		Parent = parent;
		Tags = tags;
		Links = links;
		IdFormat = idFormat;
		if (IdFormat == ActivityIdFormat.Unknown && Activity.ForceDefaultIdFormat)
		{
			IdFormat = Activity.DefaultIdFormat;
		}
		_samplerTags = null;
		_traceState = null;
		if (parent is ActivityContext activityContext && activityContext != default(ActivityContext))
		{
			_context = activityContext;
			if (IdFormat == ActivityIdFormat.Unknown)
			{
				IdFormat = ActivityIdFormat.W3C;
			}
			_traceState = activityContext.TraceState;
		}
		else if (parent is string text && text != null)
		{
			if (IdFormat != ActivityIdFormat.Hierarchical)
			{
				if (ActivityContext.TryParse(text, null, out _context))
				{
					IdFormat = ActivityIdFormat.W3C;
				}
				if (IdFormat == ActivityIdFormat.Unknown)
				{
					IdFormat = ActivityIdFormat.Hierarchical;
				}
			}
			else
			{
				_context = default;
			}
		}
		else
		{
			_context = default;
			if (IdFormat == ActivityIdFormat.Unknown)
			{
				IdFormat = ((Activity.Current != null) ? Activity.Current.IdFormat : Activity.DefaultIdFormat);
			}
		}
	}

	[SecuritySafeCritical]
	internal void SetTraceState(string traceState)
	{
		Unsafe.AsRef(ref _traceState) = traceState;
	}

	internal ActivityTagsCollection GetSamplingTags()
	{
		return _samplerTags;
	}

	internal ActivityContext GetContext()
	{
		return _context;
	}
}
