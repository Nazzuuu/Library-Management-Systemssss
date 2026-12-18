<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class BorrowingLimit
    Inherits System.Windows.Forms.Form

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

    Private components As System.ComponentModel.IContainer

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.pnlHeader = New System.Windows.Forms.Panel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.pnlCard = New System.Windows.Forms.Panel()
        Me.lblNote = New System.Windows.Forms.Label()
        Me.btnClose = New System.Windows.Forms.Button()
        Me.btnDefault = New System.Windows.Forms.Button()
        Me.btnSave = New System.Windows.Forms.Button()
        Me.nudTeacher = New System.Windows.Forms.NumericUpDown()
        Me.lblTeacher = New System.Windows.Forms.Label()
        Me.nudStudent = New System.Windows.Forms.NumericUpDown()
        Me.lblStudent = New System.Windows.Forms.Label()
        Me.pnlHeader.SuspendLayout()
        Me.pnlCard.SuspendLayout()
        CType(Me.nudTeacher, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudStudent, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pnlHeader
        '
        Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(CType(CType(207, Byte), Integer), CType(CType(58, Byte), Integer), CType(CType(109, Byte), Integer))
        Me.pnlHeader.Controls.Add(Me.lblTitle)
        Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
        Me.pnlHeader.Name = "pnlHeader"
        Me.pnlHeader.Size = New System.Drawing.Size(460, 60)
        Me.pnlHeader.TabIndex = 0
        '
        'lblTitle
        '
        Me.lblTitle.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblTitle.Font = New System.Drawing.Font("Georgia", 14.0!, System.Drawing.FontStyle.Bold)
        Me.lblTitle.ForeColor = System.Drawing.Color.White
        Me.lblTitle.Location = New System.Drawing.Point(0, 0)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Size = New System.Drawing.Size(460, 60)
        Me.lblTitle.TabIndex = 0
        Me.lblTitle.Text = "BORROWING LIMIT MAINTENANCE"
        Me.lblTitle.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        '
        'pnlCard
        '
        Me.pnlCard.BackColor = System.Drawing.Color.White
        Me.pnlCard.Controls.Add(Me.lblNote)
        Me.pnlCard.Controls.Add(Me.btnClose)
        Me.pnlCard.Controls.Add(Me.btnDefault)
        Me.pnlCard.Controls.Add(Me.btnSave)
        Me.pnlCard.Controls.Add(Me.nudTeacher)
        Me.pnlCard.Controls.Add(Me.lblTeacher)
        Me.pnlCard.Controls.Add(Me.nudStudent)
        Me.pnlCard.Controls.Add(Me.lblStudent)
        Me.pnlCard.Location = New System.Drawing.Point(25, 80)
        Me.pnlCard.Name = "pnlCard"
        Me.pnlCard.Size = New System.Drawing.Size(410, 250)
        Me.pnlCard.TabIndex = 1
        '
        'lblNote
        '
        Me.lblNote.Font = New System.Drawing.Font("Segoe UI", 8.25!, System.Drawing.FontStyle.Italic)
        Me.lblNote.ForeColor = System.Drawing.Color.FromArgb(CType(CType(207, Byte), Integer), CType(CType(58, Byte), Integer), CType(CType(109, Byte), Integer))
        Me.lblNote.Location = New System.Drawing.Point(20, 135)
        Me.lblNote.Name = "lblNote"
        Me.lblNote.Size = New System.Drawing.Size(370, 32)
        Me.lblNote.TabIndex = 7
        Me.lblNote.Text = "Note: Maximum number of books a borrower can borrow at the same time."
        '
        'btnClose
        '
        Me.btnClose.BackColor = System.Drawing.Color.White
        Me.btnClose.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnClose.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(207, Byte), Integer), CType(CType(58, Byte), Integer), CType(CType(109, Byte), Integer))
        Me.btnClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnClose.Font = New System.Drawing.Font("Segoe UI", 9.0!, System.Drawing.FontStyle.Bold)
        Me.btnClose.ForeColor = System.Drawing.Color.FromArgb(CType(CType(207, Byte), Integer), CType(CType(58, Byte), Integer), CType(CType(109, Byte), Integer))
        Me.btnClose.Location = New System.Drawing.Point(280, 185)
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Size = New System.Drawing.Size(110, 38)
        Me.btnClose.TabIndex = 6
        Me.btnClose.Text = "Close"
        Me.btnClose.UseVisualStyleBackColor = False
        '
        'btnDefault
        '
        Me.btnDefault.BackColor = System.Drawing.Color.White
        Me.btnDefault.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnDefault.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(207, Byte), Integer), CType(CType(58, Byte), Integer), CType(CType(109, Byte), Integer))
        Me.btnDefault.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnDefault.Font = New System.Drawing.Font("Segoe UI", 9.0!, System.Drawing.FontStyle.Bold)
        Me.btnDefault.ForeColor = System.Drawing.Color.FromArgb(CType(CType(207, Byte), Integer), CType(CType(58, Byte), Integer), CType(CType(109, Byte), Integer))
        Me.btnDefault.Location = New System.Drawing.Point(150, 185)
        Me.btnDefault.Name = "btnDefault"
        Me.btnDefault.Size = New System.Drawing.Size(110, 38)
        Me.btnDefault.TabIndex = 5
        Me.btnDefault.Text = "Default"
        Me.btnDefault.UseVisualStyleBackColor = False
        '
        'btnSave
        '
        Me.btnSave.BackColor = System.Drawing.Color.FromArgb(CType(CType(207, Byte), Integer), CType(CType(58, Byte), Integer), CType(CType(109, Byte), Integer))
        Me.btnSave.Cursor = System.Windows.Forms.Cursors.Hand
        Me.btnSave.FlatAppearance.BorderSize = 0
        Me.btnSave.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnSave.Font = New System.Drawing.Font("Segoe UI", 9.0!, System.Drawing.FontStyle.Bold)
        Me.btnSave.ForeColor = System.Drawing.Color.White
        Me.btnSave.Location = New System.Drawing.Point(20, 185)
        Me.btnSave.Name = "btnSave"
        Me.btnSave.Size = New System.Drawing.Size(110, 38)
        Me.btnSave.TabIndex = 4
        Me.btnSave.Text = "Save"
        Me.btnSave.UseVisualStyleBackColor = False
        '
        'nudTeacher
        '
        Me.nudTeacher.Font = New System.Drawing.Font("Segoe UI", 12.0!)
        Me.nudTeacher.Location = New System.Drawing.Point(220, 82)
        Me.nudTeacher.Maximum = New Decimal(New Integer() {50, 0, 0, 0})
        Me.nudTeacher.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudTeacher.Name = "nudTeacher"
        Me.nudTeacher.Size = New System.Drawing.Size(170, 29)
        Me.nudTeacher.TabIndex = 3
        Me.nudTeacher.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        Me.nudTeacher.Value = New Decimal(New Integer() {5, 0, 0, 0})
        '
        'lblTeacher
        '
        Me.lblTeacher.AutoSize = True
        Me.lblTeacher.Font = New System.Drawing.Font("Segoe UI", 9.0!, System.Drawing.FontStyle.Bold)
        Me.lblTeacher.ForeColor = System.Drawing.Color.FromArgb(CType(CType(207, Byte), Integer), CType(CType(58, Byte), Integer), CType(CType(109, Byte), Integer))
        Me.lblTeacher.Location = New System.Drawing.Point(217, 60)
        Me.lblTeacher.Name = "lblTeacher"
        Me.lblTeacher.Size = New System.Drawing.Size(108, 15)
        Me.lblTeacher.TabIndex = 2
        Me.lblTeacher.Text = "Teacher Max Books:"
        '
        'nudStudent
        '
        Me.nudStudent.Font = New System.Drawing.Font("Segoe UI", 12.0!)
        Me.nudStudent.Location = New System.Drawing.Point(20, 82)
        Me.nudStudent.Maximum = New Decimal(New Integer() {50, 0, 0, 0})
        Me.nudStudent.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudStudent.Name = "nudStudent"
        Me.nudStudent.Size = New System.Drawing.Size(170, 29)
        Me.nudStudent.TabIndex = 1
        Me.nudStudent.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        Me.nudStudent.Value = New Decimal(New Integer() {3, 0, 0, 0})
        '
        'lblStudent
        '
        Me.lblStudent.AutoSize = True
        Me.lblStudent.Font = New System.Drawing.Font("Segoe UI", 9.0!, System.Drawing.FontStyle.Bold)
        Me.lblStudent.ForeColor = System.Drawing.Color.FromArgb(CType(CType(207, Byte), Integer), CType(CType(58, Byte), Integer), CType(CType(109, Byte), Integer))
        Me.lblStudent.Location = New System.Drawing.Point(17, 60)
        Me.lblStudent.Name = "lblStudent"
        Me.lblStudent.Size = New System.Drawing.Size(107, 15)
        Me.lblStudent.TabIndex = 0
        Me.lblStudent.Text = "Student Max Books:"
        '
        'BorrowingLimit
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(240, Byte), Integer), CType(CType(240, Byte), Integer), CType(CType(240, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(460, 355)
        Me.Controls.Add(Me.pnlCard)
        Me.Controls.Add(Me.pnlHeader)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "BorrowingLimit"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "Borrowing Limit Maintenance"
        Me.pnlHeader.ResumeLayout(False)
        Me.pnlCard.ResumeLayout(False)
        Me.pnlCard.PerformLayout()
        CType(Me.nudTeacher, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudStudent, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pnlHeader As Panel
    Friend WithEvents lblTitle As Label
    Friend WithEvents pnlCard As Panel
    Friend WithEvents lblStudent As Label
    Friend WithEvents nudStudent As NumericUpDown
    Friend WithEvents lblTeacher As Label
    Friend WithEvents nudTeacher As NumericUpDown
    Friend WithEvents btnSave As Button
    Friend WithEvents btnDefault As Button
    Friend WithEvents btnClose As Button
    Friend WithEvents lblNote As Label
End Class