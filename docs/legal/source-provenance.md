# ソースの由来・参照実装との比較

## 保持する比較記録

比較日 2026-11-17。公開 upstream master の比較固定 commit `a6462c30568f333e16b770a4b56551fa3b294129`（git ls-remote）。R1時点の環境記録は別forkの `dde4279e2bbaadcbe7444cd694a8c13d7bd9def0` を記録しているが、その版が実際の引用元である確証はない。現在の比較版を過去の参考版とみなさない。

固定URLのHTTP応答テキストをUTF-8に再エンコードしたSHA256（raw byte hashとは区別）:
- [NumberTextSource.cs](https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/blob/a6462c30568f333e16b770a4b56551fa3b294129/YukkuriMovieMaker.Plugin.Community/Shape/NumberText/NumberTextSource.cs) 647a71c57efc0db24706a6b280f88c194e2331f25182a6e931e986de66475186
- [NumberTextParameter.cs](https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/blob/a6462c30568f333e16b770a4b56551fa3b294129/YukkuriMovieMaker.Plugin.Community/Shape/NumberText/NumberTextParameter.cs) 7da27753bc5eba8776d0c0142106d17df74559447ef43c262406362bc0d14276

| 対象 | 分類 | 比較と制限 |
|---|---|---|
| Prototype/Justification.cs | UNKNOWN | 初回3261a10、独自の段落・cluster計算を備えるが独自性の来歴は未確証 |
| Shape plugin / parameter | API_USAGE / UNKNOWN | 初回1a3d449。IShapePlugin/IShapeParameter公開API、Animation/UI属性などは共通。個別コードの由来は未確定 |
| ShapeSource Update | REFERENCE_ONLY / UNKNOWN | NumberTextSource 75,81,133–141行とNoWrap、CreateTextLayout、CreateCommandList、BeginDraw、DrawTextLayout、EndDrawが共通。NumberTextは数値書式と9位置整列、当方は複数行・shaping clusterと spacing、失敗集約。API共通のみではコピー判定不可 |
| SharedDataStore / Animation | REFERENCE_ONLY / UNKNOWN | NumberTextParameter 131–162行とLoad/Save snapshot、Animation.CopyFrom順序が類似。R5文書は例に倣ったと記録。表現の法的評価と直接コピーの有無は未確定 |
| cleanup / Output | UNKNOWN | 当方R11-A〜Eで例外・Target・ownership処理を追加。比較元の通常描画構造と異なるが、起源の完全証明ではない |

第三者コード全体を保存せず該当行と機能を照合。比較は対象2ファイル・主要処理に限定され、直接コピーや改変の有無を確定する監査ではない。履歴: SharedDataStore 84a118e、cleanup 3581b2f〜120bc04。由来不明項目は法的レビューへ引継ぐ。


## 現在の判断（2026-11-29）

プラグイン本体はMIT、Copyright (c) 2026 hazimeyou。既存LICENSEの同一権利者の別名も維持する。Communityをユーザーの開発資産として扱う決定を尊重するが、fork所有だけで上流著作権・LGPL義務が消えるとは扱わない。

R1で記録したforkの固定commitはdde4279e2bbaadcbe7444cd694a8c13d7bd9def0、公開NumberTextSourceの初期履歴にはp-rer、後続にはmanju-summoner/thiramisuの寄与がある。計算器導入3261a10、Shape導入1a3d449、SharedDataStore導入84a118eなど、削除前資料の参照履歴はGitに残る。公開APIの定型順序が共通するだけで保護表現のコピーとは断定しない。

2026-11-29の別Codexエージェントによる再調査でも、比較対象の範囲で特徴的な実装部分の直接コピーは特定していない。ただし、全コードの由来や法的帰属を確定したものではない。参考範囲・権利の確認は公開判断の残件。実質的な第三者コードの取り込みが新たに確認された場合は適用義務・許諾を確認するまで公開を停止する。プラグイン全体をLGPLと断定することも、第三者義務がないと断定することもしない。

依存DLLの固定revision、非同梱方針、ライセンスへのリンクは[THIRD_PARTY_NOTICES](../../THIRD_PARTY_NOTICES.md)を参照する。旧資料の削除は権利問題の解消や履歴の非公開化ではない。
