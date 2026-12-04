using System;
using System.Collections.Generic;
using System.Linq;
using ConVar;
using Facepunch;
using Rust;
using UnityEngine;

public class Climate : SingletonComponent<Climate>
{
	[Serializable]
	public class ClimateParameters
	{
		public AnimationCurve Temperature;

		[Horizontal(4, -1)]
		public Float4 AerialDensity;

		[Horizontal(4, -1)]
		public Float4 FogDensity;

		[Horizontal(4, -1)]
		public Color4 FogColorGrad;

		[Horizontal(4, -1)]
		public Float4 FogAmbientIntensity = Float4.One();

		[Horizontal(4, -1)]
		[Range(0f, 1f)]
		public Float4 FogAmbientSaturation = Float4.One();

		[Horizontal(4, -1)]
		public Float4 FogLightBoost = Float4.One();

		public float BiomeWeightExponent = 1f;

		public float FogHeightFalloff = 0.02f;
	}

	[Serializable]
	public class WeatherParameters
	{
		[Range(0f, 1f)]
		public float ClearChance = 1f;

		[Range(0f, 1f)]
		public float DustChance;

		[Range(0f, 1f)]
		public float FogChance;

		[Range(0f, 1f)]
		public float OvercastChance;

		[Range(0f, 1f)]
		public float StormChance;

		[Range(0f, 1f)]
		public float RainChance;
	}

	[Serializable]
	public class Value4<T>
	{
		public T Dawn;

		public T Noon;

		public T Dusk;

		public T Night;

		public float FindBlendParameters(TOD_Sky sky, out T src, out T dst)
		{
			float num = Mathf.Abs(sky.SunriseTime - sky.Cycle.Hour);
			float num2 = Mathf.Abs(sky.SunsetTime - sky.Cycle.Hour);
			float num3 = (180f - sky.SunZenith) / 180f;
			float num4 = 1f / 9f;
			if (num < num2)
			{
				if (num3 < 0.5f)
				{
					src = Night;
					dst = Dawn;
					return Mathf.InverseLerp(0.5f - num4, 0.5f, num3);
				}
				src = Dawn;
				dst = Noon;
				return Mathf.InverseLerp(0.5f, 0.5f + num4, num3);
			}
			if (num3 > 0.5f)
			{
				src = Noon;
				dst = Dusk;
				return Mathf.InverseLerp(0.5f + num4, 0.5f, num3);
			}
			src = Dusk;
			dst = Night;
			return Mathf.InverseLerp(0.5f, 0.5f - num4, num3);
		}
	}

	[Serializable]
	public class Float4 : Value4<float>
	{
		public static Float4 One()
		{
			return new Float4
			{
				Dawn = 1f,
				Dusk = 1f,
				Noon = 1f,
				Night = 1f
			};
		}
	}

	[Serializable]
	public class Color4 : Value4<Color>
	{
	}

	[Serializable]
	public class Texture2D4 : Value4<Texture2D>
	{
	}

	private const int forecastStretches = 8;

	private static readonly int[] forecastChances = new int[3] { 10, 40, 80 };

	private const float forecastMadeUpChangeChance = 0.1f;

	private const float forecastNoChangeWrongChance = 0.1f;

	private const int forecastMaxTimeErrorHours = 2;

	private static readonly WeatherPresetType[] weatherTypes = (WeatherPresetType[])Enum.GetValues(typeof(WeatherPresetType));

	private const float fadeAngle = 20f;

	private const float defaultTemp = 15f;

	private const int weatherDurationHours = 18;

	private const int weatherFadeHours = 6;

	public float BiomeFogShoreDistanceFalloff = -25f;

	[Range(0f, 1f)]
	public float BlendingSpeed = 1f;

	public float FogDarknessDistance = 200f;

	public bool DebugLUTBlending;

	public WeatherParameters Weather;

	public WeatherPreset[] WeatherPresets;

	public WeatherPreset DeepSeaCalmWeather;

	public WeatherPreset DeepSeaWipeWeather;

	public WeatherPreset DeepSeaPortalWeather;

	public ClimateParameters Arid;

	public ClimateParameters Temperate;

	public ClimateParameters Tundra;

	public ClimateParameters Arctic;

	public ClimateParameters Jungle;

	public ClimateParameters DeepSea;

	public float UndergroundFogDensity;

	public Color UndergroundFogColor = Color.black;

