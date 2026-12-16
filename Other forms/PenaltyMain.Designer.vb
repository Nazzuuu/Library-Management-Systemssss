<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class PenaltyMain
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
        TabControl1 = New TabControl()
        tpStudent = New TabPage()
        tpTeacher = New TabPage()
        TabControl1.SuspendLayout()
        SuspendLayout()
        '
        ' TabControl1
        '
        TabControl1.Controls.Add(tpStudent)
        TabControl1.Controls.Add(tpTeacher)
        TabControl1.DrawMode = TabDrawMode.OwnerDrawFixed
        TabControl1.ItemSize = New Size(220, 34)
        TabControl1.Location = New Point(12, 6)
        TabControl1.Name = "TabControl1"
        TabControl1.SelectedIndex = 0
        TabControl1.Size = New Size(1346, 626)
        TabControl1.SizeMode = TabSizeMode.Fixed
        TabControl1.TabIndex = 0
        '
        ' tpStudent
        '
        tpStudent.BackColor = SystemColors.Control
        tpStudent.Location = New Point(4, 38)
        tpStudent.Name = "tpStudent"
        tpStudent.Size = New Size(1338, 584)
        tpStudent.TabIndex = 0
        tpStudent.Text = "Penalty - Student"
        '
        ' tpTeacher
        '
        tpTeacher.BackColor = SystemColors.Control
        tpTeacher.Location = New Point(4, 38)
        tpTeacher.Name = "tpTeacher"
        tpTeacher.Size = New Size(1338, 584)
        tpTeacher.TabIndex = 1
        tpTeacher.Text = "Penalty - Teacher"
        '
        ' PenaltyMain
        '
        AutoScaleDimensions = New SizeF(7.0F, 15.0F)
        AutoScaleMode = AutoScaleMode.Font
        ClientSize = New Size(1370, 640)
        Controls.Add(TabControl1)
        FormBorderStyle = FormBorderStyle.None
        MaximizeBox = False
        MinimizeBox = False
        Name = "PenaltyMain"
        ShowIcon = False
        StartPosition = FormStartPosition.CenterScreen
        Text = "PenaltyMain"
        TabControl1.ResumeLayout(False)
        ResumeLayout(False)
    End Sub

    Friend WithEvents TabControl1 As TabControl
    Friend WithEvents tpStudent As TabPage
    Friend WithEvents tpTeacher As TabPage
End Class