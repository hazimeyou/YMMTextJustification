# R12 UI metadata

JustificationParameterのTextEditor(AcceptsReturn)、FontComboBox、AnimationSlider 3件、EnumComboBox、ToggleSliderを公開属性からreflectionで確認。Display名は既存属性を用いて「配置」→「配置基準」、「幅」→「指定幅」のみ変更。原文・字体・均等配置の値と保存対象は変更しない。

EnumComboBoxがMode各値をどう表示するか、Display説明・表示順・条件付き表示が実際にどう機能するかはUNVERIFIED。実YMM4のUIは起動しておらず表示成功としない。固定幅を他modeで非表示にするなどの未確認SDK機能は追加しない。同一Textの再代入は通知0、値変更の通知はR5テストで確認。ホストが通知からUpdateをいつ呼ぶか不明。