	public VolumeCloudsConfig[] DefaultCloudConfigs;

	public VolumeCloudsCirrusConfig[] DefaultCirrusConfigs;

	public VolumeCloudsConfig[] AllCloudConfigs;

	private ConsoleSystem.Command _rainGraceActiveCommand;

	private const long TicksPerHour = 36000000000L;

	public Dictionary<WeatherPresetType, WeatherPreset[]> presetLookup;

	private ClimateParameters[] climateLookup;

	public float WeatherStateBlend { get; set; }

	public uint WeatherSeedPrevious { get; set; }

	public uint WeatherSeedTarget { get; set; }

	public uint WeatherSeedNext { get; set; }

	public long RainGraceStartTicks { get; set; }

	private ConsoleSystem.Command RainGraceActiveCommand
	{
		get
		{
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			return _rainGraceActiveCommand ?? (_rainGraceActiveCommand = ConsoleSystem.Index.Server.Find(StringView.op_Implicit("weather.rain_grace_active")));
		}
	}

	public WeatherPreset WeatherStatePrevious { get; set; }

	public WeatherPreset WeatherStateTarget { get; set; }

	public WeatherPreset WeatherStateNext { get; set; }

	public WeatherPreset DeepSeaWeatherState { get; private set; }

	public WeatherPreset WeatherState { get; set; }

	public WeatherPreset WeatherClampsMin { get; private set; }

	public WeatherPreset WeatherClampsMax { get; private set; }

	public WeatherPreset WeatherOverrides { get; set; }

	public LegacyWeatherState Overrides { get; set; }

	public WeatherPreset ForcedWeather { get; set; }

	public WeatherPreset CurrentWeather
	{
		get
		{
			if (!((Object)(object)ForcedWeather != (Object)null))
			{
				if (!(WeatherStateBlend < 0.5f))
				{
					return WeatherStateTarget;
				}
				return WeatherStatePrevious;
			}
			return ForcedWeather;
		}
	}

	public bool TryGetWeatherForecast(out WeatherPresetType forecastType, out int chance, out float hoursUntil)
	{
		forecastType = WeatherPresetType.Clear;
		chance = 0;
		hoursUntil = 0f;
		if ((Object)(object)CurrentWeather == (Object)null || !TryGetFirstUpcomingWeather(out var seed, out var hoursUntil2))
		{
			return false;
		}
		uint seed2 = GetForecastSeed(GetSeedFromLong(seed));
		if (!((!TryGetNextWeatherChange(out var nextWeather, out hoursUntil)) ? TryMakeUpChange(ref seed2, hoursUntil2, out forecastType, out chance, out hoursUntil) : TryForecastChange(ref seed2, nextWeather.Type, out forecastType, out chance)))
		{
			return false;
		}
		int num = SeedRandom.Range(ref seed2, 0, 3) * SeedRandom.Sign(ref seed2);
		hoursUntil = Mathf.Max(0f, hoursUntil + (float)num);
		return true;
	}

	private bool TryGetFirstUpcomingWeather(out long seed, out float hoursUntil)
	{
		seed = 0L;
		hoursUntil = 0f;
		TOD_Sky instance = TOD_Sky.Instance;
		if (!Object.op_Implicit((Object)(object)instance))
		{
			return false;
		}
		long num = 648000000000L;
		long num2 = instance.Cycle.Ticks / num + World.Seed;
		float num3 = (float)(instance.Cycle.Ticks % num) / 3.6E+10f;
		int num4 = ((num3 < 3f) ? 1 : 2);
		seed = num2 + num4;
		hoursUntil = (float)((num4 - 1) * 18) + 3f - num3;
		return true;
	}

	private bool TryGetNextWeatherChange(out WeatherPreset nextWeather, out float hoursUntil)
	{
		nextWeather = null;
		hoursUntil = 0f;
		if ((Object)(object)ForcedWeather != (Object)null)
		{
			return false;
		}
		WeatherPreset currentWeather = CurrentWeather;
		if ((Object)(object)currentWeather == (Object)null || !TryGetFirstUpcomingWeather(out var seed, out var hoursUntil2))
		{
			return false;
		}
		for (int i = 0; i < 8; i++)
		{
			WeatherPreset weatherPreset = GetWeatherPreset(GetSeedFromLong(seed + i));
			if (weatherPreset.Type != currentWeather.Type)
			{
				nextWeather = weatherPreset;
				hoursUntil = hoursUntil2 + (float)(i * 18);
				return true;
			}
		}
		return false;
	}

