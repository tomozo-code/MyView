using PhotoSauce.MagicScaler;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.DirectoryServices;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

// --------------------------------------------------------
// 一覧印刷フォーム
// --------------------------------------------------------

// 印刷設定値は、「PrintSettings.txt」へ保存

namespace MyView
{
    public partial class Form4 : Form
    {
        private readonly PrintDocument _printDocument = new PrintDocument();
        private readonly List<string> _imageFiles = new List<string>();
        private int _currentPageIndex = 0;

        // プレビュー専用ページ番号（0から開始）
        private int _previewPageIndex = 0;

        private bool _isActualPrinting = false;
        // 印刷範囲
        private int _printFromPage = 1;
        private int _printToPage = 1;

        private bool _isLoadingSettings = false;

        private bool _isRestoringPrinter = false;

        private bool _isSyncingPrinterSettings = false;

        // 前回終了時(Form4を閉じたとき)の印刷設定保存
        // C:\Users\ユーザー名\AppData\Local\MyView\LastFolder.txt
        private string PrintSettingsFilePath =>
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "MyView",
                "PrintSettings.txt");


        // 右ドラッグによるプレビュー移動
        private bool _isPreviewDragging = false;
        private Point _previewDragStartPoint;
        private int _previewDragStartHorizontalValue;
        private int _previewDragStartVerticalValue;

        // ============================================================
        // コンストラクタ
        // ============================================================

        public Form4(List<string> imageFiles)
        {
            InitializeComponent();

            // Form4でKeyDownを拾えるように
            this.KeyPreview = true;

            // フォームサイズ
            this.Width = 1000;
            this.Height = 700;
            this.MinimumSize = new Size(400, 400);
            this.WindowState = FormWindowState.Maximized;

            toolStripContainer1.Dock = DockStyle.Fill;

            splitContainer1.Dock = DockStyle.Fill;
            splitContainer1.SplitterDistance = 100;
            splitContainer1.Panel1MinSize = 200;
            splitContainer1.Panel1.BackColor = Color.Gray;

            previewControl.Dock = DockStyle.Fill;

            // 背景色
            previewControl.BackColor = Color.Gray;


            setDpi.Items.AddRange(new string[] { "100", "200", "300", "400", "500", "600" });
            setDpi.SelectedIndex = 2;

            setDirection.Items.AddRange(new string[] { "縦", "横" });
            setDirection.SelectedIndex = 0;

            setFileName.Items.AddRange(new string[] { "拡張子あり", "拡張子なし", "ファイル名なし" });
            setFileName.SelectedIndex = 0;

            toolStripStatusLabel1.Text = "一覧印刷を行います。";

            // NumericUpDown の初期値・範囲ガード設定
            tate.Minimum = 1;
            tate.Maximum = 10;
            if (tate.Value < 1) tate.Value = 4;

            yoko.Minimum = 1;
            yoko.Maximum = 10;
            if (yoko.Value < 1) yoko.Value = 2;

            if (imageFiles != null)
            {
                _imageFiles = new List<string>(imageFiles);
            }

            // PrintPreviewControl に Document を割り当て
            //previewControl.Document = _printDocument;

            // 印刷設定の初期値
            // A4(210mm×297mm)・幅・高さ
            _printDocument.DefaultPageSettings.PaperSize = new PaperSize("A4 (210x297mm)", 827, 1169);
            // 縦:false、横:ture
            _printDocument.DefaultPageSettings.Landscape = false;
            // 余白10mm 指定は1/100インチ
            int margin = (int)Math.Round(10 / 25.4 * 100);

            _printDocument.DefaultPageSettings.Margins =
                new Margins(
                    margin,
                    margin,
                    margin,
                    margin);

            setMarginLeft.Text = "10.00";
            setMarginRight.Text = "10.00";
            setMarginTop.Text = "10.00";
            setMarginBottom.Text = "10.00";

            // ページ設定は非表示にしておく
            btnPageSet.Visible = false;

            // フォント一覧を取得して追加
            foreach (FontFamily font in FontFamily.Families.OrderBy(f => f.Name))
            {
                setFont.Items.Add(font.Name);
            }
            setFont.SelectedItem = "Yu Gothic UI";

            setFontSize.Minimum = 1;
            setFontSize.Maximum = 16;
            if (setFontSize.Value < 1) setFontSize.Value = 8;

            // NumericUpDown などのコントロールにイベントを一括紐付け
            tate.MouseMove += NumericUpDown_MouseMove;
            yoko.MouseMove += NumericUpDown_MouseMove;
            setFontSize.MouseMove += NumericUpDown_MouseMove;

            // 印刷ページ描画イベントを登録
            _printDocument.PrintPage += PrintDocument_PrintPage;

            // ページ切り替えイベント
            previewControl.PreviousPageRequested += (_, _) => GoToPreviousPage();
            previewControl.NextPageRequested += (_, _) => GoToNextPage();

            previewControl.Focus();

        }

        // ============================================================
        // マウスONで説明 
        // ============================================================
        private void Menu_MouseEnter(object? sender, EventArgs e)
        {
            string? message = null;

            // 通常のコントロール（Button, TextBox など）
            if (sender is Control control)
            {
                Control? target = control;

                // Tagが見つかるまで親をたどる
                while (target != null)
                {
                    if (target.Tag != null)
                    {
                        message = target.Tag.ToString();
                        break;
                    }

                    target = target.Parent;
                }

                // Tagが設定されていればToolTipをセット
                if (!string.IsNullOrEmpty(message))
                {
                    toolTip1.SetToolTip(control, message);
                }
            }
            // メニュー項目やツールバー項目（ToolStripMenuItem, ToolStripButton など）
            else if (sender is ToolStripItem item)
            {
                if (item.Tag != null)
                {
                    message = item.Tag.ToString();
                }

                if (!string.IsNullOrEmpty(message))
                {
                    item.ToolTipText = message;
                }
            }

            // ステータスバーへの表示更新
            if (!string.IsNullOrEmpty(message))
            {
                toolStripStatusLabel1.Text = message;
            }
        }

        // ============================================================
        // マウス離脱 
        // ============================================================
        private void Menu_MouseLeave(object? sender, EventArgs e)
        {
            toolStripStatusLabel1.Text = "一覧印刷を行います。";
        }

        // ============================================================
        // NumericUpDown上で説明
        // ============================================================
        private void NumericUpDown_MouseMove(object? sender, MouseEventArgs e)
        {
            if (sender is NumericUpDown nud &&
                nud.Tag != null)
            {
                string message = nud.Tag.ToString()!;

                if (toolStripStatusLabel1.Text != message)
                {
                    toolStripStatusLabel1.Text = message;
                }

                toolTip1.SetToolTip(nud, message);
            }
        }

        // ============================================================
        // フォームを閉じるとき
        // ============================================================
        private void Form4_FormClosing(object sender, FormClosingEventArgs e)
        {
            // 余白チェック
            if (!ApplyMargins())
            {
                // エラーがある場合はフォームを閉じない
                e.Cancel = true;
                return;
            }

            // 印刷設定を保存
            SavePrintSettings();
        }

        // ============================================================
        // 閉じるを押したとき
        // ============================================================
        private void btnClose_Click(object sender, EventArgs e)
        {

            // 現在のフォームを閉じる
            this.Close();
        }

