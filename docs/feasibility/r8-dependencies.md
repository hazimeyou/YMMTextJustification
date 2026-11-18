# 依存関係

直接 managed 参照は contract-and-references.log。ShapePrototype 1.0.0.0 は YukkuriMovieMaker.Plugin 1.0.0.0、Vortice.Direct2D1 2.1.8.0、Vortice.Mathematics 1.4.0.0、SharpGen.Runtime 2.0.0.0、System.Runtime / Collections / Linq / ComponentModel.Annotations / Numerics 10.0.0.0 を直接参照。プロジェクトは更に YukkuriMovieMaker.Controls、Vortice.DirectX、SharpGen.Runtime.COM を build reference として指定するが直接参照リストではない。これらと依存の推移的 closure、Windows Desktop runtime、Windows Direct2D/DirectWrite は host/runtime による提供が前提で、isolated YMM4 での実際の解決は UNVERIFIED。

第三者・YMM4 DLL は同梱しない。SDK DLL はローカル YMM4 から参照し system DLL をコピーしない。NuGet PackageReference は project にない。native/推移依存の網羅、YMM4 と各第三者の再配布条件、試作独自コードの配布ライセンスは未確認。よって配布承認ではなく PRIVATE TEST BUILD。正式配布前に権利と依存を確認する。
