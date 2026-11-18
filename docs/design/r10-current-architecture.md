# R10 現在の構成

Prototype/Justification.cs は描画非依存の measured cluster 幅と行単位の計算。DirectWriteProbe は Windows DirectWrite の計測実験。ShapePrototype は YMM4 public Shape API、DirectWrite 計測・SetCharacterSpacing・Direct2D command list と SharedDataStore を扱う。RenderHarness は独立の WIC/Direct2D 比較用描画で、ShapeSource 自体ではない。StateTests は公開 SDK に対する独立 parameter / animation 試験。

計算器は二つの project に source link しておりコードの分岐はない。一方 cluster の測定・描画間隔適用は ShapeSource と RenderHarness に重複しており、独立描画の成功が ShapeSource の実行成功を意味しない。R10 は依存や抽象化を増やさず維持。Shape source は Update ごとに再構築し、host 通知・device lost・実機性能未確認。YMM4 本体、設定、ACL は変更せず。
