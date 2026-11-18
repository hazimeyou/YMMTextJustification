# ACL 設計（未適用）

本番設定・project は test user から読み書き禁止、本番 plugin は少なくとも書込禁止、private recovery backup はアクセス禁止。test user は自分の profile 配下の test app/user、projects、output、logs のみ必要な変更権限を持つ。evidence 移送は明示的に用意した限定領域で合成データだけを受け渡す。parent traversal、継承、group membership と effective access を認証済み対象 user で確認し、共有サービスや HKLM は別途評価する。

読み取り調査では本番 app / user / plugin に sandbox group の ReadAndExecute ACE、ProgramData に Users の Write ACE を観測した。これは将来 user の実効権限や YMM4 の書込先の証明ではない。R8.1 backup の protected ACL は現在 user・SYSTEM・Administrators のみ（ログには識別子を記録しない）。既存 ACL は変更していない。変更が必要な場合は対象 path・事前 ACL の export・差分・継承・正確な復元手順を提示し明示承認を得る。
