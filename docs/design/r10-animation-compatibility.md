# Animation 互換性

R7 の公開 SDK 独立試験で parameter に SetKeyFrames / SetAnimationParameters を手動再接続し、3 / 5 keyframe の複数時刻の値一致を確認。CopyFrom は values と mode を保持した実験があるが、context は自動コピーされない。DeepEquals false の条件は不明。host が切替後に context を再接続するか、3 animation の同時多点、保存・reload は NOT_RUN。SharedDataStore の既存実装を変えず、参照元・復元後の分離は限定的な state test で確認。
