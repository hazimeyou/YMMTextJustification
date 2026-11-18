# 復元 build

展開した bundle clone のソースから、外部 YMM4 SDK DLL を YMM4_DIR に指定し Release build と tests を行う。SDK はバックアップに含まれず、元の開発ソースではなく復元 clone の project を使用する。Shape、StateTests、DirectWriteProbe、RenderHarness、Prototype を対象。Windows / .NET SDK 10 / 適合 SDK DLL が必要。実行結果は作成後の log に記録し、YMM4 host 成功と混同しない。
