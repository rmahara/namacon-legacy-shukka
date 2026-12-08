using System.Data;
using LegacyShukka.Common;
using Microsoft.Data.Sqlite;

namespace LegacyShukka.Shukka
{
    /// <summary>
    /// 出荷予定。キーは 出荷日＋出荷No＋枝番（画面には「出荷No-枝番」で出す）。
    /// 新規のときは、出荷日・契約・配合から登録時に自動で振る（同じ出荷日・同じ契約の予定があればその出荷No で枝番を次の番号に、
    /// なければその出荷日の次の出荷No で枝番 01）。登録済みの予定の出荷日・契約・配合は変えられない（キーが変わるため）。
    /// 一覧は日付のプルダウン（予定がある出荷日を新しい順）で選んだ日の予定だけを出す。開いたときは今日の予定があれば今日、
    /// なければ一番新しい日を選ぶ。予定を登録したらその日を、削除したらその日（予定がなくなったら初めの日）を選び直す
    /// </summary>
    public partial class FrmYotei : Form
    {
        // 予定数量の桁（整数3桁、小数2桁。m³）
        private const int KETA_SURYO_SEISU = 3;
        private const int KETA_SURYO_SHOSU = 2;

        // 備考の桁数
        private const int KETA_BIKO = 200;

        // 契約コード・配合番号の入力欄とコンボボックスの連動
        private readonly CodeComboRendo _keiyakuRendo;
        private readonly CodeComboRendo _haigoRendo;

        /// <summary>表示している登録済みの予定のキー（新規入力のときは null）</summary>
        private YoteiKey? _sentakuKey;

        /// <summary>
        /// 出荷予定の1件分の値
        /// </summary>
        internal sealed class YoteiData
        {
            /// <summary>予定のキー（null は新規。登録時に自動で振る）</summary>
            public YoteiKey? Key { get; set; }
            public string ShukkaBi { get; set; } = "";
            public string KeiyakuCd { get; set; } = "";
            public string HaigoNo { get; set; } = "";
            public decimal YoteiSuryo { get; set; }
            public string KaishiJikoku { get; set; } = "";
            public string Biko { get; set; } = "";
        }

        public FrmYotei()
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
            dgvIchiran.AutoGenerateColumns = false;
            _keiyakuRendo = new CodeComboRendo(txtKeiyakuCd, cboKeiyaku, "契約コード");
            _haigoRendo = new CodeComboRendo(txtHaigoNo, cboHaigo, "配合番号");
        }

        // ============================================================
        // イベント
        // ============================================================

