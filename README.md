# 生コン出荷管理（LegacyShukka）

## 起動

配布された `LegacyShukka.exe` をダブルクリックします。.NET のインストールは不要です。
初回起動時に、exe と同じフォルダに `shukka.db` が作られます（サンプルデータ入り）。
最初の状態に戻したいときは、アプリを閉じて `shukka.db` を削除してから起動します。

## ソースから動かす（.NET 10 SDK が必要）

```
dotnet run --project src/LegacyShukka
dotnet test
```

## exe を作る

```
dotnet publish src/LegacyShukka -p:PublishProfile=win-x64
```

`publish/LegacyShukka.exe` ができます。
