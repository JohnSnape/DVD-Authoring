namespace Authoring.App
{
    partial class MenuEditor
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
            canvas = new Authoring.App.MenuCanvas();
            canvasBar = new System.Windows.Forms.FlowLayoutPanel();
            addButtonButton = new System.Windows.Forms.Button();
            deleteButtonButton = new System.Windows.Forms.Button();
            safeAreaCheck = new System.Windows.Forms.CheckBox();
            propertyPanel = new System.Windows.Forms.Panel();
            buttonGroup = new System.Windows.Forms.GroupBox();
            buttonTable = new System.Windows.Forms.TableLayoutPanel();
            textLabel = new System.Windows.Forms.Label();
            textBox = new System.Windows.Forms.TextBox();
            linkLabel = new System.Windows.Forms.Label();
            linkBox = new System.Windows.Forms.ComboBox();
            audioLabel = new System.Windows.Forms.Label();
            audioBox = new System.Windows.Forms.ComboBox();
            subtitleLabel = new System.Windows.Forms.Label();
            subtitleBox = new System.Windows.Forms.ComboBox();
            xLabel = new System.Windows.Forms.Label();
            xBox = new System.Windows.Forms.NumericUpDown();
            yLabel = new System.Windows.Forms.Label();
            yBox = new System.Windows.Forms.NumericUpDown();
            widthLabel = new System.Windows.Forms.Label();
            widthBox = new System.Windows.Forms.NumericUpDown();
            heightLabel = new System.Windows.Forms.Label();
            heightBox = new System.Windows.Forms.NumericUpDown();
            showTextLabel = new System.Windows.Forms.Label();
            showTextCheck = new System.Windows.Forms.CheckBox();
            thumbnailLabel = new System.Windows.Forms.Label();
            thumbnailCheck = new System.Windows.Forms.CheckBox();
            defaultLabel = new System.Windows.Forms.Label();
            defaultCheck = new System.Windows.Forms.CheckBox();
            upLabel = new System.Windows.Forms.Label();
            upBox = new System.Windows.Forms.ComboBox();
            downLabel = new System.Windows.Forms.Label();
            downBox = new System.Windows.Forms.ComboBox();
            leftLabel = new System.Windows.Forms.Label();
            leftBox = new System.Windows.Forms.ComboBox();
            rightLabel = new System.Windows.Forms.Label();
            rightBox = new System.Windows.Forms.ComboBox();
            menuGroup = new System.Windows.Forms.GroupBox();
            menuTable = new System.Windows.Forms.TableLayoutPanel();
            menuNameLabel = new System.Windows.Forms.Label();
            nameBox = new System.Windows.Forms.TextBox();
            headingLabel = new System.Windows.Forms.Label();
            headingBox = new System.Windows.Forms.TextBox();
            backgroundLabel = new System.Windows.Forms.Label();
            backgroundBox = new System.Windows.Forms.ComboBox();
            musicLabel = new System.Windows.Forms.Label();
            musicBox = new System.Windows.Forms.ComboBox();
            loopLabel = new System.Windows.Forms.Label();
            loopBox = new System.Windows.Forms.NumericUpDown();
            backgroundColorLabel = new System.Windows.Forms.Label();
            backgroundColorButton = new System.Windows.Forms.Button();
            textColorLabel = new System.Windows.Forms.Label();
            textColorButton = new System.Windows.Forms.Button();
            highlightColorLabel = new System.Windows.Forms.Label();
            highlightColorButton = new System.Windows.Forms.Button();
            timeoutLabel = new System.Windows.Forms.Label();
            timeoutBox = new System.Windows.Forms.NumericUpDown();
            timeoutActionLabel = new System.Windows.Forms.Label();
            timeoutActionBox = new System.Windows.Forms.ComboBox();
            topMenuLabel = new System.Windows.Forms.Label();
            topMenuCheck = new System.Windows.Forms.CheckBox();
            ((System.ComponentModel.ISupportInitialize)xBox).BeginInit();
            ((System.ComponentModel.ISupportInitialize)yBox).BeginInit();
            ((System.ComponentModel.ISupportInitialize)widthBox).BeginInit();
            ((System.ComponentModel.ISupportInitialize)heightBox).BeginInit();
            ((System.ComponentModel.ISupportInitialize)loopBox).BeginInit();
            ((System.ComponentModel.ISupportInitialize)timeoutBox).BeginInit();
            canvasBar.SuspendLayout();
            propertyPanel.SuspendLayout();
            buttonGroup.SuspendLayout();
            buttonTable.SuspendLayout();
            menuGroup.SuspendLayout();
            menuTable.SuspendLayout();
            SuspendLayout();
            // 
            // canvas
            // 
            canvas.Name = "canvas";
            canvas.Dock = System.Windows.Forms.DockStyle.Fill;
            canvas.SelectionChanged += canvas_SelectionChanged;
            canvas.Edited += canvas_Edited;
            // 
            // canvasBar
            // 
            canvasBar.Controls.Add(addButtonButton);
            canvasBar.Controls.Add(deleteButtonButton);
            canvasBar.Controls.Add(safeAreaCheck);
            canvasBar.Name = "canvasBar";
            canvasBar.AutoSize = true;
            canvasBar.Dock = System.Windows.Forms.DockStyle.Top;
            canvasBar.Margin = new System.Windows.Forms.Padding(0);
            // 
            // addButtonButton
            // 
            addButtonButton.Name = "addButtonButton";
            addButtonButton.Text = "Add button";
            addButtonButton.AutoSize = true;
            addButtonButton.UseVisualStyleBackColor = true;
            addButtonButton.Click += addButtonButton_Click;
            // 
            // deleteButtonButton
            // 
            deleteButtonButton.Name = "deleteButtonButton";
            deleteButtonButton.Text = "Delete button";
            deleteButtonButton.AutoSize = true;
            deleteButtonButton.UseVisualStyleBackColor = true;
            deleteButtonButton.Click += deleteButtonButton_Click;
            // 
            // safeAreaCheck
            // 
            safeAreaCheck.Name = "safeAreaCheck";
            safeAreaCheck.Text = "Show TV safe area";
            safeAreaCheck.Checked = true;
            safeAreaCheck.CheckState = System.Windows.Forms.CheckState.Checked;
            safeAreaCheck.AutoSize = true;
            safeAreaCheck.Margin = new System.Windows.Forms.Padding(12, 7, 3, 0);
            safeAreaCheck.CheckedChanged += safeAreaCheck_CheckedChanged;
            // 
            // propertyPanel
            // 
            propertyPanel.Controls.Add(buttonGroup);
            propertyPanel.Controls.Add(menuGroup);
            propertyPanel.Name = "propertyPanel";
            propertyPanel.Dock = System.Windows.Forms.DockStyle.Right;
            propertyPanel.Width = 310;
            propertyPanel.AutoScroll = true;
            propertyPanel.Padding = new System.Windows.Forms.Padding(4);
            // 
            // buttonGroup
            // 
            buttonGroup.Controls.Add(buttonTable);
            buttonGroup.Name = "buttonGroup";
            buttonGroup.Text = "Selected button";
            buttonGroup.Dock = System.Windows.Forms.DockStyle.Top;
            buttonGroup.AutoSize = true;
            buttonGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            // 
            // buttonTable
            // 
            buttonTable.ColumnCount = 2;
            buttonTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            buttonTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            buttonTable.Controls.Add(textLabel, 0, 0);
            buttonTable.Controls.Add(textBox, 1, 0);
            buttonTable.Controls.Add(linkLabel, 0, 1);
            buttonTable.Controls.Add(linkBox, 1, 1);
            buttonTable.Controls.Add(audioLabel, 0, 2);
            buttonTable.Controls.Add(audioBox, 1, 2);
            buttonTable.Controls.Add(subtitleLabel, 0, 3);
            buttonTable.Controls.Add(subtitleBox, 1, 3);
            buttonTable.Controls.Add(xLabel, 0, 4);
            buttonTable.Controls.Add(xBox, 1, 4);
            buttonTable.Controls.Add(yLabel, 0, 5);
            buttonTable.Controls.Add(yBox, 1, 5);
            buttonTable.Controls.Add(widthLabel, 0, 6);
            buttonTable.Controls.Add(widthBox, 1, 6);
            buttonTable.Controls.Add(heightLabel, 0, 7);
            buttonTable.Controls.Add(heightBox, 1, 7);
            buttonTable.Controls.Add(showTextLabel, 0, 8);
            buttonTable.Controls.Add(showTextCheck, 1, 8);
            buttonTable.Controls.Add(thumbnailLabel, 0, 9);
            buttonTable.Controls.Add(thumbnailCheck, 1, 9);
            buttonTable.Controls.Add(defaultLabel, 0, 10);
            buttonTable.Controls.Add(defaultCheck, 1, 10);
            buttonTable.Controls.Add(upLabel, 0, 11);
            buttonTable.Controls.Add(upBox, 1, 11);
            buttonTable.Controls.Add(downLabel, 0, 12);
            buttonTable.Controls.Add(downBox, 1, 12);
            buttonTable.Controls.Add(leftLabel, 0, 13);
            buttonTable.Controls.Add(leftBox, 1, 13);
            buttonTable.Controls.Add(rightLabel, 0, 14);
            buttonTable.Controls.Add(rightBox, 1, 14);
            buttonTable.RowCount = 15;
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            buttonTable.Name = "buttonTable";
            buttonTable.Dock = System.Windows.Forms.DockStyle.Top;
            buttonTable.AutoSize = true;
            // 
            // textLabel
            // 
            textLabel.Name = "textLabel";
            textLabel.Text = "Text";
            textLabel.AutoSize = true;
            textLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // textBox
            // 
            textBox.Name = "textBox";
            textBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            textBox.Validated += textBox_Validated;
            textBox.KeyDown += Enter_Commits;
            // 
            // linkLabel
            // 
            linkLabel.Name = "linkLabel";
            linkLabel.Text = "Goes to";
            linkLabel.AutoSize = true;
            linkLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // linkBox
            // 
            linkBox.Name = "linkBox";
            linkBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            linkBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            linkBox.SelectionChangeCommitted += buttonOption_Changed;
            // 
            // audioLabel
            // 
            audioLabel.Name = "audioLabel";
            audioLabel.Text = "Sets audio";
            audioLabel.AutoSize = true;
            audioLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // audioBox
            // 
            audioBox.Name = "audioBox";
            audioBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            audioBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            audioBox.SelectionChangeCommitted += buttonOption_Changed;
            // 
            // subtitleLabel
            // 
            subtitleLabel.Name = "subtitleLabel";
            subtitleLabel.Text = "Sets subtitles";
            subtitleLabel.AutoSize = true;
            subtitleLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // subtitleBox
            // 
            subtitleBox.Name = "subtitleBox";
            subtitleBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            subtitleBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            subtitleBox.SelectionChangeCommitted += buttonOption_Changed;
            // 
            // xLabel
            // 
            xLabel.Name = "xLabel";
            xLabel.Text = "Left";
            xLabel.AutoSize = true;
            xLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // xBox
            // 
            xBox.Name = "xBox";
            xBox.Maximum = new decimal(new int[] { 720, 0, 0, 0 });
            xBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            xBox.ValueChanged += bounds_ValueChanged;
            // 
            // yLabel
            // 
            yLabel.Name = "yLabel";
            yLabel.Text = "Top";
            yLabel.AutoSize = true;
            yLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // yBox
            // 
            yBox.Name = "yBox";
            yBox.Maximum = new decimal(new int[] { 576, 0, 0, 0 });
            yBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            yBox.ValueChanged += bounds_ValueChanged;
            // 
            // widthLabel
            // 
            widthLabel.Name = "widthLabel";
            widthLabel.Text = "Width";
            widthLabel.AutoSize = true;
            widthLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // widthBox
            // 
            widthBox.Name = "widthBox";
            widthBox.Maximum = new decimal(new int[] { 720, 0, 0, 0 });
            widthBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            widthBox.ValueChanged += bounds_ValueChanged;
            // 
            // heightLabel
            // 
            heightLabel.Name = "heightLabel";
            heightLabel.Text = "Height";
            heightLabel.AutoSize = true;
            heightLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // heightBox
            // 
            heightBox.Name = "heightBox";
            heightBox.Maximum = new decimal(new int[] { 576, 0, 0, 0 });
            heightBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            heightBox.ValueChanged += bounds_ValueChanged;
            // 
            // showTextLabel
            // 
            showTextLabel.Name = "showTextLabel";
            showTextLabel.Text = "";
            showTextLabel.AutoSize = true;
            showTextLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // showTextCheck
            // 
            showTextCheck.Name = "showTextCheck";
            showTextCheck.Text = "Draw the text";
            showTextCheck.AutoSize = true;
            showTextCheck.CheckedChanged += buttonOption_Changed;
            // 
            // thumbnailLabel
            // 
            thumbnailLabel.Name = "thumbnailLabel";
            thumbnailLabel.Text = "";
            thumbnailLabel.AutoSize = true;
            thumbnailLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // thumbnailCheck
            // 
            thumbnailCheck.Name = "thumbnailCheck";
            thumbnailCheck.Text = "Video thumbnail";
            thumbnailCheck.AutoSize = true;
            thumbnailCheck.CheckedChanged += buttonOption_Changed;
            // 
            // defaultLabel
            // 
            defaultLabel.Name = "defaultLabel";
            defaultLabel.Text = "";
            defaultLabel.AutoSize = true;
            defaultLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // defaultCheck
            // 
            defaultCheck.Name = "defaultCheck";
            defaultCheck.Text = "Selected at first";
            defaultCheck.AutoSize = true;
            defaultCheck.CheckedChanged += buttonOption_Changed;
            // 
            // upLabel
            // 
            upLabel.Name = "upLabel";
            upLabel.Text = "Arrow up";
            upLabel.AutoSize = true;
            upLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // upBox
            // 
            upBox.Name = "upBox";
            upBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            upBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            upBox.SelectionChangeCommitted += buttonOption_Changed;
            // 
            // downLabel
            // 
            downLabel.Name = "downLabel";
            downLabel.Text = "Arrow down";
            downLabel.AutoSize = true;
            downLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // downBox
            // 
            downBox.Name = "downBox";
            downBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            downBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            downBox.SelectionChangeCommitted += buttonOption_Changed;
            // 
            // leftLabel
            // 
            leftLabel.Name = "leftLabel";
            leftLabel.Text = "Arrow left";
            leftLabel.AutoSize = true;
            leftLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // leftBox
            // 
            leftBox.Name = "leftBox";
            leftBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            leftBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            leftBox.SelectionChangeCommitted += buttonOption_Changed;
            // 
            // rightLabel
            // 
            rightLabel.Name = "rightLabel";
            rightLabel.Text = "Arrow right";
            rightLabel.AutoSize = true;
            rightLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // rightBox
            // 
            rightBox.Name = "rightBox";
            rightBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            rightBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            rightBox.SelectionChangeCommitted += buttonOption_Changed;
            // 
            // menuGroup
            // 
            menuGroup.Controls.Add(menuTable);
            menuGroup.Name = "menuGroup";
            menuGroup.Text = "Menu";
            menuGroup.Dock = System.Windows.Forms.DockStyle.Top;
            menuGroup.AutoSize = true;
            menuGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            // 
            // menuTable
            // 
            menuTable.ColumnCount = 2;
            menuTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            menuTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            menuTable.Controls.Add(menuNameLabel, 0, 0);
            menuTable.Controls.Add(nameBox, 1, 0);
            menuTable.Controls.Add(headingLabel, 0, 1);
            menuTable.Controls.Add(headingBox, 1, 1);
            menuTable.Controls.Add(backgroundLabel, 0, 2);
            menuTable.Controls.Add(backgroundBox, 1, 2);
            menuTable.Controls.Add(musicLabel, 0, 3);
            menuTable.Controls.Add(musicBox, 1, 3);
            menuTable.Controls.Add(loopLabel, 0, 4);
            menuTable.Controls.Add(loopBox, 1, 4);
            menuTable.Controls.Add(backgroundColorLabel, 0, 5);
            menuTable.Controls.Add(backgroundColorButton, 1, 5);
            menuTable.Controls.Add(textColorLabel, 0, 6);
            menuTable.Controls.Add(textColorButton, 1, 6);
            menuTable.Controls.Add(highlightColorLabel, 0, 7);
            menuTable.Controls.Add(highlightColorButton, 1, 7);
            menuTable.Controls.Add(timeoutLabel, 0, 8);
            menuTable.Controls.Add(timeoutBox, 1, 8);
            menuTable.Controls.Add(timeoutActionLabel, 0, 9);
            menuTable.Controls.Add(timeoutActionBox, 1, 9);
            menuTable.Controls.Add(topMenuLabel, 0, 10);
            menuTable.Controls.Add(topMenuCheck, 1, 10);
            menuTable.RowCount = 11;
            menuTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            menuTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            menuTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            menuTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            menuTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            menuTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            menuTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            menuTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            menuTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            menuTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            menuTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            menuTable.Name = "menuTable";
            menuTable.Dock = System.Windows.Forms.DockStyle.Top;
            menuTable.AutoSize = true;
            // 
            // menuNameLabel
            // 
            menuNameLabel.Name = "menuNameLabel";
            menuNameLabel.Text = "Name";
            menuNameLabel.AutoSize = true;
            menuNameLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // nameBox
            // 
            nameBox.Name = "nameBox";
            nameBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            nameBox.Validated += menuText_Validated;
            nameBox.KeyDown += Enter_Commits;
            // 
            // headingLabel
            // 
            headingLabel.Name = "headingLabel";
            headingLabel.Text = "Heading";
            headingLabel.AutoSize = true;
            headingLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // headingBox
            // 
            headingBox.Name = "headingBox";
            headingBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            headingBox.Validated += menuText_Validated;
            headingBox.KeyDown += Enter_Commits;
            // 
            // backgroundLabel
            // 
            backgroundLabel.Name = "backgroundLabel";
            backgroundLabel.Text = "Background";
            backgroundLabel.AutoSize = true;
            backgroundLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // backgroundBox
            // 
            backgroundBox.Name = "backgroundBox";
            backgroundBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            backgroundBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            backgroundBox.SelectionChangeCommitted += backgroundBox_SelectionChangeCommitted;
            // 
            // musicLabel
            // 
            musicLabel.Name = "musicLabel";
            musicLabel.Text = "Music";
            musicLabel.AutoSize = true;
            musicLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // musicBox
            // 
            musicBox.Name = "musicBox";
            musicBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            musicBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            musicBox.SelectionChangeCommitted += musicBox_SelectionChangeCommitted;
            // 
            // loopLabel
            // 
            loopLabel.Name = "loopLabel";
            loopLabel.Text = "Loop (s, 0 = auto)";
            loopLabel.AutoSize = true;
            loopLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // loopBox
            // 
            loopBox.Name = "loopBox";
            loopBox.Maximum = new decimal(new int[] { 600, 0, 0, 0 });
            loopBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            loopBox.ValueChanged += loopBox_ValueChanged;
            // 
            // backgroundColorLabel
            // 
            backgroundColorLabel.Name = "backgroundColorLabel";
            backgroundColorLabel.Text = "Back colour";
            backgroundColorLabel.AutoSize = true;
            backgroundColorLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // backgroundColorButton
            // 
            backgroundColorButton.Name = "backgroundColorButton";
            backgroundColorButton.Text = "";
            backgroundColorButton.AutoSize = true;
            backgroundColorButton.UseVisualStyleBackColor = false;
            backgroundColorButton.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            backgroundColorButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            backgroundColorButton.Click += colorButton_Click;
            // 
            // textColorLabel
            // 
            textColorLabel.Name = "textColorLabel";
            textColorLabel.Text = "Text colour";
            textColorLabel.AutoSize = true;
            textColorLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // textColorButton
            // 
            textColorButton.Name = "textColorButton";
            textColorButton.Text = "";
            textColorButton.AutoSize = true;
            textColorButton.UseVisualStyleBackColor = false;
            textColorButton.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            textColorButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            textColorButton.Click += colorButton_Click;
            // 
            // highlightColorLabel
            // 
            highlightColorLabel.Name = "highlightColorLabel";
            highlightColorLabel.Text = "Highlight";
            highlightColorLabel.AutoSize = true;
            highlightColorLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // highlightColorButton
            // 
            highlightColorButton.Name = "highlightColorButton";
            highlightColorButton.Text = "";
            highlightColorButton.AutoSize = true;
            highlightColorButton.UseVisualStyleBackColor = false;
            highlightColorButton.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            highlightColorButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            highlightColorButton.Click += colorButton_Click;
            // 
            // timeoutLabel
            // 
            timeoutLabel.Name = "timeoutLabel";
            timeoutLabel.Text = "Timeout (s)";
            timeoutLabel.AutoSize = true;
            timeoutLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // timeoutBox
            // 
            timeoutBox.Name = "timeoutBox";
            timeoutBox.Maximum = new decimal(new int[] { 254, 0, 0, 0 });
            timeoutBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            timeoutBox.ValueChanged += timeout_Changed;
            // 
            // timeoutActionLabel
            // 
            timeoutActionLabel.Name = "timeoutActionLabel";
            timeoutActionLabel.Text = "Then go to";
            timeoutActionLabel.AutoSize = true;
            timeoutActionLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // timeoutActionBox
            // 
            timeoutActionBox.Name = "timeoutActionBox";
            timeoutActionBox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            timeoutActionBox.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            timeoutActionBox.SelectionChangeCommitted += timeout_Changed;
            // 
            // topMenuLabel
            // 
            topMenuLabel.Name = "topMenuLabel";
            topMenuLabel.Text = "";
            topMenuLabel.AutoSize = true;
            topMenuLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            // 
            // topMenuCheck
            // 
            topMenuCheck.Name = "topMenuCheck";
            topMenuCheck.Text = "Top Menu key opens this";
            topMenuCheck.AutoSize = true;
            topMenuCheck.CheckedChanged += topMenuCheck_CheckedChanged;
            // 
            // MenuEditor
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(canvas);
            Controls.Add(canvasBar);
            Controls.Add(propertyPanel);
            Name = "MenuEditor";
            Size = new System.Drawing.Size(980, 640);
            ((System.ComponentModel.ISupportInitialize)xBox).EndInit();
            ((System.ComponentModel.ISupportInitialize)yBox).EndInit();
            ((System.ComponentModel.ISupportInitialize)widthBox).EndInit();
            ((System.ComponentModel.ISupportInitialize)heightBox).EndInit();
            ((System.ComponentModel.ISupportInitialize)loopBox).EndInit();
            ((System.ComponentModel.ISupportInitialize)timeoutBox).EndInit();
            canvasBar.ResumeLayout(false);
            canvasBar.PerformLayout();
            propertyPanel.ResumeLayout(false);
            propertyPanel.PerformLayout();
            buttonGroup.ResumeLayout(false);
            buttonGroup.PerformLayout();
            buttonTable.ResumeLayout(false);
            buttonTable.PerformLayout();
            menuGroup.ResumeLayout(false);
            menuGroup.PerformLayout();
            menuTable.ResumeLayout(false);
            menuTable.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Authoring.App.MenuCanvas canvas;
        private System.Windows.Forms.FlowLayoutPanel canvasBar;
        private System.Windows.Forms.Button addButtonButton;
        private System.Windows.Forms.Button deleteButtonButton;
        private System.Windows.Forms.CheckBox safeAreaCheck;
        private System.Windows.Forms.Panel propertyPanel;
        private System.Windows.Forms.GroupBox buttonGroup;
        private System.Windows.Forms.TableLayoutPanel buttonTable;
        private System.Windows.Forms.Label textLabel;
        private System.Windows.Forms.TextBox textBox;
        private System.Windows.Forms.Label linkLabel;
        private System.Windows.Forms.ComboBox linkBox;
        private System.Windows.Forms.Label audioLabel;
        private System.Windows.Forms.ComboBox audioBox;
        private System.Windows.Forms.Label subtitleLabel;
        private System.Windows.Forms.ComboBox subtitleBox;
        private System.Windows.Forms.Label xLabel;
        private System.Windows.Forms.NumericUpDown xBox;
        private System.Windows.Forms.Label yLabel;
        private System.Windows.Forms.NumericUpDown yBox;
        private System.Windows.Forms.Label widthLabel;
        private System.Windows.Forms.NumericUpDown widthBox;
        private System.Windows.Forms.Label heightLabel;
        private System.Windows.Forms.NumericUpDown heightBox;
        private System.Windows.Forms.Label showTextLabel;
        private System.Windows.Forms.CheckBox showTextCheck;
        private System.Windows.Forms.Label thumbnailLabel;
        private System.Windows.Forms.CheckBox thumbnailCheck;
        private System.Windows.Forms.Label defaultLabel;
        private System.Windows.Forms.CheckBox defaultCheck;
        private System.Windows.Forms.Label upLabel;
        private System.Windows.Forms.ComboBox upBox;
        private System.Windows.Forms.Label downLabel;
        private System.Windows.Forms.ComboBox downBox;
        private System.Windows.Forms.Label leftLabel;
        private System.Windows.Forms.ComboBox leftBox;
        private System.Windows.Forms.Label rightLabel;
        private System.Windows.Forms.ComboBox rightBox;
        private System.Windows.Forms.GroupBox menuGroup;
        private System.Windows.Forms.TableLayoutPanel menuTable;
        private System.Windows.Forms.Label menuNameLabel;
        private System.Windows.Forms.TextBox nameBox;
        private System.Windows.Forms.Label headingLabel;
        private System.Windows.Forms.TextBox headingBox;
        private System.Windows.Forms.Label backgroundLabel;
        private System.Windows.Forms.ComboBox backgroundBox;
        private System.Windows.Forms.Label musicLabel;
        private System.Windows.Forms.ComboBox musicBox;
        private System.Windows.Forms.Label loopLabel;
        private System.Windows.Forms.NumericUpDown loopBox;
        private System.Windows.Forms.Label backgroundColorLabel;
        private System.Windows.Forms.Button backgroundColorButton;
        private System.Windows.Forms.Label textColorLabel;
        private System.Windows.Forms.Button textColorButton;
        private System.Windows.Forms.Label highlightColorLabel;
        private System.Windows.Forms.Button highlightColorButton;
        private System.Windows.Forms.Label timeoutLabel;
        private System.Windows.Forms.NumericUpDown timeoutBox;
        private System.Windows.Forms.Label timeoutActionLabel;
        private System.Windows.Forms.ComboBox timeoutActionBox;
        private System.Windows.Forms.Label topMenuLabel;
        private System.Windows.Forms.CheckBox topMenuCheck;
    }
}
