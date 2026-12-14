
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// ============================================================
// 印刷プレビュー表示するためのユーザーコントロール
// ============================================================

namespace MyView
{
    public partial class printPreviewViewer : UserControl
    {
        // 表示するページ画像
        private Bitmap? _pageImage;

        // 表示倍率
        private float _zoom = 1.0f;

        // 自動フィット表示中か
        private bool _autoFit = true;

        // ページ周囲の余白
        private const int PageMargin = 24;

        // ズーム倍率の範囲
        private const float MinZoom = 0.02f;
        private const float MaxZoom = 5.0f;

        // 水平スクロールバー
        private readonly HScrollBar _horizontalScrollBar;

        // 垂直スクロールバー
        private readonly VScrollBar _verticalScrollBar;

        // スクロールバー更新中か
        private bool _updatingScrollBars;

        // 前のページ・次のページへの移動要求
        public event EventHandler? PreviousPageRequested;
        public event EventHandler? NextPageRequested;

        // 右ドラッグによる移動
        private bool _isPanning = false;

        // ドラッグ開始位置
        private Point _panStartPoint;

        // ドラッグ開始時のスクロール位置
        private Point _panStartScrollPosition;

        // ドラッグ開始前のカーソル
        private Cursor _panPreviousCursor = Cursors.Default;

        public printPreviewViewer()
        {
            InitializeComponent();

            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            // AutoScrollは使用しない
            AutoScroll = false;

            BackColor = Color.FromArgb(90, 90, 90);
            TabStop = true;

            // 水平スクロールバーを生成
            _horizontalScrollBar = new HScrollBar
            {
                Visible = false,
                TabStop = false
            };

            // 垂直スクロールバーを生成
            _verticalScrollBar = new VScrollBar
            {
                Visible = false,
                TabStop = false
            };

            _horizontalScrollBar.ValueChanged +=
                ScrollBar_ValueChanged;

            _verticalScrollBar.ValueChanged +=
                ScrollBar_ValueChanged;

            Controls.Add(_horizontalScrollBar);
            Controls.Add(_verticalScrollBar);

            UpdateScrollBars();
        }

