Public Class PenaltyMain

    Private _student As PenaltyStudents
    Private _teacher As PenaltyTeacher
    Private ReadOnly PinkColor As Color = Color.FromArgb(207, 58, 109)

    Private Sub PenaltyMain_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        _student = New PenaltyStudents()
        _teacher = New PenaltyTeacher()

        EmbedForm(_student, tpStudent)
        EmbedForm(_teacher, tpTeacher)

        TabControl1.SelectedIndex = 0
    End Sub

    Private Sub EmbedForm(f As Form, host As TabPage)
        f.TopLevel = False
        f.FormBorderStyle = FormBorderStyle.None
        f.Dock = DockStyle.Fill
        host.Controls.Add(f)
        f.Show()
    End Sub

    Public Sub RefreshAll()
        If _student IsNot Nothing Then _student.RefreshPenaltyData()
        If _teacher IsNot Nothing Then _teacher.RefreshPenaltyData()
    End Sub

    Private Sub TabControl1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles TabControl1.SelectedIndexChanged
        If TabControl1.SelectedTab Is tpStudent Then
            If _student IsNot Nothing Then _student.RefreshPenaltyData()
        ElseIf TabControl1.SelectedTab Is tpTeacher Then
            If _teacher IsNot Nothing Then _teacher.RefreshPenaltyData()
        End If
    End Sub

    Private Sub TabControl1_DrawItem(sender As Object, e As DrawItemEventArgs) Handles TabControl1.DrawItem
        Dim tc As TabControl = DirectCast(sender, TabControl)
        Dim rect As Rectangle = tc.GetTabRect(e.Index)
        Dim isSelected As Boolean = (e.Index = tc.SelectedIndex)

        Dim backColor As Color = If(isSelected, PinkColor, Color.FromArgb(240, 240, 240))
        Dim foreColor As Color = If(isSelected, Color.White, PinkColor)

        Using b As New SolidBrush(backColor)
            e.Graphics.FillRectangle(b, rect)
        End Using

        Using p As New Pen(PinkColor)
            e.Graphics.DrawRectangle(p, rect.X, rect.Y, rect.Width - 1, rect.Height - 1)
        End Using

        TextRenderer.DrawText(
            e.Graphics,
            tc.TabPages(e.Index).Text,
            New Font("Tahoma", 11.25F, FontStyle.Bold),
            rect,
            foreColor,
            TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter
        )
    End Sub

End Class