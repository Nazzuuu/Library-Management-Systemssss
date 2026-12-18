Public Class ImportGuide

    Private ReadOnly pink As Color = Color.FromArgb(207, 58, 109)

    Private Sub ImportGuide_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        SetupGuideGrid()
        SetupNotes()
    End Sub


    Private Sub SetupGuideGrid()

        dgvColumns.Columns.Clear()
        dgvColumns.Rows.Clear()

        dgvColumns.AllowUserToAddRows = False
        dgvColumns.AllowUserToDeleteRows = False
        dgvColumns.AllowUserToResizeRows = False
        dgvColumns.AllowUserToResizeColumns = False
        dgvColumns.ReadOnly = True
        dgvColumns.RowHeadersVisible = False
        dgvColumns.MultiSelect = False
        dgvColumns.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        dgvColumns.BackgroundColor = Color.White
        dgvColumns.BorderStyle = BorderStyle.FixedSingle
        dgvColumns.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        dgvColumns.GridColor = Color.FromArgb(230, 190, 205)
        dgvColumns.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        dgvColumns.ColumnHeadersHeight = 32
        dgvColumns.RowTemplate.Height = 24

        dgvColumns.EnableHeadersVisualStyles = False
        dgvColumns.ColumnHeadersDefaultCellStyle.BackColor = pink
        dgvColumns.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        dgvColumns.ColumnHeadersDefaultCellStyle.SelectionBackColor = pink
        dgvColumns.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White
        dgvColumns.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        dgvColumns.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        dgvColumns.DefaultCellStyle.Font = New Font("Segoe UI", 9.0F)
        dgvColumns.DefaultCellStyle.BackColor = Color.White
        dgvColumns.DefaultCellStyle.ForeColor = Color.Black
        dgvColumns.DefaultCellStyle.SelectionBackColor = Color.White
        dgvColumns.DefaultCellStyle.SelectionForeColor = Color.Black
        dgvColumns.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
        dgvColumns.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(252, 238, 244)
        dgvColumns.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(252, 238, 244)
        dgvColumns.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.Black

        dgvColumns.Columns.Add("colNo", "#")
        dgvColumns.Columns.Add("colName", "COLUMN NAME")
        dgvColumns.Columns.Add("colReq", "REQUIRED FOR")
        dgvColumns.Columns.Add("colEx", "EXAMPLE")

        dgvColumns.Columns("colNo").Width = 40
        dgvColumns.Columns("colName").Width = 130
        dgvColumns.Columns("colReq").Width = 230
        dgvColumns.Columns("colEx").AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill

        For Each col As DataGridViewColumn In dgvColumns.Columns
            col.SortMode = DataGridViewColumnSortMode.NotSortable
        Next

        dgvColumns.Columns("colName").DefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        dgvColumns.Columns("colName").DefaultCellStyle.ForeColor = pink

        dgvColumns.Rows.Add("1", "Borrower", "Required", "Student or Teacher")
        dgvColumns.Rows.Add("2", "FirstName", "Required", "Juan")
        dgvColumns.Rows.Add("3", "LastName", "Required", "Dela Cruz")
        dgvColumns.Rows.Add("4", "MiddleName", "Optional (1 letter, or N/A)", "A")
        dgvColumns.Rows.Add("5", "LRN", "Students only (12 digits)", "112233445566")
        dgvColumns.Rows.Add("6", "EmployeeNo", "Teachers only (8 digits)", "12345678")
        dgvColumns.Rows.Add("7", "ContactNumber", "Required (11 digits, starts with 09)", "09123456789")
        dgvColumns.Rows.Add("8", "Department", "Required", "Senior High School")
        dgvColumns.Rows.Add("9", "Grade", "Students only", "11")
        dgvColumns.Rows.Add("10", "Section", "Students only", "Apple")
        dgvColumns.Rows.Add("11", "Strand", "Senior High School students only", "STEM")

        dgvColumns.ClearSelection()
        dgvColumns.CurrentCell = Nothing

    End Sub

    Private Sub SetupNotes()
        lblNotes.Text =
            "•  Only .xlsx or .csv files are supported." & vbCrLf &
            "•  The first row must contain the column headers exactly as shown above (Row 1 = headers, data starts on Row 2)." & vbCrLf &
            "•  Set the LRN, EmployeeNo and ContactNumber columns to Text format, so the numbers do not turn into 1.36875E+11 or lose the leading 0." & vbCrLf &
            "•  Rows with an LRN, Employee No., Contact Number or Full Name that already exists in the system are flagged as duplicates before importing."
    End Sub

    Private Sub dgvColumns_SelectionChanged(sender As Object, e As EventArgs) Handles dgvColumns.SelectionChanged
        dgvColumns.ClearSelection()
    End Sub

    Private Sub btnContinue_MouseHover(sender As Object, e As EventArgs) Handles btnContinue.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub btnContinue_MouseLeave(sender As Object, e As EventArgs) Handles btnContinue.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub btnCancel_MouseHover(sender As Object, e As EventArgs) Handles btnCancel.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub btnCancel_MouseLeave(sender As Object, e As EventArgs) Handles btnCancel.MouseLeave
        Cursor = Cursors.Default
    End Sub

End Class