        // ============================================================
        // 表示倍率
        // ============================================================
        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(
            System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public float Zoom
        {
            get => _zoom;
            set => ZoomAtPoint(value, GetViewCenter());
        }

        // 表示倍率（パーセント）
        [System.ComponentModel.Browsable(false)]
        public int ZoomPercentage =>
            (int)Math.Round(_zoom * 100);

        // 自動フィット表示中か
        [System.ComponentModel.Browsable(false)]
        public bool IsAutoFit => _autoFit;

        // 現在表示しているページ画像
        public Bitmap? PageImage => _pageImage;

        // ============================================================
        // ページ画像を設定
        //
        // 渡されたBitmapの所有権は、このコントロールに移る。
        // ============================================================
        public void SetPageImage(Bitmap? image, bool fitToView = true)
        {
            if (!ReferenceEquals(_pageImage, image))
            {
                _pageImage?.Dispose();
                _pageImage = image;
            }

            if (fitToView)
            {
                FitToView();
            }
            else
            {
                UpdateScrollBars();
                Invalidate();
            }
        }

        // ============================================================
        // ページ画像をクリア
        // ============================================================
        public void ClearPageImage()
        {
            _pageImage?.Dispose();
            _pageImage = null;

            _zoom = 1.0f;
            _autoFit = true;

            _horizontalScrollBar.Visible = false;
            _verticalScrollBar.Visible = false;

            _horizontalScrollBar.Value = 0;
            _verticalScrollBar.Value = 0;

            Invalidate();
        }

        // ============================================================
        // 表示領域のサイズを取得
        // ============================================================
        private Size GetViewSize()
        {
            int width = ClientSize.Width;
            int height = ClientSize.Height;

            if (_verticalScrollBar.Visible)
            {
                width -= _verticalScrollBar.Width;
            }

            if (_horizontalScrollBar.Visible)
            {
                height -= _horizontalScrollBar.Height;
            }

            return new Size(
                Math.Max(1, width),
                Math.Max(1, height));
        }

        // ============================================================
        // ページ全体が表示領域に収まる倍率にする
        // ============================================================
        public void FitToView()
        {
            if (_pageImage == null ||
                ClientSize.Width <= 0 ||
                ClientSize.Height <= 0)
            {
                return;
            }

            // フィット計算時はいったん両方のバーを非表示
            _horizontalScrollBar.Visible = false;
            _verticalScrollBar.Visible = false;

            float availableWidth =
                Math.Max(1, ClientSize.Width - PageMargin * 2);

            float availableHeight =
                Math.Max(1, ClientSize.Height - PageMargin * 2);

            float scaleX =
                availableWidth / _pageImage.Width;

            float scaleY =
                availableHeight / _pageImage.Height;

            _zoom = Math.Clamp(
                Math.Min(scaleX, scaleY),
                MinZoom,
                MaxZoom);

            _autoFit = true;

            UpdateScrollBars();

            SetScrollPosition(0, 0);

            Invalidate();
        }

        // ============================================================
        // 拡大
        // ============================================================
        public void ZoomIn()
        {
            ZoomAtPoint(_zoom * 1.2f, GetViewCenter());
        }

        // ============================================================
        // 縮小
        // ============================================================
        public void ZoomOut()
        {
            ZoomAtPoint(_zoom / 1.2f, GetViewCenter());
        }

        // ============================================================
        // 表示領域の中央座標
        // ============================================================
        private Point GetViewCenter()
        {
            Size viewSize = GetViewSize();

            return new Point(
                viewSize.Width / 2,
                viewSize.Height / 2);
        }

        // ============================================================
        // スクロール位置を設定
        // ============================================================
        private void SetScrollPosition(int x, int y)
        {
            _updatingScrollBars = true;

            try
            {
                int maxX = Math.Max(
                    0,
                    _horizontalScrollBar.Maximum -
                    _horizontalScrollBar.LargeChange + 1);

                int maxY = Math.Max(
                    0,
                    _verticalScrollBar.Maximum -
                    _verticalScrollBar.LargeChange + 1);

                _horizontalScrollBar.Value =
                    Math.Clamp(x, 0, maxX);

                _verticalScrollBar.Value =
                    Math.Clamp(y, 0, maxY);
            }
            finally
            {
                _updatingScrollBars = false;
            }
        }

        // ============================================================
        // 指定位置を基準に拡大・縮小
        // ============================================================
        private void ZoomAtPoint(float newZoom, Point anchor)
        {
            if (_pageImage == null)
            {
                return;
            }

            newZoom = Math.Clamp(
                newZoom,
                MinZoom,
                MaxZoom);

            if (Math.Abs(newZoom - _zoom) < 0.0001f)
            {
                return;
            }

            Size oldViewSize = GetViewSize();

            int oldWidth = (int)Math.Ceiling(
                _pageImage.Width * _zoom);

            int oldHeight = (int)Math.Ceiling(
                _pageImage.Height * _zoom);

            // 現在のページ左上座標
            int oldX =
                PageMargin - _horizontalScrollBar.Value;

            int oldY =
                PageMargin - _verticalScrollBar.Value;

            // ページが表示領域より小さい場合の中央寄せ
            if (oldWidth < oldViewSize.Width - PageMargin * 2)
            {
                oldX +=
                    (oldViewSize.Width - PageMargin * 2 - oldWidth) / 2;
            }

            if (oldHeight < oldViewSize.Height - PageMargin * 2)
            {
                oldY +=
                    (oldViewSize.Height - PageMargin * 2 - oldHeight) / 2;
            }

            // マウス位置に対応するページ上の座標
            float imageX = (anchor.X - oldX) / _zoom;
            float imageY = (anchor.Y - oldY) / _zoom;

            // 新しい倍率を設定
            _zoom = newZoom;
            _autoFit = false;

            // 新しいスクロール領域を計算
            UpdateScrollBars();

            Size newViewSize = GetViewSize();

            int newWidth = (int)Math.Ceiling(
                _pageImage.Width * _zoom);

            int newHeight = (int)Math.Ceiling(
                _pageImage.Height * _zoom);

            int centerX = 0;
            int centerY = 0;

            if (newWidth < newViewSize.Width - PageMargin * 2)
            {
                centerX =
                    (newViewSize.Width - PageMargin * 2 - newWidth) / 2;
            }

            if (newHeight < newViewSize.Height - PageMargin * 2)
            {
                centerY =
                    (newViewSize.Height - PageMargin * 2 - newHeight) / 2;
            }

            // マウス位置を基準にスクロール位置を調整
            int scrollX = (int)Math.Round(
                PageMargin + centerX + imageX * _zoom - anchor.X);

            int scrollY = (int)Math.Round(
                PageMargin + centerY + imageY * _zoom - anchor.Y);

            SetScrollPosition(scrollX, scrollY);

            Invalidate();
        }

        // ============================================================
        // スクロール範囲を更新
        // ============================================================
        private void UpdateScrollBars()
        {
            if (_pageImage == null)
            {
                _horizontalScrollBar.Visible = false;
                _verticalScrollBar.Visible = false;

                SetScrollPosition(0, 0);
                return;
            }

            // ページ全体の表示サイズ
            int contentWidth =
                (int)Math.Ceiling(_pageImage.Width * _zoom)
                + PageMargin * 2;

            int contentHeight =
                (int)Math.Ceiling(_pageImage.Height * _zoom)
                + PageMargin * 2;

            _updatingScrollBars = true;

            try
            {
                // 水平方向のスクロール範囲
                _horizontalScrollBar.Minimum = 0;
                _horizontalScrollBar.LargeChange =
                    Math.Max(1, ClientSize.Width);
                _horizontalScrollBar.SmallChange = 30;
                _horizontalScrollBar.Maximum =
                    Math.Max(0, contentWidth - 1);

                // 垂直方向のスクロール範囲
                _verticalScrollBar.Minimum = 0;
                _verticalScrollBar.LargeChange =
                    Math.Max(1, ClientSize.Height);
                _verticalScrollBar.SmallChange = 30;
                _verticalScrollBar.Maximum =
                    Math.Max(0, contentHeight - 1);

                // スクロールバーは画面に表示しない
                _horizontalScrollBar.Visible = false;
                _verticalScrollBar.Visible = false;

                // 現在の位置を有効範囲内に収める
                int maxX = Math.Max(
                    0,
                    _horizontalScrollBar.Maximum -
                    _horizontalScrollBar.LargeChange + 1);

                int maxY = Math.Max(
                    0,
                    _verticalScrollBar.Maximum -
                    _verticalScrollBar.LargeChange + 1);

                _horizontalScrollBar.Value =
                    Math.Clamp(_horizontalScrollBar.Value, 0, maxX);

                _verticalScrollBar.Value =
                    Math.Clamp(_verticalScrollBar.Value, 0, maxY);
            }
            finally
            {
                _updatingScrollBars = false;
            }

            Invalidate();
        }

        // ============================================================
        // スクロールバー操作
        // ============================================================
        private void ScrollBar_ValueChanged(object? sender, EventArgs e)
        {
            if (_updatingScrollBars)
            {
                return;
            }

            Invalidate();
        }

        // ============================================================
        // 右ドラッグ開始
        // ============================================================
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Right || _pageImage == null)
            {
                return;
            }

