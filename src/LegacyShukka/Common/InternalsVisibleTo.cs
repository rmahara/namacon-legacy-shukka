using System.Runtime.CompilerServices;

// テストプロジェクトから画面の internal メソッド（登録・削除の処理）を呼べるようにする
[assembly: InternalsVisibleTo("LegacyShukka.Tests")]
