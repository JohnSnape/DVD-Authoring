namespace Authoring.App
{
    partial class BuildForm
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
            folderLabel = new System.Windows.Forms.Label();
            folderBox = new System.Windows.Forms.TextBox();
            browseButton = new System.Windows.Forms.Button();
            progressBar = new System.Windows.Forms.ProgressBar();
            logBox = new System.Windows.Forms.TextBox();
            openButton = new System.Windows.Forms.Button();
            buildButton = new System.Windows.Forms.Button();
            cancelButton = new System.Windows.Forms.Button();
            SuspendLayout();
            // 
            // folderLabel
            // 
            folderLabel.Name = "folderLabel";
            folderLabel.Text = "Output folder";
            folderLabel.AutoSize = true;
            folderLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            folderLabel.Location = new System.Drawing.Point(12, 16);
            // 
            // folderBox
            // 
            folderBox.Name = "folderBox";
            folderBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            folderBox.Location = new System.Drawing.Point(104, 12);
            folderBox.Size = new System.Drawing.Size(400, 23);
            // 
            // browseButton
            // 
            browseButton.Name = "browseButton";
            browseButton.Text = "Browse...";
            browseButton.AutoSize = false;
            browseButton.UseVisualStyleBackColor = true;
            browseButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            browseButton.Location = new System.Drawing.Point(512, 11);
            browseButton.Size = new System.Drawing.Size(90, 25);
            browseButton.Click += browseButton_Click;
            // 
            // progressBar
            // 
            progressBar.Name = "progressBar";
            progressBar.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            progressBar.MarqueeAnimationSpeed = 30;
            progressBar.Location = new System.Drawing.Point(12, 44);
            progressBar.Size = new System.Drawing.Size(590, 20);
            // 
            // logBox
            // 
            logBox.Name = "logBox";
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            logBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            logBox.Location = new System.Drawing.Point(12, 74);
            logBox.Size = new System.Drawing.Size(590, 220);
            // 
            // openButton
            // 
            openButton.Name = "openButton";
            openButton.Text = "Open folder";
            openButton.AutoSize = false;
            openButton.UseVisualStyleBackColor = true;
            openButton.Enabled = false;
            openButton.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            openButton.Location = new System.Drawing.Point(12, 304);
            openButton.Size = new System.Drawing.Size(110, 27);
            openButton.Click += openButton_Click;
            // 
            // buildButton
            // 
            buildButton.Name = "buildButton";
            buildButton.Text = "Build";
            buildButton.AutoSize = false;
            buildButton.UseVisualStyleBackColor = true;
            buildButton.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            buildButton.Location = new System.Drawing.Point(422, 304);
            buildButton.Size = new System.Drawing.Size(85, 27);
            buildButton.Click += buildButton_Click;
            // 
            // cancelButton
            // 
            cancelButton.Name = "cancelButton";
            cancelButton.Text = "Close";
            cancelButton.AutoSize = false;
            cancelButton.UseVisualStyleBackColor = true;
            cancelButton.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            cancelButton.Location = new System.Drawing.Point(517, 304);
            cancelButton.Size = new System.Drawing.Size(85, 27);
            cancelButton.Click += cancelButton_Click;
            // 
            // BuildForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(folderLabel);
            Controls.Add(folderBox);
            Controls.Add(browseButton);
            Controls.Add(progressBar);
            Controls.Add(logBox);
            Controls.Add(openButton);
            Controls.Add(buildButton);
            Controls.Add(cancelButton);
            Name = "BuildForm";
            ClientSize = new System.Drawing.Size(614, 342);
            Text = "Build disc";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            MinimumSize = new System.Drawing.Size(480, 300);
            FormClosing += BuildForm_FormClosing;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label folderLabel;
        private System.Windows.Forms.TextBox folderBox;
        private System.Windows.Forms.Button browseButton;
        private System.Windows.Forms.ProgressBar progressBar;
        private System.Windows.Forms.TextBox logBox;
        private System.Windows.Forms.Button openButton;
        private System.Windows.Forms.Button buildButton;
        private System.Windows.Forms.Button cancelButton;
    }
}
