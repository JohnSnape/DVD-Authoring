namespace SceneSplitter
{
    partial class MainForm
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
            splitGroup = new System.Windows.Forms.GroupBox();
            videoLabel = new System.Windows.Forms.Label();
            videoBox = new System.Windows.Forms.TextBox();
            videoButton = new System.Windows.Forms.Button();
            splitFolderLabel = new System.Windows.Forms.Label();
            splitFolderBox = new System.Windows.Forms.TextBox();
            splitFolderButton = new System.Windows.Forms.Button();
            sensitivityLabel = new System.Windows.Forms.Label();
            sensitivityBox = new System.Windows.Forms.NumericUpDown();
            sensitivityHint = new System.Windows.Forms.Label();
            shortestLabel = new System.Windows.Forms.Label();
            shortestBox = new System.Windows.Forms.NumericUpDown();
            soundLabel = new System.Windows.Forms.Label();
            soundCheck = new System.Windows.Forms.CheckBox();
            soundKindBox = new System.Windows.Forms.ComboBox();
            soundButton = new System.Windows.Forms.Button();
            splitButton = new System.Windows.Forms.Button();
            joinGroup = new System.Windows.Forms.GroupBox();
            joinFolderLabel = new System.Windows.Forms.Label();
            joinFolderBox = new System.Windows.Forms.TextBox();
            joinFolderButton = new System.Windows.Forms.Button();
            outputLabel = new System.Windows.Forms.Label();
            outputBox = new System.Windows.Forms.TextBox();
            outputButton = new System.Windows.Forms.Button();
            joinButton = new System.Windows.Forms.Button();
            statusLabel = new System.Windows.Forms.Label();
            progressBar = new System.Windows.Forms.ProgressBar();
            cancelButton = new System.Windows.Forms.Button();
            logBox = new System.Windows.Forms.TextBox();
            splitGroup.SuspendLayout();
            joinGroup.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)sensitivityBox).BeginInit();
            ((System.ComponentModel.ISupportInitialize)shortestBox).BeginInit();
            SuspendLayout();
            // 
            // splitGroup
            // 
            splitGroup.Controls.Add(videoLabel);
            splitGroup.Controls.Add(videoBox);
            splitGroup.Controls.Add(videoButton);
            splitGroup.Controls.Add(splitFolderLabel);
            splitGroup.Controls.Add(splitFolderBox);
            splitGroup.Controls.Add(splitFolderButton);
            splitGroup.Controls.Add(sensitivityLabel);
            splitGroup.Controls.Add(sensitivityBox);
            splitGroup.Controls.Add(sensitivityHint);
            splitGroup.Controls.Add(shortestLabel);
            splitGroup.Controls.Add(shortestBox);
            splitGroup.Controls.Add(soundLabel);
            splitGroup.Controls.Add(soundCheck);
            splitGroup.Controls.Add(soundKindBox);
            splitGroup.Controls.Add(soundButton);
            splitGroup.Controls.Add(splitButton);
            splitGroup.Name = "splitGroup";
            splitGroup.Location = new System.Drawing.Point(12, 12);
            splitGroup.Size = new System.Drawing.Size(660, 192);
            splitGroup.TabIndex = 0;
            splitGroup.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            splitGroup.Text = "1. Cut a video into scenes";
            // 
            // videoLabel
            // 
            videoLabel.Name = "videoLabel";
            videoLabel.Location = new System.Drawing.Point(12, 33);
            videoLabel.Size = new System.Drawing.Size(100, 15);
            videoLabel.TabIndex = 1;
            videoLabel.Text = "Video";
            // 
            // videoBox
            // 
            videoBox.Name = "videoBox";
            videoBox.Location = new System.Drawing.Point(118, 29);
            videoBox.Size = new System.Drawing.Size(440, 23);
            videoBox.TabIndex = 2;
            videoBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            // 
            // videoButton
            // 
            videoButton.Name = "videoButton";
            videoButton.Location = new System.Drawing.Point(566, 28);
            videoButton.Size = new System.Drawing.Size(82, 25);
            videoButton.TabIndex = 3;
            videoButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            videoButton.Click += videoButton_Click;
            videoButton.Text = "Browse...";
            videoButton.UseVisualStyleBackColor = true;
            // 
            // splitFolderLabel
            // 
            splitFolderLabel.Name = "splitFolderLabel";
            splitFolderLabel.Location = new System.Drawing.Point(12, 66);
            splitFolderLabel.Size = new System.Drawing.Size(100, 15);
            splitFolderLabel.TabIndex = 4;
            splitFolderLabel.Text = "Scenes folder";
            // 
            // splitFolderBox
            // 
            splitFolderBox.Name = "splitFolderBox";
            splitFolderBox.Location = new System.Drawing.Point(118, 62);
            splitFolderBox.Size = new System.Drawing.Size(440, 23);
            splitFolderBox.TabIndex = 5;
            splitFolderBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            // 
            // splitFolderButton
            // 
            splitFolderButton.Name = "splitFolderButton";
            splitFolderButton.Location = new System.Drawing.Point(566, 61);
            splitFolderButton.Size = new System.Drawing.Size(82, 25);
            splitFolderButton.TabIndex = 6;
            splitFolderButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            splitFolderButton.Click += splitFolderButton_Click;
            splitFolderButton.Text = "Browse...";
            splitFolderButton.UseVisualStyleBackColor = true;
            // 
            // sensitivityLabel
            // 
            sensitivityLabel.Name = "sensitivityLabel";
            sensitivityLabel.Location = new System.Drawing.Point(12, 99);
            sensitivityLabel.Size = new System.Drawing.Size(100, 15);
            sensitivityLabel.TabIndex = 7;
            sensitivityLabel.Text = "Sensitivity";
            // 
            // sensitivityBox
            // 
            sensitivityBox.Name = "sensitivityBox";
            sensitivityBox.Location = new System.Drawing.Point(118, 95);
            sensitivityBox.Size = new System.Drawing.Size(60, 23);
            sensitivityBox.TabIndex = 8;
            sensitivityBox.Minimum = new decimal(1);
            sensitivityBox.Maximum = new decimal(100);
            sensitivityBox.Value = new decimal(10);
            // 
            // sensitivityHint
            // 
            sensitivityHint.Name = "sensitivityHint";
            sensitivityHint.Location = new System.Drawing.Point(184, 99);
            sensitivityHint.Size = new System.Drawing.Size(160, 15);
            sensitivityHint.TabIndex = 9;
            sensitivityHint.Text = "lower finds more cuts";
            // 
            // shortestLabel
            // 
            shortestLabel.Name = "shortestLabel";
            shortestLabel.Location = new System.Drawing.Point(350, 99);
            shortestLabel.Size = new System.Drawing.Size(150, 15);
            shortestLabel.TabIndex = 10;
            shortestLabel.Text = "Shortest scene (seconds)";
            // 
            // shortestBox
            // 
            shortestBox.Name = "shortestBox";
            shortestBox.Location = new System.Drawing.Point(504, 95);
            shortestBox.Size = new System.Drawing.Size(60, 23);
            shortestBox.TabIndex = 11;
            shortestBox.DecimalPlaces = 1;
            shortestBox.Minimum = new decimal(0);
            shortestBox.Maximum = new decimal(600);
            shortestBox.Value = new decimal(1);
            // 
            // soundLabel
            // 
            soundLabel.Name = "soundLabel";
            soundLabel.Location = new System.Drawing.Point(12, 130);
            soundLabel.Size = new System.Drawing.Size(100, 15);
            soundLabel.TabIndex = 24;
            soundLabel.Text = "Sound";
            // 
            // soundCheck
            // 
            soundCheck.Name = "soundCheck";
            soundCheck.Location = new System.Drawing.Point(118, 128);
            soundCheck.Size = new System.Drawing.Size(130, 19);
            soundCheck.TabIndex = 25;
            soundCheck.Text = "Save as WAV too";
            soundCheck.UseVisualStyleBackColor = true;
            // 
            // soundKindBox
            // 
            soundKindBox.Name = "soundKindBox";
            soundKindBox.Location = new System.Drawing.Point(264, 126);
            soundKindBox.Size = new System.Drawing.Size(300, 23);
            soundKindBox.TabIndex = 26;
            soundKindBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            soundKindBox.Items.AddRange(new object[] { "One WAV with all channels", "A separate WAV for each channel", "One mono WAV (first track mixed down)" });
            // 
            // soundButton
            // 
            soundButton.Name = "soundButton";
            soundButton.Location = new System.Drawing.Point(264, 156);
            soundButton.Size = new System.Drawing.Size(140, 28);
            soundButton.TabIndex = 28;
            soundButton.Text = "Save sound only";
            soundButton.UseVisualStyleBackColor = true;
            soundButton.Click += soundButton_Click;
            // 
            // splitButton
            // 
            splitButton.Name = "splitButton";
            splitButton.Location = new System.Drawing.Point(118, 156);
            splitButton.Size = new System.Drawing.Size(140, 28);
            splitButton.TabIndex = 12;
            splitButton.Click += splitButton_Click;
            splitButton.Text = "Cut into scenes";
            splitButton.UseVisualStyleBackColor = true;
            // 
            // joinGroup
            // 
            joinGroup.Controls.Add(joinFolderLabel);
            joinGroup.Controls.Add(joinFolderBox);
            joinGroup.Controls.Add(joinFolderButton);
            joinGroup.Controls.Add(outputLabel);
            joinGroup.Controls.Add(outputBox);
            joinGroup.Controls.Add(outputButton);
            joinGroup.Controls.Add(joinButton);
            joinGroup.Name = "joinGroup";
            joinGroup.Location = new System.Drawing.Point(12, 214);
            joinGroup.Size = new System.Drawing.Size(660, 128);
            joinGroup.TabIndex = 13;
            joinGroup.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            joinGroup.Text = "2. Put the edited scenes back together";
            // 
            // joinFolderLabel
            // 
            joinFolderLabel.Name = "joinFolderLabel";
            joinFolderLabel.Location = new System.Drawing.Point(12, 33);
            joinFolderLabel.Size = new System.Drawing.Size(100, 15);
            joinFolderLabel.TabIndex = 14;
            joinFolderLabel.Text = "Scenes folder";
            // 
            // joinFolderBox
            // 
            joinFolderBox.Name = "joinFolderBox";
            joinFolderBox.Location = new System.Drawing.Point(118, 29);
            joinFolderBox.Size = new System.Drawing.Size(440, 23);
            joinFolderBox.TabIndex = 15;
            joinFolderBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            // 
            // joinFolderButton
            // 
            joinFolderButton.Name = "joinFolderButton";
            joinFolderButton.Location = new System.Drawing.Point(566, 28);
            joinFolderButton.Size = new System.Drawing.Size(82, 25);
            joinFolderButton.TabIndex = 16;
            joinFolderButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            joinFolderButton.Click += joinFolderButton_Click;
            joinFolderButton.Text = "Browse...";
            joinFolderButton.UseVisualStyleBackColor = true;
            // 
            // outputLabel
            // 
            outputLabel.Name = "outputLabel";
            outputLabel.Location = new System.Drawing.Point(12, 66);
            outputLabel.Size = new System.Drawing.Size(100, 15);
            outputLabel.TabIndex = 17;
            outputLabel.Text = "New video";
            // 
            // outputBox
            // 
            outputBox.Name = "outputBox";
            outputBox.Location = new System.Drawing.Point(118, 62);
            outputBox.Size = new System.Drawing.Size(440, 23);
            outputBox.TabIndex = 18;
            outputBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            // 
            // outputButton
            // 
            outputButton.Name = "outputButton";
            outputButton.Location = new System.Drawing.Point(566, 61);
            outputButton.Size = new System.Drawing.Size(82, 25);
            outputButton.TabIndex = 19;
            outputButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            outputButton.Click += outputButton_Click;
            outputButton.Text = "Browse...";
            outputButton.UseVisualStyleBackColor = true;
            // 
            // joinButton
            // 
            joinButton.Name = "joinButton";
            joinButton.Location = new System.Drawing.Point(118, 92);
            joinButton.Size = new System.Drawing.Size(140, 28);
            joinButton.TabIndex = 20;
            joinButton.Click += joinButton_Click;
            joinButton.Text = "Make new video";
            joinButton.UseVisualStyleBackColor = true;
            // 
            // statusLabel
            // 
            statusLabel.Name = "statusLabel";
            statusLabel.Location = new System.Drawing.Point(12, 352);
            statusLabel.Size = new System.Drawing.Size(570, 15);
            statusLabel.TabIndex = 21;
            statusLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            statusLabel.Text = "";
            // 
            // progressBar
            // 
            progressBar.Name = "progressBar";
            progressBar.Location = new System.Drawing.Point(12, 372);
            progressBar.Size = new System.Drawing.Size(570, 23);
            progressBar.TabIndex = 22;
            progressBar.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            // 
            // cancelButton
            // 
            cancelButton.Name = "cancelButton";
            cancelButton.Location = new System.Drawing.Point(590, 371);
            cancelButton.Size = new System.Drawing.Size(82, 25);
            cancelButton.TabIndex = 23;
            cancelButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            cancelButton.Click += cancelButton_Click;
            cancelButton.Enabled = false;
            cancelButton.Text = "Cancel";
            cancelButton.UseVisualStyleBackColor = true;
            // 
            // logBox
            // 
            logBox.Name = "logBox";
            logBox.Location = new System.Drawing.Point(12, 406);
            logBox.Size = new System.Drawing.Size(660, 135);
            logBox.TabIndex = 24;
            logBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(684, 553);
            Controls.Add(splitGroup);
            Controls.Add(joinGroup);
            Controls.Add(statusLabel);
            Controls.Add(progressBar);
            Controls.Add(cancelButton);
            Controls.Add(logBox);
            MinimumSize = new System.Drawing.Size(620, 552);
            Name = "MainForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = "Scene Splitter";
            FormClosing += MainForm_FormClosing;
            ((System.ComponentModel.ISupportInitialize)sensitivityBox).EndInit();
            ((System.ComponentModel.ISupportInitialize)shortestBox).EndInit();
            splitGroup.ResumeLayout(false);
            splitGroup.PerformLayout();
            joinGroup.ResumeLayout(false);
            joinGroup.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.GroupBox splitGroup;
        private System.Windows.Forms.Label videoLabel;
        private System.Windows.Forms.TextBox videoBox;
        private System.Windows.Forms.Button videoButton;
        private System.Windows.Forms.Label splitFolderLabel;
        private System.Windows.Forms.TextBox splitFolderBox;
        private System.Windows.Forms.Button splitFolderButton;
        private System.Windows.Forms.Label sensitivityLabel;
        private System.Windows.Forms.NumericUpDown sensitivityBox;
        private System.Windows.Forms.Label sensitivityHint;
        private System.Windows.Forms.Label shortestLabel;
        private System.Windows.Forms.NumericUpDown shortestBox;
        private System.Windows.Forms.Label soundLabel;
        private System.Windows.Forms.CheckBox soundCheck;
        private System.Windows.Forms.ComboBox soundKindBox;
        private System.Windows.Forms.Button soundButton;
        private System.Windows.Forms.Button splitButton;
        private System.Windows.Forms.GroupBox joinGroup;
        private System.Windows.Forms.Label joinFolderLabel;
        private System.Windows.Forms.TextBox joinFolderBox;
        private System.Windows.Forms.Button joinFolderButton;
        private System.Windows.Forms.Label outputLabel;
        private System.Windows.Forms.TextBox outputBox;
        private System.Windows.Forms.Button outputButton;
        private System.Windows.Forms.Button joinButton;
        private System.Windows.Forms.Label statusLabel;
        private System.Windows.Forms.ProgressBar progressBar;
        private System.Windows.Forms.Button cancelButton;
        private System.Windows.Forms.TextBox logBox;
    }
}
