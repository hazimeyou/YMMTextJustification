# R9-A5 PARTIAL / R9-B NOT_READY

開発側で A02 と A03 の本番配置候補を filesystem metadata と公式資料から確認。A11 は target profile 読取不能で未特定。A09 の拒否は user report として引き継ぎ raw evidence は未受領。対象 user token での DACL、専用領域・双方向移送・target rollback は実行できず。R9-A4 DACL probe の synthetic regression、wrong-user guard、template と ZIP hash、synthetic marker rollback は PASS。既存 private config、production、backup、既存 YMMPrint、ACL、registry、YMM4 は変更・起動しない。

次は target user が private config の新規 targeted copy を作り A02/A03 を指定して read-only DACL を取得し、安全な証跡移送と A11 の場所を確認する。本人確認、共有書込、effective rights、rollback が未実証のままでは R9-B を起動しない。
