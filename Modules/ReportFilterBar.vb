Imports MySql.Data.MySqlClient

Public Class ReportFilterBar
    Inherits Panel

    Public Event FiltersChanged As EventHandler

    Private ReadOnly cboBorrower As New ComboBox()
    Private ReadOnly txtSearch As New TextBox()
    Private ReadOnly chkDate As New CheckBox()
    Private ReadOnly dtpFrom As New DateTimePicker()
    Private ReadOnly dtpTo As New DateTimePicker()
    Private ReadOnly btnClear As New Button()
    Private ReadOnly delayTimer As New System.Windows.Forms.Timer() With {.Interval = 400}

    Public Sub New()
        Me.Dock = DockStyle.Top
        Me.Height = 96
        Me.BackColor = Color.FromArgb(207, 58, 109)
        Me.Font = New Font("Tahoma", 10.0F)
        Me.ForeColor = Color.White

        AddLabel("BORROWER:", 16, 16)
        cboBorrower.DropDownStyle = ComboBoxStyle.DropDownList
        cboBorrower.Items.AddRange(New Object() {"All", "Teacher", "Student"})
        cboBorrower.SelectedIndex = 0
        cboBorrower.SetBounds(125, 12, 140, 28)

        AddLabel("SEARCH:", 290, 16)
        txtSearch.SetBounds(370, 12, 500, 28)

        chkDate.Text = "FILTER BY DATE"
        chkDate.AutoSize = True
        chkDate.Location = New Point(16, 56)

        AddLabel("From:", 180, 57)
        dtpFrom.Format = DateTimePickerFormat.Short
        dtpFrom.SetBounds(230, 53, 140, 28)
        dtpFrom.Enabled = False

        AddLabel("To:", 390, 57)
        dtpTo.Format = DateTimePickerFormat.Short
        dtpTo.SetBounds(425, 53, 140, 28)
        dtpTo.Enabled = False

        btnClear.Text = "CLEAR"
        btnClear.SetBounds(590, 51, 100, 32)
        btnClear.BackColor = Color.White
        btnClear.ForeColor = Color.FromArgb(207, 58, 109)
        btnClear.FlatStyle = FlatStyle.Flat

        Me.Controls.AddRange(New Control() {cboBorrower, txtSearch, chkDate, dtpFrom, dtpTo, btnClear})

        AddHandler cboBorrower.SelectedIndexChanged, AddressOf InputChanged
        AddHandler txtSearch.TextChanged, AddressOf InputChanged
        AddHandler chkDate.CheckedChanged, AddressOf InputChanged
        AddHandler dtpFrom.ValueChanged, AddressOf InputChanged
        AddHandler dtpTo.ValueChanged, AddressOf InputChanged
        AddHandler btnClear.Click, AddressOf ClearFilters
        AddHandler delayTimer.Tick, AddressOf DelayElapsed
    End Sub

    Private Sub AddLabel(text As String, x As Integer, y As Integer)
        Me.Controls.Add(New Label() With {.Text = text, .AutoSize = True, .Location = New Point(x, y)})
    End Sub

    Private Sub InputChanged(sender As Object, e As EventArgs)
        dtpFrom.Enabled = chkDate.Checked
        dtpTo.Enabled = chkDate.Checked
        Restart()
    End Sub

    Private Sub ClearFilters(sender As Object, e As EventArgs)
        cboBorrower.SelectedIndex = 0
        txtSearch.Clear()
        chkDate.Checked = False
        dtpFrom.Value = Date.Today
        dtpTo.Value = Date.Today
    End Sub

    Public Sub Restart()
        delayTimer.Stop()
        delayTimer.Start()
    End Sub

    Private Sub DelayElapsed(sender As Object, e As EventArgs)
        delayTimer.Stop()
        RaiseEvent FiltersChanged(Me, EventArgs.Empty)
    End Sub

    Public Shared Function ParseDate(column As String) As String
        Return "COALESCE(STR_TO_DATE(" & column & ", '%m/%d/%Y'), STR_TO_DATE(" & column & ", '%Y-%m-%d'))"
    End Function

    Public Shared Function Conditions(borrowerColumn As String, searchColumns As String, dateExpression As String) As String
        Return "(@Borrower = 'All' OR TRIM(" & borrowerColumn & ") = @Borrower) " &
               "AND CONCAT_WS(' ', " & searchColumns & ") LIKE @Search " &
               "AND (@UseDate = 0 OR " & dateExpression & " BETWEEN @From AND @To) "
    End Function

    Public Sub AddParameters(cmd As MySqlCommand)
        Dim search As String = txtSearch.Text.Trim().Replace("\", "\\").Replace("%", "\%").Replace("_", "\_")
        Dim fromDate As Date = dtpFrom.Value.Date
        Dim toDate As Date = dtpTo.Value.Date

        If fromDate > toDate Then
            fromDate = dtpTo.Value.Date
            toDate = dtpFrom.Value.Date
        End If

        cmd.Parameters.AddWithValue("@Borrower", cboBorrower.SelectedItem.ToString())
        cmd.Parameters.AddWithValue("@Search", "%" & search & "%")
        cmd.Parameters.AddWithValue("@UseDate", If(chkDate.Checked, 1, 0))
        cmd.Parameters.AddWithValue("@From", fromDate.ToString("yyyy-MM-dd"))
        cmd.Parameters.AddWithValue("@To", toDate.ToString("yyyy-MM-dd"))
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then delayTimer.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class