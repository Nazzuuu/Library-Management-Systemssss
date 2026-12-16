<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ServerConnection
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Dim CustomizableEdges1 As Guna.UI2.WinForms.Suite.CustomizableEdges = New Guna.UI2.WinForms.Suite.CustomizableEdges()
        Dim CustomizableEdges2 As Guna.UI2.WinForms.Suite.CustomizableEdges = New Guna.UI2.WinForms.Suite.CustomizableEdges()
        Dim CustomizableEdges3 As Guna.UI2.WinForms.Suite.CustomizableEdges = New Guna.UI2.WinForms.Suite.CustomizableEdges()
        Dim CustomizableEdges4 As Guna.UI2.WinForms.Suite.CustomizableEdges = New Guna.UI2.WinForms.Suite.CustomizableEdges()
        Dim CustomizableEdges5 As Guna.UI2.WinForms.Suite.CustomizableEdges = New Guna.UI2.WinForms.Suite.CustomizableEdges()
        Dim CustomizableEdges6 As Guna.UI2.WinForms.Suite.CustomizableEdges = New Guna.UI2.WinForms.Suite.CustomizableEdges()
        Dim CustomizableEdges7 As Guna.UI2.WinForms.Suite.CustomizableEdges = New Guna.UI2.WinForms.Suite.CustomizableEdges()
        Dim CustomizableEdges8 As Guna.UI2.WinForms.Suite.CustomizableEdges = New Guna.UI2.WinForms.Suite.CustomizableEdges()
        lbltitle = New Label()
        lblhelp = New Label()
        Label6 = New Label()
        txtserver = New Guna.UI2.WinForms.Guna2TextBox()
        btnfind = New Button()
        lblstatus = New Label()
        btntest = New Button()
        btnconnect = New Button()
        btncancel = New Button()
        btnsetup = New Button()
        btnrequest = New Button()
        chkedit = New CheckBox()
        pnladvanced = New Panel()
        Label2 = New Label()
        txtusername = New Guna.UI2.WinForms.Guna2TextBox()
        Label3 = New Label()
        txtpassword = New Guna.UI2.WinForms.Guna2TextBox()
        PictureBox1 = New PictureBox()
        Label1 = New Label()
        txtdatabase = New Guna.UI2.WinForms.Guna2TextBox()
        CType(PictureBox1, ComponentModel.ISupportInitialize).BeginInit()
        pnladvanced.SuspendLayout()
        SuspendLayout()
        ' 
        ' lbltitle
        ' 
        lbltitle.AutoSize = True
        lbltitle.Font = New Font("Tahoma", 12.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lbltitle.ForeColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        lbltitle.Location = New Point(30, 14)
        lbltitle.Name = "lbltitle"
        lbltitle.Size = New Size(149, 19)
        lbltitle.TabIndex = 140
        lbltitle.Text = "Server Connection"
        ' 
        ' lblhelp
        ' 
        lblhelp.AutoSize = False
        lblhelp.Font = New Font("Segoe UI", 9.0F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        lblhelp.ForeColor = Color.DimGray
        lblhelp.Location = New Point(30, 42)
        lblhelp.Name = "lblhelp"
        lblhelp.Size = New Size(425, 36)
        lblhelp.TabIndex = 141
        lblhelp.Text = "Enter the IP address of the server computer, or click FIND SERVER to search for it automatically."
        ' 
        ' Label6
        ' 
        Label6.AutoSize = True
        Label6.Font = New Font("Tahoma", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        Label6.ForeColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        Label6.Location = New Point(30, 88)
        Label6.Name = "Label6"
        Label6.Size = New Size(192, 16)
        Label6.TabIndex = 119
        Label6.Text = "Server computer IP address:"
        ' 
        ' txtserver
        ' 
        txtserver.BorderColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        txtserver.BorderRadius = 6
        txtserver.CustomizableEdges = CustomizableEdges1
        txtserver.DefaultText = ""
        txtserver.DisabledState.BorderColor = Color.FromArgb(CByte(208), CByte(208), CByte(208))
        txtserver.DisabledState.FillColor = Color.FromArgb(CByte(226), CByte(226), CByte(226))
        txtserver.DisabledState.ForeColor = Color.FromArgb(CByte(138), CByte(138), CByte(138))
        txtserver.DisabledState.PlaceholderForeColor = Color.FromArgb(CByte(138), CByte(138), CByte(138))
        txtserver.FocusedState.BorderColor = Color.FromArgb(CByte(94), CByte(148), CByte(255))
        txtserver.Font = New Font("Microsoft Sans Serif", 9.0F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        txtserver.ForeColor = Color.Black
        txtserver.HoverState.BorderColor = Color.FromArgb(CByte(94), CByte(148), CByte(255))
        txtserver.Location = New Point(30, 108)
        txtserver.Margin = New Padding(3, 5, 3, 5)
        txtserver.Name = "txtserver"
        txtserver.PlaceholderText = ""
        txtserver.SelectedText = ""
        txtserver.ShadowDecoration.CustomizableEdges = CustomizableEdges2
        txtserver.Size = New Size(280, 33)
        txtserver.TabIndex = 0
        ' 
        ' btnfind
        ' 
        btnfind.BackColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        btnfind.FlatStyle = FlatStyle.Flat
        btnfind.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnfind.ForeColor = Color.White
        btnfind.Location = New Point(322, 108)
        btnfind.Name = "btnfind"
        btnfind.Size = New Size(133, 33)
        btnfind.TabIndex = 1
        btnfind.Text = "FIND SERVER"
        btnfind.UseVisualStyleBackColor = False
        ' 
        ' lblstatus
        ' 
        lblstatus.AutoSize = False
        lblstatus.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblstatus.ForeColor = Color.DimGray
        lblstatus.Location = New Point(30, 150)
        lblstatus.Name = "lblstatus"
        lblstatus.Size = New Size(425, 34)
        lblstatus.TabIndex = 142
        lblstatus.Text = "Not tested yet."
        ' 
        ' btntest
        ' 
        btntest.BackColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        btntest.FlatStyle = FlatStyle.Flat
        btntest.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btntest.ForeColor = Color.White
        btntest.Location = New Point(30, 190)
        btntest.Name = "btntest"
        btntest.Size = New Size(140, 44)
        btntest.TabIndex = 2
        btntest.Text = "TEST CONNECTION"
        btntest.UseVisualStyleBackColor = False
        ' 
        ' btnconnect
        ' 
        btnconnect.BackColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        btnconnect.FlatStyle = FlatStyle.Flat
        btnconnect.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnconnect.ForeColor = Color.White
        btnconnect.Location = New Point(180, 190)
        btnconnect.Name = "btnconnect"
        btnconnect.Size = New Size(150, 44)
        btnconnect.TabIndex = 3
        btnconnect.Text = "SAVE AND CONNECT"
        btnconnect.UseVisualStyleBackColor = False
        ' 
        ' btncancel
        ' 
        btncancel.BackColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        btncancel.FlatStyle = FlatStyle.Flat
        btncancel.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btncancel.ForeColor = Color.White
        btncancel.Location = New Point(340, 190)
        btncancel.Name = "btncancel"
        btncancel.Size = New Size(115, 44)
        btncancel.TabIndex = 4
        btncancel.Text = "CANCEL"
        btncancel.UseVisualStyleBackColor = False
        ' 
        ' btnsetup
        ' 
        btnsetup.BackColor = Color.White
        btnsetup.FlatAppearance.BorderColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        btnsetup.FlatStyle = FlatStyle.Flat
        btnsetup.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnsetup.ForeColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        btnsetup.Location = New Point(30, 244)
        btnsetup.Name = "btnsetup"
        btnsetup.Size = New Size(425, 40)
        btnsetup.TabIndex = 5
        btnsetup.Text = "SET UP THIS COMPUTER AS SERVER"
        btnsetup.UseVisualStyleBackColor = False
        ' 
        ' btnrequest
        ' 
        btnrequest.BackColor = Color.White
        btnrequest.FlatAppearance.BorderColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        btnrequest.FlatStyle = FlatStyle.Flat
        btnrequest.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnrequest.ForeColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        btnrequest.Location = New Point(30, 290)
        btnrequest.Name = "btnrequest"
        btnrequest.Size = New Size(425, 40)
        btnrequest.TabIndex = 6
        btnrequest.Text = "REQUEST TO MAKE THIS PC THE SERVER"
        btnrequest.UseVisualStyleBackColor = False
        ' 
        ' chkedit
        ' 
        chkedit.AutoSize = True
        chkedit.Font = New Font("Tahoma", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        chkedit.ForeColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        chkedit.Location = New Point(30, 340)
        chkedit.Name = "chkedit"
        chkedit.Size = New Size(262, 20)
        chkedit.TabIndex = 7
        chkedit.Text = "Advanced settings (administrator)"
        chkedit.UseVisualStyleBackColor = True
        ' 
        ' pnladvanced
        ' 
        pnladvanced.Controls.Add(PictureBox1)
        pnladvanced.Controls.Add(Label1)
        pnladvanced.Controls.Add(txtdatabase)
        pnladvanced.Controls.Add(Label3)
        pnladvanced.Controls.Add(txtpassword)
        pnladvanced.Controls.Add(Label2)
        pnladvanced.Controls.Add(txtusername)
        pnladvanced.Location = New Point(0, 368)
        pnladvanced.Name = "pnladvanced"
        pnladvanced.Size = New Size(485, 130)
        pnladvanced.TabIndex = 8
        pnladvanced.Visible = False
        ' 
        ' Label2
        ' 
        Label2.AutoSize = True
        Label2.Font = New Font("Tahoma", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        Label2.ForeColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        Label2.Location = New Point(30, 0)
        Label2.Name = "Label2"
        Label2.Size = New Size(76, 16)
        Label2.TabIndex = 127
        Label2.Text = "Username:"
        ' 
        ' txtusername
        ' 
        txtusername.BorderColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        txtusername.BorderRadius = 6
        txtusername.CustomizableEdges = CustomizableEdges3
        txtusername.DefaultText = ""
        txtusername.DisabledState.BorderColor = Color.FromArgb(CByte(208), CByte(208), CByte(208))
        txtusername.DisabledState.FillColor = Color.FromArgb(CByte(226), CByte(226), CByte(226))
        txtusername.DisabledState.ForeColor = Color.FromArgb(CByte(138), CByte(138), CByte(138))
        txtusername.DisabledState.PlaceholderForeColor = Color.FromArgb(CByte(138), CByte(138), CByte(138))
        txtusername.FocusedState.BorderColor = Color.FromArgb(CByte(94), CByte(148), CByte(255))
        txtusername.Font = New Font("Microsoft Sans Serif", 9.0F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        txtusername.ForeColor = Color.Black
        txtusername.HoverState.BorderColor = Color.FromArgb(CByte(94), CByte(148), CByte(255))
        txtusername.Location = New Point(30, 21)
        txtusername.Margin = New Padding(3, 5, 3, 5)
        txtusername.Name = "txtusername"
        txtusername.PlaceholderText = ""
        txtusername.SelectedText = ""
        txtusername.ShadowDecoration.CustomizableEdges = CustomizableEdges4
        txtusername.Size = New Size(260, 33)
        txtusername.TabIndex = 0
        ' 
        ' Label3
        ' 
        Label3.AutoSize = True
        Label3.Font = New Font("Tahoma", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        Label3.ForeColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        Label3.Location = New Point(30, 64)
        Label3.Name = "Label3"
        Label3.Size = New Size(75, 16)
        Label3.TabIndex = 128
        Label3.Text = "Password:"
        ' 
        ' txtpassword
        ' 
        txtpassword.BorderColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        txtpassword.BorderRadius = 6
        txtpassword.CustomizableEdges = CustomizableEdges5
        txtpassword.DefaultText = ""
        txtpassword.DisabledState.BorderColor = Color.FromArgb(CByte(208), CByte(208), CByte(208))
        txtpassword.DisabledState.FillColor = Color.FromArgb(CByte(226), CByte(226), CByte(226))
        txtpassword.DisabledState.ForeColor = Color.FromArgb(CByte(138), CByte(138), CByte(138))
        txtpassword.DisabledState.PlaceholderForeColor = Color.FromArgb(CByte(138), CByte(138), CByte(138))
        txtpassword.FocusedState.BorderColor = Color.FromArgb(CByte(94), CByte(148), CByte(255))
        txtpassword.Font = New Font("Microsoft Sans Serif", 9.0F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        txtpassword.ForeColor = Color.Black
        txtpassword.HoverState.BorderColor = Color.FromArgb(CByte(94), CByte(148), CByte(255))
        txtpassword.Location = New Point(30, 85)
        txtpassword.Margin = New Padding(3, 5, 3, 5)
        txtpassword.Name = "txtpassword"
        txtpassword.PlaceholderText = ""
        txtpassword.SelectedText = ""
        txtpassword.ShadowDecoration.CustomizableEdges = CustomizableEdges6
        txtpassword.Size = New Size(260, 33)
        txtpassword.TabIndex = 1
        ' 
        ' PictureBox1
        ' 
        PictureBox1.BackColor = Color.White
        PictureBox1.BackgroundImageLayout = ImageLayout.Zoom
        PictureBox1.Location = New Point(255, 92)
        PictureBox1.Name = "PictureBox1"
        PictureBox1.Size = New Size(28, 18)
        PictureBox1.SizeMode = PictureBoxSizeMode.Zoom
        PictureBox1.TabIndex = 131
        PictureBox1.TabStop = False
        ' 
        ' Label1
        ' 
        Label1.AutoSize = True
        Label1.Font = New Font("Tahoma", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        Label1.ForeColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        Label1.Location = New Point(300, 0)
        Label1.Name = "Label1"
        Label1.Size = New Size(74, 16)
        Label1.TabIndex = 130
        Label1.Text = "Database:"
        Label1.Visible = False
        ' 
        ' txtdatabase
        ' 
        txtdatabase.BorderColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        txtdatabase.BorderRadius = 6
        txtdatabase.CustomizableEdges = CustomizableEdges7
        txtdatabase.DefaultText = ""
        txtdatabase.DisabledState.BorderColor = Color.FromArgb(CByte(208), CByte(208), CByte(208))
        txtdatabase.DisabledState.FillColor = Color.FromArgb(CByte(226), CByte(226), CByte(226))
        txtdatabase.DisabledState.ForeColor = Color.FromArgb(CByte(138), CByte(138), CByte(138))
        txtdatabase.DisabledState.PlaceholderForeColor = Color.FromArgb(CByte(138), CByte(138), CByte(138))
        txtdatabase.FocusedState.BorderColor = Color.FromArgb(CByte(94), CByte(148), CByte(255))
        txtdatabase.Font = New Font("Microsoft Sans Serif", 9.0F, FontStyle.Regular, GraphicsUnit.Point, CByte(0))
        txtdatabase.ForeColor = Color.Black
        txtdatabase.HoverState.BorderColor = Color.FromArgb(CByte(94), CByte(148), CByte(255))
        txtdatabase.Location = New Point(300, 21)
        txtdatabase.Margin = New Padding(3, 5, 3, 5)
        txtdatabase.Name = "txtdatabase"
        txtdatabase.PlaceholderText = ""
        txtdatabase.SelectedText = ""
        txtdatabase.ShadowDecoration.CustomizableEdges = CustomizableEdges8
        txtdatabase.Size = New Size(155, 33)
        txtdatabase.TabIndex = 2
        txtdatabase.Visible = False
        ' 
        ' ServerConnection
        ' 
        AutoScaleDimensions = New SizeF(7.0F, 15.0F)
        AutoScaleMode = AutoScaleMode.Font
        ClientSize = New Size(485, 372)
        Controls.Add(pnladvanced)
        Controls.Add(chkedit)
        Controls.Add(btnsetup)
        Controls.Add(btnrequest)
        Controls.Add(btncancel)
        Controls.Add(btnconnect)
        Controls.Add(btntest)
        Controls.Add(lblstatus)
        Controls.Add(btnfind)
        Controls.Add(txtserver)
        Controls.Add(Label6)
        Controls.Add(lblhelp)
        Controls.Add(lbltitle)
        FormBorderStyle = FormBorderStyle.FixedDialog
        KeyPreview = True
        MaximizeBox = False
        MinimizeBox = False
        Name = "ServerConnection"
        ShowIcon = False
        StartPosition = FormStartPosition.CenterScreen
        Text = "Server Connection"
        CType(PictureBox1, ComponentModel.ISupportInitialize).EndInit()
        pnladvanced.ResumeLayout(False)
        pnladvanced.PerformLayout()
        ResumeLayout(False)
        PerformLayout()
    End Sub

    Friend WithEvents lbltitle As Label
    Friend WithEvents lblhelp As Label
    Friend WithEvents Label6 As Label
    Friend WithEvents txtserver As Guna.UI2.WinForms.Guna2TextBox
    Friend WithEvents btnfind As Button
    Friend WithEvents lblstatus As Label
    Friend WithEvents btntest As Button
    Friend WithEvents btnconnect As Button
    Friend WithEvents btncancel As Button
    Friend WithEvents btnsetup As Button
    Friend WithEvents btnrequest As Button
    Friend WithEvents chkedit As CheckBox
    Friend WithEvents pnladvanced As Panel
    Friend WithEvents Label2 As Label
    Friend WithEvents txtusername As Guna.UI2.WinForms.Guna2TextBox
    Friend WithEvents Label3 As Label
    Friend WithEvents txtpassword As Guna.UI2.WinForms.Guna2TextBox
    Friend WithEvents PictureBox1 As PictureBox
    Friend WithEvents Label1 As Label
    Friend WithEvents txtdatabase As Guna.UI2.WinForms.Guna2TextBox
End Class