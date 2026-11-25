using System.IO;
using System.Runtime.Loader;

var dir=Environment.GetEnvironmentVariable("YMM4_DIR") ?? throw new InvalidOperationException("Set YMM4_DIR");
AssemblyLoadContext.Default.Resolving += (_, name) => { var path=Path.Combine(dir,name.Name+".dll"); return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null; };
PersistenceInventory.Run(); var jsonProbe=PublicJsonProbe.Run(); var config=ConfigurationTests.Run(); var first=Tests.Run(); var second=AnimationTests.Run(); var third=ContractTests.Run(); var advanced=AdvancedLayoutTests.Run(); var acceptance=AcceptanceFixtureTests.Run(); return acceptance == 0 && advanced == 0 && jsonProbe == 0 && config == 0 && first == 0 && second == 0 && third == 0 ? 0 : 1;
