# R13-A ライセンス監査

| 対象 | 根拠・判定 |
|---|---|
| 本プラグイン | repositoryにLICENSEなし。著作権者・license・販売許可の確定はユーザー判断、UNKNOWN |
| YMM4 SDK/本体 | 配布再同梱条件・利用契約は未特定。DLL同梱なし、商用プラグイン配布許可はUNKNOWN |
| Community NumberText | 参考元のCommunity repositoryはLGPL-3.0: https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/blob/master/LICENSE.txt 。参考/流用の由来比較は未完、適用義務は法的判断が必要 |
| Vortice.Windows upstream | https://github.com/amerkoleci/Vortice.Windows/blob/main/LICENSE はMIT。参照DLLはYMM同梱2.1.8 betaでfork/該当版・配布物への適用を要確認。MIT該当なら著作権/許諾表示条件を確認 |
| SharpGenTools upstream | https://github.com/SharpGenTools/SharpGenTools/blob/master/LICENSE.txt はMIT。参照した具体binaryの由来/版は要確認 |
| .NET/WPF/Windows | SDK/Windows provided、別契約を要確認。runtime再配布なし |
| font/画像 | 同梱なし。Yu Gothic/Arialは実行環境依存、font配布権未判断 |

https://manjubox.net/ymm4/faq/etc/free/ はYMM4Lite本体の利用と通常YMM4/AquesTalkの条件を区別する。これは本プラグインの販売・SDK再配布許可を意味しない。NOTICE/ソース公開/改変時の義務は、コード由来と実配布物を確定してから個別に確認。内部NOTICEは確認未了を示すだけで、正式license本文ではない。法的結論・営利配布可否は未確定。