        // ============================================================
        // フォームを閉じるときに印刷設定を保存
        // ============================================================
        private void SavePrintSettings()
        {
            try
            {
                string folder = Path.GetDirectoryName(PrintSettingsFilePath)!;

                Directory.CreateDirectory(folder);

                var pageSettings = _printDocument.DefaultPageSettings;

                string paperName = setPaper.SelectedItem?.ToString()!;

                PaperSize? paperSize =
                    _printDocument.PrinterSettings.PaperSizes
                        .Cast<PaperSize>()
                        .FirstOrDefault(p =>
                            string.Equals(
                                p.PaperName,
                                paperName,
                                StringComparison.OrdinalIgnoreCase));


                var lines = new List<string>
                {
                    // 縦配置数
                    $"tate={tate.Value}",
                    // 横配置数
                    $"yoko={yoko.Value}", 
                     // 解像度
                    $"dpi={setDpi.Text}",
                    // ファイル名の表示
                    $"fileName={setFileName.Text}",
                    // フォント
                    $"font={setFont.Text}",
                    // フォントサイズ
                    $"fontSize={setFontSize.Value}",
                    // プリンタ名
                    $"printerName={_printDocument.PrinterSettings.PrinterName}",
                    // 用紙
                    $"paperName={paperSize?.PaperName}",
                    $"paperWidth={paperSize?.Width}",
                    $"paperHeight={paperSize?.Height}",
                    // 用紙の方向(縦・横)
                    $"landscape={_printDocument.DefaultPageSettings.Landscape}",
                    // 余白(mmで保存)
                    $"marginLeft={setMarginLeft.Text}",
                    $"marginRight={setMarginRight.Text}",
                    $"marginTop={setMarginTop.Text}",
                    $"marginBottom={setMarginBottom.Text}"
                };

                File.WriteAllLines(PrintSettingsFilePath, lines, Encoding.UTF8);
            }
            catch
            {
                // 設定保存失敗はアプリの動作を止めない
            }
        }

        // ============================================================
        // プレビューの拡大・縮小
        // ============================================================
        private void ChangeZoom(double amount)
        {
            // 現在の倍率に増減値を加算
            float newZoom = previewControl.Zoom + (float)amount;

            // ズーム範囲を制限
            if (newZoom < 0.2f)
                newZoom = 0.2f;

            if (newZoom > 3.0f)
                newZoom = 3.0f;

            // 拡大率を反映
            previewControl.Zoom = newZoom;
        }

        // ============================================================
        // フォームを開いたとき
        // ============================================================
        private void Form4_Load(object sender, EventArgs e)
        {
            _isLoadingSettings = true;
            try
            {
                // 印刷設定を読み込む
                LoadPrintSettings();

                // プリンタ一覧を取得
                LoadPrinterName();

                // 選択しているプリンタの用紙取得
                LoadPaperSizes();

                // プリンタ名ラベルの更新
                UpdatePrinterInfo();
            }
            finally
            {
                _isLoadingSettings = false;
            }

            // 設定ファイルの余白をチェック
            // この時点では setPaper / setDirection が設定済み
            if (!ApplyMargins())
            {
                // 不正な余白だった場合は初期値に戻す
                setMarginLeft.Text = "10.00";
                setMarginRight.Text = "10.00";
                setMarginTop.Text = "10.00";
                setMarginBottom.Text = "10.00";

                _printDocument.DefaultPageSettings.Margins =
                    new Margins(
                        MmToHundredthsInch(10.00m),
                        MmToHundredthsInch(10.00m),
                        MmToHundredthsInch(10.00m),
                        MmToHundredthsInch(10.00m));
            }

            // プレビューの再描画更新
            RefreshPreview();

        }

