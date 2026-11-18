# R11 ShapeSource 契約

公開インターフェースの利用: IShapePlugin.CreateShapeParameter、IShapeParameter.CreateShapeSource、IShapeSource.Update/Output/Dispose。実装は Update でパラメータの FontSize/Width/MaxSpacing を同じフレーム条件で評価し、毎回 layout と command list を再生成する。キャッシュは存在しない。Animation の値変更は次の Update で再計算されるが、host がいつ Update を呼ぶかは未確認。

Output は Image 型の command list を返し、成功時に古いものを破棄して新規に置き換える。失敗時は例外を伝播し、新 command list は破棄されるが、従来の Output は残る。失敗後に host がそれを利用するか、描画中例外後の DeviceContext の扱い、ホストによる出力参照・所有権は UNVERIFIED。仕様を推測して変更しない。実ホスト load、保存、再読込、animation context 再接続は NOT_RUN。
