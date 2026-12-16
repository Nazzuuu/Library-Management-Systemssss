Imports System.Data
Imports System.Text
Imports MySql.Data.MySqlClient

Public Class Returning

#Region "State, constants and helper types"

    Private IsLoadingTransaction As Boolean = False
    Private pausedByScan As Boolean = False
    Private loadedFromHistory As Boolean = False
    Private currentHistoryID As Integer = 0
    Private remainingActiveCount As Integer = 0
    Private suppressGridEvents As Boolean = False

    Private Const COL_SELECT As String = "colSelect"
    Private Const COL_TITLE As String = "colTitle"
    Private Const COL_CODE As String = "colCode"
    Private Const COL_ACCESSION As String = "colAccession"
    Private Const COL_STATUS As String = "colStatus"

    Private Shared ReadOnly StatusChoices As String() = {"Normal", "Overdue", "Damaged (Minor)", "Damaged (Major)", "Damaged (Irreparable)", "Lost"}
    Private pager As GridPager

    Private Enum MsgKind
        Info
        Success
        Warn
        Problem
    End Enum

    Private Class BookItem
        Public RowIndex As Integer = -1
        Public Title As String = ""
        Public Code As String = ""
        Public AccessionID As String = ""
        Public Choice As String = "Normal"
        Public OriginalChoice As String = "Normal"
    End Class

    Private Class StatusInfo
        Public BookStatus As String = "Normal"
        Public AccessionStatus As String = "Available"
        Public Description As String = "Normal Return"
        Public BorrowerStatus As String = "N/A"
    End Class

#End Region

#Region "Small helpers"

    Private Sub ShowMessage(text As String, Optional kind As MsgKind = MsgKind.Info)
        lblmessagesu.Text = text
        Select Case kind
            Case MsgKind.Success
                lblmessagesu.ForeColor = Color.DarkGreen
            Case MsgKind.Warn
                lblmessagesu.ForeColor = Color.DarkOrange
                System.Media.SystemSounds.Beep.Play()
            Case MsgKind.Problem
                lblmessagesu.ForeColor = Color.Firebrick
                System.Media.SystemSounds.Beep.Play()
            Case Else
                lblmessagesu.ForeColor = Color.DimGray
        End Select
    End Sub

    Private Function ResolveStatus(choice As String) As StatusInfo
        Dim s As New StatusInfo()
        Select Case choice
            Case "Overdue"
                s.BookStatus = "Overdue"
                s.AccessionStatus = "Available"
                s.Description = "Overdue"
                s.BorrowerStatus = "NOT PENALIZED"
            Case "Lost"
                s.BookStatus = "Lost"
                s.AccessionStatus = "Lost"
                s.Description = "Lost"
                s.BorrowerStatus = "NOT PENALIZED"
            Case "Damaged (Minor)", "Damaged (Major)", "Damaged (Irreparable)"
                s.BookStatus = choice
                s.AccessionStatus = If(choice = "Damaged (Minor)", "Available", "Damaged")
                s.Description = "Damaged"
                s.BorrowerStatus = "NOT PENALIZED"
            Case Else
                s.BookStatus = "Normal"
                s.AccessionStatus = "Available"
                s.Description = "Normal Return"
                s.BorrowerStatus = "N/A"
        End Select
        Return s
    End Function


    Private Function NormalizeChoice(statusText As String) As String
        If String.IsNullOrWhiteSpace(statusText) Then Return "Normal"
        Dim t As String = statusText.Trim()

        If t.StartsWith("Overdue", StringComparison.OrdinalIgnoreCase) Then Return "Overdue"
        If t.StartsWith("Lost", StringComparison.OrdinalIgnoreCase) Then Return "Lost"

        If t.IndexOf("Damaged", StringComparison.OrdinalIgnoreCase) >= 0 Then
            If t.IndexOf("Irreparable", StringComparison.OrdinalIgnoreCase) >= 0 Then Return "Damaged (Irreparable)"
            If t.IndexOf("Major", StringComparison.OrdinalIgnoreCase) >= 0 Then Return "Damaged (Major)"
            Return "Damaged (Minor)"
        End If

        Return "Normal"
    End Function

    Private Function IsPastDue(dueText As String) As Boolean
        Dim d As Date
        Return Date.TryParse(dueText, d) AndAlso DateTime.Now.Date > d.Date
    End Function

    Private Function DefaultChoice() As String
        Return If(IsPastDue(lblduedate.Text), "Overdue", "Normal")
    End Function

    Private Function ToDbValue(text As String) As Object
        If String.IsNullOrWhiteSpace(text) OrElse text.Trim() = "N/A" Then Return DBNull.Value
        Return text
    End Function

    Private Function SafeShortDate(value As Object) As String
        If value Is Nothing OrElse IsDBNull(value) Then Return ""
        Try
            Return Convert.ToDateTime(value).ToShortDateString()
        Catch
            Return Convert.ToString(value)
        End Try
    End Function

    Private Function TitlesOf(items As List(Of BookItem)) As String
        Dim arr(items.Count - 1) As String
        For i As Integer = 0 To items.Count - 1
            arr(i) = items(i).Title
        Next
        Return String.Join(" | ", arr)
    End Function

    Private Function GroupByChoice(items As List(Of BookItem)) As Dictionary(Of String, List(Of BookItem))
        Dim groups As New Dictionary(Of String, List(Of BookItem))
        For Each b As BookItem In items
            If Not groups.ContainsKey(b.Choice) Then
                groups.Add(b.Choice, New List(Of BookItem))
            End If
            groups(b.Choice).Add(b)
        Next
        Return groups
    End Function

    Private Function EscapeLike(value As String) As String
        Dim sb As New StringBuilder()
        For Each ch As Char In value
            Select Case ch
                Case "'"c
                    sb.Append("''")
                Case "["c, "]"c, "*"c, "%"c
                    sb.Append("[").Append(ch).Append("]")
                Case Else
                    sb.Append(ch)
            End Select
        Next
        Return sb.ToString()
    End Function

#End Region