            Focus();

            _isPanning = true;

            // ドラッグ開始位置
            _panStartPoint = e.Location;

            // ドラッグ開始時のスクロール位置
            _panStartScrollPosition = new Point(
                _horizontalScrollBar.Value,
                _verticalScrollBar.Value);

            // カーソルを保存して変更
            _panPreviousCursor = Cursor;
            // カーソルを手の形にする
            Cursor = Cursors.Hand;

            // コントロール外までドラッグできるようにする
            Capture = true;
        }

        // ============================================================
        // 右ドラッグ中
        // ============================================================
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (!_isPanning)
            {
                return;
            }

            int deltaX = e.X - _panStartPoint.X;
            int deltaY = e.Y - _panStartPoint.Y;

            // ドラッグした方向に用紙を移動
            SetScrollPosition(
                _panStartScrollPosition.X - deltaX,
                _panStartScrollPosition.Y - deltaY);

            // 即時再描画
            Invalidate();
            Update();
        }

        // ============================================================
        // 右ドラッグ終了
        // ============================================================
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button == MouseButtons.Right && _isPanning)
            {
                EndPanning();
            }
        }

        // ============================================================
        // ドラッグ終了処理
        // ============================================================
        private void EndPanning()
        {
            _isPanning = false;

            // マウスキャプチャを解除
            Capture = false;

            // 元のカーソルに戻す
            Cursor = _panPreviousCursor;

            Invalidate();
        }

        // ============================================================
        // マウスキャプチャが失われた場合
        // ============================================================
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);

            if (_isPanning && !Capture)
            {
                _isPanning = false;
                Cursor = _panPreviousCursor;
            }
        }

        // ============================================================
        // マウスホイール操作
        //
        // Ctrl + ホイール上：拡大
        // Ctrl + ホイール下：縮小
        // 通常のホイール上：前のページ
        // 通常のホイール下：次のページ
        // ============================================================
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if ((ModifierKeys & Keys.Control) == Keys.Control)
            {
                if (_pageImage != null && e.Delta != 0)
                {
                    float newZoom = e.Delta > 0
                        ? _zoom * 1.2f
                        : _zoom / 1.2f;

                    ZoomAtPoint(newZoom, e.Location);
                }
            }
            else
            {
                if (e.Delta > 0)
                {
                    PreviousPageRequested?.Invoke(
                        this, EventArgs.Empty);
                }
                else if (e.Delta < 0)
                {
                    NextPageRequested?.Invoke(
                        this, EventArgs.Empty);
                }
            }
        }

        // ============================================================
        // マウスが入ったらフォーカスを取得
        // ============================================================
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            Focus();
        }

        // ============================================================
        // サイズ変更
        // ============================================================
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            if (_autoFit && _pageImage != null)
            {
                FitToView();
            }
            else
            {
                UpdateScrollBars();
                Invalidate();
            }
        }

        // ============================================================
        // 描画
        // ============================================================
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (_pageImage == null)
            {
                return;
            }

            Graphics g = e.Graphics;

            g.InterpolationMode =
                InterpolationMode.HighQualityBicubic;

            g.PixelOffsetMode =
                PixelOffsetMode.HighQuality;

            g.SmoothingMode =
                SmoothingMode.HighQuality;

            Size viewSize = GetViewSize();

            // ページサイズ
            int width = (int)Math.Ceiling(
                _pageImage.Width * _zoom);

            int height = (int)Math.Ceiling(
                _pageImage.Height * _zoom);

            // スクロール位置を反映
            int x = PageMargin - _horizontalScrollBar.Value;
            int y = PageMargin - _verticalScrollBar.Value;

            // 表示領域よりページが小さい場合は中央に配置
            if (width < viewSize.Width - PageMargin * 2)
            {
                x +=
                    (viewSize.Width - PageMargin * 2 - width) / 2;
            }

            if (height < viewSize.Height - PageMargin * 2)
            {
                y +=
                    (viewSize.Height - PageMargin * 2 - height) / 2;
            }

            Rectangle pageRect = new Rectangle(
                x, y, width, height);

            // スクロールバー部分には描画しない
            GraphicsState state = g.Save();

            try
            {
                g.SetClip(new Rectangle(
                    0, 0, viewSize.Width, viewSize.Height));

                // ページの影
                Rectangle shadowRect = pageRect;
                shadowRect.Offset(4, 4);

                using (SolidBrush shadowBrush =
                    new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
                {
                    g.FillRectangle(shadowBrush, shadowRect);
                }

                // 白い用紙
                g.FillRectangle(Brushes.White, pageRect);

                // ページ画像
                g.DrawImage(_pageImage, pageRect);

                // 用紙の枠線
                using (Pen borderPen = new Pen(Color.Gray, 1))
                {
                    g.DrawRectangle(borderPen, pageRect);
                }
            }
            finally
            {
                g.Restore(state);
            }
        }
    }
}
