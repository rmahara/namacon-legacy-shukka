using System.Data;
using LegacyShukka.Common;
using LegacyShukka.Report;

namespace LegacyShukka.Master
{
    /// <summary>
    /// 配合情報。
    /// 配合（M_HAIGO）と、その配合の単位量（M_HAIGO_TANNI）を1画面で登録する。
    /// 単位量と比率は使用中のビンごとに入力し、「配合表単位量に反映」で配合表単位量を出してから登録する。
    /// 比率は配合ごとに持ち（M_HAIGO_TANNI.KONGO_HIRITSU）、入れなくてもよい（入れない区分は単位量をそのまま写す）
    /// </summary>
    public partial class FrmHaigo : Form
    {
        // 入力欄の桁数
        private const int KETA_HAIGO_NO = 10;
        private const int KETA_YOBIKATA = 30;
        private const int KETA_SEISU_3 = 3;
        private const int KETA_CEMENT_SHURUI = 30;
        private const int KETA_BIKO = 200;

        // 容積割増の桁（整数1桁、小数3桁。例: 1.015）
        private const int KETA_WARIMASHI_SEISU = 1;
        private const int KETA_WARIMASHI_SHOSU = 3;

        // 細骨材率（%）の桁と範囲（整数3桁、小数1桁。0〜100）
        private const int KETA_SAIKOTSUZAI_SEISU = 3;
        private const int KETA_SAIKOTSUZAI_SHOSU = 1;
        private const decimal SAIKOTSUZAI_RITSU_MAX = 100m;

        // 単位量の整数部の桁（小数部の桁はビンの KEIRYO_KETA）
        private const int KETA_TANNI_SEISU = 5;

        // 比率（%）の桁と上限（整数3桁、小数1桁。0 より大きく 100 以下）
        private const int KETA_HIRITSU_SEISU = 3;
        private const int KETA_HIRITSU_SHOSU = 1;
        private const decimal HIRITSU_MAX = 100m;

        /// <summary>新規の配合を入力しているときは true（一覧の配合を表示しているときは false）</summary>
        private bool _isShinki;

        /// <summary>単位量の一覧を表示したときの値（ビン番号、比率、入力した単位量、配合表単位量）。変えたかどうかを見るのに使う</summary>
        private List<(int BinNo, decimal? Hiritsu, decimal? HaigoRyo, decimal? TanniRyo)> _hyojiMeisai = new();

        /// <summary>
        /// 配合の1件分の値
        /// </summary>
        internal sealed class HaigoData
        {
            public string HaigoNo { get; set; } = "";
            public string Yobikata { get; set; } = "";
            public int? YobiKyodo { get; set; }
            public int? Slump { get; set; }
            public int? SaidaiSunpo { get; set; }
            public string CementShurui { get; set; } = "";
            public decimal YosekiWarimashi { get; set; }
            public string Biko { get; set; } = "";
            /// <summary>細骨材率（%）。空欄は null</summary>
            public decimal? SaikotsuzaiRitsu { get; set; }
        }

        public FrmHaigo()
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
            dgvIchiran.AutoGenerateColumns = false;
        }

        // ============================================================
        // イベント
        // ============================================================

