namespace Authoring.App
{
    partial class PreviewForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            screen = new System.Windows.Forms.PictureBox();
            remotePanel = new System.Windows.Forms.Panel();
            upButton = new System.Windows.Forms.Button();
            leftButton = new System.Windows.Forms.Button();
            okButton = new System.Windows.Forms.Button();
            rightButton = new System.Windows.Forms.Button();
            downButton = new System.Windows.Forms.Button();
            menuButton = new System.Windows.Forms.Button();
            topMenuButton = new System.Windows.Forms.Button();
            previousButton = new System.Windows.Forms.Button();
            nextButton = new System.Windows.Forms.Button();
            endButton = new System.Windows.Forms.Button();
            restartButton = new System.Windows.Forms.Button();
            statusLabel = new System.Windows.Forms.Label();
            timeoutTimer = new System.Windows.Forms.Timer(components);
            ((System.ComponentModel.ISupportInitialize)screen).BeginInit();
            remotePanel.SuspendLayout();
            SuspendLayout();
            // 
            // screen
            // 
            screen.Name = "screen";
            screen.Dock = System.Windows.Forms.DockStyle.Fill;
            screen.BackColor = System.Drawing.Color.Black;
            screen.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            screen.TabStop = false;
            screen.MouseClick += screen_MouseClick;
            // 
            // remotePanel
            // 
            remotePanel.Controls.Add(upButton);
            remotePanel.Controls.Add(leftButton);
            remotePanel.Controls.Add(okButton);
            remotePanel.Controls.Add(rightButton);
            remotePanel.Controls.Add(downButton);
            remotePanel.Controls.Add(menuButton);
            remotePanel.Controls.Add(topMenuButton);
            remotePanel.Controls.Add(previousButton);
            remotePanel.Controls.Add(nextButton);
            remotePanel.Controls.Add(endButton);
            remotePanel.Controls.Add(restartButton);
            remotePanel.Name = "remotePanel";
            remotePanel.Dock = System.Windows.Forms.DockStyle.Right;
            remotePanel.Width = 220;
            // 
            // upButton
            // 
            upButton.Name = "upButton";
            upButton.Text = "▲";
            upButton.AutoSize = false;
            upButton.UseVisualStyleBackColor = true;
            upButton.TabStop = false;
            upButton.Location = new System.Drawing.Point(80, 12);
            upButton.Size = new System.Drawing.Size(60, 30);
            upButton.Click += upButton_Click;
            // 
            // leftButton
            // 
            leftButton.Name = "leftButton";
            leftButton.Text = "◀";
            leftButton.AutoSize = false;
            leftButton.UseVisualStyleBackColor = true;
            leftButton.TabStop = false;
            leftButton.Location = new System.Drawing.Point(14, 48);
            leftButton.Size = new System.Drawing.Size(60, 30);
            leftButton.Click += leftButton_Click;
            // 
            // okButton
            // 
            okButton.Name = "okButton";
            okButton.Text = "OK";
            okButton.AutoSize = false;
            okButton.UseVisualStyleBackColor = true;
            okButton.TabStop = false;
            okButton.Location = new System.Drawing.Point(80, 48);
            okButton.Size = new System.Drawing.Size(60, 30);
            okButton.Click += okButton_Click;
            // 
            // rightButton
            // 
            rightButton.Name = "rightButton";
            rightButton.Text = "▶";
            rightButton.AutoSize = false;
            rightButton.UseVisualStyleBackColor = true;
            rightButton.TabStop = false;
            rightButton.Location = new System.Drawing.Point(146, 48);
            rightButton.Size = new System.Drawing.Size(60, 30);
            rightButton.Click += rightButton_Click;
            // 
            // downButton
            // 
            downButton.Name = "downButton";
            downButton.Text = "▼";
            downButton.AutoSize = false;
            downButton.UseVisualStyleBackColor = true;
            downButton.TabStop = false;
            downButton.Location = new System.Drawing.Point(80, 84);
            downButton.Size = new System.Drawing.Size(60, 30);
            downButton.Click += downButton_Click;
            // 
            // menuButton
            // 
            menuButton.Name = "menuButton";
            menuButton.Text = "Menu";
            menuButton.AutoSize = false;
            menuButton.UseVisualStyleBackColor = true;
            menuButton.TabStop = false;
            menuButton.Location = new System.Drawing.Point(14, 136);
            menuButton.Size = new System.Drawing.Size(93, 30);
            menuButton.Click += menuButton_Click;
            // 
            // topMenuButton
            // 
            topMenuButton.Name = "topMenuButton";
            topMenuButton.Text = "Top menu";
            topMenuButton.AutoSize = false;
            topMenuButton.UseVisualStyleBackColor = true;
            topMenuButton.TabStop = false;
            topMenuButton.Location = new System.Drawing.Point(113, 136);
            topMenuButton.Size = new System.Drawing.Size(93, 30);
            topMenuButton.Click += topMenuButton_Click;
            // 
            // previousButton
            // 
            previousButton.Name = "previousButton";
            previousButton.Text = "Prev chapter";
            previousButton.AutoSize = false;
            previousButton.UseVisualStyleBackColor = true;
            previousButton.TabStop = false;
            previousButton.Location = new System.Drawing.Point(14, 172);
            previousButton.Size = new System.Drawing.Size(93, 30);
            previousButton.Click += previousButton_Click;
            // 
            // nextButton
            // 
            nextButton.Name = "nextButton";
            nextButton.Text = "Next chapter";
            nextButton.AutoSize = false;
            nextButton.UseVisualStyleBackColor = true;
            nextButton.TabStop = false;
            nextButton.Location = new System.Drawing.Point(113, 172);
            nextButton.Size = new System.Drawing.Size(93, 30);
            nextButton.Click += nextButton_Click;
            // 
            // endButton
            // 
            endButton.Name = "endButton";
            endButton.Text = "Skip to end";
            endButton.AutoSize = false;
            endButton.UseVisualStyleBackColor = true;
            endButton.TabStop = false;
            endButton.Location = new System.Drawing.Point(14, 208);
            endButton.Size = new System.Drawing.Size(192, 30);
            endButton.Click += endButton_Click;
            // 
            // restartButton
            // 
            restartButton.Name = "restartButton";
            restartButton.Text = "Reinsert disc";
            restartButton.AutoSize = false;
            restartButton.UseVisualStyleBackColor = true;
            restartButton.TabStop = false;
            restartButton.Location = new System.Drawing.Point(14, 260);
            restartButton.Size = new System.Drawing.Size(192, 30);
            restartButton.Click += restartButton_Click;
            // 
            // statusLabel
            // 
            statusLabel.Name = "statusLabel";
            statusLabel.Text = "";
            statusLabel.AutoSize = false;
            statusLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            statusLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
            statusLabel.Height = 28;
            statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // timeoutTimer
            // 
            timeoutTimer.Tick += timeoutTimer_Tick;
            // 
            // PreviewForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(screen);
            Controls.Add(remotePanel);
            Controls.Add(statusLabel);
            Name = "PreviewForm";
            ClientSize = new System.Drawing.Size(1074, 508);
            Text = "Preview (menus and links; video does not play)";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            MinimumSize = new System.Drawing.Size(700, 420);
            ShowInTaskbar = false;
            Shown += PreviewForm_Shown;
            FormClosed += PreviewForm_FormClosed;
            ((System.ComponentModel.ISupportInitialize)screen).EndInit();
            remotePanel.ResumeLayout(false);
            remotePanel.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.PictureBox screen;
        private System.Windows.Forms.Panel remotePanel;
        private System.Windows.Forms.Button upButton;
        private System.Windows.Forms.Button leftButton;
        private System.Windows.Forms.Button okButton;
        private System.Windows.Forms.Button rightButton;
        private System.Windows.Forms.Button downButton;
        private System.Windows.Forms.Button menuButton;
        private System.Windows.Forms.Button topMenuButton;
        private System.Windows.Forms.Button previousButton;
        private System.Windows.Forms.Button nextButton;
        private System.Windows.Forms.Button endButton;
        private System.Windows.Forms.Button restartButton;
        private System.Windows.Forms.Label statusLabel;
        private System.Windows.Forms.Timer timeoutTimer;
    }
}