        private void FrmYotei_Load(object? sender, EventArgs e)
        {
            try
            {
                ShokiHyoji();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "出荷予定の一覧を読み込めませんでした。", ex);
            }
        }

        private void FrmYotei_Shown(object? sender, EventArgs e)
        {
            // 開いた直後は一覧を選んでいない状態にする（新規入力の状態）
            dgvIchiran.ClearSelection();
            txtShukkaBi.Focus();
        }

        private void dgvIchiran_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                ShowSentakuGyo();
            }
        }

        private void dgvIchiran_SelectionChanged(object? sender, EventArgs e)
        {
            // キーボードで行を移したときだけ表示する
            if (dgvIchiran.Focused)
            {
                ShowSentakuGyo();
            }
        }

        private void cboHyojiBi_SelectionChangeCommitted(object? sender, EventArgs e)
        {
            try
            {
                SelectHyojiBi(GetSentakuHyojiBi());
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "出荷予定の一覧を読み込めませんでした。", ex);
            }
        }

        private void btnShinki_Click(object? sender, EventArgs e)
        {
            ShowShinki();
            txtShukkaBi.Focus();
        }

        private void btnToroku_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!InputCheck())
                {
                    return;
                }
                var data = GetInputData();
                if (!GamenUtil.Confirm(this, GetTorokuKakunin(data, data.Key != null)))
                {
                    return;
                }
                YoteiKey key = SaveYotei(data);
                SelectYotei(key);
                GamenUtil.ShowInfo(this, "登録しました（出荷日 " + key.ShukkaBi + "　出荷No " + key.Bangou + "）。");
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
                YoteiKey? key = _sentakuKey;
                if (key == null || !IsSonzai(key))
                {
                    GamenUtil.ShowNyuryokuError(this, "削除する出荷予定を一覧から選んでください。", dgvIchiran);
                    return;
                }
                string? riyu = GetSakujoFukaRiyu(key);
                if (riyu != null)
                {
                    GamenUtil.ShowNyuryokuError(this, riyu, null);
                    return;
                }
                if (!GamenUtil.Confirm(this, "出荷日 " + key.ShukkaBi + " の出荷No " + key.Bangou + " を削除します。よろしいですか？", true))
                {
                    return;
                }
                DeleteYotei(key);
                ShowSakujoGo();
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
        // 画面の処理
        // ============================================================

        /// <summary>
        /// 開いたときの表示（コンボボックスと、初めの日の一覧を作り、新規入力の状態にする）
        /// </summary>
        internal void ShokiHyoji()
        {
            GamenUtil.BindCombo(cboKeiyaku, ComboList.GetKeiyakuList(), "KEIYAKU_CD", "HYOJI");
            GamenUtil.BindCombo(cboHaigo, ComboList.GetHaigoList(), "HAIGO_NO", "HYOJI");
            ShowHizukeList(null);
            ShowIchiran(null);
            ClearInput();
        }

        /// <summary>
        /// 日付のプルダウンを作り直して hizuke（yyyy-MM-dd）を選ぶ。null か予定がない日なら初めの日（GetShokiHyojiBi）を選ぶ
        /// </summary>
        private void ShowHizukeList(string? hizuke)
        {
            DataTable dt = GetShukkaBiList();
            var list = dt.Rows.Cast<DataRow>().Select(r => DbAccess.ToStr(r["SHUKKA_BI"])).ToList();
            GamenUtil.BindCombo(cboHyojiBi, dt, "SHUKKA_BI", "SHUKKA_BI");
            GamenUtil.SelectCombo(cboHyojiBi, hizuke != null && list.Contains(hizuke) ? hizuke : GetShokiHyojiBi(list, DateTime.Today));
        }

        /// <summary>日付のプルダウンで選んでいる出荷日（yyyy-MM-dd。予定が1件もなければ空文字）</summary>
        private string GetSentakuHyojiBi()
        {
            return DbAccess.ToStr(cboHyojiBi.SelectedValue);
        }

        /// <summary>
        /// 日付のプルダウンで hizuke（yyyy-MM-dd）を選び、その日の一覧を出して新規入力の状態にする（日付を選んだとき）
        /// </summary>
        internal void SelectHyojiBi(string hizuke)
        {
            GamenUtil.SelectCombo(cboHyojiBi, hizuke);
            ShowIchiran(null);
            ClearInput();
        }

        /// <summary>
        /// 削除した後の表示。日付のプルダウンを作り直し（その日の予定がなくなったら初めの日を選ぶ）、一覧を出して新規入力の状態にする
        /// </summary>
        internal void ShowSakujoGo()
        {
            ShowHizukeList(GetSentakuHyojiBi());
            ShowIchiran(null);
            ClearInput();
        }

        /// <summary>
        /// 開いたときに選ぶ出荷日。hizuke（予定がある出荷日。新しい順）に今日があれば今日、なければ先頭（一番新しい日）。
        /// 予定がなければ空文字
        /// </summary>
        internal static string GetShokiHyojiBi(IReadOnlyList<string> hizuke, DateTime today)
        {
            string kyo = GamenUtil.ToHizukeMojiretsu(today);
            return hizuke.Contains(kyo) ? kyo : hizuke.FirstOrDefault() ?? "";
        }

        /// <summary>
        /// 日付のプルダウンで選んでいる日の一覧を表示する。sentaku があればその行を選ぶ
        /// </summary>
        internal void ShowIchiran(YoteiKey? sentaku)
        {
            dgvIchiran.DataSource = GetIchiran(GetSentakuHyojiBi());
            dgvIchiran.ClearSelection();
            foreach (DataGridViewRow row in dgvIchiran.Rows)
            {
                if (sentaku != null && row.DataBoundItem is DataRowView drv && ToKey(drv) == sentaku)
                {
                    dgvIchiran.CurrentCell = row.Cells[colShukkaNo.Name];
                    row.Selected = true;
                    return;
                }
            }
        }

        /// <summary>一覧の行の予定のキー</summary>
        private static YoteiKey ToKey(DataRowView drv)
        {
            return new YoteiKey(DbAccess.ToStr(drv["SHUKKA_BI"]), DbAccess.ToInt(drv["SHUKKA_NO"]) ?? 0, DbAccess.ToInt(drv["EDABAN"]) ?? 0);
        }

        /// <summary>
        /// 予定の出荷日を日付のプルダウンで選び（新しい日なら日付のプルダウンに足す）、一覧のその予定の行を選んで、
        /// 入力欄に表示する（登録した後。一覧にないときは行を選ばない）
        /// </summary>
        internal void SelectYotei(YoteiKey key)
        {
            ShowHizukeList(key.ShukkaBi);
            ShowIchiran(key);
            ShowSentakuGyo();
        }

        /// <summary>
        /// 新規入力の状態にする（「新規」を押したとき）
        /// </summary>
        internal void ShowShinki()
        {
            ClearInput();
            dgvIchiran.ClearSelection();
        }

        /// <summary>
        /// 入力欄を空にして、新規入力の状態にする（出荷日は日付のプルダウンで選んでいる日。変えてもよい）
        /// </summary>
        private void ClearInput()
        {
            _sentakuKey = null;
            SetKeyNyuryoku(true);
            txtShukkaNo.Text = "";
            txtShukkaBi.Text = GetSentakuHyojiBi();
            _keiyakuRendo.Clear();
            _haigoRendo.Clear();
            txtYoteiSuryo.Text = "";
            txtKaishiJikoku.Text = "";
            txtBiko.Text = "";
        }

        /// <summary>
        /// 一覧で選んだ行を入力欄に表示する
        /// </summary>
        private void ShowSentakuGyo()
        {
            if (dgvIchiran.SelectedRows.Count == 0 || dgvIchiran.SelectedRows[0].DataBoundItem is not DataRowView drv)
            {
                return;
            }
            _sentakuKey = ToKey(drv);
            SetKeyNyuryoku(false);
            txtShukkaNo.Text = _sentakuKey.Bangou;
            txtShukkaBi.Text = DbAccess.ToStr(drv["SHUKKA_BI"]);
            _keiyakuRendo.SetCode(DbAccess.ToStr(drv["KEIYAKU_CD"]));
            _haigoRendo.SetCode(DbAccess.ToStr(drv["HAIGO_NO"]));
            txtYoteiSuryo.Text = NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(drv["YOTEI_SURYO"]), KETA_SURYO_SHOSU);
            txtKaishiJikoku.Text = DbAccess.ToStr(drv["KAISHI_JIKOKU"]);
            txtBiko.Text = DbAccess.ToStr(drv["BIKO"]);
        }

        /// <summary>
        /// キーを決める欄（出荷日・契約・配合）を入力できるようにする（新規）か、できないようにする（登録済みの予定）
        /// </summary>
        private void SetKeyNyuryoku(bool isNyuryokuKa)
        {
            txtShukkaBi.ReadOnly = !isNyuryokuKa;
            txtKeiyakuCd.ReadOnly = !isNyuryokuKa;
            cboKeiyaku.Enabled = isNyuryokuKa;
            txtHaigoNo.ReadOnly = !isNyuryokuKa;
            cboHaigo.Enabled = isNyuryokuKa;
        }

        /// <summary>
        /// 入力チェック。エラーならメッセージを出してその欄にフォーカスを移し、false を返す
        /// </summary>
        private bool InputCheck()
        {
            return GamenUtil.CheckDate(this, txtShukkaBi, "出荷日", true)
                && _keiyakuRendo.Check(this)
                && _haigoRendo.Check(this)
                && CheckJufuku()
                && CheckYoteiSuryo()
                && GamenUtil.CheckTime(this, txtKaishiJikoku, "開始時刻", true)
                && GamenUtil.CheckMojiretsu(this, txtBiko, "備考", false, KETA_BIKO);
        }

        /// <summary>
        /// 新規のとき、同じ出荷日・契約・配合の予定がまだないかのチェック（同じ配合の予定は枝番を分けない）
        /// </summary>
        private bool CheckJufuku()
        {
            if (_sentakuKey != null)
            {
                return true;
            }
            YoteiKey? jufuku = GetJufukuKey(txtShukkaBi.Text.Trim(), _keiyakuRendo.Code, _haigoRendo.Code);
            if (jufuku == null)
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "出荷日 " + jufuku.ShukkaBi + " に、同じ契約・配合の出荷予定（出荷No " + jufuku.Bangou + "）がすでにあります。\n" +
                "その予定を直すときは、一覧から選んでください。", txtHaigoNo);
        }

        /// <summary>予定数量のチェック（0 より大きい）</summary>
        private bool CheckYoteiSuryo()
        {
            if (!GamenUtil.CheckSuchi(this, txtYoteiSuryo, "予定数量", true, KETA_SURYO_SEISU, KETA_SURYO_SHOSU))
            {
                return false;
            }
            if (NyuryokuCheck.ToDecimal(txtYoteiSuryo.Text) <= 0)
            {
                return GamenUtil.ShowNyuryokuError(this, "予定数量は 0 より大きい値を入力してください。", txtYoteiSuryo);
            }
            return true;
        }

        /// <summary>
        /// 入力欄の値を取り出す
        /// </summary>
        private YoteiData GetInputData()
        {
            return new YoteiData
            {
                Key = _sentakuKey,
                ShukkaBi = txtShukkaBi.Text.Trim(),
                KeiyakuCd = _keiyakuRendo.Code,
                HaigoNo = _haigoRendo.Code,
                YoteiSuryo = NyuryokuCheck.ToDecimal(txtYoteiSuryo.Text),
                KaishiJikoku = txtKaishiJikoku.Text.Trim(),
                Biko = txtBiko.Text.Trim(),
            };
        }

        // ============================================================
        // DB の処理（テストから呼ぶので internal static にしている）
        // ============================================================

        /// <summary>
        /// 一覧のデータ（出荷日・出荷No・枝番の順）。「出荷No-枝番」（YOTEI_BANGOU）と、現場名と呼び方を付ける。
        /// shukkaBi（yyyy-MM-dd）を渡すとその日の予定だけ、null なら全部の予定
        /// </summary>
        internal static DataTable GetIchiran(string? shukkaBi = null)
        {
            // 小数の列（TEXT）は一覧の書式（0.00）が効くよう decimal の列にする
            return DbAccess.ToSuchiRetsu(DbAccess.Query(
                "SELECT Y.SHUKKA_BI, Y.SHUKKA_NO, Y.EDABAN, " + YoteiKey.BangouSql("Y") + " AS YOTEI_BANGOU, " +
                "Y.KAISHI_JIKOKU, Y.KEIYAKU_CD, K.GENBA_MEI, Y.HAIGO_NO, H.YOBIKATA, Y.YOTEI_SURYO, Y.BIKO " +
                "FROM T_YOTEI Y " +
                "LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = Y.KEIYAKU_CD " +
                "LEFT JOIN M_HAIGO H ON H.HAIGO_NO = Y.HAIGO_NO " +
                "WHERE @SHUKKA_BI IS NULL OR Y.SHUKKA_BI = @SHUKKA_BI " +
                "ORDER BY Y.SHUKKA_BI, Y.SHUKKA_NO, Y.EDABAN",
                DbAccess.P("@SHUKKA_BI", shukkaBi)), "YOTEI_SURYO");
        }

        /// <summary>日付のプルダウン用の一覧。予定がある出荷日（SHUKKA_BI。yyyy-MM-dd）を新しい順に返す</summary>
        internal static DataTable GetShukkaBiList()
        {
            return DbAccess.Query("SELECT DISTINCT SHUKKA_BI FROM T_YOTEI ORDER BY SHUKKA_BI DESC");
        }

        /// <summary>予定が登録済みか</summary>
        internal static bool IsSonzai(YoteiKey key)
        {
            return DbHojo.Exists("SELECT COUNT(*) FROM T_YOTEI WHERE " + YoteiKey.WHERE, key.P());
        }

        /// <summary>同じ出荷日・契約・配合の予定のキー（なければ null）</summary>
        internal static YoteiKey? GetJufukuKey(string shukkaBi, string keiyakuCd, string haigoNo)
        {
            using var cn = DbAccess.GetConnection();
            return GetJufukuKey(cn, null, shukkaBi, keiyakuCd, haigoNo);
        }

        private static YoteiKey? GetJufukuKey(SqliteConnection cn, SqliteTransaction? tran, string shukkaBi, string keiyakuCd, string haigoNo)
        {
            DataTable dt = DbAccess.Query(cn, tran,
                "SELECT SHUKKA_NO, EDABAN FROM T_YOTEI WHERE SHUKKA_BI = @SHUKKA_BI AND KEIYAKU_CD = @KEIYAKU_CD AND HAIGO_NO = @HAIGO_NO " +
                "ORDER BY SHUKKA_NO, EDABAN LIMIT 1",
                DbAccess.P("@SHUKKA_BI", shukkaBi), DbAccess.P("@KEIYAKU_CD", keiyakuCd), DbAccess.P("@HAIGO_NO", haigoNo));
            if (dt.Rows.Count == 0)
            {
                return null;
            }
            return new YoteiKey(shukkaBi, DbAccess.ToInt(dt.Rows[0]["SHUKKA_NO"]) ?? 0, DbAccess.ToInt(dt.Rows[0]["EDABAN"]) ?? 0);
        }

        /// <summary>
        /// 新しい予定に振るキー。同じ出荷日・同じ契約の予定があれば、その出荷No で枝番をその出荷No の最大＋1 に、
        /// なければ、その出荷日の出荷No の最大＋1 で枝番 1 にする（出荷No は日ごとに 1 から、契約ごと）
        /// </summary>
        internal static YoteiKey GetFuriKey(string shukkaBi, string keiyakuCd)
        {
            using var cn = DbAccess.GetConnection();
            return GetFuriKey(cn, null, shukkaBi, keiyakuCd);
        }

        private static YoteiKey GetFuriKey(SqliteConnection cn, SqliteTransaction? tran, string shukkaBi, string keiyakuCd)
        {
            int? shukkaNo = DbAccess.ToInt(DbAccess.Scalar(cn, tran,
                "SELECT MIN(SHUKKA_NO) FROM T_YOTEI WHERE SHUKKA_BI = @SHUKKA_BI AND KEIYAKU_CD = @KEIYAKU_CD",
                DbAccess.P("@SHUKKA_BI", shukkaBi), DbAccess.P("@KEIYAKU_CD", keiyakuCd)));
            if (shukkaNo == null)
            {
                int no = DbAccess.ToInt(DbAccess.Scalar(cn, tran,
                    "SELECT IFNULL(MAX(SHUKKA_NO), 0) + 1 FROM T_YOTEI WHERE SHUKKA_BI = @SHUKKA_BI", DbAccess.P("@SHUKKA_BI", shukkaBi))) ?? 1;
                if (no > YoteiKey.SHUKKA_NO_MAX)
                {
                    throw new InvalidOperationException("出荷日 " + shukkaBi + " の出荷No は " + YoteiKey.SHUKKA_NO_MAX +
                        " まで使っているため、新しい契約の予定を追加できません。");
                }
                return new YoteiKey(shukkaBi, no, 1);
            }
            int edaban = DbAccess.ToInt(DbAccess.Scalar(cn, tran,
                "SELECT IFNULL(MAX(EDABAN), 0) + 1 FROM T_YOTEI WHERE SHUKKA_BI = @SHUKKA_BI AND SHUKKA_NO = @SHUKKA_NO",
                DbAccess.P("@SHUKKA_BI", shukkaBi), DbAccess.P("@SHUKKA_NO", shukkaNo.Value))) ?? 1;
            if (edaban > YoteiKey.EDABAN_MAX)
            {
                throw new InvalidOperationException("出荷日 " + shukkaBi + " の出荷No " + shukkaNo.Value.ToString("000", System.Globalization.CultureInfo.InvariantCulture) +
                    " の枝番は " + YoteiKey.EDABAN_MAX + " まで使っているため、この契約の予定を追加できません。");
            }
            return new YoteiKey(shukkaBi, shukkaNo.Value, edaban);
        }

        /// <summary>
        /// 登録の確認のメッセージ。追加のときは番号を出さない（確認してから登録するまでに、ほかの PC が同じ日の予定を足すと
        /// 番号が変わるため。実際の番号は登録した後に知らせる）
        /// </summary>
        internal static string GetTorokuKakunin(YoteiData data, bool isKoshin)
        {
            return isKoshin
                ? "出荷No " + data.Key!.Bangou + " を更新します。よろしいですか？"
                : "出荷予定を追加します（出荷No・枝番は登録のときに自動で振ります）。よろしいですか？";
        }

        /// <summary>
        /// 登録する。キーがあれば更新（予定数量・開始時刻・備考だけ。出荷日・契約・配合はキーなので変えない）、
        /// なければ追加（キーは GetFuriKey で自動で振る）。登録した予定のキーを返す。
        /// 更新のとき、その予定がなければ（ほかの PC が削除したなど）例外にする。
        /// 追加のとき、同じ出荷日・契約・配合の予定がすでにあれば例外にする
        /// </summary>
        internal static YoteiKey SaveYotei(YoteiData data)
        {
            if (data.Key != null)
            {
                UpdateYotei(data.Key, data);
                return data.Key;
            }

            YoteiKey? newKey = null;
            DbAccess.RunInTransaction((cn, tran) =>
            {
                // 画面でも調べるが、調べた後にほかの PC が同じ予定を足すことがあるので、登録のトランザクションの中でも調べる
                YoteiKey? jufuku = GetJufukuKey(cn, tran, data.ShukkaBi, data.KeiyakuCd, data.HaigoNo);
                if (jufuku != null)
                {
                    throw new InvalidOperationException("出荷日 " + data.ShukkaBi + " に、同じ契約・配合の出荷予定（出荷No " + jufuku.Bangou + "）がすでにあります。");
                }
                newKey = GetFuriKey(cn, tran, data.ShukkaBi, data.KeiyakuCd);
                DbAccess.Execute(cn, tran,
                    "INSERT INTO T_YOTEI (SHUKKA_BI, SHUKKA_NO, EDABAN, KEIYAKU_CD, HAIGO_NO, YOTEI_SURYO, KAISHI_JIKOKU, BIKO) " +
                    "VALUES (@SHUKKA_BI, @SHUKKA_NO, @EDABAN, @KEIYAKU_CD, @HAIGO_NO, @YOTEI_SURYO, @KAISHI_JIKOKU, @BIKO)",
                    newKey.P(DbAccess.P("@KEIYAKU_CD", data.KeiyakuCd), DbAccess.P("@HAIGO_NO", data.HaigoNo),
                        DbAccess.P("@YOTEI_SURYO", data.YoteiSuryo), DbAccess.P("@KAISHI_JIKOKU", data.KaishiJikoku),
                        DbAccess.P("@BIKO", data.Biko)));
            });
            return newKey!;
        }

        /// <summary>予定数量・開始時刻・備考を更新する。更新した件数が 0 件（予定がない）なら例外にする</summary>
        private static void UpdateYotei(YoteiKey key, YoteiData data)
        {
            DbAccess.RunInTransaction((cn, tran) =>
            {
                int kensu = DbAccess.Execute(cn, tran,
                    "UPDATE T_YOTEI SET YOTEI_SURYO = @YOTEI_SURYO, KAISHI_JIKOKU = @KAISHI_JIKOKU, BIKO = @BIKO WHERE " + YoteiKey.WHERE,
                    key.P(DbAccess.P("@YOTEI_SURYO", data.YoteiSuryo), DbAccess.P("@KAISHI_JIKOKU", data.KaishiJikoku),
                        DbAccess.P("@BIKO", data.Biko)));
                if (kensu == 0)
                {
                    throw new InvalidOperationException("出荷日 " + key.ShukkaBi + " の出荷No " + key.Bangou +
                        " の予定がありません（ほかの PC で削除されたかもしれません）。");
                }
            });
        }

        /// <summary>
        /// 削除できない理由を返す。削除できるときは null。
        /// 出荷実績（伝票）がある予定は削除できない
        /// </summary>
        internal static string? GetSakujoFukaRiyu(YoteiKey key)
        {
            using var cn = DbAccess.GetConnection();
            return GetSakujoFukaRiyu(cn, null, key);
        }

        private static string? GetSakujoFukaRiyu(SqliteConnection cn, SqliteTransaction? tran, YoteiKey key)
        {
            long jisseki = DbHojo.Count(cn, tran, "SELECT COUNT(*) FROM T_JISSEKI WHERE " + YoteiKey.WHERE, key.P());
            if (jisseki > 0)
            {
                return "この予定には出荷実績（" + jisseki + " 件）があるため、削除できません。";
            }
            return null;
        }

        /// <summary>
        /// 削除する。その予定の出荷指示配合値も消す。画面では GetSakujoFukaRiyu で先に調べるが、調べた後にほかの PC が
        /// 伝票を足すことがあるので、削除のトランザクションの中でも調べ直し、削除できなければ例外にする
        /// </summary>
        internal static void DeleteYotei(YoteiKey key)
        {
            DbAccess.RunInTransaction((cn, tran) =>
            {
                string? riyu = GetSakujoFukaRiyu(cn, tran, key);
                if (riyu != null)
                {
                    throw new InvalidOperationException(riyu);
                }
                DbAccess.Execute(cn, tran, "DELETE FROM T_YOTEI_SHIJI WHERE " + YoteiKey.WHERE, key.P());
                DbAccess.Execute(cn, tran, "DELETE FROM T_YOTEI WHERE " + YoteiKey.WHERE, key.P());
            });
        }
    }
}