	private bool TryForecastChange(ref uint seed, WeatherPresetType nextType, out WeatherPresetType forecastType, out int chance)
	{
		forecastType = WeatherPresetType.Clear;
		chance = 0;
		if (SeedRandom.Value(ref seed) < GetMissedChangeChance())
		{
			return false;
		}
		chance = forecastChances[SeedRandom.Range(ref seed, 0, forecastChances.Length)];
		if (SeedRandom.Range(ref seed, 0, 100) < chance)
		{
			forecastType = nextType;
			return true;
		}
		return TryPickWrongForecastType(ref seed, nextType, out forecastType);
	}

	private bool TryMakeUpChange(ref uint seed, float firstHoursUntil, out WeatherPresetType forecastType, out int chance, out float hoursUntil)
	{
		forecastType = WeatherPresetType.Clear;
		chance = 0;
		hoursUntil = 0f;
		if (SeedRandom.Value(ref seed) >= 0.1f)
		{
			return false;
		}
		chance = forecastChances[0];
		hoursUntil = firstHoursUntil + (float)(SeedRandom.Range(ref seed, 0, 8) * 18);
		return TryPickWrongForecastType(ref seed, CurrentWeather.Type, out forecastType);
	}

	private float GetMissedChangeChance()
	{
		float chanceWeatherLasts = GetChanceWeatherLasts(CurrentWeather.Type);
		if (chanceWeatherLasts >= 1f)
		{
			return 0f;
		}
		return Mathf.Clamp01(chanceWeatherLasts * 0.9f * 0.1f / 0.9f / (1f - chanceWeatherLasts));
	}

	private float GetChanceWeatherLasts(WeatherPresetType currentType)
	{
		float num = 0f;
		WeatherPresetType[] array = weatherTypes;
		foreach (WeatherPresetType type in array)
		{
			num += GetWeatherChance(type);
		}
		if (!(num > 0f))
		{
			return 1f;
		}
		return Mathf.Pow(GetWeatherChance(currentType) / num, 8f);
	}

	private bool TryPickWrongForecastType(ref uint seed, WeatherPresetType comingType, out WeatherPresetType wrongType)
	{
		wrongType = WeatherPresetType.Clear;
		float num = 0f;
		WeatherPresetType[] array = weatherTypes;
		foreach (WeatherPresetType type in array)
		{
			num += GetWrongForecastWeight(type, comingType);
		}
		if (num <= 0f)
		{
			return false;
		}
		float num2 = SeedRandom.Range(ref seed, 0f, num);
		array = weatherTypes;
		foreach (WeatherPresetType weatherPresetType in array)
		{
			float wrongForecastWeight = GetWrongForecastWeight(weatherPresetType, comingType);
			if (!(wrongForecastWeight <= 0f))
			{
				wrongType = weatherPresetType;
				num2 -= wrongForecastWeight;
				if (num2 < 0f)
				{
					break;
				}
			}
		}
		return true;
	}

	private float GetWrongForecastWeight(WeatherPresetType type, WeatherPresetType comingType)
	{
		if (type != comingType && type != CurrentWeather.Type)
		{
			return GetWeatherChance(type);
		}
		return 0f;
	}

	private float GetWeatherChance(WeatherPresetType type)
	{
		if (IsInRainGracePeriod())
		{
			return (type == WeatherPresetType.Clear) ? 1 : 0;
		}
		return type switch
		{
			WeatherPresetType.Clear => Weather.ClearChance, 
			WeatherPresetType.Dust => Weather.DustChance, 
			WeatherPresetType.Fog => Weather.FogChance, 
			WeatherPresetType.Overcast => Weather.OvercastChance, 
			WeatherPresetType.Storm => Weather.StormChance, 
			WeatherPresetType.Rain => Weather.RainChance, 
			_ => 0f, 
		};
	}

	private static uint GetForecastSeed(uint weatherSeed)
	{
		uint result = weatherSeed ^ 0x9E3779B9u;
		SeedRandom.Wanghash(ref result);
		return result;
	}