        // ============================================================
        // キー操作
        // ============================================================
        private void Form4_KeyDown(object sender, KeyEventArgs e)
        {
            // EscキーでForm4を閉じる
            if (e.KeyCode == Keys.Escape)
            {
                Close();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
        }

        // ============================================================
        // フォームを開いたときに印刷設定を読み込む
        // ============================================================
        private void LoadPrintSettings()
        {
            try
            {
                if (!File.Exists(PrintSettingsFilePath))
                    return;

                string[] lines = File.ReadAllLines(PrintSettingsFilePath, Encoding.UTF8);
                // プリンタ名(とりあえず空白に)
                string printerName = "";
                // 用紙サイズ
                string paperName = "A4 (210x297mm)";
                int paperWidth = 827;
                int paperHeight = 1169;
                // 用紙方向
                bool landscape = false;
                // 余白（mm）
                decimal marginLeftMm = 10.00m;
                decimal marginRightMm = 10.00m;
                decimal marginTopMm = 10.00m;
                decimal marginBottomMm = 10.00m;
                // フォント
                string fontName = "Yu Gothic UI";
                //setFont.SelectedItem = fontName;
                //int fontSize = 8;

                foreach (string line in lines)
                {
                    string[] parts = line.Split('=', 2);

                    if (parts.Length != 2)
                        continue;

                    string key = parts[0];
                    string value = parts[1];

                    switch (key)
                    {
                        // 縦配置数
                        case "tate":
                            if (decimal.TryParse(value, out decimal tateValue))
                            {
                                tate.Value =
                                    Math.Max(
                                        tate.Minimum,
                                        Math.Min(
                                            tate.Maximum,
                                            tateValue));
                            }
                            break;
                        // 横配置数
                        case "yoko":
                            if (decimal.TryParse(value, out decimal yokoValue))
                            {
                                yoko.Value =
                                    Math.Max(
                                        yoko.Minimum,
                                        Math.Min(
                                            yoko.Maximum,
                                            yokoValue));
                            }
                            break;
                        // 解像度
                        case "dpi":
                            if (setDpi.Items.Contains(value))
                            {
                                setDpi.SelectedItem = value;
                            }
                            break;
                        // ファイル名
                        case "fileName":
                            if (setFileName.Items.Contains(value))
                            {
                                setFileName.SelectedItem = value;
                            }
                            break;
                        // フォント
                        case "font":
                            fontName = value;
                            if (!string.IsNullOrEmpty(fontName) && setFont.Items.Contains(fontName))
                            {
                                setFont.SelectedItem = fontName;
                            }
                            break;
                        // フォントサイズ
                        case "fontSize":
                            if (decimal.TryParse(value, out decimal fontSizeValue))
                            {
                                setFontSize.Value =
                                    Math.Max(
                                        setFontSize.Minimum,
                                        Math.Min(
                                            setFontSize.Maximum,
                                            fontSizeValue));
                            }
                            break;
                        // プリンタ名
                        case "printerName":
                            printerName = value;
                            break;
                        // 用紙名
                        case "paperName":
                            paperName = value;
                            break;
                        // 用紙の幅
                        case "paperWidth":
                            int.TryParse(value, out paperWidth);
                            break;
                        // 用紙の高さ
                        case "paperHeight":
                            int.TryParse(value, out paperHeight);
                            break;
                        // 用紙方向
                        case "landscape":
                            bool.TryParse(value, out landscape);
                            break;
                        // 余白
                        case "marginLeft":
                            decimal.TryParse(value, out marginLeftMm);
                            break;

                        case "marginRight":
                            decimal.TryParse(value, out marginRightMm);
                            break;

                        case "marginTop":
                            decimal.TryParse(value, out marginTopMm);
                            break;

                        case "marginBottom":
                            decimal.TryParse(value, out marginBottomMm);
                            break;
                    }
                }

                // 読み込んだページ設定を PrintDocument に反映
                // 保存されていたプリンタを反映
                if (!string.IsNullOrWhiteSpace(printerName) &&
                    PrinterSettings.InstalledPrinters
                        .Cast<string>()
                        .Any(p =>
                            string.Equals(
                                p,
                                printerName,
                                StringComparison.OrdinalIgnoreCase)))
                {
                    _printDocument.PrinterSettings.PrinterName = printerName;
                }

                // 用紙、用紙サイズ
                PaperSize? foundPaperSize =
                    _printDocument.PrinterSettings.PaperSizes
                        .Cast<PaperSize>()
                        .FirstOrDefault(p =>
                            string.Equals(
                                p.PaperName,
                                paperName,
                                StringComparison.OrdinalIgnoreCase));

                if (foundPaperSize != null)
                {
                    _printDocument.DefaultPageSettings.PaperSize = foundPaperSize;
                }
                else
                {
                    // プリンターに該当用紙がない場合は保存値を使用
                    _printDocument.DefaultPageSettings.PaperSize =
                        new PaperSize(
                            paperName,
                            paperWidth,
                            paperHeight);
                }

                // 用紙方向(縦、横)
                _printDocument.DefaultPageSettings.Landscape = landscape;

                // 余白
                _printDocument.DefaultPageSettings.Margins =
                    new Margins(
                        MmToHundredthsInch(marginLeftMm),
                        MmToHundredthsInch(marginRightMm),
                        MmToHundredthsInch(marginTopMm),
                        MmToHundredthsInch(marginBottomMm)
                        );

                // 読み込んだ余白をTextBoxに表示
                setMarginLeft.Text = marginLeftMm.ToString("F2");
                setMarginRight.Text = marginRightMm.ToString("F2");
                setMarginTop.Text = marginTopMm.ToString("F2");
                setMarginBottom.Text = marginBottomMm.ToString("F2");

            }
            catch
            {
                // 読み込み失敗時は初期設定のまま
            }
        }

        // ============================================================
        // プリンタ一覧を取得
        // ============================================================
        private void LoadPrinterName()
        {
            setPrinterName.Items.Clear();

            foreach (string printerName in PrinterSettings.InstalledPrinters)
            {
                setPrinterName.Items.Add(printerName);
            }

            // 現在のプリンタを選択
            string currentPrinter = _printDocument.PrinterSettings.PrinterName;

            int index = setPrinterName.Items.IndexOf(currentPrinter);

            if (index >= 0)
            {
                setPrinterName.SelectedIndex = index;
            }
            else if (setPrinterName.Items.Count > 0)
            {
                setPrinterName.SelectedIndex = 0;
            }

        }

        // ============================================================
        // 選択しているプリンタの用紙取得
        // ============================================================
        private void LoadPaperSizes()
        {
            setPaper.Items.Clear();

            foreach (PaperSize paperSize in
                _printDocument.PrinterSettings.PaperSizes)
            {
                setPaper.Items.Add(paperSize.PaperName);
            }

            // プリンタの既定用紙を選択
            int index = setPaper.Items.IndexOf(_printDocument.DefaultPageSettings.PaperSize.PaperName);

            if (index >= 0)
            {
                setPaper.SelectedIndex = index;
            }
            else if (setPaper.Items.Count > 0)
            {
                setPaper.SelectedIndex = 0;
            }

        }

        // ============================================================
        // プレビューの再描画更新
        // ============================================================
        private void RefreshPreview()
        {
            _previewPageIndex = 0;
            UpdatePreviewPage();

        }

        // ============================================================
        // プレビュー画像の生成・表示
        // ============================================================
        private void UpdatePreviewPage()
        {
            int rows = (int)tate.Value;
            int cols = (int)yoko.Value;

            int itemsPerPage = rows * cols;

            if (itemsPerPage <= 0 || _imageFiles.Count == 0)
            {
                previewControl.ClearPageImage();
                UpdatePageLabel();
                return;
            }

            int totalPages = (int)Math.Ceiling((double)_imageFiles.Count / itemsPerPage);

            // ページ番号の範囲チェック
            if (_previewPageIndex < 0)
                _previewPageIndex = 0;

            if (_previewPageIndex >= totalPages)
                _previewPageIndex = totalPages - 1;

            Bitmap? previewImage = null;

            try
            {
                previewImage = CreatePreviewPageImage(_previewPageIndex);

                // Bitmapの所有権をpreviewControlへ渡す
                previewControl.SetPageImage(previewImage);

                previewImage = null;
            }
            catch (Exception ex)
            {
                previewImage?.Dispose();

                previewControl.ClearPageImage();

                MessageBox.Show(
                    $"プレビュー画像の生成に失敗しました。\n{ex.Message}",
                    "プレビュー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            UpdatePageLabel();
        }

        // ============================================================
        // プレビュー用1ページ画像の生成
        // ============================================================
        private Bitmap CreatePreviewPageImage(int pageIndex)
        {
            const float previewDpi = 120f;

            int rows = (int)tate.Value;
            int cols = (int)yoko.Value;

            int itemsPerPage = rows * cols;

            int startIndex = pageIndex * itemsPerPage;

            int imageCount = Math.Min(itemsPerPage, _imageFiles.Count - startIndex);

            if (imageCount <= 0)
                throw new InvalidOperationException("表示する画像がありません。");

            string[] pageFilePaths =
                _imageFiles.Skip(startIndex)
                           .Take(imageCount)
                           .ToArray();

            // 用紙サイズ（1/100インチ）
            PageSettings pageSettings = _printDocument.DefaultPageSettings;

            int paperWidth = pageSettings.PaperSize.Width;
            int paperHeight = pageSettings.PaperSize.Height;

            // 横向きの場合は幅と高さを入れ替える
            if (pageSettings.Landscape)
            {
                (paperWidth, paperHeight) = (paperHeight, paperWidth);
            }

            // プレビューBitmapのピクセルサイズ
            int bitmapWidth = Math.Max(1, (int)Math.Round(paperWidth / 100f * previewDpi));

            int bitmapHeight = Math.Max(1, (int)Math.Round(paperHeight / 100f * previewDpi));

            Bitmap bitmap = new Bitmap(bitmapWidth, bitmapHeight);

            bitmap.SetResolution(previewDpi, previewDpi);

            try
            {
                using Graphics g = Graphics.FromImage(bitmap);

                g.Clear(Color.White);

                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                // 1/100インチ単位で描画できるようにする
                g.ScaleTransform(previewDpi / 100f, previewDpi / 100f);

                Margins margins = pageSettings.Margins;

                Rectangle marginBounds =
                    new Rectangle(
                        margins.Left,
                        margins.Top,
                        paperWidth - margins.Left - margins.Right,
                        paperHeight - margins.Top - margins.Bottom);

                float cellWidth = (float)marginBounds.Width / cols;
                float cellHeight = (float)marginBounds.Height / rows;

                // 印刷プレビューは120dpi固定
                float fileNameHeight = setFileName.SelectedIndex == 2 ? 0 : 20;

                float imageAreaWidth = cellWidth - 4;

                float imageAreaHeight = cellHeight - fileNameHeight - 6;

                int targetWidth =
                    Math.Max(
                        1,
                        (int)Math.Ceiling(
                            imageAreaWidth / 100f * previewDpi));

                int targetHeight =
                    Math.Max(
                        1,
                        (int)Math.Ceiling(
                            imageAreaHeight / 100f * previewDpi));

                Image?[] pageImages =
                    CreatePageImagesAsync(
                        pageFilePaths,
                        targetWidth,
                        targetHeight)
                    .GetAwaiter()
                    .GetResult();

                try
                {
                    using Font fileNameFont = new Font(setFont.Text, (float)setFontSize.Value);

                    using StringFormat stringFormat = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Near
                    };

                    for (int localIndex = 0;
                         localIndex < itemsPerPage;
                         localIndex++)
                    {
                        int row = localIndex / cols;
                        int col = localIndex % cols;

                        float x = marginBounds.Left + col * cellWidth;
                        float y = marginBounds.Top + row * cellHeight;

                        RectangleF cellRect =
                            new RectangleF(
                                x,
                                y,
                                cellWidth,
                                cellHeight);

                        // セルの枠線
                        g.DrawRectangle(
                            Pens.LightGray,
                            cellRect.X,
                            cellRect.Y,
                            cellRect.Width,
                            cellRect.Height);

                        int imageIndex = startIndex + localIndex;

                        if (imageIndex >= _imageFiles.Count)
                            continue;

                        RectangleF imageRect =
                            new RectangleF(
                                cellRect.X + 2,
                                cellRect.Y + 2,
                                cellRect.Width - 4,
                                cellRect.Height - fileNameHeight - 6);

                        // 画像描画
                        if (localIndex < pageImages.Length)
                        {
                            Image? img = pageImages[localIndex];

                            if (img != null)
                            {
                                DrawImageKeepAspectRatio(g, img, imageRect);
                            }
                        }

                        // ファイル名
                        string fileName = "";

                        switch (setFileName.SelectedIndex)
                        {
                            case 0:
                                fileName = Path.GetFileName(
                                    _imageFiles[imageIndex]);
                                break;

                            case 1:
                                fileName = Path.GetFileNameWithoutExtension(
                                    _imageFiles[imageIndex]);
                                break;

                            case 2:
                                fileName = "";
                                break;
                        }

                        if (setFileName.SelectedIndex != 2)
                        {
                            RectangleF fileNameRect =
                                new RectangleF(
                                    cellRect.X + 5,
                                    cellRect.Bottom - fileNameHeight - 5,
                                    cellRect.Width - 10,
                                    fileNameHeight);

                            g.DrawString(
                                fileName,
                                fileNameFont,
                                Brushes.Black,
                                fileNameRect,
                                stringFormat);
                        }
                    }
                }
                finally
                {
                    foreach (Image? image in pageImages)
                    {
                        image?.Dispose();
                    }
                }

                return bitmap;
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }

        // ============================================================
        // プリンタ名ラベルの更新
        // ============================================================
        private void UpdatePrinterInfo()
        {
            // 用紙の向き 縦:1、横:0
            setDirection.SelectedIndex = _printDocument.DefaultPageSettings.Landscape ? 1 : 0;

            // setPrinterName の選択状態を復元
            int printerIndex = setPrinterName.Items.IndexOf(_printDocument.PrinterSettings.PrinterName);

            if (printerIndex >= 0)
            {
                setPrinterName.SelectedIndex = printerIndex;
            }
            else if (setPrinterName.Items.Count > 0)
            {
                setPrinterName.SelectedIndex = 0;
            }
        }

        // ============================================================
        // ページ数表示ラベルの更新
        // ============================================================
        private void UpdatePageLabel()
        {
            int rows = (int)tate.Value;
            int cols = (int)yoko.Value;

            int itemsPerPage = rows * cols;

            if (itemsPerPage <= 0 || _imageFiles.Count == 0)
            {
                Pagelabel.Text = "ページ：0 / 0";
                return;
            }

            int totalPages = (int)Math.Ceiling((double)_imageFiles.Count / itemsPerPage);

            Pagelabel.Text = $"ページ：{_previewPageIndex + 1} / {totalPages}";

        }

        // ============================================================
        // グリッドサイズ（縦・横）変更時
        // ============================================================
        private void GridSize_ValueChanged(object? sender, EventArgs e)
        {
            RefreshPreview();
        }

        // ============================================================
        // 印刷・プレビュー描画メインルーチン
        // ============================================================
        private void PrintDocument_PrintPage(object sender, PrintPageEventArgs e)
        {
            Graphics? g = e.Graphics;
            if (g == null)
                return;

            // 実際の印刷時だけ、プリンターのハードマージンを補正
            // プレビューには適用しない
            if (_isActualPrinting)
            {
                g.TranslateTransform(-e.PageSettings.HardMarginX, -e.PageSettings.HardMarginY);
            }

            int rows = (int)tate.Value;
            int cols = (int)yoko.Value;

            int itemsPerPage = rows * cols;

            if (itemsPerPage <= 0)
            {
                e.HasMorePages = false;
                return;
            }

            Rectangle marginBounds = e.MarginBounds;

            float cellWidth = (float)marginBounds.Width / cols;

            float cellHeight = (float)marginBounds.Height / rows;

            // 現在描画しているページ番号
            // 1ページ目 = 1
            int currentPrintPage = _currentPageIndex + 1;

            // 実際の印刷の場合だけ、印刷範囲をチェック
            // プレビューでは全ページを生成する
            if (_isActualPrinting)
            {
                if (currentPrintPage < _printFromPage)
                {
                    _currentPageIndex++;

                    e.HasMorePages =
                        _currentPageIndex < _printToPage &&
                        (_currentPageIndex * itemsPerPage < _imageFiles.Count);

                    return;
                }

                if (currentPrintPage > _printToPage)
                {
                    e.HasMorePages = false;
                    return;
                }
            }

            // このページで使用する画像の開始位置
            int startIndex = _currentPageIndex * itemsPerPage;

            // フォント
            using Font fileNameFont = new Font(setFont.Text, (float)setFontSize.Value);

            using StringFormat stringFormat = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Near
            };

            // このページで使用する画像を取得
            int imageCount =
                Math.Min(
                    itemsPerPage,
                    _imageFiles.Count - startIndex);

            if (imageCount <= 0)
            {
                e.HasMorePages = false;
                _currentPageIndex = 0;
                return;
            }

            string[] pageFilePaths = new string[imageCount];

            for (int i = 0; i < imageCount; i++)
            {
                pageFilePaths[i] = _imageFiles[startIndex + i];
            }



            // 画像をバックグラウンドで並列生成

            // 印刷プレビューは120dpi固定
            // 実際の印刷時だけ、選択された印刷解像度を使用
            float imageDpi = _isActualPrinting
                ? float.Parse(setDpi.Text)
                : 120f;

            int targetWidth =
                Math.Max(
                    1,
                    (int)Math.Ceiling(
                        (cellWidth - 10) / 100f * imageDpi));

            int targetHeight =
                Math.Max(
                    1,
                    (int)Math.Ceiling(
                        (cellHeight - 30) / 100f * imageDpi));

            // 画像生成
            Image?[] pageImages =
                CreatePageImagesAsync(
                    pageFilePaths,
                    targetWidth,
                    targetHeight)
                .GetAwaiter()
                .GetResult();

            try
            {

                // ページ描画
                for (
                    int localIndex = 0;
                    localIndex < itemsPerPage;
                    localIndex++)
                {
                    int row = localIndex / cols;

                    int col = localIndex % cols;

                    float x = marginBounds.Left + (col * cellWidth);

                    float y = marginBounds.Top + (row * cellHeight);

                    RectangleF cellRect =
                        new RectangleF(
                            x,
                            y,
                            cellWidth,
                            cellHeight);

                    // セルの枠線
                    g.DrawRectangle(
                        Pens.LightGray,
                        cellRect.X,
                        cellRect.Y,
                        cellRect.Width,
                        cellRect.Height);

                    int imageIndex = startIndex + localIndex;

                    if (imageIndex >= _imageFiles.Count)
                    {
                        continue;
                    }

                    // ファイル名表示領域
                    float fileNameHeight = setFileName.SelectedIndex == 2 ? 0 : 20;

                    RectangleF imageRect =
                        new RectangleF(
                            cellRect.X + 2,
                            cellRect.Y + 2,
                            cellRect.Width - 4,
                            cellRect.Height -
                                fileNameHeight - 6);

                    // 画像描画
                    int pageImageIndex = localIndex;

                    if (pageImageIndex < pageImages.Length)
                    {
                        Image? img =
                            pageImages[pageImageIndex];

                        if (img != null)
                        {
                            DrawImageKeepAspectRatio(g, img, imageRect);
                        }
                    }

                    // ファイル名
                    string fileName = "";
                    switch (setFileName.SelectedIndex)
                    {
                        case 0:
                            // ファイル名＋拡張子
                            fileName = Path.GetFileName(_imageFiles[imageIndex]);
                            break;

                        case 1:
                            // ファイル名のみ
                            fileName = Path.GetFileNameWithoutExtension(_imageFiles[imageIndex]);
                            break;

                        case 2:
                            // ファイル名なし
                            fileName = "";
                            break;
                    }

                    // ファイル名を表示
                    if (setFileName.SelectedIndex != 2)
                    {
                        RectangleF fileNameRect =
                            new RectangleF(
                                cellRect.X + 5,
                                cellRect.Bottom -
                                    fileNameHeight - 5,
                                cellRect.Width - 10,
                                fileNameHeight);

                        g.DrawString(
                            fileName,
                            fileNameFont,
                            Brushes.Black,
                            fileNameRect,
                            stringFormat);
                    }

                }

            }
            finally
            {

                // 今回のページで作ったBitmapを破棄
                foreach (Image? image in pageImages)
                {
                    image?.Dispose();
                }

            }

            // 次のページ
            _currentPageIndex++;

            if (_isActualPrinting)
            {
                // 実際の印刷では指定範囲まで
                e.HasMorePages =
                    _currentPageIndex < _printToPage &&
                    (_currentPageIndex * itemsPerPage < _imageFiles.Count);
            }
            else
            {
                // 印刷プレビューでは全ページを生成
                e.HasMorePages = (_currentPageIndex * itemsPerPage < _imageFiles.Count);
            }

            // 最後まで描画したらページ番号を初期化
            if (!e.HasMorePages)
            {
                _currentPageIndex = 0;
            }

        }

        // ============================================================
        // 1ページ分の画像を最大8枚程度ずつ並列処理
        // ============================================================
        private Image CreatePrintImage(string filePath, int width, int height)
        {
            using var inputStream =
                new FileStream(
                    filePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read);

            using var outputStream = new MemoryStream();

            var settings = new ProcessImageSettings
            {
                Width = width,
                Height = height,
                ResizeMode = CropScaleMode.Max
            };

            MagicImageProcessor.ProcessImage(inputStream, outputStream, settings);

            outputStream.Position = 0;

            using var resizedImage = Image.FromStream(outputStream, false, false);

            var bitmap = new Bitmap(width, height);

            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.White);

                float scale =
                    Math.Min(
                        (float)width / resizedImage.Width,
                        (float)height / resizedImage.Height);

                int drawWidth = (int)(resizedImage.Width * scale);

                int drawHeight = (int)(resizedImage.Height * scale);

                int x = (width - drawWidth) / 2;

                int y = (height - drawHeight) / 2;

                g.InterpolationMode = InterpolationMode.HighQualityBilinear;

                g.PixelOffsetMode = PixelOffsetMode.HighQuality;


                g.DrawImage(
                    resizedImage,
                    new Rectangle(
                        x,
                        y,
                        drawWidth,
                        drawHeight));
            }

            return bitmap;
        }

