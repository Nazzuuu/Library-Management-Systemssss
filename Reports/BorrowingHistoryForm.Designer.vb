<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class BorrowingHistoryForm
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
        ReportViewer1 = New Microsoft.Reporting.WinForms.ReportViewer()
        panelpager = New Panel()
        btnprev = New Button()
        lblpage = New Label()
        btnnext = New Button()
        panelpager.SuspendLayout()
        SuspendLayout()
        ' 
        ' ReportViewer1
        ' 
        ReportViewer1.Location = New Point(0, 0)
        ReportViewer1.Name = "ReportViewer"
        ReportViewer1.ServerReport.BearerToken = Nothing
        ReportViewer1.Size = New Size(396, 246)
        ReportViewer1.TabIndex = 0
        ' 
        ' panelpager
        ' 
        panelpager.Controls.Add(btnprev)
        panelpager.Controls.Add(lblpage)
        panelpager.Controls.Add(btnnext)
        panelpager.Dock = DockStyle.Bottom
        panelpager.Location = New Point(0, 319)
        panelpager.Name = "panelpager"
        panelpager.Size = New Size(800, 44)
        panelpager.TabIndex = 1
        ' 
        ' btnprev
        ' 
        btnprev.Anchor = AnchorStyles.None
        btnprev.BackColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        btnprev.Cursor = Cursors.Hand
        btnprev.FlatAppearance.BorderSize = 0
        btnprev.FlatStyle = FlatStyle.Flat
        btnprev.Font = New Font("Tahoma", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnprev.ForeColor = Color.White
        btnprev.Location = New Point(290, 7)
        btnprev.Name = "btnprev"
        btnprev.Size = New Size(40, 30)
        btnprev.TabIndex = 0
        btnprev.Text = "<"
        btnprev.UseVisualStyleBackColor = False
        ' 
        ' lblpage
        ' 
        lblpage.Anchor = AnchorStyles.None
        lblpage.Font = New Font("Tahoma", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblpage.ForeColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        lblpage.Location = New Point(340, 12)
        lblpage.Name = "lblpage"
        lblpage.Size = New Size(120, 20)
        lblpage.TabIndex = 1
        lblpage.Text = "Page 1 of 1"
        lblpage.TextAlign = ContentAlignment.MiddleCenter
        ' 
        ' btnnext
        ' 
        btnnext.Anchor = AnchorStyles.None
        btnnext.BackColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        btnnext.Cursor = Cursors.Hand
        btnnext.FlatAppearance.BorderSize = 0
        btnnext.FlatStyle = FlatStyle.Flat
        btnnext.Font = New Font("Tahoma", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnnext.ForeColor = Color.White
        btnnext.Location = New Point(470, 7)
        btnnext.Name = "btnnext"
        btnnext.Size = New Size(40, 30)
        btnnext.TabIndex = 2
        btnnext.Text = ">"
        btnnext.UseVisualStyleBackColor = False
        ' 
        ' BorrowingHistoryForm
        ' 
        AutoScaleDimensions = New SizeF(7.0F, 15.0F)
        AutoScaleMode = AutoScaleMode.Font
        ClientSize = New Size(800, 363)
        Controls.Add(panelpager)
        Name = "BorrowingHistoryForm"
        StartPosition = FormStartPosition.CenterScreen
        Text = "Borrowing History Report"
        panelpager.ResumeLayout(False)
        ResumeLayout(False)
    End Sub

    Friend WithEvents ReportViewer1 As Microsoft.Reporting.WinForms.ReportViewer
    Friend WithEvents panelpager As Panel
    Friend WithEvents btnprev As Button
    Friend WithEvents lblpage As Label
    Friend WithEvents btnnext As Button
End Class