	protected override void Awake()
	{
		base.Awake();
		WeatherState = ScriptableObject.CreateInstance(typeof(WeatherPreset)) as WeatherPreset;
		WeatherClampsMin = ScriptableObject.CreateInstance(typeof(WeatherPreset)) as WeatherPreset;
		WeatherClampsMax = ScriptableObject.CreateInstance(typeof(WeatherPreset)) as WeatherPreset;
		WeatherOverrides = ScriptableObject.CreateInstance(typeof(WeatherPreset)) as WeatherPreset;
		WeatherState = ScriptableObject.CreateInstance(typeof(WeatherPreset)) as WeatherPreset;
		DeepSeaWeatherState = ScriptableObject.CreateInstance(typeof(WeatherPreset)) as WeatherPreset;
		WeatherState.Reset();
		DeepSeaWeatherState.Reset();
		WeatherClampsMin.Reset();
		WeatherClampsMax.Reset();
		WeatherOverrides.Reset();
		Overrides = new LegacyWeatherState(WeatherOverrides);
	}

	protected override void OnDestroy()
	{
		if (!Application.isQuitting)
		{
			base.OnDestroy();
			if ((Object)(object)WeatherState != (Object)null)
			{
				Object.Destroy((Object)(object)WeatherState);
			}
			if ((Object)(object)WeatherClampsMin != (Object)null)
			{
				Object.Destroy((Object)(object)WeatherClampsMin);
			}
			if ((Object)(object)WeatherClampsMax != (Object)null)
			{
				Object.Destroy((Object)(object)WeatherClampsMax);
			}
			if ((Object)(object)WeatherOverrides != (Object)null)
			{
				Object.Destroy((Object)(object)WeatherOverrides);
			}
		}
	}

	private void GetPresetVCloudConfigs(WeatherPreset preset, uint seed, out VolumeCloudsConfig cfg, out VolumeCloudsCirrusConfig cfgCirrus, out VolumeCloudsRadialWeatherLayerConfig cfgStorm)
	{
		if (preset.VolumeCloudsConfigs != null && preset.VolumeCloudsConfigs.Length != 0)
		{
			cfg = preset.VolumeCloudsConfigs[SeedRandom.Range(seed, 0, preset.VolumeCloudsConfigs.Length)];
		}
		else if (DefaultCloudConfigs.Length == 0)
		{
			Debug.LogError((object)"Current weather profile has no cloud config, and default cloud config list is empty!  This shouldn't be so");
			cfg = null;
		}
		else
		{
			cfg = DefaultCloudConfigs[SeedRandom.Range(seed, 0, DefaultCloudConfigs.Length)];
		}
		if (preset.VolumeCloudsCirrusConfigs != null && preset.VolumeCloudsCirrusConfigs.Length != 0)
		{
			cfgCirrus = preset.VolumeCloudsCirrusConfigs[SeedRandom.Range(seed, 0, preset.VolumeCloudsCirrusConfigs.Length)];
		}
		else if (DefaultCirrusConfigs.Length == 0)
		{
			Debug.LogError((object)"Current weather profile has no cirrus cloud config, and default cirrus cloud config list is empty!  This shouldn't be so");
			cfgCirrus = null;
		}
		else
		{
			cfgCirrus = DefaultCirrusConfigs[SeedRandom.Range(seed, 0, DefaultCirrusConfigs.Length)];
		}
		if (preset.VolumeCloudsStormLayers != null && preset.VolumeCloudsStormLayers.Length != 0)
		{
			cfgStorm = preset.VolumeCloudsStormLayers[SeedRandom.Range(seed, 0, preset.VolumeCloudsStormLayers.Length)];
		}
		else
		{
			cfgStorm = null;
		}
	}

	public void Update()
	{
		if (!Application.isReceiving && !Application.isLoading && Object.op_Implicit((Object)(object)TOD_Sky.Instance))
		{
			TOD_Sky instance = TOD_Sky.Instance;
			float num = 0f;
			long ticks = instance.Cycle.Ticks;
			long num2 = 648000000000L;
			long num3 = 216000000000L;
			long num4 = ticks / num2 + World.Seed;
			WeatherStateBlend = Mathf.InverseLerp(0f, (float)num3, (float)(ticks % num2));
			uint seed = (WeatherSeedPrevious = GetSeedFromLong(num4));
			WeatherStatePrevious = GetWeatherPreset(seed);
			seed = (WeatherSeedTarget = GetSeedFromLong(num4 + 1));
			WeatherStateTarget = GetWeatherPreset(seed);
			seed = (WeatherSeedNext = GetSeedFromLong(num4 + 2));
			WeatherStateNext = GetWeatherPreset(seed);
			WeatherState.Fade(WeatherStatePrevious, WeatherStateTarget, WeatherStateBlend);
			WeatherState.Override(WeatherOverrides);
			DeepSeaManager serverInstance = PointEntity<DeepSeaManager>.ServerInstance;
			if ((Object)(object)serverInstance != (Object)null)
			{
				num = serverInstance.GetWipeWeatherLerp();
				DeepSeaWeatherState.Fade(DeepSeaCalmWeather, DeepSeaWipeWeather, num);
			}
		}
	}

