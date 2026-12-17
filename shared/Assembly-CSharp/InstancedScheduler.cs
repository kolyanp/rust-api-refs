using System.Collections.Generic;
using UnityEngine;

public class InstancedScheduler : SingletonComponent<InstancedScheduler>
{
	public ComputeShader CullShader;

	public ComputeShader SimplePostCullShader;

	public ComputeShader ClearBufferShader;

	public ComputeShader WriteIndirectArgsShader;

	public ComputeShader CopyMeshShader;

	[ColorDatasetIdentifier]
	public string coloredSkinsColorDatasetIdentifier;

	public List<BuildingGrade> coloredSkins;

	public EntityColorSwapLookup.ColorDataset coloredSkinsDataset
	{
		get
		{
			if (!EntityColorSwapLookup.instance.TryGetColorDataset(coloredSkinsColorDatasetIdentifier, out var colorDataset))
			{
				return null;
			}
			return colorDataset;
		}
	}
}
