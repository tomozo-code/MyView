namespace MyView
{
    partial class Form7
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form7));
            label1 = new Label();
            bookMarkName = new TextBox();
            label2 = new Label();
            addDestination = new ComboBox();
            label3 = new Label();
            pathtextBox = new TextBox();
            panel1 = new Panel();
            CancelBtn = new Button();
            OkBtn = new Button();
            referenceBtn = new Button();
            statusStrip1 = new StatusStrip();
            toolStripStatusLabel1 = new ToolStripStatusLabel();
            toolTip1 = new ToolTip(components);
            panel1.SuspendLayout();
            statusStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(12, 17);
            label1.Name = "label1";
            label1.Size = new Size(74, 21);
            label1.TabIndex = 0;
            label1.Text = "表示名：";
            // 
            // bookMarkName
            // 
            bookMarkName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            bookMarkName.Location = new Point(92, 14);
            bookMarkName.Name = "bookMarkName";
            bookMarkName.Size = new Size(299, 29);
            bookMarkName.TabIndex = 1;
            bookMarkName.Tag = "ブックマークに表示する名称を入力します。";
            bookMarkName.TextChanged += bookMarkName_TextChanged;
            bookMarkName.MouseEnter += Menu_MouseEnter;
            bookMarkName.MouseLeave += Menu_MouseLeave;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(12, 61);
            label2.Name = "label2";
            label2.Size = new Size(74, 21);
            label2.TabIndex = 2;
            label2.Text = "追加先：";
            // 
            // addDestination
            // 
            addDestination.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            addDestination.DropDownStyle = ComboBoxStyle.DropDownList;
            addDestination.FormattingEnabled = true;
            addDestination.Location = new Point(92, 58);
            addDestination.Name = "addDestination";
            addDestination.Size = new Size(299, 29);
            addDestination.TabIndex = 3;
            addDestination.Tag = "追加先(最上位もしくはグループ)を指定します。";
            addDestination.MouseEnter += Menu_MouseEnter;
            addDestination.MouseLeave += Menu_MouseLeave;
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(35, 105);
            label3.Name = "label3";
            label3.Size = new Size(51, 21);
            label3.TabIndex = 4;
            label3.Text = "パス：";
            // 
            // pathtextBox
            // 
            pathtextBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            pathtextBox.Location = new Point(92, 102);
            pathtextBox.Name = "pathtextBox";
            pathtextBox.Size = new Size(299, 29);
            pathtextBox.TabIndex = 5;
            pathtextBox.Tag = "フォルダーのフルパスを入力または参照ボタンから設定します。";
            pathtextBox.MouseEnter += Menu_MouseEnter;
            pathtextBox.MouseLeave += Menu_MouseLeave;
            // 
            // panel1
            // 
            panel1.Controls.Add(CancelBtn);
            panel1.Controls.Add(OkBtn);
            panel1.Dock = DockStyle.Bottom;
            panel1.Location = new Point(0, 151);
            panel1.Name = "panel1";
            panel1.Size = new Size(480, 50);
            panel1.TabIndex = 7;
            // 
            // CancelBtn
            // 
            CancelBtn.Location = new Point(128, 8);
            CancelBtn.Name = "CancelBtn";
            CancelBtn.Size = new Size(100, 30);
            CancelBtn.TabIndex = 1;
            CancelBtn.Tag = "キャンセルし、ウィンドウを閉じます。";
            CancelBtn.Text = "キャンセル";
            CancelBtn.UseVisualStyleBackColor = true;
            CancelBtn.Click += CancelBtn_Click;
            CancelBtn.MouseEnter += Menu_MouseEnter;
            CancelBtn.MouseLeave += Menu_MouseLeave;
            // 
            // OkBtn
            // 
            OkBtn.Location = new Point(12, 8);
            OkBtn.Name = "OkBtn";
            OkBtn.Size = new Size(100, 30);
            OkBtn.TabIndex = 0;
            OkBtn.Tag = "入力を確定し、ブックマークに登録します。";
            OkBtn.Text = "OK";
            OkBtn.UseVisualStyleBackColor = true;
            OkBtn.Click += OkBtn_Click;
            OkBtn.MouseEnter += Menu_MouseEnter;
            OkBtn.MouseLeave += Menu_MouseLeave;
            // 
            // referenceBtn
            // 
            referenceBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            referenceBtn.Location = new Point(397, 102);
            referenceBtn.Name = "referenceBtn";
            referenceBtn.Size = new Size(75, 29);
            referenceBtn.TabIndex = 6;
            referenceBtn.Tag = "ブックマークに登録したいパスを参照します。";
            referenceBtn.Text = "参照...";
            referenceBtn.UseVisualStyleBackColor = true;
            referenceBtn.Click += referenceBtn_Click;
            referenceBtn.MouseEnter += Menu_MouseEnter;
            referenceBtn.MouseLeave += Menu_MouseLeave;
            // 
            // statusStrip1
            // 
            statusStrip1.Font = new Font("Yu Gothic UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 128);
            statusStrip1.Items.AddRange(new ToolStripItem[] { toolStripStatusLabel1 });
            statusStrip1.Location = new Point(0, 201);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Size = new Size(480, 26);
            statusStrip1.TabIndex = 8;
            statusStrip1.Text = "statusStrip1";
            // 
            // toolStripStatusLabel1
            // 
            toolStripStatusLabel1.Name = "toolStripStatusLabel1";
            toolStripStatusLabel1.Size = new Size(159, 21);
            toolStripStatusLabel1.Text = "toolStripStatusLabel1";
            // 
            // Form7
            // 
            AutoScaleDimensions = new SizeF(9F, 21F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(480, 227);
            Controls.Add(referenceBtn);
            Controls.Add(panel1);
            Controls.Add(pathtextBox);
            Controls.Add(label3);
            Controls.Add(addDestination);
            Controls.Add(label2);
            Controls.Add(bookMarkName);
            Controls.Add(label1);
            Controls.Add(statusStrip1);
            Font = new Font("Yu Gothic UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 128);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "Form7";
            StartPosition = FormStartPosition.CenterParent;
            Text = "ブックマークに登録";
            panel1.ResumeLayout(false);
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label label1;
        private TextBox bookMarkName;
        private Label label2;
        private ComboBox addDestination;
        private Label label3;
        private TextBox pathtextBox;
        private Panel panel1;
        private Button referenceBtn;
        private Button OkBtn;
        private Button CancelBtn;
        private StatusStrip statusStrip1;
        private ToolStripStatusLabel toolStripStatusLabel1;
        private ToolTip toolTip1;
    }
}