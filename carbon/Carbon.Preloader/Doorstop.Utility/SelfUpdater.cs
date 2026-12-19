using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Carbon.Core;
using Carbon.Extensions;
using Mono.Cecil;
using Newtonsoft.Json;

namespace Doorstop.Utility;

public static class SelfUpdater
{
	private enum OsType
	{
		Windows,
		Linux
	}

	private enum ReleaseType
	{
		Edge,
		Experimental,
		RustRelease,
		RustStaging,
		RustAux01,
		RustAux02,
		RustAux03,
		RustAux04,
		Production
	}

	private const string Repository = "CarbonCommunity/Carbon";

	private const string CarbonVersionsEndpoint = "https://api.carbonmod.gg/releases";

	private const int ConnectTimeout = 10;

	private const int VersionsMaxTime = 20;

	private const int GithubVersionMaxTime = 10;

	private const int PatchMaxTime = 300;

	private static OsType Platform;

	private static ReleaseType Release;

	private static string Target;

	private static string Flavor;

	private static bool IsMinimal;

	private static string BuildTag;

	private static Version LocalCarbonProtocol;

	private static Version LocalRustProtocol;

	private const string TagSuffix = "";

	private static readonly string[] Files = new string[2] { "carbon/managed", "carbon/native" };

	private const string PendingSuffix = ".update-new";

	private const string ReplacedSuffix = ".update-old";

	private static string Tag => BuildTag ?? DefaultTag;

	private static string DefaultTag => Release switch
	{
		ReleaseType.Edge => "edge_build", 
		ReleaseType.Experimental => "experimental_build", 
		ReleaseType.RustRelease => "rustbeta_release_build", 
		ReleaseType.RustStaging => "rustbeta_staging_build", 
		ReleaseType.RustAux01 => "rustbeta_aux01_build", 
		ReleaseType.RustAux02 => "rustbeta_aux02_build", 
		ReleaseType.RustAux03 => "rustbeta_aux03_build", 
		ReleaseType.RustAux04 => "rustbeta_aux04_build", 
		ReleaseType.Production => "production_build", 
		_ => throw new ArgumentOutOfRangeException(), 
	};

	private static string File => Platform switch
	{
		OsType.Windows => "Carbon.Windows." + Target + Flavor + ".zip", 
		OsType.Linux => "Carbon.Linux." + Target + Flavor + ".tar.gz", 
		_ => throw new ArgumentOutOfRangeException(), 
	};

	private static string LocalProtocolFile => Path.Combine(Defines.GetRootFolder(), ".protocol");

	private static string CurlTimeouts(int maxTime)
	{
		return $"--connect-timeout {10} --max-time {maxTime}";
	}

	internal static void Init()
	{
		CleanupReplacedFiles();
		OsType platform = ((!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) ? OsType.Linux : OsType.Windows);
		Platform = platform;
		Release = ReleaseType.Production;
		IsMinimal = false;
		Target = (IsMinimal ? "Minimal" : "Release");
		Flavor = string.Empty;
		BuildTag = typeof(SelfUpdater).Assembly.GetCustomAttributes(typeof(AssemblyMetadataAttribute), inherit: false).Cast<AssemblyMetadataAttribute>().FirstOrDefault((AssemblyMetadataAttribute x) => x.Key == "CarbonTag" && !string.IsNullOrEmpty(x.Value))?.Value;
		if (System.IO.File.Exists(LocalProtocolFile))
		{
			string[] array = System.IO.File.ReadAllLines(LocalProtocolFile);
			if (array.Length >= 1 && Version.TryParse(array[0], out Version result))
			{
				LocalRustProtocol = result;
			}
			if (array.Length >= 2 && Version.TryParse(array[1], out Version result2))
			{
				LocalCarbonProtocol = result2;
			}
		}
	}