#Region "Books grid (checklist with a status per book)"

    Private Sub BuildBooksGrid()
        dgvBooks.Columns.Clear()
        dgvBooks.AutoGenerateColumns = False
        dgvBooks.AllowUserToAddRows = False
        dgvBooks.AllowUserToDeleteRows = False
        dgvBooks.AllowUserToResizeRows = False
        dgvBooks.AllowUserToResizeColumns = False
        dgvBooks.RowHeadersVisible = False
        dgvBooks.MultiSelect = False
        dgvBooks.SelectionMode = DataGridViewSelectionMode.CellSelect
        dgvBooks.EditMode = DataGridViewEditMode.EditOnEnter
        dgvBooks.BackgroundColor = Color.White
        dgvBooks.BorderStyle = BorderStyle.None
        dgvBooks.ForeColor = Color.Black
        dgvBooks.RowTemplate.Height = 24

        dgvBooks.EnableHeadersVisualStyles = False
        dgvBooks.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        dgvBooks.ColumnHeadersHeight = 28
        dgvBooks.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(207, 58, 109)
        dgvBooks.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        dgvBooks.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(207, 58, 109)
        dgvBooks.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White
        dgvBooks.ColumnHeadersDefaultCellStyle.Font = New Font("Tahoma", 9.75F, FontStyle.Bold)
        dgvBooks.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        dgvBooks.DefaultCellStyle.Font = New Font("Tahoma", 9.0F)
        dgvBooks.DefaultCellStyle.ForeColor = Color.Black
        dgvBooks.DefaultCellStyle.BackColor = Color.White
        dgvBooks.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 228, 238)
        dgvBooks.DefaultCellStyle.SelectionForeColor = Color.Black

        Dim cSelect As New DataGridViewCheckBoxColumn()
        cSelect.Name = COL_SELECT
        cSelect.HeaderText = "Select"
        cSelect.Width = 60
        cSelect.Resizable = DataGridViewTriState.False

        Dim cTitle As New DataGridViewTextBoxColumn()
        cTitle.Name = COL_TITLE
        cTitle.HeaderText = "Book Title"
        cTitle.ReadOnly = True
        cTitle.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill

        Dim cCode As New DataGridViewTextBoxColumn()
        cCode.Name = COL_CODE
        cCode.HeaderText = "ISBN/Barcode"
        cCode.ReadOnly = True
        cCode.Width = 125

        Dim cAcc As New DataGridViewTextBoxColumn()
        cAcc.Name = COL_ACCESSION
        cAcc.HeaderText = "AccessionID"
        cAcc.ReadOnly = True
        cAcc.Width = 105

        Dim cStatus As New DataGridViewComboBoxColumn()
        cStatus.Name = COL_STATUS
        cStatus.HeaderText = "Status"
        cStatus.Width = 175
        cStatus.FlatStyle = FlatStyle.Flat
        cStatus.Items.AddRange(StatusChoices)

        dgvBooks.Columns.Add(cSelect)
        dgvBooks.Columns.Add(cTitle)
        dgvBooks.Columns.Add(cCode)
        dgvBooks.Columns.Add(cAcc)
        dgvBooks.Columns.Add(cStatus)
    End Sub

    Private Sub AddBookRow(title As String, code As String, accession As String, choice As String, isChecked As Boolean)
        Dim idx As Integer = dgvBooks.Rows.Add(isChecked, title, code, accession, choice)
        dgvBooks.Rows(idx).Tag = choice
        ApplyRowColor(dgvBooks.Rows(idx))
    End Sub

    Private Sub ApplyRowColor(row As DataGridViewRow)
        Dim choice As String = Convert.ToString(row.Cells(COL_STATUS).Value)
        row.DefaultCellStyle.BackColor = If(choice = "Normal" OrElse choice = "", Color.White, Color.LightCoral)
    End Sub

    Private Function IsRowChecked(row As DataGridViewRow) As Boolean
        Dim v As Object = row.Cells(COL_SELECT).Value
        Return v IsNot Nothing AndAlso Convert.ToBoolean(v)
    End Function

    Private Function CountChecked() As Integer
        Dim n As Integer = 0
        For Each row As DataGridViewRow In dgvBooks.Rows
            If IsRowChecked(row) Then n += 1
        Next
        Return n
    End Function


    Private Function IsStatusChanged(row As DataGridViewRow) As Boolean
        Return Convert.ToString(row.Cells(COL_STATUS).Value) <> Convert.ToString(row.Tag)
    End Function

    Private Function HasStatusChanges() As Boolean
        For Each row As DataGridViewRow In dgvBooks.Rows
            If IsStatusChanged(row) Then Return True
        Next
        Return False
    End Function

    Private Function CollectCheckedBooks() As List(Of BookItem)
        dgvBooks.EndEdit()
        Dim result As New List(Of BookItem)
        For Each row As DataGridViewRow In dgvBooks.Rows
            If IsRowChecked(row) Then
                Dim b As New BookItem()
                b.RowIndex = row.Index
                b.Title = Convert.ToString(row.Cells(COL_TITLE).Value)
                b.Code = Convert.ToString(row.Cells(COL_CODE).Value)
                b.AccessionID = Convert.ToString(row.Cells(COL_ACCESSION).Value)
                b.Choice = Convert.ToString(row.Cells(COL_STATUS).Value)
                If String.IsNullOrWhiteSpace(b.Choice) Then b.Choice = "Normal"
                b.OriginalChoice = If(row.Tag Is Nothing, "Normal", Convert.ToString(row.Tag))
                result.Add(b)
            End If
        Next
        Return result
    End Function

    Private Sub FocusBookRow(rowIndex As Integer)
        Try
            If rowIndex >= 0 AndAlso rowIndex < dgvBooks.Rows.Count Then
                dgvBooks.CurrentCell = dgvBooks.Rows(rowIndex).Cells(COL_STATUS)
            End If
        Catch
        End Try
    End Sub

    Private Sub SyncSelectAll()
        Dim total As Integer = dgvBooks.Rows.Count
        suppressGridEvents = True
        Try
            chkSelectAll.Checked = (total > 0 AndAlso CountChecked() = total)
        Finally
            suppressGridEvents = False
        End Try
    End Sub

    Private Sub UpdateActionButtons()
        Dim n As Integer = CountChecked()

        If loadedFromHistory Then
            btnreturn.Text = "LOAD REMAINING"
            btnreturn.Enabled = remainingActiveCount > 0


            Dim hasUpdate As Boolean = n > 0 OrElse HasStatusChanges()
            btnedit.Text = If(hasUpdate, "UPDATE", "EDIT")
            btnedit.Enabled = hasUpdate
        Else
            btnreturn.Text = If(n > 0, "RETURN (" & n.ToString() & ")", "RETURN")
            btnreturn.Enabled = n > 0
            btnedit.Text = "EDIT"
            btnedit.Enabled = False
        End If
    End Sub

    Private Sub dgvBooks_CurrentCellDirtyStateChanged(sender As Object, e As EventArgs) Handles dgvBooks.CurrentCellDirtyStateChanged
        If dgvBooks.IsCurrentCellDirty Then
            dgvBooks.CommitEdit(DataGridViewDataErrorContexts.Commit)
        End If
    End Sub

    Private Sub dgvBooks_CellValueChanged(sender As Object, e As DataGridViewCellEventArgs) Handles dgvBooks.CellValueChanged
        If suppressGridEvents OrElse e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return

        Dim colName As String = dgvBooks.Columns(e.ColumnIndex).Name
        If colName = COL_STATUS Then
            Dim row As DataGridViewRow = dgvBooks.Rows(e.RowIndex)
            ApplyRowColor(row)


            If loadedFromHistory Then
                row.Cells(COL_SELECT).Value = IsStatusChanged(row)
                SyncSelectAll()
                UpdateActionButtons()
            End If
        ElseIf colName = COL_SELECT Then
            SyncSelectAll()
            UpdateActionButtons()
        End If
    End Sub

    Private Sub dgvBooks_DataError(sender As Object, e As DataGridViewDataErrorEventArgs) Handles dgvBooks.DataError
        e.ThrowException = False
    End Sub

    Private Sub chkSelectAll_CheckedChanged(sender As Object, e As EventArgs) Handles chkSelectAll.CheckedChanged
        If suppressGridEvents Then Return

        dgvBooks.EndEdit()
        suppressGridEvents = True
        Try
            For Each row As DataGridViewRow In dgvBooks.Rows
                row.Cells(COL_SELECT).Value = chkSelectAll.Checked
            Next
        Finally
            suppressGridEvents = False
        End Try
        UpdateActionButtons()
    End Sub

#End Region

