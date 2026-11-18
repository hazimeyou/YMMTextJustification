# ソース保全

ローカル Git の全履歴にはコミット作者情報と以前の build log の Windows ユーザー名入りパスがある。元履歴の内容を変えずに bundle へ取り込むと個人情報を含むため、個人情報を除外する要件と完全な元履歴を同じ ZIP に入れる要件は両立しない。履歴の検証とソースの安全な書き出しは分離し、ユーザー向け SourceBackup ZIP に個人情報を含む bundle を同梱しない。履歴そのものは既存リポジトリに保全されるが、この ZIP は Git 履歴バックアップではない。

source ZIP はコードと project、tests、package script、build instructions を含める。既存の raw logs と local path 入り docs は含めない。off-device backup は未実施。別の安全な保存先または個人情報を含む原本保全の明示的な許容が決まるまで、完全な履歴のユーザー向け保全は PARTIAL。
