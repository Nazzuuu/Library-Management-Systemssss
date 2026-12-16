Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Drawing

Public Class Penalty_Management


    Dim selectrow As Integer

    Private pager As GridPager

    Private Function IsPenaltyTypeExist(
    ByVal penaltyType As String,
    Optional ByVal excludeId As Integer = 0
) As Boolean

        Dim borrowerType As String = GetSelectedBorrowerType()
        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)

        Dim query As String =
        "SELECT COUNT(*) FROM `penalty_management_tbl` " &
        "WHERE `PenaltyType` = @type " &
        "AND `BorrowerType` = @borrower " &
        "AND `ID` <> @id"

        Dim count As Integer = 0

        Try
            con.Open()

            Using cmd As New MySqlCommand(query, con)

                cmd.Parameters.AddWithValue("@type", penaltyType)
                cmd.Parameters.AddWithValue("@borrower", borrowerType)
                cmd.Parameters.AddWithValue("@id", excludeId)

                count = Convert.ToInt32(cmd.ExecuteScalar())

            End Using

        Catch ex As Exception

            MessageBox.Show(ex.Message, "Database Error")

        Finally
            If con.State = ConnectionState.Open Then con.Close()
        End Try

        Return count > 0

    End Function

    Private Function IsValidAmount(ByVal amountText As String) As Boolean
        Dim amount As Decimal
        If Not Decimal.TryParse(amountText, amount) Then
            Return False
        End If
        Return amount > 0
    End Function

    Private Sub Penalty_Management_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        DisablePaste_AllTextBoxes()
        TopMost = True
        Me.Refresh()

        refreshPenaltyManagement()
        UpdateOverdueControls()
        pager = New GridPager(DataGridView1, 10)

        RemoveHandler GlobalVarsModule.DatabaseUpdated, AddressOf OnDatabaseUpdated
        AddHandler GlobalVarsModule.DatabaseUpdated, AddressOf OnDatabaseUpdated
    End Sub

    Public Sub refreshPenaltyManagement()

        Dim borrowerType As String = GetSelectedBorrowerType()

        Dim query As String =
    "SELECT ID, PenaltyType, Amount, Nodays, PeriodFee " &
    "FROM penalty_management_tbl " &
    "WHERE BorrowerType = '" & borrowerType & "'"

        GlobalVarsModule.AutoRefreshGrid(DataGridView1, query, 2000)

        SetupGridStyle()

    End Sub

    Private Async Sub OnDatabaseUpdated()

        Dim borrowerType As String = GetSelectedBorrowerType()

        Dim query As String =
    "SELECT ID, PenaltyType, Amount, Nodays, PeriodFee " &
    "FROM penalty_management_tbl " &
    "WHERE BorrowerType = '" & borrowerType & "'"

        Await GlobalVarsModule.LoadToGridAsync(DataGridView1, query)

        SetupGridStyle()

    End Sub

    Private Sub SetupGridStyle()


        If DataGridView1 Is Nothing OrElse DataGridView1.Columns.Count = 0 Then Return

        If DataGridView1.Columns.Contains("ID") Then
            DataGridView1.Columns("ID").Visible = False
        End If

        If DataGridView1.Columns.Contains("Nodays") Then
            DataGridView1.Columns("Nodays").Visible = False
        End If

        If DataGridView1.Columns.Contains("PeriodFee") Then
            DataGridView1.Columns("PeriodFee").Visible = False
        End If

        DataGridView1.ClearSelection()
        DataGridView1.CurrentCell = Nothing

        DataGridView1.EnableHeadersVisualStyles = False
        DataGridView1.ColumnHeadersDefaultCellStyle.BackColor =
            Color.FromArgb(207, 58, 109)
        DataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White

    End Sub


    Private Sub DataGridView1_DataBindingComplete(sender As Object, e As DataGridViewBindingCompleteEventArgs) Handles DataGridView1.DataBindingComplete

        SetupGridStyle()

    End Sub


    Private Sub Penalty_Management_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown

        DataGridView1.ClearSelection()

    End Sub

    Private Sub Penalty_Management_FormClosed(sender As Object, e As FormClosedEventArgs) Handles Me.FormClosed

        Dim activeMain As MainForm = GlobalVarsModule.ActiveMainForm
        If activeMain Is Nothing OrElse activeMain.IsDisposed Then
            activeMain = New MainForm()
            GlobalVarsModule.ActiveMainForm = activeMain
            activeMain.Show()
        End If

        activeMain.MaintenanceToolStripMenuItem.ShowDropDown()
        activeMain.MaintenanceToolStripMenuItem.ForeColor = Color.Gray
        txtamount.Text = ""
        cbpenaltytype.SelectedIndex = -1


    End Sub

    Private Sub txtsearch_TextChanged(sender As Object, e As EventArgs) Handles txtsearch.TextChanged

        HandleAutoRefreshPause(DataGridView1, txtsearch)

        Dim dt As DataTable = DirectCast(DataGridView1.DataSource, DataTable)
        If dt IsNot Nothing Then
            If txtsearch.Text.Trim() <> "" Then
                Dim filter As String = String.Format("PenaltyType LIKE '*{0}*'", txtsearch.Text.Trim())
                dt.DefaultView.RowFilter = filter
            Else
                dt.DefaultView.RowFilter = ""
            End If
        End If

    End Sub

    Private Sub txtsearch_KeyDown(sender As Object, e As KeyEventArgs) Handles txtsearch.KeyDown
        If e.Control AndAlso (e.KeyCode = Keys.V Or e.KeyCode = Keys.C Or e.KeyCode = Keys.X) Then
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub txtamount_KeyDown(sender As Object, e As KeyEventArgs) Handles txtamount.KeyDown
        If e.Control AndAlso (e.KeyCode = Keys.V Or e.KeyCode = Keys.C Or e.KeyCode = Keys.X) Then
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub txtamount_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtamount.KeyPress
        If Not Char.IsDigit(e.KeyChar) And Not Char.IsControl(e.KeyChar) And Not e.KeyChar = "." Then
            e.Handled = True
        End If

    End Sub


    Private Sub Penalty_Management_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown

        If e.KeyCode = Keys.Escape Then
            Me.Close()
        End If

    End Sub

    Private Sub radionstudent_CheckedChanged(sender As Object, e As EventArgs) Handles radiostudent.CheckedChanged

        If radiostudent.Checked Then
            clearlahat()
            refreshPenaltyManagement()
        End If

    End Sub

    Private Sub rbTeacher_CheckedChanged(sender As Object, e As EventArgs) Handles rbTeacher.CheckedChanged

        If rbTeacher.Checked Then
            clearlahat()
            refreshPenaltyManagement()
        End If

    End Sub

    Private Function GetSelectedBorrowerType() As String

        If rbTeacher.Checked Then
            Return "Teacher"
        Else
            Return "Student"
        End If

    End Function

    Public Sub clearlahat()

        txtamount.Text = ""
        cbpenaltytype.SelectedIndex = -1

        numofdays.Value = 0
        periodfee.Value = 0

        UpdateOverdueControls()

        DataGridView1.ClearSelection()
        selectrow = 0

    End Sub

    Private Sub btnadd_Click(sender As Object, e As EventArgs) Handles btnadd.Click

        If String.IsNullOrWhiteSpace(cbpenaltytype.Text) OrElse
           String.IsNullOrWhiteSpace(txtamount.Text) Then
            MessageBox.Show("Please fill out all fields.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If Not IsValidAmount(txtamount.Text) Then
            MessageBox.Show("Amount must be a positive number (greater than zero).", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If


        Dim amountValue As Decimal
        If Decimal.TryParse(txtamount.Text, amountValue) Then
            If amountValue < 1D Then
                MessageBox.Show("Amount must be 1.0 or greater.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
        Else

            MessageBox.Show("Invalid amount format. Please enter a valid number.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If


        Dim penaltyType = cbpenaltytype.Text

        Dim amount = Decimal.Parse(txtamount.Text)
        Dim daysValue As Integer
        Dim feeValue As Decimal

        GetOverdueValues(daysValue, feeValue)

        If penaltyType.Trim().Equals("Overdue", StringComparison.OrdinalIgnoreCase) Then

            If daysValue <= 0 OrElse feeValue <= 0D Then
                MessageBox.Show(
            "Please enter a valid number of days and period fee for Overdue.",
            "Input Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning
        )
                Return
            End If

        End If

        If Not IsPenaltyAmountValid(penaltyType, amount) Then
            Return
        End If

        If IsPenaltyTypeExist(penaltyType) Then
            MessageBox.Show("Penalty Type '" & penaltyType & "' already exists. Penalty types must be unique.", "Redundancy Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim newID As Integer = 0

        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim borrowerType As String = GetSelectedBorrowerType()

        Dim com =
    "INSERT INTO penalty_management_tbl " &
    "(PenaltyType, Amount, BorrowerType, Nodays, PeriodFee) " &
    "VALUES (@type, @amount, @borrower, @days, @fee); " &
    "SELECT LAST_INSERT_ID();"

        Dim cmd As New MySqlCommand(com, con)

        cmd.Parameters.AddWithValue("@type", penaltyType)
        cmd.Parameters.AddWithValue("@amount", amount)
        cmd.Parameters.AddWithValue("@borrower", borrowerType)
        cmd.Parameters.AddWithValue("@days", daysValue)
        cmd.Parameters.AddWithValue("@fee", feeValue)

        Try
            con.Open()
            newID = Convert.ToInt32(cmd.ExecuteScalar())

            GlobalVarsModule.LogAudit(
            actionType:="ADD",
            formName:="PENALTY MANAGEMENT",
            description:=$"Added new penalty: {penaltyType}",
            recordID:=newID.ToString()
        )

            For Each form In Application.OpenForms
                If TypeOf form Is AuditTrail Then
                    DirectCast(form, AuditTrail).refreshaudit()
                End If
            Next

            MessageBox.Show(borrowerType & " penalty added successfully!",
                "Success",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)
            Penalty_Management_Load(sender, e)
            clearlahat()
        Catch ex As Exception
            MessageBox.Show("Error adding penalty: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            If con.State = ConnectionState.Open Then con.Close()
        End Try

    End Sub

    Private Sub btnedit_Click(sender As Object, e As EventArgs) Handles btnedit.Click

        If selectrow = 0 Then
            MessageBox.Show("Please select a record to edit.", "Selection Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If String.IsNullOrWhiteSpace(cbpenaltytype.Text) OrElse
       String.IsNullOrWhiteSpace(txtamount.Text) Then

            MessageBox.Show("Please fill out all required fields.",
                        "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If Not IsValidAmount(txtamount.Text) Then
            MessageBox.Show("Amount must be a positive number.",
                        "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim amount As Decimal

        If Not Decimal.TryParse(txtamount.Text, amount) OrElse amount < 1D Then
            MessageBox.Show("Amount must be 1.0 or greater.",
                        "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim penaltyType As String = cbpenaltytype.Text.Trim()
        Dim daysValue As Integer
        Dim feeValue As Decimal

        GetOverdueValues(daysValue, feeValue)

        If penaltyType.Equals("Overdue", StringComparison.OrdinalIgnoreCase) Then
            If daysValue <= 0 OrElse feeValue <= 0D Then
                MessageBox.Show("Please enter a valid number of days and period fee for Overdue.",
                            "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
        End If

        If Not IsPenaltyAmountValid(penaltyType, amount) Then
            Return
        End If

        If IsPenaltyTypeExist(penaltyType, selectrow) Then
            MessageBox.Show("This penalty type already exists.",
                        "Redundancy Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim oldRow As DataGridViewRow =
        DataGridView1.Rows.Cast(Of DataGridViewRow)().
        Where(Function(r) Not r.IsNewRow AndAlso
        Convert.ToInt32(r.Cells("ID").Value) = selectrow).
        FirstOrDefault()

        If oldRow Is Nothing Then
            MessageBox.Show("Selected record could not be found.",
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim oldPenaltyType As String = oldRow.Cells("PenaltyType").Value.ToString()
        Dim oldAmount As Decimal = Convert.ToDecimal(oldRow.Cells("Amount").Value)
        Dim oldDays As Integer = Convert.ToInt32(oldRow.Cells("Nodays").Value)
        Dim oldFee As Decimal = Convert.ToDecimal(oldRow.Cells("PeriodFee").Value)

        If oldPenaltyType.Equals(penaltyType) AndAlso
       oldAmount = amount AndAlso
       oldDays = daysValue AndAlso
       oldFee = feeValue Then

            MessageBox.Show("No changes were made.",
                        "No Update", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim borrowerType As String = GetSelectedBorrowerType()

        Dim query As String =
        "UPDATE penalty_management_tbl SET " &
        "PenaltyType = @type, " &
        "Amount = @amount, " &
        "BorrowerType = @borrower, " &
        "Nodays = @days, " &
        "PeriodFee = @fee " &
        "WHERE ID = @id"

        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                Using cmd As New MySqlCommand(query, con)

                    cmd.Parameters.AddWithValue("@type", penaltyType)
                    cmd.Parameters.AddWithValue("@amount", amount)
                    cmd.Parameters.AddWithValue("@borrower", borrowerType)
                    cmd.Parameters.AddWithValue("@days", daysValue)
                    cmd.Parameters.AddWithValue("@fee", feeValue)
                    cmd.Parameters.AddWithValue("@id", selectrow)

                    con.Open()
                    cmd.ExecuteNonQuery()

                End Using
            End Using

            GlobalVarsModule.LogAudit(
            actionType:="UPDATE",
            formName:="PENALTY MANAGEMENT",
            description:=$"Updated penalty ID {selectrow}",
            recordID:=selectrow.ToString(),
            oldValue:=$"Type: {oldPenaltyType}, Amount: {oldAmount}, Days: {oldDays}, Period Fee: {oldFee}",
            newValue:=$"Type: {penaltyType}, Amount: {amount}, Days: {daysValue}, Period Fee: {feeValue}"
        )

            For Each form In Application.OpenForms
                If TypeOf form Is AuditTrail Then
                    DirectCast(form, AuditTrail).refreshaudit()
                End If
            Next

            MessageBox.Show("Penalty updated successfully!",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)

            refreshPenaltyManagement()
            clearlahat()

        Catch ex As Exception
            MessageBox.Show("Error updating penalty: " & ex.Message,
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

    End Sub


    Private Sub btnclear_Click(sender As Object, e As EventArgs) Handles btnclear.Click
        clearlahat()
    End Sub

    Private Sub DataGridView1_CellClick_1(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellClick


        If e.RowIndex >= 0 Then

            Dim row = DataGridView1.Rows(e.RowIndex)

            selectrow = Convert.ToInt32(row.Cells("ID").Value)

            cbpenaltytype.Text = row.Cells("PenaltyType").Value.ToString()
            txtamount.Text = row.Cells("Amount").Value.ToString()

            numofdays.Value = Convert.ToDecimal(row.Cells("Nodays").Value)
            periodfee.Value = Convert.ToDecimal(row.Cells("PeriodFee").Value)

            UpdateOverdueControls()

        End If


    End Sub


    Private Sub btnadd_MouseHover(sender As Object, e As EventArgs) Handles btnadd.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub btnadd_MouseLeave(sender As Object, e As EventArgs) Handles btnadd.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub btnedit_MouseHover(sender As Object, e As EventArgs) Handles btnedit.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub btnedit_MouseLeave(sender As Object, e As EventArgs) Handles btnedit.MouseLeave
        Cursor = Cursors.Default
    End Sub


    Private Sub btnclear_MouseHover(sender As Object, e As EventArgs) Handles btnclear.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub btnclear_MouseLeave(sender As Object, e As EventArgs) Handles btnclear.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub DisablePaste_AllTextBoxes()
        For Each ctrl As Control In Me.Controls
            AddHandlerToTextBoxes_NoPaste(ctrl)
        Next
    End Sub

    Private Sub AddHandlerToTextBoxes_NoPaste(parent As Control)
        For Each ctrl As Control In parent.Controls
            If TypeOf ctrl Is TextBox Then
                Dim tb As TextBox = CType(ctrl, TextBox)

                tb.ContextMenuStrip = New ContextMenuStrip()

                AddHandler tb.KeyDown, AddressOf BlockPasteKey
                AddHandler tb.MouseUp, AddressOf BlockRightClick

            End If

            If ctrl.HasChildren Then
                AddHandlerToTextBoxes_NoPaste(ctrl)
            End If
        Next

    End Sub


    Private Sub BlockPasteKey(sender As Object, e As KeyEventArgs)

        If (e.Control AndAlso e.KeyCode = Keys.V) OrElse (e.Shift AndAlso e.KeyCode = Keys.Insert) Then
            e.SuppressKeyPress = True
        End If

    End Sub

    Private Sub BlockRightClick(sender As Object, e As MouseEventArgs)

        If e.Button = MouseButtons.Right Then

            Dim tb As TextBox = TryCast(sender, TextBox)
            If tb IsNot Nothing Then
                tb.ContextMenuStrip = New ContextMenuStrip()
            End If
        End If

    End Sub


    Private Function IsPenaltyAmountValid(
    ByVal penaltyType As String,
    ByVal newAmount As Decimal
) As Boolean

        Dim borrowerType As String = GetSelectedBorrowerType()
        Dim oppositeBorrower As String

        If borrowerType = "Teacher" Then
            oppositeBorrower = "Student"
        Else
            oppositeBorrower = "Teacher"
        End If

        Dim query As String =
        "SELECT Amount FROM penalty_management_tbl " &
        "WHERE PenaltyType = @type " &
        "AND BorrowerType = @borrower LIMIT 1"

        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                Using cmd As New MySqlCommand(query, con)

                    cmd.Parameters.AddWithValue("@type", penaltyType)
                    cmd.Parameters.AddWithValue("@borrower", oppositeBorrower)

                    con.Open()

                    Dim result As Object = cmd.ExecuteScalar()

                    ' Allow saving if the corresponding penalty
                    ' for the other borrower type does not exist yet.
                    If result Is Nothing OrElse IsDBNull(result) Then
                        Return True
                    End If

                    Dim existingAmount As Decimal =
                    Convert.ToDecimal(result)

                    If borrowerType = "Teacher" Then

                        If newAmount <= existingAmount Then
                            MessageBox.Show(
                            "Teacher penalty must be HIGHER than Student penalty." &
                            vbCrLf & vbCrLf &
                            "Student Penalty: ₱" & existingAmount.ToString("N2") &
                            vbCrLf &
                            "Teacher Penalty: ₱" & newAmount.ToString("N2"),
                            "Invalid Penalty Amount",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning
                        )

                            Return False
                        End If

                    Else

                        If newAmount >= existingAmount Then
                            MessageBox.Show(
                            "Student penalty must be LOWER than Teacher penalty." &
                            vbCrLf & vbCrLf &
                            "Student Penalty: ₱" & newAmount.ToString("N2") &
                            vbCrLf &
                            "Teacher Penalty: ₱" & existingAmount.ToString("N2"),
                            "Invalid Penalty Amount",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning
                        )

                            Return False
                        End If

                    End If

                End Using
            End Using

        Catch ex As Exception

            MessageBox.Show(
            "Unable to validate penalty amount: " & ex.Message,
            "Database Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error
        )

            Return False

        End Try

        Return True

    End Function



    Private Sub UpdateOverdueControls()

        Dim isOverdue As Boolean =
        cbpenaltytype.Text.Trim().Equals(
            "Overdue",
            StringComparison.OrdinalIgnoreCase
        )

        numofdays.Enabled = isOverdue
        periodfee.Enabled = isOverdue

        If Not isOverdue Then
            numofdays.Value = 0
            periodfee.Value = 0
        End If

    End Sub

    Private Sub cbpenaltytype_SelectedIndexChanged(
    sender As Object,
    e As EventArgs
) Handles cbpenaltytype.SelectedIndexChanged

        UpdateOverdueControls()

    End Sub

    Private Sub GetOverdueValues(
    ByRef daysValue As Integer,
    ByRef feeValue As Decimal
)

        daysValue = 0
        feeValue = 0D

        If cbpenaltytype.Text.Trim().Equals(
        "Overdue",
        StringComparison.OrdinalIgnoreCase
    ) Then

            daysValue = Convert.ToInt32(numofdays.Value)
            feeValue = periodfee.Value

        End If

    End Sub

    Private Sub Guna2GradientPanel1_Paint(sender As Object, e As PaintEventArgs) Handles Guna2GradientPanel1.Paint

    End Sub

    Private Sub numofdays_ValueChanged(sender As Object, e As EventArgs) Handles numofdays.ValueChanged

    End Sub

    Private Sub periodfee_ValueChanged(sender As Object, e As EventArgs) Handles periodfee.ValueChanged

    End Sub
End Class