        // ============================================================
        // 1ページ分の画像を最大8枚程度ずつ並列処理
        // ============================================================
        private async Task<Image?[]> CreatePageImagesAsync(string[] filePaths, int width, int height)
        {
            int maxParallel = Math.Min(Environment.ProcessorCount, 8);

            using var semaphore = new SemaphoreSlim(maxParallel);

            Image?[] images = new Image?[filePaths.Length];

            var tasks = filePaths.Select(async (filePath, index) =>
                {
                    if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                    {
                        return;
                    }

                    await semaphore.WaitAsync().ConfigureAwait(false);

                    try
                    {
                        images[index] =
                            await Task.Run(() =>
                                CreatePrintImage(
                                    filePath,
                                    width,
                                    height))
                            .ConfigureAwait(false);
                    }
                    catch
                    {
                        images[index] = null;
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });

            await Task.WhenAll(tasks).ConfigureAwait(false);

            return images;
        }

        // ============================================================
        // アスペクト比を維持した画像描画
        // ============================================================
        private void DrawImageKeepAspectRatio(Graphics g, Image img, RectangleF destRect)
        {
            float imgRatio = (float)img.Width / img.Height;
            float destRatio = destRect.Width / destRect.Height;

            float drawWidth = destRect.Width;
            float drawHeight = destRect.Height;
            float x = destRect.X;
            float y = destRect.Y;

            if (imgRatio > destRatio)
            {
                drawHeight = destRect.Width / imgRatio;
                y += (destRect.Height - drawHeight) / 2;
            }
            else
            {
                drawWidth = destRect.Height * imgRatio;
                x += (destRect.Width - drawWidth) / 2;
            }

            g.DrawImage(img, x, y, drawWidth, drawHeight);
        }

        // ============================================================
        // 印刷を押したとき
        // ============================================================
        private void btnPrint_Click(object sender, EventArgs e)
        {
            try
            {
                // PrintDialogを開く前の設定を保存
                string oldPrinterName = _printDocument.PrinterSettings.PrinterName;

                PaperSize oldPaperSize = _printDocument.DefaultPageSettings.PaperSize;

                string? oldPaperName = setPaper.SelectedItem?.ToString();

                int oldPaperWidth = oldPaperSize.Width;
                int oldPaperHeight = oldPaperSize.Height;

                bool oldLandscape = _printDocument.DefaultPageSettings.Landscape;

                Margins oldMargins = _printDocument.DefaultPageSettings.Margins;

                // 総ページ数を計算
                int rows = (int)tate.Value;
                int cols = (int)yoko.Value;

                int itemsPerPage = rows * cols;

                int totalPages =
                    itemsPerPage > 0
                        ? (int)Math.Ceiling(
                            (double)_imageFiles.Count /
                            itemsPerPage)
                        : 0;

                using (PrintDialog pd = new PrintDialog())
                {
                    pd.Document = _printDocument;

                    // 印刷範囲
                    // 「すべて」・「ページ指定」を有効にする
                    pd.AllowSomePages = true;
                    // 「選択した部分」は無効
                    pd.AllowSelection = false;

                    int maximumPage = Math.Max(1, totalPages);

                    pd.PrinterSettings.MinimumPage = 1;
                    pd.PrinterSettings.MaximumPage = (short)maximumPage;

                    // FromPage / ToPage も必ず有効範囲にする
                    pd.PrinterSettings.FromPage = 1;
                    pd.PrinterSettings.ToPage = (short)maximumPage;

                    // 初期状態は「すべて」
                    pd.PrinterSettings.PrintRange = PrintRange.AllPages;

                    if (pd.ShowDialog() != DialogResult.OK)
                        return;

                    // プリンタ変更後の共通処理
                    if (!ApplyPrinterChange(
                        oldPrinterName,
                        oldPaperName,
                        oldPaperWidth,
                        oldPaperHeight,
                        oldLandscape,
                        oldMargins))
                    {
                        return;
                    }

                    // 印刷範囲を保存
                    if (_printDocument.PrinterSettings.PrintRange == PrintRange.SomePages)
                    {
                        _printFromPage = _printDocument.PrinterSettings.FromPage;

                        _printToPage = _printDocument.PrinterSettings.ToPage;
                    }
                    else
                    {
                        // 「すべて」
                        _printFromPage = 1;
                        _printToPage = totalPages;
                    }

                    // 問題なければ印刷
                    //_currentPageIndex = 0;
                    //_printDocument.Print();



                    _isActualPrinting = true;
                    _currentPageIndex = _printFromPage - 1;

                    // 印刷中であることを表示
                    toolStripStatusLabel1.Text = "印刷中・・・";

                    // ステータスバーの表示を即時更新
                    toolStripStatusLabel1.Owner?.Refresh();
                    Application.DoEvents();

                    try
                    {
                        _printDocument.Print();
                    }
                    finally
                    {
                        _isActualPrinting = false;
                        _currentPageIndex = 0;

                        // ステータス表示を元に戻す
                        toolStripStatusLabel1.Text = "一覧印刷を行います。";
                    }

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "印刷エラー\n" + ex.Message);
            }
        }

        // ============================================================
        // プリンタ設定を押したとき
        // ============================================================
        private void btnPrintSet_Click(object sender, EventArgs e)
        {
            // PrintDialogを開く前の設定を保存
            string oldPrinterName = _printDocument.PrinterSettings.PrinterName;

            PaperSize oldPaperSize = _printDocument.DefaultPageSettings.PaperSize;

            string? oldPaperName = setPaper.SelectedItem?.ToString();

            int oldPaperWidth = oldPaperSize.Width;
            int oldPaperHeight = oldPaperSize.Height;

            bool oldLandscape = _printDocument.DefaultPageSettings.Landscape;

            Margins oldMargins = _printDocument.DefaultPageSettings.Margins;

            using (PrintDialog pd = new PrintDialog())
            {
                pd.Document = _printDocument;

                if (pd.ShowDialog() != DialogResult.OK)
                    return;

                // PrintDialogで変更されたプリンタを共通処理
                if (!ApplyPrinterChange(
                    oldPrinterName,
                    oldPaperName,
                    oldPaperWidth,
                    oldPaperHeight,
                    oldLandscape,
                    oldMargins))
                {
                    return;
                }

                // 問題なければプレビュー更新
                RefreshPreview();
            }
        }

        // ============================================================
        // ページ設定を押したとき(このコードは使ってないがとりあえず残しておく)
        // ============================================================
        private void btnPageSet_Click(object sender, EventArgs e)
        {
            using (PageSetupDialog psd = new PageSetupDialog())
            {
                // インチとミリメートルの変換が正常に行われるようにする
                // これがないと余白が0.3937倍され続ける
                psd.EnableMetric = true;

                psd.Document = _printDocument;

                if (psd.ShowDialog() == DialogResult.OK)
                {
                    // 選択しているプリンタの用紙取得
                    LoadPaperSizes();
                    // プリンタ名ラベルの更新
                    UpdatePrinterInfo();
                    // プレビューの再描画更新
                    RefreshPreview();
                }
            }
        }

        // ============================================================
        // 前のページを押したとき
        // ============================================================
        private void btnPrev_Click(object sender, EventArgs e)
        {
            GoToPreviousPage();
        }

        // ============================================================
        // 前のページへ移動
        // ============================================================
        private void GoToPreviousPage()
        {
            if (_previewPageIndex <= 0)
                return;

            _previewPageIndex--;

            UpdatePreviewPage();

        }

        // ============================================================
        // 次のページを押したとき
        // ============================================================
        private void btnNext_Click(object sender, EventArgs e)
        {
            GoToNextPage();
        }

        // ============================================================
        // 次のページへ移動
        // ============================================================
        private void GoToNextPage()
        {
            int rows = (int)tate.Value;
            int cols = (int)yoko.Value;

            int itemsPerPage = rows * cols;

            if (itemsPerPage <= 0)
                return;

            int totalPages =
                (int)Math.Ceiling((double)_imageFiles.Count / itemsPerPage);

            if (_previewPageIndex >= totalPages - 1)
                return;

            _previewPageIndex++;

            UpdatePreviewPage();

        }

        // ============================================================
        // プレビューを押したとき
        // ============================================================
        private void btnPreview_Click(object sender, EventArgs e)
        {
            // 用紙
            if (setPaper.SelectedItem == null)
                return;

            string paperName = setPaper.SelectedItem.ToString()!;

            PaperSize? paperSize =
                _printDocument.PrinterSettings.PaperSizes
                    .Cast<PaperSize>()
                    .FirstOrDefault(p =>
                        string.Equals(
                            p.PaperName,
                            paperName,
                            StringComparison.OrdinalIgnoreCase));

            if (paperSize == null)
                return;

            // まず、選択中の用紙を使って余白チェック
            if (!ApplyMargins())
                return;

            // 問題なければ、ここで初めて用紙を内部設定へ反映
            _printDocument.DefaultPageSettings.PaperSize = paperSize;

            // 用紙の向き
            _printDocument.DefaultPageSettings.Landscape =
                setDirection.SelectedIndex != 0;

            // 1ページ目からプレビューを再描画
            RefreshPreview();
        }

        // ============================================================
        // 横スクロールバーを取得
        // ============================================================
        private HScrollBar? GetPreviewHorizontalScrollBar()
        {
            return previewControl.Controls
                .OfType<HScrollBar>()
                .FirstOrDefault();
        }

        // ============================================================
        // 縦スクロールバーを取得
        // ============================================================
        private VScrollBar? GetPreviewVerticalScrollBar()
        {
            return previewControl.Controls
                .OfType<VScrollBar>()
                .FirstOrDefault();
        }

        // ============================================================
        // 右ボタンを押した
        // ============================================================
        private void previewControl_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right)
                return;