	internal static void Execute()
	{
		string versionOverride = GetVersionOverride();
		bool flag = !string.IsNullOrEmpty(versionOverride);
		Versions.VersionValue versionValue = (flag ? null : GetPublishedVersion());
		if (!flag && versionValue == null)
		{
			Logger.Log(" No published Carbon version found for tag '" + Tag + "', skipping self-update.");
			return;
		}
		if (!flag && versionValue.Version.Equals(Versions.CurrentVersion))
		{
			Logger.Log(string.Format(" Carbon {0} is up to date, no self-updating necessary. Running {1} build [{2}] on tag '{3}'.", new object[4]
			{
				Target,
				Release,
				Versions.CurrentVersion,
				Tag
			}));
			return;
		}
		string currentRustProtocol = string.Empty;
		if (!flag && !HasValidLocalProtocol(versionValue, out currentRustProtocol))
		{
			Logger.Log(" Skipped self-updating since the pending Carbon update has changed its protocol. Update the Rust server to self-update!");
			return;
		}
		string text = versionOverride ?? GithubReleaseUrl(File);
		if (flag)
		{
			Logger.Log(string.Format(" Carbon version override detected and now self-updating - {0} [{1}] on {2} [{3}]", new object[4] { Release, Tag, Platform, text }));
		}
		else
		{
			Logger.Log(string.Format(" Carbon {0} is out of date and now self-updating - {1} [{2}] on {3} [{4} -> {5}]", new object[6]
			{
				Target,
				Release,
				Tag,
				Platform,
				Versions.CurrentVersion,
				versionValue.Version
			}));
		}
		if (!OsEx.ExecuteProcess("curl", "-s " + CurlTimeouts(300) + " -H \"Cache-Control: no-store, no-cache, must-revalidate, max-age=0\" -H \"Pragma: no-cache\" -fSL -o \"" + Path.Combine(Defines.GetTempFolder(), "patch.zip") + "\" \"" + text + "\""))
		{
			Logger.Error("Failed downloading Carbon update from '" + text + "', skipping self-update.");
			return;
		}
		if (!flag)
		{
			WriteLocalProtocol(currentRustProtocol, versionValue.Protocol);
		}
		int num = 0;
		try
		{
			string archiveFileName = Path.Combine(Defines.GetTempFolder(), "patch.zip");
			Console.Write(" Updating Carbon... ");
			using ZipArchive zipArchive = ZipFile.OpenRead(archiveFileName);
			foreach (ZipArchiveEntry entry in zipArchive.Entries)
			{
				if (!string.IsNullOrEmpty(entry.Name) && Files.Any((string x) => entry.FullName.Contains(x)) && UpdateFile(entry.FullName, entry.Length, entry.Open))
				{
					num++;
				}
			}
			Console.WriteLine(string.Empty);
		}
		catch (Exception ex)
		{
			Logger.Error($"Error while updating 'Carbon [{Platform}]'", ex);
		}
		if (flag)
		{
			Logger.Log($" Carbon finished self-updating the custom version override with {num:n0} files. You're now running the latest build.");
		}
		else
		{
			Logger.Log($" Carbon {Target} finished self-updating {num:n0} files. You're now running the latest {Release} build.");
		}
	}

	private static bool UpdateFile(string entryName, long size, Func<Stream> open)
	{
		string text = entryName.Replace("carbon/", string.Empty).Replace("carbon\\", string.Empty);
		string rootFolder = Defines.GetRootFolder();
		try
		{
			using Stream content = open();
			ReplaceFile(Path.Combine(rootFolder, text), content);
			Console.Write(Environment.NewLine + " - " + text + " (" + size.Format().ToUpper() + ")");
			return true;
		}
		catch (Exception ex)
		{
			Console.Write(Environment.NewLine + " Failed updating '" + text + "', skipping (" + ex.Message + ")");
			return false;
		}
	}

	internal static void ReplaceFile(string destination, Stream content)
	{
		string text = destination + ".update-new";
		string text2 = destination + ".update-old";
		Directory.CreateDirectory(Path.GetDirectoryName(destination));
		using (FileStream destination2 = new FileStream(text, FileMode.Create, FileAccess.Write, FileShare.None))
		{
			content.CopyTo(destination2);
		}
		if (!System.IO.File.Exists(destination))
		{
			System.IO.File.Move(text, destination);
			return;
		}
		System.IO.File.Delete(text2);
		System.IO.File.Move(destination, text2);
		try
		{
			System.IO.File.Move(text, destination);
		}
		catch
		{
			System.IO.File.Move(text2, destination);
			throw;
		}
		TryDelete(text2);
	}

	private static void CleanupReplacedFiles()
	{
		string[] source = new string[2]
		{
			Path.Combine(Defines.GetRootFolder(), "managed"),
			Path.Combine(Defines.GetRootFolder(), "native")
		};
		foreach (string item in source.Where(Directory.Exists))
		{
			string[] files = Directory.GetFiles(item, "*.update-*", SearchOption.AllDirectories);
			foreach (string text in files)
			{
				if (text.EndsWith(".update-new") || text.EndsWith(".update-old"))
				{
					TryDelete(text);
				}
			}
		}
	}

	private static void TryDelete(string file)
	{
		try
		{
			System.IO.File.Delete(file);
		}
		catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
		{
		}
	}

