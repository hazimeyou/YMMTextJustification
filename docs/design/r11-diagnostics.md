# R11 診断

既存計算器は invalid width、非有限値、advance 合計 overflow を拒否し、幅不足・spacing limit 等を行診断として返す。ShapeSource は診断を UI に公開せず例外を伝播する。未知フォントの実 face / fallback は確認できない。Unsupported RTL / grapheme 分割は NotSupportedException。

Direct2D の EndDraw は遅延描画の失敗を HRESULT として返す。R11 の独立 WIC 試験は二重 BeginDraw により失敗 HRESULT を再現し、CheckError で例外を確認した。ShapeSource はこの結果を確認せず成功へ進むため CheckError を追加した。対象の ShapeSource command list 上での障害注入は未実施。HRESULT がエラーなら新 command list は catch で解放され例外伝播する。既存 output は保持される。

診断の分類候補 InvalidInput、FontUnavailable/Fallback、LayoutOverflow、RenderFailure、ResourceFailure、UnsupportedFeature のユーザー表示や回復動作は設計課題であり実装済みではない。原因例外を握りつぶさず、個人パスをログに出さない設計が必要。

根拠: https://learn.microsoft.com/en-us/windows/win32/api/d2d1/nf-d2d1-id2d1rendertarget-begindraw および https://learn.microsoft.com/en-us/windows/win32/learnwin32/drawing-with-direct2d