	private static bool Initialized()
	{
		if (!Object.op_Implicit((Object)(object)SingletonComponent<Climate>.Instance))
		{
			return false;
		}
		if (!Object.op_Implicit((Object)(object)SingletonComponent<Climate>.Instance.WeatherStatePrevious))
		{
			return false;
		}
		if (!Object.op_Implicit((Object)(object)SingletonComponent<Climate>.Instance.WeatherStateTarget))
		{
			return false;
		}
		if (!Object.op_Implicit((Object)(object)SingletonComponent<Climate>.Instance.WeatherStateNext))
		{
			return false;
		}
		if (!Object.op_Implicit((Object)(object)SingletonComponent<Climate>.Instance.WeatherState))
		{
			return false;
		}
		if (!Object.op_Implicit((Object)(object)SingletonComponent<Climate>.Instance.WeatherClampsMin))
		{
			return false;
		}
		if (!Object.op_Implicit((Object)(object)SingletonComponent<Climate>.Instance.WeatherOverrides))
		{
			return false;
		}
		return true;
	}

	public static float GetClouds(Vector3 position)
	{
		if (!Initialized())
		{
			return 0f;
		}
		return SingletonComponent<Climate>.Instance.WeatherState.Clouds.Coverage;
	}

	public static float GetFog(Vector3 position)
	{
		if (!Initialized())
		{
			return 0f;
		}
		return SingletonComponent<Climate>.Instance.WeatherState.Atmosphere.Fogginess;
	}

	public static float GetWind(Vector3 position)
	{
		if (!Initialized())
		{
			return 0f;
		}
		return SingletonComponent<Climate>.Instance.WeatherState.Wind;
	}

