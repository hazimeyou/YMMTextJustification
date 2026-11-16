# R13-A2: コード由来・ライセンスと依存

Git履歴では計算器は 3261a10、Shape/DirectWrite試作は 1a3d449、SharedDataStoreは 84a118e に導入。R1文書はCommunity NumberTextSourceのDirectWrite/DrawTextLayout使用を参考例として明記し、R5文書はNumberText/PdfPageのSharedDataStore/CopyFrom例に倣ったと記載する。一般的API使用と第三者表現のコピーの区別は、対象版の行単位比較と作成経緯の確認が不足するため未確定。独自実装や直接コピーと断定しない。計算器、ShapeSource、Animationを含む権利帰属は要確認。

Community https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/blob/master/LICENSE.txt は LGPL-3.0。具体的な適用、表示・ソース提供・改変義務は実際の由来と配布方式に依存し法的確認が必要。YMM4公式 https://manjubox.net/ymm4/ の商用利用説明は使用状況でライセンスが必要な場合を記載するが、本プラグインの有料頒布やSDK DLL再配布の許可を確定しない。プラグイン本体のライセンスは未決定。

Vortice upstream https://github.com/amerkoleci/Vortice.Windows/blob/main/LICENSE と SharpGen upstream https://github.com/SharpGenTools/SharpGenTools/blob/master/LICENSE.txt はMIT。既存R13-AのDLL版とtokenは docs/release/r13a-dependency-inventory.md を参照。具体DLLとupstream releaseの対応、ライセンス適用、ホストの依存解決はUNKNOWN。SDK等はZIPへ同梱しないが、非同梱だけでは利用・商用条件を満たす証明にならない。素材・フォントは同梱しない。
