namespace Authoring.App
{
    partial class SettingsForm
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
            nameLabel = new System.Windows.Forms.Label();
            nameBox = new System.Windows.Forms.TextBox();
            standardLabel = new System.Windows.Forms.Label();
            standardBox = new System.Windows.Forms.ComboBox();
            aspectLabel = new System.Windows.Forms.Label();
            aspectBox = new System.Windows.Forms.ComboBox();
            discLabel = new System.Windows.Forms.Label();
            discBox = new System.Windows.Forms.ComboBox();
            okButton = new System.Windows.Forms.Button();
            cancelButton = new System.Windows.Forms.Button();
            SuspendLayout();
            // 
            // nameLabel
            // 
            nameLabel.Name = "nameLabel";
            nameLabel.Text = "Disc name";
            nameLabel.AutoSize = true;
            nameLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            nameLabel.Location = new System.Drawing.Point(12, 16);
            // 
            // nameBox
            // 
            nameBox.Name = "nameBox";
            nameBox.Location = new System.Drawing.Point(120, 12);
            nameBox.Size = new System.Drawing.Size(250, 23);
            // 
            // standardLabel
            // 
            standardLabel.Name = "standardLabel";
            standardLabel.Text = "TV standard";
            standardLabel.AutoSize = true;
            standardLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            standardLabel.Location = new System.Drawing.Point(12, 48);
            // 
            // standardBox
            // 
            standardBox.Name = "standardBox";
            standardBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            standardBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            standardBox.Location = new System.Drawing.Point(120, 44);
            standardBox.Size = new System.Drawing.Size(250, 23);
            // 
            // aspectLabel
            // 
            aspectLabel.Name = "aspectLabel";
            aspectLabel.Text = "Screen shape";
            aspectLabel.AutoSize = true;
            aspectLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            aspectLabel.Location = new System.Drawing.Point(12, 80);
            // 
            // aspectBox
            // 
            aspectBox.Name = "aspectBox";
            aspectBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            aspectBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            aspectBox.Location = new System.Drawing.Point(120, 76);
            aspectBox.Size = new System.Drawing.Size(250, 23);
            // 
            // discLabel
            // 
            discLabel.Name = "discLabel";
            discLabel.Text = "Disc size";
            discLabel.AutoSize = true;
            discLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            discLabel.Location = new System.Drawing.Point(12, 112);
            // 
            // discBox
            // 
            discBox.Name = "discBox";
            discBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            discBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            discBox.Location = new System.Drawing.Point(120, 108);
            discBox.Size = new System.Drawing.Size(250, 23);
            // 
            // okButton
            // 
            okButton.Name = "okButton";
            okButton.Text = "OK";
            okButton.AutoSize = false;
            okButton.UseVisualStyleBackColor = true;
            okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            okButton.Location = new System.Drawing.Point(200, 150);
            okButton.Size = new System.Drawing.Size(80, 27);
            okButton.Click += okButton_Click;
            // 
            // cancelButton
            // 
            cancelButton.Name = "cancelButton";
            cancelButton.Text = "Cancel";
            cancelButton.AutoSize = false;
            cancelButton.UseVisualStyleBackColor = true;
            cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            cancelButton.Location = new System.Drawing.Point(290, 150);
            cancelButton.Size = new System.Drawing.Size(80, 27);
            // 
            // SettingsForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(nameLabel);
            Controls.Add(nameBox);
            Controls.Add(standardLabel);
            Controls.Add(standardBox);
            Controls.Add(aspectLabel);
            Controls.Add(aspectBox);
            Controls.Add(discLabel);
            Controls.Add(discBox);
            Controls.Add(okButton);
            Controls.Add(cancelButton);
            Name = "SettingsForm";
            ClientSize = new System.Drawing.Size(384, 190);
            Text = "Project settings";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            AcceptButton = okButton;
            CancelButton = cancelButton;
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label nameLabel;
        private System.Windows.Forms.TextBox nameBox;
        private System.Windows.Forms.Label standardLabel;
        private System.Windows.Forms.ComboBox standardBox;
        private System.Windows.Forms.Label aspectLabel;
        private System.Windows.Forms.ComboBox aspectBox;
        private System.Windows.Forms.Label discLabel;
        private System.Windows.Forms.ComboBox discBox;
        private System.Windows.Forms.Button okButton;
        private System.Windows.Forms.Button cancelButton;
    }
}