	public static float GetThunder(Vector3 position)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		if (!Initialized())
		{
			return 0f;
		}
		if (DeepSeaManager.IsInsideDeepSea(position))
		{
			return SingletonComponent<Climate>.Instance.DeepSeaWeatherState.Thunder;
		}
		float thunder = SingletonComponent<Climate>.Instance.WeatherOverrides.Thunder;
		if (thunder >= 0f)
		{
			return thunder;
		}
		float thunder2 = SingletonComponent<Climate>.Instance.WeatherState.Thunder;
		float thunder3 = SingletonComponent<Climate>.Instance.WeatherStatePrevious.Thunder;
		float thunder4 = SingletonComponent<Climate>.Instance.WeatherStateTarget.Thunder;
		if (thunder3 > 0f && thunder2 > 0.5f * thunder3)
		{
			return thunder2;
		}
		if (thunder4 > 0f && thunder2 > 0.5f * thunder4)
		{
			return thunder2;
		}
		return 0f;
	}

	public static float GetRainbow(Vector3 position)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		if (!Initialized())
		{
			return 0f;
		}
		TOD_Sky instance = TOD_Sky.Instance;
		if (!Object.op_Implicit((Object)(object)instance) || !instance.IsDay || instance.LerpValue < 1f)
		{
			return 0f;
		}
		if (GetFog(position) > 0.25f)
		{
			return 0f;
		}
		float num = (Object.op_Implicit((Object)(object)TerrainMeta.BiomeMap) ? TerrainMeta.BiomeMap.GetBiome(position, 3) : 0f);
		if (num <= 0f)
		{
			return 0f;
		}
		float rainbow = SingletonComponent<Climate>.Instance.WeatherOverrides.Rainbow;
		if (rainbow >= 0f)
		{
			return rainbow * num;
		}
		if (SingletonComponent<Climate>.Instance.WeatherState.Rainbow <= 0f)
		{
			return 0f;
		}
		if (SingletonComponent<Climate>.Instance.WeatherStateTarget.Rainbow > 0f)
		{
			return 0f;
		}
		float rainbow2 = SingletonComponent<Climate>.Instance.WeatherStatePrevious.Rainbow;
		float num2 = SeedRandom.Value(SingletonComponent<Climate>.Instance.WeatherSeedPrevious);
		if (rainbow2 < num2)
		{
			return 0f;
		}
		return num;
	}

	public static float GetAurora(Vector3 position)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		if (!Initialized())
		{
			return 0f;
		}
		TOD_Sky instance = TOD_Sky.Instance;
		if (!Object.op_Implicit((Object)(object)instance) || !instance.IsNight || instance.LerpValue > 0f)
		{
			return 0f;
		}
		if (GetClouds(position) > 0.1f)
		{
			return 0f;
		}
		if (GetFog(position) > 0.1f)
		{
			return 0f;
		}
		if (!Object.op_Implicit((Object)(object)TerrainMeta.BiomeMap))
		{
			return 0f;
		}
		return TerrainMeta.BiomeMap.GetBiome(position, 8);
	}

	public static float GetRain(Vector3 position)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		if (!Initialized())
		{
			return 0f;
		}
		if (UsesDeepSeaPortalWeather(position))
		{
			return SingletonComponent<Climate>.Instance.WeatherState.Rain;
		}
		float num = (Object.op_Implicit((Object)(object)TerrainMeta.BiomeMap) ? TerrainMeta.BiomeMap.GetBiome(position, 1) : 0f);
		float num2 = (Object.op_Implicit((Object)(object)TerrainMeta.BiomeMap) ? TerrainMeta.BiomeMap.GetBiome(position, 8) : 0f);
		return SingletonComponent<Climate>.Instance.WeatherState.Rain * Mathf.Lerp(1f, 0.5f, num) * (1f - num2);
	}

	private static bool UsesDeepSeaPortalWeather(Vector3 position)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		if (!DeepSeaManager.IsInsidePortal(position, DeepSeaPortal.PortalModeEnum.Entrance))
		{
			return DeepSeaManager.IsInsidePortal(position, DeepSeaPortal.PortalModeEnum.Exit);
		}
		return true;
	}

	public static float GetSnow(Vector3 position)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		if (!Initialized())
		{
			return 0f;
		}
		float num = (Object.op_Implicit((Object)(object)TerrainMeta.BiomeMap) ? TerrainMeta.BiomeMap.GetBiome(position, 8) : 0f);
		if (num != 0f && DeepSeaManager.IsInsidePortal(position, DeepSeaPortal.PortalModeEnum.Entrance))
		{
			return 0f;
		}
		return SingletonComponent<Climate>.Instance.WeatherState.Rain * num;
	}

	public static float GetTemperature(Vector3 position)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		if (!Initialized())
		{
			return 15f;
		}
		TOD_Sky instance = TOD_Sky.Instance;
		if (!Object.op_Implicit((Object)(object)instance))
		{
			return 15f;
		}
		float num = SingletonComponent<Climate>.Instance.FindBlendParameters(position, out var src, out var dst);
		if (src == null || dst == null)
		{
			return 15f;
		}
		float hour = instance.Cycle.Hour;
		float num2 = src.Temperature.Evaluate(hour);
		float num3 = dst.Temperature.Evaluate(hour);
		return Mathf.Lerp(num2, num3, num);
	}

	private uint GetSeedFromLong(long val)
	{
		uint result = (uint)((val % uint.MaxValue + uint.MaxValue) % uint.MaxValue);
		SeedRandom.Wanghash(ref result);
		SeedRandom.Wanghash(ref result);
		SeedRandom.Wanghash(ref result);
		return result;
	}

	private WeatherPreset GetWeatherPreset(uint seed)
	{
		if (IsInRainGracePeriod())
		{
			return GetWeatherPreset(seed, WeatherPresetType.Clear);
		}
		float num = Weather.ClearChance + Weather.DustChance + Weather.FogChance + Weather.OvercastChance + Weather.StormChance + Weather.RainChance;
		float num2 = SeedRandom.Range(ref seed, 0f, num);
		if (num2 < Weather.RainChance)
		{
			return GetWeatherPreset(seed, WeatherPresetType.Rain);
		}
		if (num2 < Weather.RainChance + Weather.StormChance)
		{
			return GetWeatherPreset(seed, WeatherPresetType.Storm);
		}
		if (num2 < Weather.RainChance + Weather.StormChance + Weather.OvercastChance)
		{
			return GetWeatherPreset(seed, WeatherPresetType.Overcast);
		}
		if (num2 < Weather.RainChance + Weather.StormChance + Weather.OvercastChance + Weather.FogChance)
		{
			return GetWeatherPreset(seed, WeatherPresetType.Fog);
		}
		if (num2 < Weather.RainChance + Weather.StormChance + Weather.OvercastChance + Weather.FogChance + Weather.DustChance)
		{
			return GetWeatherPreset(seed, WeatherPresetType.Dust);
		}
		return GetWeatherPreset(seed, WeatherPresetType.Clear);
	}

	private bool IsInRainGracePeriod()
	{
		return ConVar.Weather.rain_grace_active;
	}

	public void InitRainGracePeriod()
	{
		if (!(ConVar.Weather.rain_grace_period <= 0f) && Object.op_Implicit((Object)(object)TOD_Sky.Instance))
		{
			RainGraceStartTicks = TOD_Sky.Instance.Cycle.Ticks;
			StartRainGraceCheck();
			RainGraceActiveCommand?.Set(val: true);
		}
	}

	public void RestoreRainGracePeriod()
	{
		float rain_grace_period = ConVar.Weather.rain_grace_period;
		if (!(rain_grace_period <= 0f) && Object.op_Implicit((Object)(object)TOD_Sky.Instance) && RainGraceStartTicks > 0 && !((float)(TOD_Sky.Instance.Cycle.Ticks - RainGraceStartTicks) / 3.6E+10f >= rain_grace_period))
		{
			StartRainGraceCheck();
			RainGraceActiveCommand?.Set(val: true);
		}
	}

	private void StartRainGraceCheck()
	{
		SingletonComponent<InvokeHandler>.Instance.CancelInvoke(CheckRainGracePeriod);
		SingletonComponent<InvokeHandler>.Instance.InvokeRepeating(CheckRainGracePeriod, 10f, 10f);
	}

	private void CheckRainGracePeriod()
	{
		if (!Object.op_Implicit((Object)(object)TOD_Sky.Instance) || RainGraceStartTicks <= 0)
		{
			EndRainGracePeriod();
		}
		else if ((float)(TOD_Sky.Instance.Cycle.Ticks - RainGraceStartTicks) / 3.6E+10f >= ConVar.Weather.rain_grace_period)
		{
			EndRainGracePeriod();
		}
	}

	private void EndRainGracePeriod()
	{
		SingletonComponent<InvokeHandler>.Instance.CancelInvoke(CheckRainGracePeriod);
		RainGraceActiveCommand?.Set(val: false);
	}

	private WeatherPreset GetWeatherPreset(uint seed, WeatherPresetType type)
	{
		if (presetLookup == null)
		{
			presetLookup = new Dictionary<WeatherPresetType, WeatherPreset[]>();
		}
		if (!presetLookup.TryGetValue(type, out var value))
		{
			presetLookup.Add(type, value = CacheWeatherPresets(type));
		}
		return ArrayEx.GetRandom(value, ref seed);
	}

	public WeatherPreset[] CacheWeatherPresets(WeatherPresetType type)
	{
		return WeatherPresets.Where((WeatherPreset x) => x.Type == type).ToArray();
	}

	private float FindBlendParameters(Vector3 pos, out ClimateParameters src, out ClimateParameters dst)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		if (DeepSeaManager.IsInsideDeepSea(pos))
		{
			src = DeepSea;
			dst = DeepSea;
			return 1f;
		}
		if (climateLookup == null)
		{
			climateLookup = new ClimateParameters[5] { Arid, Temperate, Tundra, Arctic, Jungle };
		}
		if ((Object)(object)TerrainMeta.BiomeMap == (Object)null)
		{
			src = Temperate;
			dst = Temperate;
			return 0.5f;
		}
		int biomeMaxType = TerrainMeta.BiomeMap.GetBiomeMaxType(pos);
		int biomeMaxType2 = TerrainMeta.BiomeMap.GetBiomeMaxType(pos, ~biomeMaxType);
		src = climateLookup[TerrainBiome.TypeToIndex(biomeMaxType)];
		dst = climateLookup[TerrainBiome.TypeToIndex(biomeMaxType2)];
		return TerrainMeta.BiomeMap.GetBiome(pos, biomeMaxType2);
	}

	public Climate()
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
	}
}
