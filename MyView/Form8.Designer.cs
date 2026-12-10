namespace MyView
{
    partial class Form8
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form8));
            statusStrip1 = new StatusStrip();
            toolStripStatusLabel1 = new ToolStripStatusLabel();
            panel1 = new Panel();
            editBtn = new Button();
            downBtn = new Button();
            upBtn = new Button();
            separatorBtn = new Button();
            alldeleteBtn = new Button();
            deleteBtn = new Button();
            groupBtn = new Button();
            addBtn = new Button();
            CancelBtn = new Button();
            OkBtn = new Button();
            bookMarkTreeView = new TreeView();
            label1 = new Label();
            panel2 = new Panel();
            toolTip1 = new ToolTip(components);
            statusStrip1.SuspendLayout();
            panel1.SuspendLayout();
            panel2.SuspendLayout();
            SuspendLayout();
            // 
            // statusStrip1
            // 
            statusStrip1.Font = new Font("Yu Gothic UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 128);
            statusStrip1.Items.AddRange(new ToolStripItem[] { toolStripStatusLabel1 });
            statusStrip1.Location = new Point(0, 466);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Size = new Size(506, 26);
            statusStrip1.TabIndex = 0;
            statusStrip1.Text = "statusStrip1";
            // 
            // toolStripStatusLabel1
            // 
            toolStripStatusLabel1.Name = "toolStripStatusLabel1";
            toolStripStatusLabel1.Size = new Size(159, 21);
            toolStripStatusLabel1.Text = "toolStripStatusLabel1";
            // 
            // panel1
            // 
            panel1.Controls.Add(editBtn);
            panel1.Controls.Add(downBtn);
            panel1.Controls.Add(upBtn);
            panel1.Controls.Add(separatorBtn);
            panel1.Controls.Add(alldeleteBtn);
            panel1.Controls.Add(deleteBtn);
            panel1.Controls.Add(groupBtn);
            panel1.Controls.Add(addBtn);
            panel1.Controls.Add(CancelBtn);
            panel1.Controls.Add(OkBtn);
            panel1.Dock = DockStyle.Right;
            panel1.Location = new Point(359, 28);
            panel1.Name = "panel1";
            panel1.Size = new Size(147, 438);
            panel1.TabIndex = 1;
            // 
            // editBtn
            // 
            editBtn.Location = new Point(13, 178);
            editBtn.Name = "editBtn";
            editBtn.Size = new Size(120, 30);
            editBtn.TabIndex = 4;
            editBtn.Tag = "選択しているブックマークを編集します。";
            editBtn.Text = "編集...";
            editBtn.UseVisualStyleBackColor = true;
            editBtn.Click += editBtn_Click;
            editBtn.MouseEnter += Menu_MouseEnter;
            editBtn.MouseLeave += Menu_MouseLeave;
            // 
            // downBtn
            // 
            downBtn.Location = new Point(13, 358);
            downBtn.Name = "downBtn";
            downBtn.Size = new Size(120, 30);
            downBtn.TabIndex = 8;
            downBtn.Tag = "選択しているブックマーク、グループ、セパレーターを下へ移動します。";
            downBtn.Text = "下へ";
            downBtn.UseVisualStyleBackColor = true;
            downBtn.Click += downBtn_Click;
            downBtn.MouseEnter += Menu_MouseEnter;
            downBtn.MouseLeave += Menu_MouseLeave;
            // 
            // upBtn
            // 
            upBtn.Location = new Point(13, 322);
            upBtn.Name = "upBtn";
            upBtn.Size = new Size(120, 30);
            upBtn.TabIndex = 7;
            upBtn.Tag = "選択しているブックマーク、グループ、セパレーターを上へ移動します。";
            upBtn.Text = "上へ";
            upBtn.UseVisualStyleBackColor = true;
            upBtn.Click += upBtn_Click;
            upBtn.MouseEnter += Menu_MouseEnter;
            upBtn.MouseLeave += Menu_MouseLeave;
            // 
            // separatorBtn
            // 
            separatorBtn.Location = new Point(13, 286);
            separatorBtn.Name = "separatorBtn";
            separatorBtn.Size = new Size(120, 30);
            separatorBtn.TabIndex = 6;
            separatorBtn.Tag = "セパレーターを追加します。";
            separatorBtn.Text = "セパレーター";
            separatorBtn.UseVisualStyleBackColor = true;
            separatorBtn.Click += separatorBtn_Click;
            separatorBtn.MouseEnter += Menu_MouseEnter;
            separatorBtn.MouseLeave += Menu_MouseLeave;
            // 
            // alldeleteBtn
            // 
            alldeleteBtn.Location = new Point(13, 250);
            alldeleteBtn.Name = "alldeleteBtn";
            alldeleteBtn.Size = new Size(120, 30);
            alldeleteBtn.TabIndex = 5;
            alldeleteBtn.Tag = "ブックマーク、グループ、セパレーターを削除します。";
            alldeleteBtn.Text = "全削除";
            alldeleteBtn.UseVisualStyleBackColor = true;
            alldeleteBtn.Click += alldeleteBtn_Click;
            alldeleteBtn.MouseEnter += Menu_MouseEnter;
            alldeleteBtn.MouseLeave += Menu_MouseLeave;
            // 
            // deleteBtn
            // 
            deleteBtn.Location = new Point(13, 214);
            deleteBtn.Name = "deleteBtn";
            deleteBtn.Size = new Size(120, 30);
            deleteBtn.TabIndex = 5;
            deleteBtn.Tag = "ブックマーク、グループ、セパレーターを削除します。";
            deleteBtn.Text = "削除";
            deleteBtn.UseVisualStyleBackColor = true;
            deleteBtn.Click += deleteBtn_Click;
            deleteBtn.MouseEnter += Menu_MouseEnter;
            deleteBtn.MouseLeave += Menu_MouseLeave;
            // 
            // groupBtn
            // 
            groupBtn.Location = new Point(13, 142);
            groupBtn.Name = "groupBtn";
            groupBtn.Size = new Size(120, 30);
            groupBtn.TabIndex = 3;
            groupBtn.Tag = "ブックマークを登録するグループを作成します。";
            groupBtn.Text = "グループ作成...";
            groupBtn.UseVisualStyleBackColor = true;
            groupBtn.Click += groupBtn_Click;
            groupBtn.MouseEnter += Menu_MouseEnter;
            groupBtn.MouseLeave += Menu_MouseLeave;
            // 
            // addBtn
            // 
            addBtn.Location = new Point(13, 106);
            addBtn.Name = "addBtn";
            addBtn.Size = new Size(120, 30);
            addBtn.TabIndex = 2;
            addBtn.Tag = "ブックマークに登録します。(ブックマークに登録ダイアログが表示されます。)";
            addBtn.Text = "登録...";
            addBtn.UseVisualStyleBackColor = true;
            addBtn.Click += addBtn_Click;
            addBtn.MouseEnter += Menu_MouseEnter;
            addBtn.MouseLeave += Menu_MouseLeave;
            // 
            // CancelBtn
            // 
            CancelBtn.Location = new Point(13, 48);
            CancelBtn.Name = "CancelBtn";
            CancelBtn.Size = new Size(120, 30);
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
            OkBtn.Location = new Point(13, 12);
            OkBtn.Name = "OkBtn";
            OkBtn.Size = new Size(120, 30);
            OkBtn.TabIndex = 0;
            OkBtn.Tag = "変更等を確定し、ウィンドウを閉じます。";
            OkBtn.Text = "OK";
            OkBtn.UseVisualStyleBackColor = true;
            OkBtn.Click += OkBtn_Click;
            OkBtn.MouseEnter += Menu_MouseEnter;
            OkBtn.MouseLeave += Menu_MouseLeave;
            // 
            // bookMarkTreeView
            // 
            bookMarkTreeView.BorderStyle = BorderStyle.FixedSingle;
            bookMarkTreeView.Location = new Point(43, 76);
            bookMarkTreeView.Name = "bookMarkTreeView";
            bookMarkTreeView.Size = new Size(180, 218);
            bookMarkTreeView.TabIndex = 0;
            bookMarkTreeView.DrawNode += bookMarkTreeView_DrawNode;
            bookMarkTreeView.AfterSelect += bookMarkTreeView_AfterSelect;
            bookMarkTreeView.MouseDown += bookMarkTreeView_MouseDown;
            bookMarkTreeView.MouseMove += bookMarkTreeView_MouseMove;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(3, 4);
            label1.Name = "label1";
            label1.Size = new Size(93, 21);
            label1.TabIndex = 10;
            label1.Text = "ブックマーク：";
            // 
            // panel2
            // 
            panel2.Controls.Add(label1);
            panel2.Dock = DockStyle.Top;
            panel2.Location = new Point(0, 0);
            panel2.Name = "panel2";
            panel2.Size = new Size(506, 28);
            panel2.TabIndex = 11;
            // 
            // Form8
            // 
            AutoScaleDimensions = new SizeF(9F, 21F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(506, 492);
            Controls.Add(bookMarkTreeView);
            Controls.Add(panel1);
            Controls.Add(panel2);
            Controls.Add(statusStrip1);
            Font = new Font("Yu Gothic UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 128);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "Form8";
            StartPosition = FormStartPosition.CenterParent;
            Text = "ブックマークを整理";
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            panel1.ResumeLayout(false);
            panel2.ResumeLayout(false);
            panel2.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private StatusStrip statusStrip1;
        private Panel panel1;
        private Button CancelBtn;
        private Button OkBtn;
        private TreeView bookMarkTreeView;
        private Label label1;
        private Panel panel2;
        private Button groupBtn;
        private Button addBtn;
        private Button downBtn;
        private Button upBtn;
        private Button separatorBtn;
        private Button deleteBtn;
        private Button editBtn;
        private ToolStripStatusLabel toolStripStatusLabel1;
        private ToolTip toolTip1;
        private Button alldeleteBtn;
    }
}