        private void FrmHaigo_Load(object? sender, EventArgs e)
        {
            try
            {
                ShokiHyoji();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "配合の一覧を読み込めませんでした。", ex);
            }
        }

        private void FrmHaigo_Shown(object? sender, EventArgs e)
        {
            // 開いた直後は一覧を選んでいない状態にする（新規入力の状態）
            dgvIchiran.ClearSelection();
            txtHaigoNo.Focus();
        }

        private void dgvIchiran_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                ShowSentakuGyoSafe();
            }
        }

        private void dgvIchiran_SelectionChanged(object? sender, EventArgs e)
        {
            // キーボードで行を移したときだけ表示する
            if (dgvIchiran.Focused)
            {
                ShowSentakuGyoSafe();
            }
        }

        private void btnShinki_Click(object? sender, EventArgs e)
        {
            try
            {
                ClearInput();
                dgvIchiran.ClearSelection();
                txtHaigoNo.Focus();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "単位量の一覧を読み込めませんでした。", ex);
            }
        }

        private void btnHanei_Click(object? sender, EventArgs e)
        {
            try
            {
                dgvTanni.EndEdit();
                if (!CheckMeisai())
                {
                    return;
                }
                string? error = KeisanHanei(out var meisai, out var kekka);
                if (error != null)
                {
                    GamenUtil.ShowNyuryokuError(this, error, dgvTanni);
                    return;
                }
                // 比率で分け直して、入れた値でない値に変わる行があれば先に知らせる（前の版から移した配合で起きる）
                string? kakunin = GetHaneiKakuninMsg(meisai, kekka);
                if (kakunin != null && !GamenUtil.Confirm(this, kakunin))
                {
                    return;
                }
                HaneiTekiyo(meisai, kekka);
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "配合表単位量に反映できませんでした。", ex);
            }
        }

        private void btnToroku_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!InputCheck() || !CheckShinkiJufuku())
                {
                    return;
                }
                dgvTanni.EndEdit();
                if (!CheckMeisai())
                {
                    return;
                }
                var data = GetInputData();
                string? riyu = GetTorokuMeisaiRiyu();
                if (riyu != null)
                {
                    GamenUtil.ShowNyuryokuError(this, riyu, btnHanei);
                    return;
                }
                // 新規か更新かは画面の状態で決める（存在チェックだけで決めると、既存の配合を上書きする）
                string msg = _isShinki
                    ? "配合番号 " + data.HaigoNo + " を追加します。よろしいですか？"
                    : "配合番号 " + data.HaigoNo + " を更新します。よろしいですか？";
                if (!GamenUtil.Confirm(this, msg))
                {
                    return;
                }
                TorokuJikko();
                GamenUtil.ShowInfo(this, "登録しました。");
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "登録できませんでした。", ex);
            }
        }

        private void btnSakujo_Click(object? sender, EventArgs e)
        {
            try
            {
                string haigoNo = txtHaigoNo.Text.Trim();
                if (haigoNo == "" || !IsSonzai(haigoNo))
                {
                    GamenUtil.ShowNyuryokuError(this, "削除する配合を一覧から選んでください。", dgvIchiran);
                    return;
                }
                string? riyu = GetSakujoFukaRiyu(haigoNo);
                if (riyu != null)
                {
                    GamenUtil.ShowNyuryokuError(this, riyu, null);
                    return;
                }
                if (!GamenUtil.Confirm(this, GetSakujoKakuninMsg(haigoNo), true))
                {
                    return;
                }
                DeleteHaigo(haigoNo);
                ShowIchiran("");
                ClearInput();
                GamenUtil.ShowInfo(this, "削除しました。");
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "削除できませんでした。", ex);
            }
        }

        private void btnTojiru_Click(object? sender, EventArgs e)
        {
            Close();
        }

        // ============================================================
        // 画面の処理（配合）
        // ============================================================

        /// <summary>
        /// 開いたときの表示（一覧を作り、新規入力の状態にする）
        /// </summary>
        internal void ShokiHyoji()
        {
            ShowIchiran("");
            ClearInput();
        }

        /// <summary>
        /// 一覧を表示する。sentakuNo があればその行を選ぶ
        /// </summary>
        internal void ShowIchiran(string sentakuNo)
        {
            dgvIchiran.DataSource = GetIchiran();
            GamenUtil.SelectIchiranRow(dgvIchiran, colHaigoNo.Name, sentakuNo);
        }

        /// <summary>
        /// 一覧を作り直して配合を選び、入力欄と単位量の一覧に表示する
        /// </summary>
        internal void SelectHaigo(string haigoNo)
        {
            ShowIchiran(haigoNo);
            ShowSentakuGyo();
        }

        /// <summary>
        /// 入力欄を空にして、新規入力の状態にする。容積割増は初期値、単位量の一覧は使用中のビンを空欄で並べる
        /// </summary>
        private void ClearInput()
        {
            _isShinki = true;
            txtHaigoNo.ReadOnly = false;
            txtHaigoNo.Text = "";
            txtYobikata.Text = "";
            txtYobiKyodo.Text = "";
            txtSlump.Text = "";
            txtSaidaiSunpo.Text = "";
            txtCementShurui.Text = "";
            txtYosekiWarimashi.Text = NyuryokuCheck.FormatSuchi(DbInit.YOSEKI_WARIMASHI_SHOKICHI, KETA_WARIMASHI_SHOSU);
            txtSaikotsuzaiRitsu.Text = "";
            txtBiko.Text = "";
            ShowMeisai("");
        }

        /// <summary>一覧で選んだ行を表示する（読めなかったときはメッセージを出す）</summary>
        private void ShowSentakuGyoSafe()
        {
            try
            {
                ShowSentakuGyo();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "単位量の一覧を読み込めませんでした。", ex);
            }
        }

        /// <summary>
        /// 一覧で選んだ行を入力欄と単位量の一覧に表示する
        /// </summary>
        private void ShowSentakuGyo()
        {
            if (dgvIchiran.SelectedRows.Count == 0 || dgvIchiran.SelectedRows[0].DataBoundItem is not DataRowView drv)
            {
                return;
            }
            _isShinki = false;
            txtHaigoNo.Text = DbAccess.ToStr(drv["HAIGO_NO"]);
            txtHaigoNo.ReadOnly = true;
            txtYobikata.Text = DbAccess.ToStr(drv["YOBIKATA"]);
            txtYobiKyodo.Text = DbAccess.ToStr(drv["YOBI_KYODO"]);
            txtSlump.Text = DbAccess.ToStr(drv["SLUMP"]);
            txtSaidaiSunpo.Text = DbAccess.ToStr(drv["SAIDAI_SUNPO"]);
            txtCementShurui.Text = DbAccess.ToStr(drv["CEMENT_SHURUI"]);
            txtYosekiWarimashi.Text = NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(drv["YOSEKI_WARIMASHI"]), KETA_WARIMASHI_SHOSU);
            txtSaikotsuzaiRitsu.Text = NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(drv["SAIKOTSUZAI_RITSU"]), KETA_SAIKOTSUZAI_SHOSU);
            txtBiko.Text = DbAccess.ToStr(drv["BIKO"]);
            ShowMeisai(txtHaigoNo.Text);
        }

        /// <summary>
        /// 入力チェック。エラーならメッセージを出してその欄にフォーカスを移し、false を返す
        /// </summary>
        private bool InputCheck()
        {
            return GamenUtil.CheckCode(this, txtHaigoNo, "配合番号", KETA_HAIGO_NO)
                && GamenUtil.CheckMojiretsu(this, txtYobikata, "呼び方", true, KETA_YOBIKATA)
                && GamenUtil.CheckSuchi(this, txtYobiKyodo, "呼び強度", false, KETA_SEISU_3, 0)
                && GamenUtil.CheckSuchi(this, txtSlump, "スランプ", false, KETA_SEISU_3, 0)
                && GamenUtil.CheckSuchi(this, txtSaidaiSunpo, "粗骨材の最大寸法", false, KETA_SEISU_3, 0)
                && GamenUtil.CheckMojiretsu(this, txtCementShurui, "セメントの種類", false, KETA_CEMENT_SHURUI)
                && CheckYosekiWarimashi()
                && CheckSaikotsuzaiRitsu()
                && GamenUtil.CheckMojiretsu(this, txtBiko, "備考", false, KETA_BIKO);
        }

        /// <summary>
        /// 新規のとき、配合番号がまだ登録されていないかのチェック（新規のつもりで既存の配合を置き換えない）
        /// </summary>
        private bool CheckShinkiJufuku()
        {
            string haigoNo = txtHaigoNo.Text.Trim();
            if (!_isShinki || !IsSonzai(haigoNo))
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "配合番号 " + haigoNo + " はすでに登録されています。\n" +
                "その配合を直すときは、一覧から選んでください。", txtHaigoNo);
        }

        /// <summary>
        /// 容積割増のチェック。単位量の計算で割る数に使うので 0 は不可
        /// </summary>
        private bool CheckYosekiWarimashi()
        {
            if (!GamenUtil.CheckSuchi(this, txtYosekiWarimashi, "容積割増", true, KETA_WARIMASHI_SEISU, KETA_WARIMASHI_SHOSU))
            {
                return false;
            }
            if (NyuryokuCheck.ToDecimal(txtYosekiWarimashi.Text) <= 0)
            {
                return GamenUtil.ShowNyuryokuError(this, "容積割増は 0 より大きい値を入力してください。", txtYosekiWarimashi);
            }
            return true;
        }

        /// <summary>
        /// 細骨材率のチェック（空欄可。0〜100 の小数1桁まで）
        /// </summary>
        private bool CheckSaikotsuzaiRitsu()
        {
            if (IsSaikotsuzaiRitsuOk(txtSaikotsuzaiRitsu.Text))
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "細骨材率は 0〜100 の数値（小数1桁まで）を入力してください。空欄でもかまいません。", txtSaikotsuzaiRitsu);
        }

        /// <summary>
        /// 細骨材率の入力が正しいか（空欄、または 0〜100 の小数1桁までの数値なら true）
        /// </summary>
        internal static bool IsSaikotsuzaiRitsuOk(string text)
        {
            if (!NyuryokuCheck.IsHissu(text))
            {
                return true;
            }
            if (!NyuryokuCheck.IsSuchi(text, KETA_SAIKOTSUZAI_SEISU, KETA_SAIKOTSUZAI_SHOSU))
            {
                return false;
            }
            decimal ritsu = NyuryokuCheck.ToDecimal(text);
            return ritsu >= 0m && ritsu <= SAIKOTSUZAI_RITSU_MAX;
        }

        /// <summary>
        /// 入力欄の値を取り出す
        /// </summary>
        private HaigoData GetInputData()
        {
            return new HaigoData
            {
                HaigoNo = txtHaigoNo.Text.Trim(),
                Yobikata = txtYobikata.Text.Trim(),
                YobiKyodo = NyuryokuCheck.ToIntOrNull(txtYobiKyodo.Text),
                Slump = NyuryokuCheck.ToIntOrNull(txtSlump.Text),
                SaidaiSunpo = NyuryokuCheck.ToIntOrNull(txtSaidaiSunpo.Text),
                CementShurui = txtCementShurui.Text.Trim(),
                YosekiWarimashi = NyuryokuCheck.ToDecimal(txtYosekiWarimashi.Text),
                SaikotsuzaiRitsu = NyuryokuCheck.ToDecimalOrNull(txtSaikotsuzaiRitsu.Text),
                Biko = txtBiko.Text.Trim(),
            };
        }

        /// <summary>
        /// 単位量の一覧で登録できない理由を返す（登録できるときは null）。
        /// 反映し直した結果と一覧が違う、または出荷実績がある配合で配合表単位量を消すときは止める（一覧の行のチェックは済んでいること）。
        /// 表示したときから一覧を変えていなければ、登録済みの値のままなので反映し直しは求めない
        /// （前の版の DB から移した配合は、入力した単位量を比率で分け直すと配合表単位量が変わることがある）
        /// </summary>
        internal string? GetTorokuMeisaiRiyu()
        {
            List<TanniGyo> meisai = GetMeisaiData();
            string? machigai = _hyojiMeisai.SequenceEqual(ToHikaku(meisai)) ? null : GetHaneiMachigaiRiyu(meisai);
            return machigai ?? GetTorokuFukaRiyu(txtHaigoNo.Text.Trim(), meisai);
        }

        /// <summary>一覧の行を、変えたかどうかを比べる値にする</summary>
        private static List<(int BinNo, decimal? Hiritsu, decimal? HaigoRyo, decimal? TanniRyo)> ToHikaku(IEnumerable<TanniGyo> meisai)
        {
            return meisai.Select(g => (g.BinNo, g.Hiritsu, g.HaigoRyo, g.TanniRyo)).ToList();
        }

        /// <summary>
        /// 入力欄と単位量の一覧を登録して、登録した配合を表示している状態（更新）にする（チェックと確認は済んでいること）
        /// </summary>
        internal void TorokuJikko()
        {
            var data = GetInputData();
            // 新規か更新かは画面の状態で決める（存在チェックだけで決めると、既存の配合を上書きする）
            SaveHaigo(data, _isShinki, GetMeisaiData());
            SelectHaigo(data.HaigoNo);
        }

        /// <summary>
        /// 削除の確認メッセージ。配合表単位量もいっしょに消えることを知らせる
        /// </summary>
        private static string GetSakujoKakuninMsg(string haigoNo)
        {
            long tanni = GetTanniKensu(haigoNo);
            string msg = "配合番号 " + haigoNo + " を削除します。";
            if (tanni > 0)
            {
                msg += "\nこの配合の配合表単位量（" + tanni + " 件）もいっしょに削除します。";
            }
            return msg + "\nよろしいですか？";
        }

        // ============================================================
        // 画面の処理（単位量の一覧）
        // ============================================================

        /// <summary>
        /// 配合の単位量を一覧に表示する（使用中のビンをビン番号順に並べる。haigoNo が空なら値は空欄）
        /// </summary>
        private void ShowMeisai(string haigoNo)
        {
            dgvTanni.Rows.Clear();
            foreach (DataRow row in GetMeisai(haigoNo).Rows)
            {
                AddGyo(row);
            }
            ShowHaigoRetsuMei();
            _hyojiMeisai = ToHikaku(GetMeisaiData());
        }

        /// <summary>
        /// 配合表の列（粗骨材① など）を出す。配合表単位量があるビンを、材料区分の中でビン番号の順に①②③へ詰める
        /// （帳票の列と同じ詰め方。TanniryoCalc.GetBinRetsuMei）。配合表単位量がないビンは空欄
        /// </summary>
        private void ShowHaigoRetsuMei()
        {
            ShowHaigoRetsuMei(TanniryoCalc.YomikomiBin());
        }

        /// <summary>配合表の列を出す（ビンは読み込み済みのものを使う。DB は読まない）</summary>
        private void ShowHaigoRetsuMei(IReadOnlyList<BinJoho> bins)
        {
            var aruBin = dgvTanni.Rows.Cast<DataGridViewRow>()
                .Where(r => DbAccess.ToStr(r.Cells[colTanniRyo.Name].Value).Trim() != "")
                .Select(r => Convert.ToInt32(r.Cells[colBinNo.Name].Value));
            IReadOnlyDictionary<int, string> retsuMei = TanniryoCalc.GetBinRetsuMei(bins, aruBin);
            foreach (DataGridViewRow r in dgvTanni.Rows)
            {
                r.Cells[colHaigoRetsuMei.Name].Value = retsuMei.GetValueOrDefault(Convert.ToInt32(r.Cells[colBinNo.Name].Value), "");
            }
        }

        /// <summary>
        /// 一覧に1行（1ビン）を足す。単位量はビンの KEIRYO_KETA の桁、比率は小数1桁で表示する
        /// （保存値の小数桁の方が多いときはその桁。ビンの桁を減らしても値を丸めない）
        /// </summary>
        private void AddGyo(DataRow row)
        {
            int keta = DbAccess.ToInt(row["KEIRYO_KETA"]) ?? 0;
            int idx = dgvTanni.Rows.Add(
                DbAccess.ToStr(row["BIN_NO"]),
                DbAccess.ToStr(row["BIN_KIGO"]),
                DbAccess.ToStr(row["ZAIRYO_MEI"]),
                "",
                "",
                "",
                "",
                DbAccess.ToInt(row["ZAIRYO_KBN"]) ?? 0,
                keta);
            var cells = dgvTanni.Rows[idx].Cells;
            GamenUtil.SetSuchiCell(cells[colHiritsu.Name], DbAccess.ToDecimal(row["KONGO_HIRITSU"]), KETA_HIRITSU_SHOSU);
            GamenUtil.SetSuchiCell(cells[colHaigoRyo.Name], DbAccess.ToDecimal(row["HAIGO_RYO"]), keta);
            GamenUtil.SetSuchiCell(cells[colTanniRyo.Name], DbAccess.ToDecimal(row["TANNI_RYO"]), keta);
        }

        /// <summary>
        /// 一覧の入力チェック。エラーならメッセージを出してそのセルにフォーカスを移し、false を返す
        /// </summary>
        private bool CheckMeisai()
        {
            for (int i = 0; i < dgvTanni.Rows.Count; i++)
            {
                string? msg = GetGyoError(i, out string colName);
                if (msg != null)
                {
                    GamenUtil.ShowNyuryokuError(this, msg, null);
                    GamenUtil.FocusCell(dgvTanni, i, colName);
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 1行分の入力チェック。エラーならメッセージを返し、colName にフォーカスを移す列を入れる（問題なければ null）
        /// </summary>
        internal string? GetGyoError(int rowIndex, out string colName)
        {
            var row = dgvTanni.Rows[rowIndex];
            string zairyo = DbAccess.ToStr(row.Cells[colZairyoMei.Name].Value);
            var hiritsuCell = row.Cells[colHiritsu.Name];
            string hiritsu = DbAccess.ToStr(hiritsuCell.Value).Trim();
            colName = colHiritsu.Name;
            if (!IsHiritsuOk(hiritsu, GamenUtil.GetKyoyoShosuKeta(hiritsuCell, hiritsu, KETA_HIRITSU_SHOSU)))
            {
                return zairyo + "の比率は 0 より大きく 100 以下の数値（小数1桁まで）を入力してください。空欄でもかまいません。";
            }

            int keta = Convert.ToInt32(row.Cells[colKeiryoKeta.Name].Value);
            var cell = row.Cells[colHaigoRyo.Name];
            string tanni = DbAccess.ToStr(cell.Value).Trim();

            colName = colHaigoRyo.Name;
            // 変更していない登録済みの値は、表示した桁まで許す
            int kyoyoKeta = GamenUtil.GetKyoyoShosuKeta(cell, tanni, keta);
            if (tanni != "" && !NyuryokuCheck.IsSuchi(tanni, KETA_TANNI_SEISU, kyoyoKeta))
            {
                return zairyo + "の単位量は" + GamenUtil.SuchiKetaSetsumei(KETA_TANNI_SEISU, keta) + "で入力してください。";
            }
            return null;
        }

        /// <summary>
        /// 比率の入力が正しいか（空欄、または 0 より大きく 100 以下で小数 shosuKeta 桁までの数値なら true）
        /// </summary>
        internal static bool IsHiritsuOk(string text, int shosuKeta)
        {
            if (!NyuryokuCheck.IsHissu(text))
            {
                return true;
            }
            if (!NyuryokuCheck.IsSuchi(text, KETA_HIRITSU_SEISU, shosuKeta))
            {
                return false;
            }
            decimal hiritsu = NyuryokuCheck.ToDecimal(text);
            return hiritsu > 0m && hiritsu <= HIRITSU_MAX;
        }

        /// <summary>
        /// 一覧の値を取り出す（チェック済みであること）
        /// </summary>
        internal List<TanniGyo> GetMeisaiData()
        {
            var list = new List<TanniGyo>();
            foreach (DataGridViewRow row in dgvTanni.Rows)
            {
                list.Add(new TanniGyo
                {
                    BinNo = Convert.ToInt32(row.Cells[colBinNo.Name].Value),
                    ZairyoKbn = Convert.ToInt32(row.Cells[colZairyoKbn.Name].Value),
                    Keta = Convert.ToInt32(row.Cells[colKeiryoKeta.Name].Value),
                    Hiritsu = NyuryokuCheck.ToDecimalOrNull(DbAccess.ToStr(row.Cells[colHiritsu.Name].Value)),
                    HaigoRyo = NyuryokuCheck.ToDecimalOrNull(DbAccess.ToStr(row.Cells[colHaigoRyo.Name].Value)),
                    TanniRyo = NyuryokuCheck.ToDecimalOrNull(DbAccess.ToStr(row.Cells[colTanniRyo.Name].Value)),
                });
            }
            return list;
        }

        /// <summary>
        /// 「配合表単位量に反映」。入力した単位量を配合で入れた比率で分けて（比率のない区分はそのまま写して）、
        /// 配合表単位量と配合表の列に出す（DB には書かない）。エラーならメッセージを返し、一覧は変えない
        /// </summary>
        internal string? HaneiMeisai()
        {
            string? error = KeisanHanei(out var meisai, out var kekka);
            if (error != null)
            {
                return error;
            }
            HaneiTekiyo(meisai, kekka);
            return null;
        }

        /// <summary>反映の計算だけをする（一覧は変えない）。エラーならメッセージを返す</summary>
        private string? KeisanHanei(out List<TanniGyo> meisai, out IReadOnlyList<HaigoHanei.HaneiKekka> kekka)
        {
            meisai = new List<TanniGyo>();
            kekka = Array.Empty<HaigoHanei.HaneiKekka>();
            for (int i = 0; i < dgvTanni.Rows.Count; i++)
            {
                string? msg = GetGyoError(i, out _);
                if (msg != null)
                {
                    return msg;
                }
            }
            meisai = GetMeisaiData();
            return HaigoHanei.Hanei(ToHaneiNyuryoku(meisai), out kekka);
        }

        /// <summary>
        /// 反映の結果を一覧に出す。ビン（配合表の列の名前に使う）は先に読む。
        /// 読めなければ例外になり、配合表単位量の一覧は書き換えない（表示が半分だけ変わらないようにする）
        /// </summary>
        private void HaneiTekiyo(List<TanniGyo> meisai, IReadOnlyList<HaigoHanei.HaneiKekka> kekka)
        {
            IReadOnlyList<BinJoho> bins = TanniryoCalc.YomikomiBin();
            for (int i = 0; i < kekka.Count; i++)
            {
                var cells = dgvTanni.Rows[i].Cells;
                GamenUtil.SetSuchiCell(cells[colTanniRyo.Name], kekka[i].TanniRyo, meisai[i].Keta);
            }
            ShowHaigoRetsuMei(bins);
        }

        /// <summary>反映の確認に出す行の数（これより多ければ「など」を付ける）</summary>
        private const int HANEI_KAKUNIN_GYO_MAX = 3;

        /// <summary>
        /// いまの一覧で反映したときの確認メッセージ（確認が要らない、または反映できないときは null）。テストから呼ぶ
        /// </summary>
        internal string? GetHaneiKakuninMsg()
        {
            return KeisanHanei(out var meisai, out var kekka) == null ? GetHaneiKakuninMsg(meisai, kekka) : null;
        }

        /// <summary>
        /// 反映で配合表単位量が、表示中の値からも入力した値からも違う値に変わる行があれば、確認のメッセージを返す。
        /// 行は配合表の列の名前（なければ材料名）と「前→後」で、先頭の数行だけを出す
        /// </summary>
        private string? GetHaneiKakuninMsg(List<TanniGyo> meisai, IReadOnlyList<HaigoHanei.HaneiKekka> kekka)
        {
            var henko = HaigoHanei.GetKakuninGyo(ToHaneiNyuryoku(meisai), meisai.Select(g => g.TanniRyo).ToList(), kekka);
            if (henko.Count == 0)
            {
                return null;
            }
            var gyo = henko.Take(HANEI_KAKUNIN_GYO_MAX).Select(h =>
            {
                int i = meisai.FindIndex(g => g.BinNo == h.BinNo);
                var cells = dgvTanni.Rows[i].Cells;
                string mei = DbAccess.ToStr(cells[colHaigoRetsuMei.Name].Value);
                mei = mei != "" ? mei : DbAccess.ToStr(cells[colZairyoMei.Name].Value);
                return mei + " " + HyojiSuchi(h.Mae, meisai[i].Keta) + "→" + HyojiSuchi(h.Ato, meisai[i].Keta);
            });
            string nado = henko.Count > HANEI_KAKUNIN_GYO_MAX ? " など" : "";
            return "配合表単位量が変わる行があります（" + string.Join("、", gyo) + nado + "）。反映しますか？";
        }

        /// <summary>確認メッセージの数値（一覧と同じ桁。空欄は「空欄」）</summary>
        private static string HyojiSuchi(decimal? value, int keta)
        {
            return value == null ? "空欄" : NyuryokuCheck.FormatSuchi(value, NyuryokuCheck.GetHyojiKeta(value, keta));
        }
    }
}