	internal static bool HasValidLocalProtocol(Versions.VersionValue version, out string currentRustProtocol)
	{
		using MemoryStream memoryStream = new MemoryStream(System.IO.File.ReadAllBytes(Path.Combine(Defines.GetRustManagedFolder(), "Rust.Global.dll")));
		AssemblyDefinition val = AssemblyDefinition.ReadAssembly((Stream)memoryStream);
		TypeDefinition type = val.MainModule.GetType("Rust.Protocol");
		object constant = ((IEnumerable<FieldDefinition>)type.Fields).FirstOrDefault((FieldDefinition x) => ((MemberReference)x).Name == "network").Constant;
		object constant2 = ((IEnumerable<FieldDefinition>)type.Fields).FirstOrDefault((FieldDefinition x) => ((MemberReference)x).Name == "save").Constant;
		object constant3 = ((IEnumerable<FieldDefinition>)type.Fields).FirstOrDefault((FieldDefinition x) => ((MemberReference)x).Name == "report").Constant;
		currentRustProtocol = $"{constant}.{constant2}.{constant3}";
		Version version2 = Version.Parse(currentRustProtocol);
		val.Dispose();
		val = null;
		if (LocalCarbonProtocol == null || LocalRustProtocol == null)
		{
			Version buildProtocol = GetBuildProtocol();
			if ((object)buildProtocol != null)
			{
				LocalRustProtocol = version2;
				LocalCarbonProtocol = buildProtocol;
				WriteLocalProtocol(currentRustProtocol, buildProtocol.ToString());
			}
		}
		if (LocalCarbonProtocol == null || LocalRustProtocol == null)
		{
			return true;
		}
		if (!Version.TryParse(version.Protocol, out Version result))
		{
			return true;
		}
		if (LocalCarbonProtocol.Revision < result.Revision)
		{
			return true;
		}
		if (LocalRustProtocol != version2)
		{
			return true;
		}
		if (LocalCarbonProtocol == result)
		{
			return true;
		}
		return false;
	}

	internal static Version GetBuildProtocol()
	{
		string input = typeof(SelfUpdater).Assembly.GetCustomAttributes(typeof(AssemblyFileVersionAttribute), inherit: false).Cast<AssemblyFileVersionAttribute>().FirstOrDefault()?.Version;
		if (!Version.TryParse(input, out Version result))
		{
			return null;
		}
		return result;
	}

	internal static void WriteLocalProtocol(string rustProtocol, string carbonProtocol)
	{
		System.IO.File.WriteAllText(LocalProtocolFile, rustProtocol + "\n" + carbonProtocol);
	}

	internal static bool GetCarbonVersions()
	{
		string text = Path.Combine(Defines.GetTempFolder(), "versions.json");
		if (!OsEx.ExecuteProcess("curl", "-s " + CurlTimeouts(20) + " -H \"Cache-Control: no-store, no-cache, must-revalidate, max-age=0\" -H \"Pragma: no-cache\" -fSL -o \"" + text + "\" \"https://api.carbonmod.gg/releases\""))
		{
			Logger.Log(" Unable to fetch Carbon versions from 'https://api.carbonmod.gg/releases'.");
			return false;
		}
		return Versions.Init(System.IO.File.ReadAllText(text));
	}

	internal static Versions.VersionValue GetPublishedVersion()
	{
		Versions.VersionValue version = Versions.GetVersion(Tag);
		if (!string.IsNullOrEmpty(version?.Version))
		{
			return version;
		}
		return GetGithubVersion();
	}

	internal static Versions.VersionValue GetGithubVersion()
	{
		string text = Path.Combine(Defines.GetTempFolder(), "version.info");
		string text2 = GithubReleaseUrl($"Carbon.{Platform}.{Target}.info");
		Logger.Log(" Carbon's API has no version for tag '" + Tag + "', checking GitHub..");
		if (!OsEx.ExecuteProcess("curl", "-s " + CurlTimeouts(10) + " -fSL -o \"" + text + "\" \"" + text2 + "\""))
		{
			return null;
		}
		try
		{
			Versions.VersionValue versionValue = JsonConvert.DeserializeObject<Versions.VersionValue>(System.IO.File.ReadAllText(text));
			return string.IsNullOrEmpty(versionValue?.Version) ? null : versionValue;
		}
		catch (Exception ex)
		{
			Logger.Error(" Failed reading the Carbon version from '" + text2 + "'", ex);
			return null;
		}
	}

	internal static string GithubReleaseUrl(string file)
	{
		return "https://github.com/CarbonCommunity/Carbon/releases/download/" + Tag + "/" + file;
	}

	internal static string GetVersionOverride()
	{
		string path = Path.Combine(Defines.GetTempFolder(), "versionoverride.txt");
		if (System.IO.File.Exists(path))
		{
			string result = System.IO.File.ReadAllText(path);
			System.IO.File.Delete(path);
			return result;
		}
		if (!string.IsNullOrEmpty(Config.Singleton.SelfUpdating.RedirectUri))
		{
			return Config.Singleton.SelfUpdating.RedirectUri;
		}
		return null;
	}
}