#Region "Form reset / load"

    Private Sub clear_details_only()

        loadedFromHistory = False
        currentHistoryID = 0
        remainingActiveCount = 0

        If DataGridView1.SelectedRows.Count > 0 Then
            DataGridView1.ClearSelection()
        End If

        lblborrowertype.Text = ""
        lbllrn.Text = ""
        lblemployeeno.Text = ""
        lblfullname.Text = ""
        lblbooktotal.Text = ""
        lblborroweddate.Text = ""
        lblduedate.Text = ""
        lblgrade.Text = ""
        lblsection.Text = ""
        lblstrand.Text = ""
        lbldepartment.Text = ""

        suppressGridEvents = True
        Try
            dgvBooks.CurrentCell = Nothing
            dgvBooks.Rows.Clear()
            chkSelectAll.Checked = False
        Finally
            suppressGridEvents = False
        End Try

        UpdateActionButtons()

        Try
            If pausedByScan Then
                GlobalVarsModule.ResumeAutoRefresh(DataGridView1)
                pausedByScan = False
            End If
        Catch
        End Try

    End Sub

    Private Sub ResetForm()
        txttransactionreceipt.Clear()
        clear_details_only()
        ShowMessage("Scan the Transaction Receipt to load the books. Click a history row to edit a returned book.")
        txttransactionreceipt.Focus()
    End Sub

    Private Sub returning_shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        DataGridView1.ClearSelection()
        txttransactionreceipt.Focus()
    End Sub

    Private Sub Returning_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        BuildBooksGrid()
        RefreshReturningData()
        UpdateActionButtons()
        ShowMessage("Scan the Transaction Receipt to load the books. Click a history row to edit a returned book.")
        pager = New GridPager(DataGridView1, 10)
        GlobalVarsModule.AutoRefreshGrid(DataGridView1, "SELECT * FROM `returning_tbl` ORDER BY ID DESC", 2000)

        AddHandler GlobalVarsModule.DatabaseUpdated, AddressOf OnDatabaseUpdated_Returning
    End Sub

    Private Sub Returning_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
        Try
            RemoveHandler GlobalVarsModule.DatabaseUpdated, AddressOf OnDatabaseUpdated_Returning
        Catch
        End Try
    End Sub

    Public Sub RefreshReturningData()
        If pausedByScan Then
            Return
        End If

        Dim preservedTransaction As String = String.Empty
        Try
            If DataGridView1.SelectedRows.Count > 0 Then
                preservedTransaction = Convert.ToString(DataGridView1.SelectedRows(0).Cells("TransactionReceipt").Value)
            End If
        Catch
            preservedTransaction = String.Empty
        End Try

        Dim ds As New DataSet

        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                Using adap As New MySqlDataAdapter("SELECT * FROM `returning_tbl` ORDER BY ID DESC", con)
                    adap.Fill(ds, "info")
                End Using
            End Using

            DataGridView1.DataSource = ds.Tables("info")

            If Not String.IsNullOrWhiteSpace(preservedTransaction) Then
                Dim found As Boolean = False
                For i As Integer = 0 To DataGridView1.Rows.Count - 1
                    Dim cellVal = DataGridView1.Rows(i).Cells("TransactionReceipt").Value
                    If cellVal IsNot Nothing AndAlso cellVal.ToString() = preservedTransaction Then
                        DataGridView1.ClearSelection()
                        DataGridView1.Rows(i).Selected = True
                        found = True
                        Exit For
                    End If
                Next

                If Not found Then
                    DataGridView1.ClearSelection()
                End If
            Else
                DataGridView1.ClearSelection()
            End If
        Catch ex As Exception
            MessageBox.Show("Error loading Returning data: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

        If DataGridView1.Columns.Contains("ID") Then
            DataGridView1.Columns("ID").Visible = False
        End If

        DataGridView1.EnableHeadersVisualStyles = False
        DataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(207, 58, 109)
        DataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White

        If String.IsNullOrWhiteSpace(preservedTransaction) AndAlso DataGridView1.SelectedRows.Count = 0 AndAlso String.IsNullOrWhiteSpace(txttransactionreceipt.Text) Then
            clear_details_only()
        End If
    End Sub

    Private Async Sub OnDatabaseUpdated_Returning()
        Try
            If pausedByScan Then
                Return
            End If

            Await GlobalVarsModule.LoadToGridAsync(DataGridView1, "SELECT * FROM `returning_tbl` ORDER BY ID DESC")

            If DataGridView1.SelectedRows.Count = 0 Then
                DataGridView1.ClearSelection()
            End If
        Catch
        End Try
    End Sub

#End Region

#Region "Loading a scanned receipt"

    Private Sub txttransactionreceipt_TextChanged(sender As Object, e As EventArgs) Handles txttransactionreceipt.TextChanged
        If IsLoadingTransaction Then Return
        Const MIN_LENGTH As Integer = 12

        Dim TransactionNo As String = txttransactionreceipt.Text.Trim()

        clear_details_only()

        If TransactionNo.Length < MIN_LENGTH Then
            Return
        End If

        If TransactionNo.Length > MIN_LENGTH Then
            TransactionNo = TransactionNo.Substring(TransactionNo.Length - MIN_LENGTH)
        End If

        Try
            GlobalVarsModule.PauseAutoRefresh(DataGridView1)
            pausedByScan = True
        Catch
        End Try

        Try
            IsLoadingTransaction = True
            LoadTransaction(TransactionNo)
        Catch ex As Exception
            MessageBox.Show("Database Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            clear_details_only()
        Finally
            IsLoadingTransaction = False
        End Try
    End Sub

    Private Sub LoadTransaction(transNo As String)

        Dim books As New List(Of BookItem)
        Dim borrowerName As String = ""
        Dim borrowerType As String = ""
        Dim borrowerIDValue As String = ""
        Dim borrowerIDColumn As String = ""
        Dim borrowedDateStr As String = ""
        Dim dueDateStr As String = ""
        Dim totalBooksCount As String = ""

        Using con As New MySqlConnection(GlobalVarsModule.connectionString)
            con.Open()


            Dim sqlBooks As String = "SELECT `BookTitle`, `ISBN`, `Barcode`, `AccessionID`, `LRN`, `EmployeeNo`, `Name`, `Borrower`, `BorrowedDate`, `DueDate` " &
                                     "FROM `borrowing_tbl` WHERE `TransactionReceipt` = @transNo"
            Using cmd As New MySqlCommand(sqlBooks, con)
                cmd.Parameters.AddWithValue("@transNo", transNo)
                Using rdr As MySqlDataReader = cmd.ExecuteReader()
                    While rdr.Read()
                        If books.Count = 0 Then
                            borrowerName = Convert.ToString(rdr("Name"))
                            borrowerType = Convert.ToString(rdr("Borrower"))
                            If borrowerType.ToLower() = "student" Then
                                borrowerIDValue = Convert.ToString(rdr("LRN"))
                                borrowerIDColumn = "LRN"
                            Else
                                borrowerIDValue = Convert.ToString(rdr("EmployeeNo"))
                                borrowerIDColumn = "EmployeeNo"
                            End If
                            borrowedDateStr = SafeShortDate(rdr("BorrowedDate"))
                            dueDateStr = SafeShortDate(rdr("DueDate"))
                        End If

                        Dim b As New BookItem()
                        b.Title = Convert.ToString(rdr("BookTitle"))
                        Dim isbn As String = Convert.ToString(rdr("ISBN"))
                        Dim barcode As String = Convert.ToString(rdr("Barcode"))
                        b.Code = If(String.IsNullOrWhiteSpace(barcode), isbn, barcode)
                        Dim acc As String = Convert.ToString(rdr("AccessionID"))
                        b.AccessionID = If(String.IsNullOrWhiteSpace(acc), "N/A", acc)
                        books.Add(b)
                    End While
                End Using
            End Using


            If books.Count = 0 Then
                Dim historyCount As Integer = 0
                Using cmdH As New MySqlCommand("SELECT COUNT(*) FROM `returning_tbl` WHERE `TransactionReceipt` = @transNo", con)
                    cmdH.Parameters.AddWithValue("@transNo", transNo)
                    historyCount = Convert.ToInt32(cmdH.ExecuteScalar())
                End Using

                txttransactionreceipt.Clear()
                clear_details_only()

                If historyCount > 0 Then
                    ShowMessage("This transaction is complete. All borrowed books have been returned.", MsgKind.Warn)
                Else
                    ShowMessage("Transaction record not found.", MsgKind.Problem)
                End If
                txttransactionreceipt.Focus()
                Return
            End If


            Using cmdHead As New MySqlCommand("SELECT `Borrower`, `Name`, `BorrowedDate`, `DueDate`, `BorrowedBookCount` FROM `printreceipt_tbl` WHERE `TransactionReceipt` = @transNo LIMIT 1", con)
                cmdHead.Parameters.AddWithValue("@transNo", transNo)
                Using rdrHead As MySqlDataReader = cmdHead.ExecuteReader()
                    If rdrHead.Read() Then
                        Dim n As String = Convert.ToString(rdrHead("Name"))
                        Dim t As String = Convert.ToString(rdrHead("Borrower"))
                        Dim bd As String = SafeShortDate(rdrHead("BorrowedDate"))
                        Dim dd As String = SafeShortDate(rdrHead("DueDate"))
                        If Not String.IsNullOrWhiteSpace(n) Then borrowerName = n
                        If Not String.IsNullOrWhiteSpace(t) Then borrowerType = t
                        If Not String.IsNullOrWhiteSpace(bd) Then borrowedDateStr = bd
                        If Not String.IsNullOrWhiteSpace(dd) Then dueDateStr = dd
                        totalBooksCount = Convert.ToString(rdrHead("BorrowedBookCount"))
                    End If
                End Using
            End Using


            If String.IsNullOrWhiteSpace(borrowerIDValue) Then
                Using cmdId As New MySqlCommand("SELECT `LRN`, `EmployeeNo`, `Borrower` FROM `borrowinghistory_tbl` WHERE `TransactionReceipt` = @transNo LIMIT 1", con)
                    cmdId.Parameters.AddWithValue("@transNo", transNo)
                    Using rdrId As MySqlDataReader = cmdId.ExecuteReader()
                        If rdrId.Read() Then
                            Dim bt As String = Convert.ToString(rdrId("Borrower"))
                            If bt.ToLower() = "student" Then
                                borrowerIDValue = Convert.ToString(rdrId("LRN"))
                                borrowerIDColumn = "LRN"
                            Else
                                borrowerIDValue = Convert.ToString(rdrId("EmployeeNo"))
                                borrowerIDColumn = "EmployeeNo"
                            End If
                        End If
                    End Using
                End Using
            End If
        End Using

        lblfullname.Text = borrowerName
        lblborrowertype.Text = borrowerType
        lblborroweddate.Text = borrowedDateStr
        lblduedate.Text = dueDateStr

        Dim totalText As String = If(String.IsNullOrWhiteSpace(totalBooksCount), books.Count.ToString(), totalBooksCount)
        lblbooktotal.Text = books.Count.ToString() & " left (of " & totalText & ")"

        If Not String.IsNullOrWhiteSpace(borrowerIDValue) Then
            LoadBorrowerDetails(borrowerIDValue, borrowerIDColumn)
        End If


        Dim defChoice As String = DefaultChoice()
        suppressGridEvents = True
        Try
            For Each b As BookItem In books
                AddBookRow(b.Title, b.Code, b.AccessionID, defChoice, True)
            Next
        Finally
            suppressGridEvents = False
        End Try

        SyncSelectAll()
        UpdateActionButtons()

        If defChoice = "Overdue" Then
            ShowMessage("Loaded " & books.Count.ToString() & " book(s). PAST DUE (" & lblduedate.Text & ") - set to Overdue. Change a book to Damaged/Lost if needed, then click [RETURN].", MsgKind.Warn)
        Else
            ShowMessage("Loaded " & books.Count.ToString() & " book(s), all selected. Uncheck books not being returned or change Status, then click [RETURN].", MsgKind.Info)
        End If
    End Sub

    Private Sub LoadBorrowerDetails(ByVal identifierValue As String, ByVal identifierColumn As String)

        lblgrade.Text = ""
        lbldepartment.Text = ""
        lblsection.Text = ""
        lblstrand.Text = ""
        lbllrn.Text = ""
        lblemployeeno.Text = ""

        Dim com As String = String.Empty

        If identifierColumn = "LRN" Then
            com = "SELECT Borrower, LRN, Grade, Section, Strand, Department FROM `borrower_tbl` " &
                  "WHERE `LRN` = @IdentifierValue LIMIT 1"
        ElseIf identifierColumn = "EmployeeNo" Then
            com = "SELECT Borrower, EmployeeNo, Department FROM `borrower_tbl` " &
                  "WHERE `EmployeeNo` = @IdentifierValue LIMIT 1"
        Else
            Return
        End If

        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()
                Using cmd As New MySqlCommand(com, con)
                    cmd.Parameters.AddWithValue("@IdentifierValue", identifierValue)

                    Using reader As MySqlDataReader = cmd.ExecuteReader()
                        If reader.Read() Then

                            If identifierColumn = "LRN" Then
                                lbllrn.Text = reader("LRN").ToString()
                                lblgrade.Text = reader("Grade").ToString()
                                lblsection.Text = reader("Section").ToString()
                                lblstrand.Text = reader("Strand").ToString()
                                lbldepartment.Text = reader("Department").ToString()
                                lblemployeeno.Text = ""
                            Else
                                lblemployeeno.Text = reader("EmployeeNo").ToString()
                                lbldepartment.Text = reader("Department").ToString()
                                lbllrn.Text = ""
                                lblgrade.Text = ""
                                lblsection.Text = ""
                                lblstrand.Text = ""
                            End If
                        Else
                            lbllrn.Text = "N/A"
                            lblemployeeno.Text = "N/A"

                            lblgrade.Text = ""
                            lbldepartment.Text = ""
                            lblsection.Text = ""
                            lblstrand.Text = ""
                        End If
                    End Using
                End Using
            End Using

        Catch ex As Exception
            MessageBox.Show("Error loading borrower details from borrower_tbl: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

#End Region

#Region "Shared validation and database helpers"


    Private Function ValidateChoices(items As List(Of BookItem), dueText As String) As Boolean
        Dim dueDate As Date
        Dim hasDue As Boolean = Date.TryParse(dueText, dueDate)
        Dim pastDue As Boolean = hasDue AndAlso DateTime.Now.Date > dueDate.Date

        For Each b As BookItem In items

            If (b.Choice = "Normal" OrElse b.Choice = "Overdue") AndAlso Not hasDue Then
                FocusBookRow(b.RowIndex)
                MessageBox.Show("Due Date format is invalid. Cannot check for Overdue status.", "Date Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return False
            End If

            If b.Choice = "Normal" AndAlso pastDue Then
                FocusBookRow(b.RowIndex)
                MessageBox.Show("'" & b.Title & "' is overdue (Due Date: " & dueText & ")." & Environment.NewLine &
                                "Please select 'Overdue' (or Damaged / Lost) as its status.",
                                "Status Conflict", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return False
            End If

            If b.Choice = "Overdue" AndAlso Not pastDue Then
                FocusBookRow(b.RowIndex)
                MessageBox.Show("Cannot set '" & b.Title & "' to Overdue. The current date is not past the Due Date (" & dueText & ").",
                                "Invalid Status", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return False
            End If
        Next

        Return True
    End Function

    Private Function ConfirmLost(items As List(Of BookItem)) As Boolean
        Dim lostCount As Integer = 0
        For Each b As BookItem In items
            If b.Choice = "Lost" Then lostCount += 1
        Next
        If lostCount = 0 Then Return True

        Return MessageBox.Show(lostCount.ToString() & " book(s) will be marked as LOST. Do you want to continue?",
                               "Confirm Lost Book", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes
    End Function

    Private Sub InsertReturningRow(con As MySqlConnection, trans As MySqlTransaction, returnedBooks As String, bookTotal As Integer,
                                   borrowedDate As String, dueDate As String, transNo As String, info As StatusInfo)

        Dim insert_com As String = "INSERT INTO `returning_tbl` " &
                                   "(`Borrower`, `LRN`, `EmployeeNo`, `FullName`, `Department`, `Grade`, `Section`, `Strand`, `ReturnedBook`, `BookTotal`, `BorrowedDate`, `DueDate`, `ReturnDate`, `TransactionReceipt`, `Status`, `BorrowerStatus`) " &
                                   "VALUES (@borrowerType, @lrn, @empNo, @fullName, @dept, @grade, @section, @strand, @returnedBook, @bookTotal, @borrowDate, @dueDate, @returnDate, @transNo, @bookStatus, @borrowerStatus)"

        Using cmd As New MySqlCommand(insert_com, con, trans)
            cmd.Parameters.AddWithValue("@borrowerType", lblborrowertype.Text)
            cmd.Parameters.AddWithValue("@lrn", ToDbValue(lbllrn.Text))
            cmd.Parameters.AddWithValue("@empNo", ToDbValue(lblemployeeno.Text))
            cmd.Parameters.AddWithValue("@fullName", lblfullname.Text)
            cmd.Parameters.AddWithValue("@dept", ToDbValue(lbldepartment.Text))
            cmd.Parameters.AddWithValue("@grade", ToDbValue(lblgrade.Text))
            cmd.Parameters.AddWithValue("@section", ToDbValue(lblsection.Text))
            cmd.Parameters.AddWithValue("@strand", ToDbValue(lblstrand.Text))
            cmd.Parameters.AddWithValue("@returnedBook", returnedBooks)
            cmd.Parameters.AddWithValue("@bookTotal", bookTotal)
            cmd.Parameters.AddWithValue("@borrowDate", borrowedDate)
            cmd.Parameters.AddWithValue("@dueDate", dueDate)
            cmd.Parameters.AddWithValue("@returnDate", DateTime.Now.ToShortDateString())
            cmd.Parameters.AddWithValue("@transNo", transNo)
            cmd.Parameters.AddWithValue("@bookStatus", info.BookStatus)
            cmd.Parameters.AddWithValue("@borrowerStatus", info.BorrowerStatus)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub InsertStudentPenalty(con As MySqlConnection, trans As MySqlTransaction, transNo As String, dueDate As String, info As StatusInfo)
        Dim insert_penalty_com As String = "INSERT INTO `pstudent_tbl` " &
                                           "(`Borrower`, `TransactionNumber`, `Lrn`, `Name`, `DueDate`, `BookStatus`, `BorrowerStatus`) " &
                                           "VALUES (@borrowerType, @transNo, @lrn, @fullName, @dueDate, @bookStatus, @borrowerStatus)"

        Using cmd As New MySqlCommand(insert_penalty_com, con, trans)
            cmd.Parameters.AddWithValue("@borrowerType", lblborrowertype.Text)
            cmd.Parameters.AddWithValue("@transNo", transNo)
            cmd.Parameters.AddWithValue("@lrn", ToDbValue(lbllrn.Text))
            cmd.Parameters.AddWithValue("@fullName", lblfullname.Text)
            cmd.Parameters.AddWithValue("@dueDate", dueDate)
            cmd.Parameters.AddWithValue("@bookStatus", info.BookStatus)
            cmd.Parameters.AddWithValue("@borrowerStatus", info.BorrowerStatus)
            cmd.ExecuteNonQuery()
        End Using
    End Sub


    Private Function ApplyBookStatus(con As MySqlConnection, trans As MySqlTransaction, accessionID As String, bookTitle As String,
                                     newAccessionStatus As String, fromBorrowed As Boolean) As String

        Dim oldStatus As String = "N/A"
        Dim isbn As String = ""
        Dim barcode As String = ""
        Dim hasAccession As Boolean = Not String.IsNullOrWhiteSpace(accessionID) AndAlso accessionID <> "N/A"

        If hasAccession Then
            Using cmd As New MySqlCommand("SELECT `Status`, `ISBN`, `Barcode` FROM `acession_tbl` WHERE `AccessionID` = @accessionId LIMIT 1", con, trans)
                cmd.Parameters.AddWithValue("@accessionId", accessionID)
                Using rdr As MySqlDataReader = cmd.ExecuteReader()
                    If rdr.Read() Then
                        oldStatus = Convert.ToString(rdr("Status")).Trim()
                        isbn = Convert.ToString(rdr("ISBN")).Trim()
                        barcode = Convert.ToString(rdr("Barcode")).Trim()
                    End If
                End Using
            End Using

            Using upd As New MySqlCommand("UPDATE `acession_tbl` SET `Status` = @newStatus WHERE `AccessionID` = @accessionId", con, trans)
                upd.Parameters.AddWithValue("@newStatus", newAccessionStatus)
                upd.Parameters.AddWithValue("@accessionId", accessionID)
                upd.ExecuteNonQuery()
            End Using
        End If

        Dim oldAvailable As Boolean = (Not fromBorrowed) AndAlso oldStatus.Equals("Available", StringComparison.OrdinalIgnoreCase)
        Dim newAvailable As Boolean = newAccessionStatus.Equals("Available", StringComparison.OrdinalIgnoreCase)
        Dim delta As Integer = If(newAvailable, 1, 0) - If(oldAvailable, 1, 0)

        If delta <> 0 Then
            AdjustQuantity(con, trans, isbn, barcode, bookTitle, delta)
        End If

        Return oldStatus
    End Function

    Private Sub AdjustQuantity(con As MySqlConnection, trans As MySqlTransaction, isbn As String, barcode As String, bookTitle As String, delta As Integer)
        Dim op As String = If(delta > 0, "+ 1", "- 1")
        Dim identifier As String = If(Not String.IsNullOrWhiteSpace(isbn), isbn, barcode)
        Dim identifierColumn As String = If(Not String.IsNullOrWhiteSpace(isbn), "ISBN", "Barcode")
        Dim affected As Integer = 0

        If Not String.IsNullOrWhiteSpace(identifier) Then
            Dim sql As String = "UPDATE `acquisition_tbl` SET `Quantity` = `Quantity` " & op & " WHERE `" & identifierColumn & "` = @identifier"
            If delta < 0 Then sql &= " AND `Quantity` > 0"
            Using cmd As New MySqlCommand(sql, con, trans)
                cmd.Parameters.AddWithValue("@identifier", identifier)
                affected = cmd.ExecuteNonQuery()
            End Using
        End If


        If affected = 0 AndAlso delta > 0 Then
            Using cmd As New MySqlCommand("UPDATE `acquisition_tbl` SET `Quantity` = `Quantity` + 1 WHERE `BookTitle` = @bookTitle", con, trans)
                cmd.Parameters.AddWithValue("@bookTitle", bookTitle)
                cmd.ExecuteNonQuery()
            End Using
        End If
    End Sub

    Private Sub DeleteBorrowingRow(con As MySqlConnection, trans As MySqlTransaction, transNo As String, b As BookItem)
        Dim affected As Integer = 0
        Dim hasAccession As Boolean = Not String.IsNullOrWhiteSpace(b.AccessionID) AndAlso b.AccessionID <> "N/A"

        If hasAccession Then
            Using cmd As New MySqlCommand("DELETE FROM `borrowing_tbl` WHERE `TransactionReceipt` = @transNo AND `BookTitle` = @bookTitle AND `AccessionID` = @accessionId LIMIT 1", con, trans)
                cmd.Parameters.AddWithValue("@transNo", transNo)
                cmd.Parameters.AddWithValue("@bookTitle", b.Title)
                cmd.Parameters.AddWithValue("@accessionId", b.AccessionID)
                affected = cmd.ExecuteNonQuery()
            End Using
        End If

        If affected = 0 Then
            Using cmd As New MySqlCommand("DELETE FROM `borrowing_tbl` WHERE `TransactionReceipt` = @transNo AND `BookTitle` = @bookTitle LIMIT 1", con, trans)
                cmd.Parameters.AddWithValue("@transNo", transNo)
                cmd.Parameters.AddWithValue("@bookTitle", b.Title)
                cmd.ExecuteNonQuery()
            End Using
        End If
    End Sub

    Private Function CountActiveBooksTx(con As MySqlConnection, trans As MySqlTransaction, transNo As String) As Integer
        Using cmd As New MySqlCommand("SELECT COUNT(*) FROM `borrowing_tbl` WHERE `TransactionReceipt` = @transNo", con, trans)
            cmd.Parameters.AddWithValue("@transNo", transNo)
            Return Convert.ToInt32(cmd.ExecuteScalar())
        End Using
    End Function

    Private Function CountActiveBooks(transNo As String) As Integer
        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()
                Using cmd As New MySqlCommand("SELECT COUNT(*) FROM `borrowing_tbl` WHERE `TransactionReceipt` = @transNo", con)
                    cmd.Parameters.AddWithValue("@transNo", transNo)
                    Return Convert.ToInt32(cmd.ExecuteScalar())
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error checking the transaction: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return -1
        End Try
    End Function

    Private Sub RefreshOpenForms()
        Try
            For Each frm As Form In Application.OpenForms
                If TypeOf frm Is AuditTrail Then DirectCast(frm, AuditTrail).refreshaudit()
                If TypeOf frm Is Accession Then DirectCast(frm, Accession).RefreshAccessionData()
                If TypeOf frm Is Acquisition2 Then DirectCast(frm, Acquisition2).refreshData()
                If TypeOf frm Is Penalty Then DirectCast(frm, Penalty).refreshpenalty()
                If TypeOf frm Is MainForm Then
                    DirectCast(frm, MainForm).lblborrowcount()
                    DirectCast(frm, MainForm).lblreturncount()
                    DirectCast(frm, MainForm).lbltotalbookscount()
                End If
            Next
        Catch
        End Try
    End Sub

#End Region

#Region "RETURN"

    Private Sub btnreturn_Click(sender As Object, e As EventArgs) Handles btnreturn.Click


        If loadedFromHistory Then
            LoadRemainingFromHistory()
            Return
        End If

        Dim TransactionNo As String = txttransactionreceipt.Text.Trim()
        If TransactionNo.Length > 12 Then
            TransactionNo = TransactionNo.Substring(TransactionNo.Length - 12)
        End If

        If String.IsNullOrWhiteSpace(lblfullname.Text) OrElse dgvBooks.Rows.Count = 0 Then
            MessageBox.Show("Please load a valid transaction receipt first.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim items As List(Of BookItem) = CollectCheckedBooks()
        If items.Count = 0 Then
            MessageBox.Show("Please check at least one book to return.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If Not ValidateChoices(items, lblduedate.Text) Then Return
        If Not ConfirmLost(items) Then Return

        Dim isStudent As Boolean = lblborrowertype.Text.Trim().Equals("Student", StringComparison.OrdinalIgnoreCase)
        Dim groups As Dictionary(Of String, List(Of BookItem)) = GroupByChoice(items)
        Dim remainingAfter As Integer = 0
        Dim trans As MySqlTransaction = Nothing

        Using con As New MySqlConnection(GlobalVarsModule.connectionString)
            Try
                con.Open()
                trans = con.BeginTransaction()


                For Each kv As KeyValuePair(Of String, List(Of BookItem)) In groups
                    Dim info As StatusInfo = ResolveStatus(kv.Key)
                    InsertReturningRow(con, trans, TitlesOf(kv.Value), kv.Value.Count, lblborroweddate.Text, lblduedate.Text, TransactionNo, info)

                    If isStudent AndAlso kv.Key <> "Normal" Then
                        InsertStudentPenalty(con, trans, TransactionNo, lblduedate.Text, info)
                    End If
                Next

                For Each b As BookItem In items
                    Dim info As StatusInfo = ResolveStatus(b.Choice)
                    ApplyBookStatus(con, trans, b.AccessionID, b.Title, info.AccessionStatus, True)
                    DeleteBorrowingRow(con, trans, TransactionNo, b)
                Next


                remainingAfter = CountActiveBooksTx(con, trans, TransactionNo)
                If remainingAfter = 0 Then
                    Using delReceipt As New MySqlCommand("DELETE FROM `printreceipt_tbl` WHERE `TransactionReceipt` = @transNo", con, trans)
                        delReceipt.Parameters.AddWithValue("@transNo", TransactionNo)
                        delReceipt.ExecuteNonQuery()
                    End Using
                End If

                trans.Commit()

            Catch ex As Exception
                Try
                    If trans IsNot Nothing Then trans.Rollback()
                Catch
                End Try
                MessageBox.Show("Error during book return: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End Try
        End Using

        Dim returnedTitles As String = TitlesOf(items)
        Dim statusSummary As String = String.Join(", ", New List(Of String)(groups.Keys).ToArray())

        Try
            GlobalVarsModule.LogAudit(
                actionType:="ADD",
                formName:="BOOK RETURN",
                description:=$"Returned {items.Count} book(s) for transaction {TransactionNo}. Status: {statusSummary}.",
                recordID:=TransactionNo,
                oldValue:=$"Borrower: {lblfullname.Text}",
                newValue:=$"Returned Books: {returnedTitles}"
            )
        Catch
        End Try

        RefreshOpenForms()

        Dim finalStatus As String = GetPenaltyStatus(TransactionNo)

        Dim msg As String = "Returned " & items.Count.ToString() & " book(s) successfully."
        If remainingAfter > 0 Then
            msg &= " " & remainingAfter.ToString() & " book(s) of that transaction are still unreturned."
        End If

        ResetForm()
        RefreshReturningData()
        ShowMessage(msg, MsgKind.Success)
    End Sub

    Private Sub LoadRemainingFromHistory()
        Dim histTrans As String = txttransactionreceipt.Text.Trim()
        If histTrans.Length > 12 Then
            histTrans = histTrans.Substring(histTrans.Length - 12)
        End If

        Dim activeCount As Integer = CountActiveBooks(histTrans)
        If activeCount < 0 Then Return

        If activeCount = 0 Then
            MessageBox.Show("All books in this transaction have already been returned." & Environment.NewLine & Environment.NewLine &
                            "To change the status of a returned book, change its Status and click [UPDATE]. To return another transaction, scan its receipt.",
                            "Transaction Complete", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If


        txttransactionreceipt.Text = ""
        txttransactionreceipt.Text = histTrans
    End Sub

#End Region

#Region "EDIT (change the status of an already-returned book)"

    Private Sub btnedit_Click(sender As Object, e As EventArgs) Handles btnedit.Click

        If Not loadedFromHistory OrElse currentHistoryID <= 0 Then
            MessageBox.Show("Please select a record from the history table first, then change the Status of the book(s) you want to update.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim transacReceipt As String = txttransactionreceipt.Text.Trim()

        If GetPenaltyStatus(transacReceipt) = "PENALIZED" Then
            MessageBox.Show("Cannot edit status. The penalty for this transaction has already been settled.", "Operation Not Allowed", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            ResetForm()
            Return
        End If

        Dim checkedBooks As List(Of BookItem) = CollectCheckedBooks()
        If checkedBooks.Count = 0 Then
            MessageBox.Show("Please check the book(s) you want to change.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim changed As New List(Of BookItem)
        For Each b As BookItem In checkedBooks
            If b.Choice <> b.OriginalChoice Then changed.Add(b)
        Next

        If changed.Count = 0 Then
            MessageBox.Show("No new status is selected. Change the Status of the checked book(s) first.", "Nothing to Update", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If


        Dim origBooks As New List(Of String)
        Dim borrowedDateStr As String = ""
        Dim dueDateStr As String = ""
        Dim rowFound As Boolean = False

        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()
                Using cmd As New MySqlCommand("SELECT `ReturnedBook`, `BorrowedDate`, `DueDate` FROM `returning_tbl` WHERE `ID` = @id", con)
                    cmd.Parameters.AddWithValue("@id", currentHistoryID)
                    Using rdr As MySqlDataReader = cmd.ExecuteReader()
                        If rdr.Read() Then
                            rowFound = True
                            Dim s As String = Convert.ToString(rdr("ReturnedBook"))
                            origBooks.AddRange(s.Split(New String() {" | "}, StringSplitOptions.RemoveEmptyEntries))
                            borrowedDateStr = Convert.ToString(rdr("BorrowedDate"))
                            dueDateStr = Convert.ToString(rdr("DueDate"))
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error reading the history record: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End Try

        If Not rowFound Then
            MessageBox.Show("The selected history record no longer exists. Please select it again.", "Record Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            ResetForm()
            RefreshReturningData()
            Return
        End If

        For Each b As BookItem In changed
            If Not origBooks.Contains(b.Title) Then
                MessageBox.Show("'" & b.Title & "' is no longer part of this history record. Please select the record again.", "Record Changed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                ResetForm()
                RefreshReturningData()
                Return
            End If

            If String.IsNullOrWhiteSpace(b.AccessionID) OrElse b.AccessionID = "N/A" Then
                MessageBox.Show("Cannot proceed with edit. AccessionID for '" & b.Title & "' is missing from the borrowing history.", "Accession ID Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End If
        Next

        If Not ValidateChoices(changed, dueDateStr) Then Return
        If Not ConfirmLost(changed) Then Return

        Dim oldNotes As New List(Of String)
        Dim newNotes As New List(Of String)
        Dim trans As MySqlTransaction = Nothing

        Using con As New MySqlConnection(GlobalVarsModule.connectionString)
            Try
                con.Open()
                trans = con.BeginTransaction()


                Dim groups As Dictionary(Of String, List(Of BookItem)) = GroupByChoice(changed)
                For Each kv As KeyValuePair(Of String, List(Of BookItem)) In groups
                    InsertReturningRow(con, trans, TitlesOf(kv.Value), kv.Value.Count, borrowedDateStr, dueDateStr, transacReceipt, ResolveStatus(kv.Key))
                Next


                For Each b As BookItem In changed
                    Dim info As StatusInfo = ResolveStatus(b.Choice)
                    Dim oldAcc As String = ApplyBookStatus(con, trans, b.AccessionID, b.Title, info.AccessionStatus, False)
                    oldNotes.Add($"Book: {b.Title}, Old Status: {b.OriginalChoice}, Old Accession: {oldAcc}")
                    newNotes.Add($"Book: {b.Title}, New Status: {info.BookStatus}, New Accession: {info.AccessionStatus}")
                Next


                Dim remaining As New List(Of String)(origBooks)
                For Each b As BookItem In changed
                    remaining.Remove(b.Title)
                Next

                If remaining.Count > 0 Then
                    Using updCmd As New MySqlCommand("UPDATE `returning_tbl` SET `ReturnedBook` = @newReturnedBook, `BookTotal` = @newBookTotal WHERE `ID` = @originalID", con, trans)
                        updCmd.Parameters.AddWithValue("@newReturnedBook", String.Join(" | ", remaining.ToArray()))
                        updCmd.Parameters.AddWithValue("@newBookTotal", remaining.Count)
                        updCmd.Parameters.AddWithValue("@originalID", currentHistoryID)
                        updCmd.ExecuteNonQuery()
                    End Using
                Else
                    Using delCmd As New MySqlCommand("DELETE FROM `returning_tbl` WHERE `ID` = @originalID", con, trans)
                        delCmd.Parameters.AddWithValue("@originalID", currentHistoryID)
                        delCmd.ExecuteNonQuery()
                    End Using
                End If


                Using delPenalty As New MySqlCommand("DELETE FROM `pstudent_tbl` WHERE `TransactionNumber` = @transNo", con, trans)
                    delPenalty.Parameters.AddWithValue("@transNo", transacReceipt)
                    delPenalty.ExecuteNonQuery()
                End Using

                Dim returningData As New DataTable()
                Using selCmd As New MySqlCommand("SELECT * FROM `returning_tbl` WHERE `TransactionReceipt` = @transNo AND (`Status` <> 'Normal')", con, trans)
                    selCmd.Parameters.AddWithValue("@transNo", transacReceipt)
                    Using adapter As New MySqlDataAdapter(selCmd)
                        adapter.Fill(returningData)
                    End Using
                End Using

                For Each dr As DataRow In returningData.Rows
                    Dim st As String = dr("Status").ToString()
                    If st.StartsWith("Overdue") OrElse st.Contains("Damaged") OrElse st.StartsWith("Lost") Then
                        InsertPenaltyRecord(dr, con, trans)
                    End If
                Next

                trans.Commit()

            Catch ex As Exception
                Try
                    If trans IsNot Nothing Then trans.Rollback()
                Catch
                End Try
                MessageBox.Show("Error editing status: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End Try
        End Using

        Try
            GlobalVarsModule.LogAudit(
                actionType:="UPDATE",
                formName:="RETURN FORM",
                description:=$"Edited status of {changed.Count} book(s) in transaction {transacReceipt}.",
                recordID:=transacReceipt,
                oldValue:=String.Join(" | ", oldNotes.ToArray()),
                newValue:=String.Join(" | ", newNotes.ToArray())
            )
        Catch
        End Try

        RefreshOpenForms()

        Dim msg As String = "Status updated for " & changed.Count.ToString() & " book(s) successfully."

        ResetForm()
        RefreshReturningData()
        ShowMessage(msg, MsgKind.Success)
    End Sub


    Private Sub InsertPenaltyRecord(ByVal row As DataRow, ByVal con As MySqlConnection, ByVal trans As MySqlTransaction)

        Dim borrowerTypeVal As String = If(row("Borrower") Is DBNull.Value, "", row("Borrower").ToString())
        If Not borrowerTypeVal.Trim().Equals("Student", StringComparison.OrdinalIgnoreCase) Then
            Return
        End If

        Dim insert_penalty_com As String = "INSERT INTO `pstudent_tbl` (`Borrower`, `TransactionNumber`, `Lrn`, `Name`, `DueDate`, `BookStatus`, `BorrowerStatus`) " &
                                           "VALUES (@borrowerType, @transNo, @lrn, @fullName, @dueDate, @bookStatus, @borrowerStatus)"

        Using insert_penalty_cmd As New MySqlCommand(insert_penalty_com, con, trans)
            insert_penalty_cmd.Parameters.AddWithValue("@borrowerType", row("Borrower"))
            insert_penalty_cmd.Parameters.AddWithValue("@transNo", row("TransactionReceipt"))
            insert_penalty_cmd.Parameters.AddWithValue("@lrn", row("LRN"))
            insert_penalty_cmd.Parameters.AddWithValue("@fullName", row("FullName"))
            insert_penalty_cmd.Parameters.AddWithValue("@dueDate", row("DueDate"))
            insert_penalty_cmd.Parameters.AddWithValue("@bookStatus", row("Status"))
            insert_penalty_cmd.Parameters.AddWithValue("@borrowerStatus", row("BorrowerStatus"))

            insert_penalty_cmd.ExecuteNonQuery()
        End Using
    End Sub

#End Region

#Region "CLEAR, history grid, search"

    Private Sub clear_click(sender As Object, e As EventArgs) Handles btnclear.Click
        ResetForm()
    End Sub

    Private Sub DataGridView1_RowPrePaint(sender As Object, e As DataGridViewRowPrePaintEventArgs) Handles DataGridView1.RowPrePaint
        If e.RowIndex < 0 OrElse e.RowIndex >= DataGridView1.Rows.Count Then Return

        Dim row As DataGridViewRow = DataGridView1.Rows(e.RowIndex)

        Dim borrowerStatus As String = ""
        If DataGridView1.Columns.Contains("BorrowerStatus") Then
            borrowerStatus = Convert.ToString(row.Cells("BorrowerStatus").Value).Trim().ToUpper()
        End If

        Dim bookStatus As String = ""
        If DataGridView1.Columns.Contains("Status") Then
            bookStatus = Convert.ToString(row.Cells("Status").Value).Trim().ToUpper()
        End If

        If borrowerStatus = "PENALIZED" Then
            row.DefaultCellStyle.BackColor = Color.LightGreen

        ElseIf Not String.IsNullOrWhiteSpace(bookStatus) AndAlso (bookStatus.StartsWith("OVERDUE") OrElse bookStatus.Contains("DAMAGED") OrElse bookStatus.StartsWith("LOST")) Then
            row.DefaultCellStyle.BackColor = Color.LightCoral

        Else
            row.DefaultCellStyle.BackColor = Color.SteelBlue
        End If
    End Sub

    Private Sub DataGridView1_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellClick

        If e.RowIndex < 0 OrElse e.RowIndex >= DataGridView1.Rows.Count Then
            clear_details_only()
            Return
        End If

        Dim selectedRow As DataGridViewRow = DataGridView1.Rows(e.RowIndex)
        Dim histTrans As String = ""

        IsLoadingTransaction = True
        Try
            clear_details_only()

            DataGridView1.ClearSelection()
            DataGridView1.Rows(e.RowIndex).Selected = True

            lblborrowertype.Text = selectedRow.Cells("Borrower").Value?.ToString()
            lblfullname.Text = selectedRow.Cells("FullName").Value?.ToString()
            lblbooktotal.Text = selectedRow.Cells("BookTotal").Value?.ToString()
            lblborroweddate.Text = selectedRow.Cells("BorrowedDate").Value?.ToString()
            lblduedate.Text = selectedRow.Cells("DueDate").Value?.ToString()

            lbldepartment.Text = selectedRow.Cells("Department").Value?.ToString()
            lblgrade.Text = selectedRow.Cells("Grade").Value?.ToString()
            lblsection.Text = selectedRow.Cells("Section").Value?.ToString()
            lblstrand.Text = selectedRow.Cells("Strand").Value?.ToString()

            lbllrn.Text = selectedRow.Cells("LRN").Value?.ToString()
            lblemployeeno.Text = selectedRow.Cells("EmployeeNo").Value?.ToString()

            histTrans = Convert.ToString(selectedRow.Cells("TransactionReceipt").Value)
            txttransactionreceipt.Text = histTrans
        Finally
            IsLoadingTransaction = False
        End Try

        Dim histID As Integer = 0
        Integer.TryParse(Convert.ToString(selectedRow.Cells("ID").Value), histID)

        Dim lookupTrans As String = histTrans.Trim()
        If lookupTrans.Length > 12 Then lookupTrans = lookupTrans.Substring(lookupTrans.Length - 12)


        Dim hist As List(Of BookItem) = LoadHistoryBooks(lookupTrans)

        Dim returnedBooksString As String = Convert.ToString(selectedRow.Cells("ReturnedBook").Value)
        Dim choice As String = NormalizeChoice(Convert.ToString(selectedRow.Cells("Status").Value))

        suppressGridEvents = True
        Try
            If Not String.IsNullOrWhiteSpace(returnedBooksString) Then
                Dim booksArray As String() = returnedBooksString.Split(New String() {" | "}, StringSplitOptions.RemoveEmptyEntries)
                For Each title As String In booksArray
                    Dim code As String = ""
                    Dim acc As String = "N/A"
                    For i As Integer = 0 To hist.Count - 1
                        If String.Equals(hist(i).Title, title, StringComparison.OrdinalIgnoreCase) Then
                            code = hist(i).Code
                            acc = hist(i).AccessionID
                            hist.RemoveAt(i)
                            Exit For
                        End If
                    Next
                    AddBookRow(title, code, acc, choice, False)
                Next
            End If
        Finally
            suppressGridEvents = False
        End Try

        currentHistoryID = histID
        loadedFromHistory = True
        remainingActiveCount = Math.Max(0, CountActiveBooks(lookupTrans))

        SyncSelectAll()
        UpdateActionButtons()

        If remainingActiveCount > 0 Then
            ShowMessage("History record. Change the Status, then [UPDATE]  -  or [LOAD REMAINING] for " & remainingActiveCount.ToString() & " unreturned book(s).", MsgKind.Info)
        Else
            ShowMessage("History record. Change the Status of the book(s), then click [UPDATE].", MsgKind.Info)
        End If
    End Sub

    Private Function LoadHistoryBooks(transNo As String) As List(Of BookItem)
        Dim result As New List(Of BookItem)
        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()
                Using cmd As New MySqlCommand("SELECT `BookTitle`, `ISBN`, `Barcode`, `AccessionID` FROM `borrowinghistory_tbl` WHERE `TransactionReceipt` = @transNo", con)
                    cmd.Parameters.AddWithValue("@transNo", transNo)
                    Using rdr As MySqlDataReader = cmd.ExecuteReader()
                        While rdr.Read()
                            Dim b As New BookItem()
                            b.Title = Convert.ToString(rdr("BookTitle"))
                            Dim isbn As String = Convert.ToString(rdr("ISBN"))
                            Dim barcode As String = Convert.ToString(rdr("Barcode"))
                            b.Code = If(String.IsNullOrWhiteSpace(barcode), isbn, barcode)
                            Dim acc As String = Convert.ToString(rdr("AccessionID"))
                            b.AccessionID = If(String.IsNullOrWhiteSpace(acc), "N/A", acc)
                            result.Add(b)
                        End While
                    End Using
                End Using
            End Using
        Catch

        End Try
        Return result
    End Function

    Private Sub txtsearch_TextChanged(sender As Object, e As EventArgs) Handles txtsearch.TextChanged

        HandleAutoRefreshPause(DataGridView1, txtsearch)

        Dim dt As DataTable = TryCast(DataGridView1.DataSource, DataTable)
        If dt Is Nothing Then Return

        Dim term As String = txtsearch.Text.Trim()
        If term = "" Then
            dt.DefaultView.RowFilter = ""
            Return
        End If

        Dim safe As String = EscapeLike(term)
        Dim parts As New List(Of String)
        For Each colName As String In {"FullName", "Borrower", "LRN", "EmployeeNo", "ReturnedBook", "TransactionReceipt", "Status"}
            If dt.Columns.Contains(colName) Then
                parts.Add("Convert([" & colName & "], 'System.String') LIKE '%" & safe & "%'")
            End If
        Next

        Try
            dt.DefaultView.RowFilter = String.Join(" OR ", parts.ToArray())
        Catch
            dt.DefaultView.RowFilter = ""
        End Try
    End Sub

    Private Function GetPenaltyStatus(ByVal transactionNo As String) As String
        Dim status As String = "NOT PENALIZED"
        Using con As New MySqlConnection(GlobalVarsModule.connectionString)
            Try
                con.Open()

                Dim penaltyQuery As String = "SELECT BorrowerStatus FROM pstudent_tbl WHERE TransactionNumber = @transNo LIMIT 1"
                Using cmdPenalty As New MySqlCommand(penaltyQuery, con)
                    cmdPenalty.Parameters.AddWithValue("@transNo", transactionNo)
                    Dim result As Object = cmdPenalty.ExecuteScalar()

                    If result IsNot Nothing AndAlso result IsNot DBNull.Value Then
                        Dim penaltyStatus As String = result.ToString().Trim().ToUpper()
                        If penaltyStatus = "PENALIZED" Then
                            Dim updateReturnQuery As String = "UPDATE returning_tbl SET BorrowerStatus = 'PENALIZED' WHERE TransactionReceipt = @transNo"
                            Using updateCmd As New MySqlCommand(updateReturnQuery, con)
                                updateCmd.Parameters.AddWithValue("@transNo", transactionNo)
                                updateCmd.ExecuteNonQuery()
                            End Using
                            Return "PENALIZED"
                        End If
                    End If
                End Using

                Dim purQuery As String = "SELECT COUNT(*) FROM pur_tbl WHERE TRIM(TransactionReceipt) = @transNo AND (LOWER(TRIM(Status)) = 'paid' OR LOWER(TRIM(Status)) = 'replaced book')"
                Using cmdPur As New MySqlCommand(purQuery, con)
                    cmdPur.Parameters.AddWithValue("@transNo", transactionNo.Trim())
                    Dim purCount As Integer = Convert.ToInt32(cmdPur.ExecuteScalar())
                    If purCount > 0 Then
                        Dim updateReturnQuery As String = "UPDATE returning_tbl SET BorrowerStatus = 'PENALIZED' WHERE TransactionReceipt = @transNo"
                        Using updateCmd As New MySqlCommand(updateReturnQuery, con)
                            updateCmd.Parameters.AddWithValue("@transNo", transactionNo)
                            updateCmd.ExecuteNonQuery()
                        End Using
                        Return "PENALIZED"
                    End If
                End Using

                Dim updateNotPenalized As String = "UPDATE returning_tbl SET BorrowerStatus = 'NOT PENALIZED' WHERE TransactionReceipt = @transNo"
                Using upd As New MySqlCommand(updateNotPenalized, con)
                    upd.Parameters.AddWithValue("@transNo", transactionNo)
                    upd.ExecuteNonQuery()
                End Using

                Return "NOT PENALIZED"
            Catch ex As Exception
                MessageBox.Show("Error checking penalty status: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using

        Return status
    End Function

    Private Sub DataGridView1_MouseHover(sender As Object, e As EventArgs) Handles DataGridView1.MouseHover
        PauseAutoRefresh(DataGridView1)
    End Sub

    Private Sub datagridview1_mouseleave(sender As Object, e As EventArgs) Handles DataGridView1.MouseLeave
        If pausedByScan Then Return
        ResumeAutoRefresh(DataGridView1)
    End Sub

#End Region

End Class