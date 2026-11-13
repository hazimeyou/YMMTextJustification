# 保存先調査

本番インストールの user 以下に backup/cache/log/plugin/project/resources/setting/temp が存在し、直下は reparse point ではない。公式文書は [user の設定保護](https://manjubox.net/ymm4/faq/startup_trouble/manualupdate/) と [user/plugin への DLL 配置](https://manjubox.net/ymm4/faq/plugin/how_to_use/) を説明する。設定の入力で保存先を変更可能という[リリース記録](https://manjubox.net/ymm4/release/4.32.0.0/)もある。

読み取りで LOCALAPPDATA/YukkuriMovieMaker/v4 と Documents/YMM4/Recording の存在を確認。APPDATA/YukkuriMovieMaker と PROGRAMDATA/YukkuriMovieMaker はその候補名では存在しなかった。HKCU/HKLM の Software 配下の YukkuriMovieMaker と Manju という4候補は存在しなかった。候補に存在しないことは全 registry や他の場所に書き込まない証明ではない。これらのデータ内容は取得していない。TEMP/TMP は現在のユーザーの Local/Temp、Documents は同ユーザーの Documents、USERPROFILE は同ユーザーの profile。YMM4 の実際の利用・外部 process・single instance は未確認。monitoring や環境変数のみでは安全を立証できない。