            HScrollBar? hScrollBar = GetPreviewHorizontalScrollBar();

            VScrollBar? vScrollBar = GetPreviewVerticalScrollBar();

            if (hScrollBar == null && vScrollBar == null)
                return;

            _isPreviewDragging = true;

            _previewDragStartPoint = e.Location;

            _previewDragStartHorizontalValue = hScrollBar?.Value ?? 0;

            _previewDragStartVerticalValue = vScrollBar?.Value ?? 0;

            // カーソルを手の形にする
            previewControl.Cursor = Cursors.Hand;

        }

        // ============================================================
        // 右ボタンを押したまま移動
        // ============================================================
        private void previewControl_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isPreviewDragging)
                return;

            int deltaX = e.X - _previewDragStartPoint.X;

            int deltaY = e.Y - _previewDragStartPoint.Y;

            HScrollBar? hScrollBar = GetPreviewHorizontalScrollBar();

            VScrollBar? vScrollBar = GetPreviewVerticalScrollBar();

            // --------------------------------------------------------
            // 横方向
            //
            // マウスを右へ動かす
            // → ページを右方向へ見る
            //
            // そのためスクロール値は減らす
            // --------------------------------------------------------
            if (hScrollBar != null)
            {
                int newValue = _previewDragStartHorizontalValue - deltaX;

                newValue =
                    Math.Max(
                        hScrollBar.Minimum,
                        Math.Min(
                            hScrollBar.Maximum - hScrollBar.LargeChange + 1,
                            newValue));

                hScrollBar.Value = newValue;
            }

            // --------------------------------------------------------
            // 縦方向
            //
            // マウスを下へ動かす
            // → ページを下方向へ見る
            // --------------------------------------------------------
            if (vScrollBar != null)
            {
                int newValue = _previewDragStartVerticalValue - deltaY;

                newValue =
                    Math.Max(
                        vScrollBar.Minimum,
                        Math.Min(
                            vScrollBar.Maximum - vScrollBar.LargeChange + 1,
                            newValue));

                vScrollBar.Value = newValue;
            }

        }

        // ============================================================
        // 数値入力共通ルーチン(クリックで全選択)
        // ============================================================
        private void NumericUpDown_MouseClick(object sender, MouseEventArgs e)
        {
            if (sender is NumericUpDown nud)
            {
                BeginInvoke(new Action(() =>
                {
                    nud.Select(0, nud.Text.Length);
                }));
            }
        }

        // ============================================================
        // 数値入力共通ルーチン(クリック・Tabで全選択)
        // ============================================================
        private void NumericUpDown_Enter(object sender, EventArgs e)
        {
            if (sender is NumericUpDown nud)
            {
                BeginInvoke(new Action(() =>
                {
                    nud.Select(0, nud.Text.Length);
                }));
            }
        }

        // ============================================================
        // プリンタ変更後の設定を同期・余白チェック
        // ============================================================
        private bool ApplyPrinterChange(string oldPrinterName, string? oldPaperName, int oldPaperWidth, int oldPaperHeight, bool oldLandscape, Margins oldMargins)
        {
            // 変更前の用紙情報を保存
            PaperSize oldPaperSize = _printDocument.DefaultPageSettings.PaperSize;

            // 新しいプリンタの用紙一覧を取得
            _isSyncingPrinterSettings = true;

            try
            {
                // プリンタ変更後は、PrintDocument内部の
                // DefaultPageSettings.PaperSize が新プリンタの
                // 既定用紙に変わることがある
                LoadPaperSizes();
                UpdatePrinterInfo();

                // まず「同じ用紙種類」を RawKind で探す
                PaperSize? newPaperSize = null;

                if (oldPaperSize.RawKind != 0)
                {
                    newPaperSize =
                        _printDocument.PrinterSettings.PaperSizes
                            .Cast<PaperSize>()
                            .FirstOrDefault(p =>
                                p.RawKind == oldPaperSize.RawKind);
                }

                // RawKindで見つからなければ、用紙名で探す
                if (newPaperSize == null &&
                    !string.IsNullOrEmpty(oldPaperName))
                {
                    newPaperSize =
                        _printDocument.PrinterSettings.PaperSizes
                            .Cast<PaperSize>()
                            .FirstOrDefault(p =>
                                string.Equals(
                                    p.PaperName,
                                    oldPaperName,
                                    StringComparison.OrdinalIgnoreCase));
                }

                // 同じ用紙が新プリンタに存在した
                if (newPaperSize != null)
                {
                    // UIを新しいプリンタ側の用紙名に合わせる
                    int newPaperIndex = setPaper.Items.IndexOf(newPaperSize.PaperName);

                    if (newPaperIndex >= 0)
                    {
                        setPaper.SelectedIndex = newPaperIndex;
                    }

                    // PrintDocument内部にも反映
                    _printDocument.DefaultPageSettings.PaperSize = newPaperSize;
                }
                else
                {
                    // 同じ用紙が存在しない場合
                    // LoadPaperSizes() が選択した
                    // 新プリンタの先頭用紙をそのまま使用する
                    if (setPaper.SelectedItem != null)
                    {
                        string paperName = setPaper.SelectedItem.ToString()!;

                        PaperSize? firstPaper =
                            _printDocument.PrinterSettings.PaperSizes
                                .Cast<PaperSize>()
                                .FirstOrDefault(p =>
                                    string.Equals(
                                        p.PaperName,
                                        paperName,
                                        StringComparison.OrdinalIgnoreCase));

                        if (firstPaper != null)
                        {
                            _printDocument.DefaultPageSettings.PaperSize = firstPaper;
                        }
                    }
                }
            }
            finally
            {
                _isSyncingPrinterSettings = false;
            }

            // 新しいプリンタ・用紙で余白チェック
            if (ApplyMargins())
            {
                return true;
            }

            // 余白NG → 元のプリンタへ戻す
            _isRestoringPrinter = true;

            try
            {
                _printDocument.PrinterSettings.PrinterName = oldPrinterName;

                // 元のプリンタの用紙一覧を取得
                LoadPaperSizes();

                // 元の用紙を選択
                if (!string.IsNullOrEmpty(oldPaperName))
                {
                    int oldPaperIndex = setPaper.Items.IndexOf(oldPaperName);

                    if (oldPaperIndex >= 0)
                    {
                        setPaper.SelectedIndex = oldPaperIndex;
                    }
                }

                // 元の用紙を内部設定へ戻す
                PaperSize? restoredPaperSize =
                    _printDocument.PrinterSettings.PaperSizes
                        .Cast<PaperSize>()
                        .FirstOrDefault(p =>
                            p.RawKind == oldPaperSize.RawKind);

                if (restoredPaperSize == null &&
                    !string.IsNullOrEmpty(oldPaperName))
                {
                    restoredPaperSize =
                        _printDocument.PrinterSettings.PaperSizes
                            .Cast<PaperSize>()
                            .FirstOrDefault(p =>
                                string.Equals(
                                    p.PaperName,
                                    oldPaperName,
                                    StringComparison.OrdinalIgnoreCase));
                }

                if (restoredPaperSize != null)
                {
                    _printDocument.DefaultPageSettings.PaperSize = restoredPaperSize;
                }
                else
                {
                    _printDocument.DefaultPageSettings.PaperSize =
                        new PaperSize(
                            oldPaperName ?? "A4 (210x297mm)",
                            oldPaperWidth,
                            oldPaperHeight);
                }

                // 元の向き・余白を復元
                _printDocument.DefaultPageSettings.Landscape = oldLandscape;

                _printDocument.DefaultPageSettings.Margins = oldMargins;

                // プリンタ名をUIへ反映
                UpdatePrinterInfo();

                // 元の用紙をUIへ反映
                if (restoredPaperSize != null)
                {
                    int restoredPaperIndex = setPaper.Items.IndexOf(restoredPaperSize.PaperName);

                    if (restoredPaperIndex >= 0)
                    {
                        setPaper.SelectedIndex = restoredPaperIndex;
                    }
                }
            }
            finally
            {
                _isRestoringPrinter = false;
            }

            return false;
        }

        // ============================================================
        // プリンタ名(setPrinterName)を変更したとき
        // ============================================================
        private void setPrinterName_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (setPrinterName.SelectedItem == null)
                return;

            if (_isRestoringPrinter || _isSyncingPrinterSettings || _isLoadingSettings)
                return;

            // 変更前の設定を保存
            string oldPrinterName = _printDocument.PrinterSettings.PrinterName;

            PaperSize oldPaperSize = _printDocument.DefaultPageSettings.PaperSize;

            string? oldPaperName = setPaper.SelectedItem?.ToString();

            int oldPaperWidth = oldPaperSize.Width;
            int oldPaperHeight = oldPaperSize.Height;

            bool oldLandscape = _printDocument.DefaultPageSettings.Landscape;

            Margins oldMargins = _printDocument.DefaultPageSettings.Margins;

            // 新しいプリンタへ変更
            string newPrinterName = setPrinterName.SelectedItem.ToString()!;

            _printDocument.PrinterSettings.PrinterName = newPrinterName;

            // プリンタ変更後の共通処理
            if (!ApplyPrinterChange(
                oldPrinterName,
                oldPaperName,
                oldPaperWidth,
                oldPaperHeight,
                oldLandscape,
                oldMargins))
            {
                return;
            }

            // 問題なければプレビュー更新
            RefreshPreview();
        }

        // ============================================================
        // 余白 入力チェック(数値と小数点のみ可)
        // ============================================================
        private void setMargin_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar))
                return;

            if (char.IsDigit(e.KeyChar))
                return;

            if (e.KeyChar == '.')
            {
                TextBox textBox = (TextBox)sender;

                // 小数点を2個以上入力させない
                if (!textBox.Text.Contains('.'))
                    return;
            }

            e.Handled = true;
        }

        // ============================================================
        // 余白 入力値をセット
        // ============================================================
        private void setMargin_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
                return;

            e.SuppressKeyPress = true;

            if (!ApplyMargins())
                return;

            RefreshPreview();

         }

        // ============================================================
        // 余白入力欄からフォーカスが離れたとき
        // ============================================================
        private void setMargin_Validating(object sender, CancelEventArgs e)
        {
            if (!ApplyMargins())
            {
                // エラーならフォーカス移動をキャンセル
                e.Cancel = true;
                return;
            }

            RefreshPreview();

        }

        // ============================================================
        // 余白 入力をクリックしたとき全選択
        // ============================================================
        private void setMargin_Click(object sender, EventArgs e)
        {
            if (sender is TextBox nud)
            {
                BeginInvoke(new Action(() =>
                {
                    nud.Select(0, nud.Text.Length);
                }));
            }
        }

        // ============================================================
        // 余白 入力にフォーカスが移動したとき全選択
        // ============================================================
        private void setMargin_Enter(object sender, EventArgs e)
        {
            if (sender is TextBox nud)
            {
                BeginInvoke(new Action(() =>
                {
                    nud.SelectAll();
                }));
            }
        }

        // ============================================================
        // 余白 数値変換ルーチン(ミリ→インチ)
        // ============================================================
        private int MmToHundredthsInch(decimal mm)
        {
            return (int)Math.Round(mm / 25.4m * 100m);
        }

        // ============================================================
        // 余白 数値変換ルーチン(インチ→ミリ)
        // ============================================================
        private decimal InchToHundredthsMm(decimal Inch)
        {
            return Math.Round(Inch * 25.4m / 100m, 2);
        }

        // ============================================================
        // 余白設定をチェックして反映
        // ============================================================
        private bool ApplyMargins()
        {
            // 空白チェック
            if (string.IsNullOrWhiteSpace(setMarginLeft.Text) ||
                string.IsNullOrWhiteSpace(setMarginRight.Text) ||
                string.IsNullOrWhiteSpace(setMarginTop.Text) ||
                string.IsNullOrWhiteSpace(setMarginBottom.Text))
            {
                MessageBox.Show(
                    "余白の入力値が空白になっています。",
                    "入力エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return false;
            }

            // 数値チェック
            if (!decimal.TryParse(setMarginLeft.Text, out decimal left) ||
                !decimal.TryParse(setMarginRight.Text, out decimal right) ||
                !decimal.TryParse(setMarginTop.Text, out decimal top) ||
                !decimal.TryParse(setMarginBottom.Text, out decimal bottom))
            {
                MessageBox.Show(
                    "余白には数値を入力してください。",
                    "入力エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return false;
            }

            // 0未満チェック
            if (left < 0 || right < 0 || top < 0 || bottom < 0)
            {
                MessageBox.Show(
                    "余白には0以上の値を入力してください。",
                    "入力エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return false;
            }

            // チェックする用紙サイズ
            // setPaperで選択されている用紙を取得
            if (setPaper.SelectedItem == null)
            {
                MessageBox.Show(
                    "用紙が選択されていません。",
                    "入力エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return false;
            }

            string paperName = setPaper.SelectedItem.ToString()!;

            PaperSize? paperSize =
                _printDocument.PrinterSettings.PaperSizes
                    .Cast<PaperSize>()
                    .FirstOrDefault(p =>
                        string.Equals(
                            p.PaperName,
                            paperName,
                            StringComparison.OrdinalIgnoreCase));

            if (paperSize == null)
            {
                MessageBox.Show(
                    "選択されている用紙サイズを取得できません。",
                    "入力エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return false;
            }

            // 用紙サイズをmmに変換
            // PaperSize.Width / Height は 1/100インチ
            decimal paperWidthMm = paperSize.Width * 25.4m / 100m;

            decimal paperHeightMm = paperSize.Height * 25.4m / 100m;

            // 「横」が選択されている場合は、幅と高さを入れ替える
            if (setDirection.SelectedIndex == 1)
            {
                (paperWidthMm, paperHeightMm) = (paperHeightMm, paperWidthMm);
            }

            // 横方向チェック
            if (left + right >= paperWidthMm)
            {
                MessageBox.Show(
                    $"左右の余白が用紙幅を超えています。\n\n" +
                    $"用紙：{paperSize.PaperName}\n" +
                    $"用紙幅：{paperWidthMm:F2} mm\n" +
                    $"左：{left:F2} mm\n" +
                    $"右：{right:F2} mm",
                    "入力エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                // 初期値を格納する
                setMarginLeft.Text = "10.00";
                setMarginRight.Text = "10.00";

                return false;
            }

            // 縦方向チェック
            if (top + bottom >= paperHeightMm)
            {
                MessageBox.Show(
                    $"上下の余白が用紙高さを超えています。\n\n" +
                    $"用紙：{paperSize.PaperName}\n" +
                    $"用紙高さ：{paperHeightMm:F2} mm\n" +
                    $"上：{top:F2} mm\n" +
                    $"下：{bottom:F2} mm",
                    "入力エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                // 初期値を格納する
                setMarginTop.Text = "10.00";
                setMarginBottom.Text = "10.00";

                return false;
            }

            // 問題なければ内部設定へ反映
            _printDocument.DefaultPageSettings.Margins =
                new Margins(
                    MmToHundredthsInch(left),
                    MmToHundredthsInch(right),
                    MmToHundredthsInch(top),
                    MmToHundredthsInch(bottom));

            return true;
        }

        // ============================================================
        // ショートカットキーの設定と実行
        // ============================================================
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Esc → 閉じる
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }

            // Ctrl + P → 印刷
            if (keyData == (Keys.Control | Keys.P))
            {
                btnPrint.PerformClick();
                return true;
            }

            // Ctrl + R → プリンタ設定
            if (keyData == (Keys.Control | Keys.R))
            {
                btnPrintSet.PerformClick();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ============================================================
        // 用紙サイズを変更した時に余白チェック
        // ============================================================
        private void setPaper_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isLoadingSettings || _isRestoringPrinter || _isSyncingPrinterSettings)
                return;

            UpdatePreviewFromSettings();

         }

        // ============================================================
        // 拡大を押したとき
        // ============================================================
        private void btnZoomIn_Click(object sender, EventArgs e)
        {
            ChangeZoom(0.1);
        }

        // ============================================================
        // 縮小を押したとき
        // ============================================================
        private void btnZoomOut_Click(object sender, EventArgs e)
        {
            ChangeZoom(-0.1);
        }

        // ============================================================
        // アイコンラベルの表示・非表示を切り替える
        // ============================================================
        private void btnIconLabel_Click(object sender, EventArgs e)
        {
            bool showText = !btnIconLabel.Checked;

            foreach (ToolStripItem item in toolStrip1.Items)
            {
                if (item is ToolStripButton button)
                {
                    button.DisplayStyle = showText
                        ? ToolStripItemDisplayStyle.ImageAndText
                        : ToolStripItemDisplayStyle.Image;
                }

                // ドロップダウンボタン
                if (item is ToolStripDropDownButton dropdownbutton)
                {
                    dropdownbutton.DisplayStyle = showText
                        ? ToolStripItemDisplayStyle.ImageAndText
                        : ToolStripItemDisplayStyle.Image;
                }
            }

            btnIconLabel.Checked = showText;
        }

        // ============================================================
        // プレビューに関係する設定変更
        // ============================================================
        private void PreviewSetting_Changed(object? sender, EventArgs e)
        {
            if (_isLoadingSettings || _isRestoringPrinter || _isSyncingPrinterSettings)
                return;

            UpdatePreviewFromSettings();
        }


        // ============================================================
        // 設定を反映してプレビューを更新
        // ============================================================
        private void UpdatePreviewFromSettings()
        {
            if (setPaper.SelectedItem == null)
                return;

            string paperName = setPaper.SelectedItem.ToString()!;

            PaperSize? paperSize =
                _printDocument.PrinterSettings.PaperSizes
                    .Cast<PaperSize>()
                    .FirstOrDefault(p =>
                        string.Equals(
                            p.PaperName,
                            paperName,
                            StringComparison.OrdinalIgnoreCase));

            if (paperSize == null)
                return;

            // 用紙サイズと向きを反映
            _printDocument.DefaultPageSettings.PaperSize = paperSize;

            _printDocument.DefaultPageSettings.Landscape =
                setDirection.SelectedIndex != 0;

            // 余白を反映
            if (!ApplyMargins())
                return;

            // プレビュー更新
            RefreshPreview();
        }


    }
}
