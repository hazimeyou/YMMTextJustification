# R13-A 依存棚卸し

ShapePrototype: net10.0-windows、UseWPF、PackageReference/ProjectReferenceなし、Prototype/Justification.csをsource link。SDK参照7件はPrivate=false。NuGet `dotnet list ... package --include-transitive` は対象frameworkでpackageなし。これはSDK DLL参照・.NET/WPF・SDK DLLの推移的依存がないという意味ではない。

PE assembly direct refs: YukkuriMovieMaker.Plugin 1.0.0.0、Vortice.Direct2D1 2.1.8.0、Vortice.Mathematics 1.4.0.0、SharpGen.Runtime 2.0.0.0、System.Runtime/Collections/Linq/Numerics/Annotations 10.0.0.0。csprojにある Controls、Vortice.DirectX、SharpGen.Runtime.COM は明示build参照だがPE direct AssemblyRefには出ない。sdk-versions.logとreferences.logにversion/token、transitive-references.logに7 SDK DLLの1段階参照を記録。PluginからNewtonsoft.Json、Vortice.DXGI等も参照されるが、全推移closureや実行時遅延load/nativeを完全には確認していない。

Vortice/SharpGenは参照環境のYMM4 Liteフォルダーに存在する。hostが全バージョンで提供しロードする保証はUNKNOWN。test WARPでSDK resolverを使って実行したことはhost提供契約の証明ではない。fontは同梱せずOS環境依存、実フォールバックface未確認。
