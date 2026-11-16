# R13-A3 ライセンスと依存の判断記録

Communityの[固定版 LICENSE](https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/blob/a6462c30568f333e16b770a4b56551fa3b294129/LICENSE.txt)は LGPL-3.0。適用対象・利用形態に応じ表示、ライセンス本文、対応ソース、改変、利用者によるライブラリ置換/再リンク等の義務の検討が必要。LGPLは有償頒布を一律禁止しない。NOTICEのみで全義務を満たすとは判断しない。現状は類似部分の法的帰属と結合形態を確定できず LEGAL_REVIEW_REQUIRED。プラグイン全体に自動適用すると断定しない。

本体ライセンスは未決定（権利者・ユーザー判断）。[YMM4公式](https://manjubox.net/ymm4/)は本体使用状況によるライセンスに言及するが、有償plugin配布、SDK DLLの再配布、公式sample流用条件を確定できない。権利者に問うべき項目: API使用と有償配布、SDK binary再配布、samples利用と表示義務、対象バージョン。問い合わせは送信しない。

[Vortice upstream](https://github.com/amerkoleci/Vortice.Windows/blob/main/LICENSE)と[SharpGen upstream](https://github.com/SharpGenTools/SharpGenTools/blob/master/LICENSE.txt)はMIT。特定DLLへの対応と著作権表示、NOTICE義務は配布物と版を特定後に確認。YMM4提供DLL・推移依存・runtime/nativeの供給契約は未確認。SDK7ファイルのAssemblyVersion/FileVersion/token/SHA256は run の sdk-dlls.log、R13-Aの docs/release/r13a-dependency-inventory.md を参照。NuGet版と同一視しない。font/画像なし。配布ライセンス未承認、正式頒布禁止。
