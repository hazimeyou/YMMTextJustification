# Animation 所有と伝播

| 対象 | 確認できたこと | 未確認 |
|---|---|---|
| Shape parameter | 試作は各 item で Text 等と3 Animation を所有 | host による更新の順序 |
| Values | 各 Animation の公開 list。CopyFrom 後の値は独立試験で一致 | 実 project serializer による保存復元 |
| KeyFrames | parameter.SetKeyFrames は3 Animation に同じ参照を伝播する独立実測 | host が切替後にいつ再接続するか、所有と寿命 |
| 評価長 / FPS | parameter.SetAnimationParameters が Length を伝播する独立実測。FPS は設定入力 | host がいつ・どの値を設定するか |
| 補間 | AnimationType と Bezier の公開設定。linear / 加減速を試験 | 他モードとすべての control point |
| 通知 | R5 で4 setter の通知 | 復元中・host 描画更新の通知順 |
| SharedDataStore | public Save/Load、試作 snapshot が値をコピー | host の store 寿命、serializing、型競合 |
| host / serializer | 統合は NOT_RUN | 作成者、更新者、永続化担当、再接続契約 |

プラグイン側に保存するものは Text、Font、Mode、JustifyLast、3 Animation の値と設定。KeyFrames/length を host が再接続することは可能だが仮説である。複数 instance、store と取得した control values の独立性は限定的な独立試験で確認。
