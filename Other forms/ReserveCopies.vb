Imports MySql.Data.MySqlClient
Imports System.Data
Imports System.Drawing

Public Class ReserveCopies

    Private Class PushRequest
        Public Property BookTitle As String
        Public Property Quantity As Integer
    End Class

    Private Sub ReserveCopies_Load(sender As Object, e As EventArgs) Handles MyBase.Load

        reserveload()
        counts()


        GlobalVarsModule.AutoRefreshGrid(DataGridView1, BuildReserveCopiesQuery(), 2000)
        AddHandler GlobalVarsModule.DatabaseUpdated, AddressOf OnDatabaseUpdated


        DataGridView1.EnableHeadersVisualStyles = False
        DataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(207, 58, 109)
        DataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        DataGridView1.ClearSelection()
        DataGridView1.AllowUserToAddRows = False
    End Sub



    Private Function BuildReserveCopiesQuery() As String
        Return "SELECT ID, TransactionNo, AccessionID, ISBN, Barcode, BookTitle, Shelf, SupplierName, Donor, Status " &
           "FROM `reservecopiess_tbl` WHERE Status = 'Reserved'"
    End Function



    Public Sub reserveload()
        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim com As String = BuildReserveCopiesQuery()
        Dim adap As New MySqlDataAdapter(com, con)
        Dim ds As New DataSet

        Try
            adap.Fill(ds, "reserve_info")
            DataGridView1.DataSource = ds.Tables("reserve_info")

            If DataGridView1.Columns.Contains("ID") Then
                DataGridView1.Columns("ID").Visible = False
            End If

            If DataGridView1.Columns.Contains("Shelf") Then
                DataGridView1.Columns("Shelf").Visible = False
            End If

        Catch ex As Exception
            MessageBox.Show("Error loading reserved copies: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

        DataGridView1.ClearSelection()
        DataGridView1.Refresh()
    End Sub



    Private Async Sub OnDatabaseUpdated()
        Try
            Dim query As String = BuildReserveCopiesQuery()
            Await GlobalVarsModule.LoadToGridAsync(DataGridView1, query)

            If DataGridView1.Columns.Contains("ID") Then
                DataGridView1.Columns("ID").Visible = False
            End If
            If DataGridView1.Columns.Contains("Shelf") Then
                DataGridView1.Columns("Shelf").Visible = False
            End If

            DataGridView1.ClearSelection()
            DataGridView1.Refresh()

        Catch ex As Exception
            MessageBox.Show("Error refreshing reserved copies: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub


    Public Sub counts()

        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)

        Try
            con.Open()


            Dim countss As String = "SELECT COUNT(*) FROM reservecopiess_tbl WHERE Status = 'Reserved'"
            Using comms As New MySqlCommand(countss, con)
                Dim count As Integer = CInt(comms.ExecuteScalar())

                lblreserve.Text = count.ToString()
            End Using

        Catch ex As Exception
            MessageBox.Show("Error updating reserved count: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            If con.State = ConnectionState.Open Then
                con.Close()
            End If
        End Try

    End Sub

    Private Sub Accession_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        DataGridView1.ClearSelection()
    End Sub

    Private Sub ReserveCopies_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown

        If e.KeyCode = Keys.Escape Then
            Me.Close()

            Accession.CheckBox1.Checked = False

        End If


    End Sub

    Private Function AskPushRequest(books As DataTable, preselectTitle As String) As PushRequest
        Dim pink As Color = Color.FromArgb(207, 58, 109)
        Dim result As PushRequest = Nothing

        Dim titles As New List(Of String)
        Dim copyCounts As New List(Of Integer)
        For Each r As DataRow In books.Rows
            titles.Add(Convert.ToString(r("BookTitle")))
            copyCounts.Add(Convert.ToInt32(r("Cnt")))
        Next

        Using f As New Form()
            f.Text = "Push to Accession"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.StartPosition = FormStartPosition.CenterParent
            f.MaximizeBox = False
            f.MinimizeBox = False
            f.ShowInTaskbar = False
            f.ClientSize = New Size(380, 214)

            Dim lblBook As New Label() With {
                .Text = "Book:",
                .AutoSize = True,
                .ForeColor = pink,
                .Font = New Font("Tahoma", 9.75F, FontStyle.Bold),
                .Location = New Point(20, 16)
            }

            Dim cmbBook As New ComboBox() With {
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .Location = New Point(20, 38),
                .Width = 340
            }
            For i As Integer = 0 To books.Rows.Count - 1
                cmbBook.Items.Add(Convert.ToString(books.Rows(i)("Display")))
            Next

            Dim lblAvail As New Label() With {
                .AutoSize = False,
                .ForeColor = Color.DimGray,
                .Font = New Font("Segoe UI", 9.0F),
                .Location = New Point(20, 68),
                .Size = New Size(340, 18)
            }

            Dim lblQty As New Label() With {
                .Text = "Quantity to push:",
                .AutoSize = True,
                .ForeColor = pink,
                .Font = New Font("Tahoma", 9.75F, FontStyle.Bold),
                .Location = New Point(20, 98)
            }

            Dim txtQty As New TextBox() With {
                .Location = New Point(20, 120),
                .Width = 120,
                .MaxLength = 4,
                .TextAlign = HorizontalAlignment.Center,
                .Font = New Font("Segoe UI", 10.5F),
                .Text = "1"
            }

            Dim btnPushNow As New Button() With {
                .Text = "PUSH",
                .Location = New Point(130, 166),
                .Size = New Size(110, 36),
                .FlatStyle = FlatStyle.Flat,
                .BackColor = pink,
                .ForeColor = Color.White,
                .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                .Cursor = Cursors.Hand
            }
            btnPushNow.FlatAppearance.BorderColor = pink

            Dim btnCancelNow As New Button() With {
                .Text = "CANCEL",
                .DialogResult = DialogResult.Cancel,
                .Location = New Point(250, 166),
                .Size = New Size(110, 36),
                .FlatStyle = FlatStyle.Flat,
                .BackColor = Color.White,
                .ForeColor = pink,
                .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                .Cursor = Cursors.Hand
            }
            btnCancelNow.FlatAppearance.BorderColor = pink

            Dim updateAvail As Action =
                Sub()
                    If cmbBook.SelectedIndex >= 0 Then
                        lblAvail.Text = "Reserved copies of this book: " & copyCounts(cmbBook.SelectedIndex).ToString()
                    Else
                        lblAvail.Text = ""
                    End If
                End Sub

            AddHandler cmbBook.SelectedIndexChanged,
                Sub(s, ev)
                    updateAvail()
                End Sub

            AddHandler txtQty.KeyPress,
                Sub(s, ev)
                    If Not Char.IsDigit(ev.KeyChar) AndAlso Not Char.IsControl(ev.KeyChar) Then
                        ev.Handled = True
                    End If
                End Sub

            AddHandler btnPushNow.Click,
                Sub(s, ev)
                    If cmbBook.SelectedIndex < 0 Then
                        MessageBox.Show("Please select a book.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        Return
                    End If

                    Dim qty As Integer
                    If Not Integer.TryParse(txtQty.Text.Trim(), qty) OrElse qty < 1 Then
                        MessageBox.Show("Please enter a quantity of at least 1.", "Invalid Quantity", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        txtQty.Focus()
                        Return
                    End If

                    Dim maxQty As Integer = copyCounts(cmbBook.SelectedIndex)

                    If qty > maxQty Then
                        MessageBox.Show($"There are only {maxQty} reserved copy(ies) of this book.", "Quantity Too High", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        txtQty.Focus()
                        Return
                    End If

                    result = New PushRequest With {
                        .BookTitle = titles(cmbBook.SelectedIndex),
                        .Quantity = qty
                    }
                    f.DialogResult = DialogResult.OK
                End Sub

            f.Controls.Add(lblBook)
            f.Controls.Add(cmbBook)
            f.Controls.Add(lblAvail)
            f.Controls.Add(lblQty)
            f.Controls.Add(txtQty)
            f.Controls.Add(btnPushNow)
            f.Controls.Add(btnCancelNow)
            f.AcceptButton = btnPushNow
            f.CancelButton = btnCancelNow

            Dim startIndex As Integer = 0
            If preselectTitle <> "" Then
                For i As Integer = 0 To titles.Count - 1
                    If String.Equals(titles(i), preselectTitle, StringComparison.OrdinalIgnoreCase) Then
                        startIndex = i
                        Exit For
                    End If
                Next
            End If
            cmbBook.SelectedIndex = startIndex

            updateAvail()

            If f.ShowDialog(Me) <> DialogResult.OK Then
                Return Nothing
            End If
        End Using

        Return result
    End Function

    Private Sub btnpush_Click(sender As Object, e As EventArgs) Handles btnpush.Click

        For Each form In Application.OpenForms
            If TypeOf form Is TransactionNumber Then
                Dim load = DirectCast(form, TransactionNumber)
                load.LoadTransactions()

            End If
        Next

        Dim books As New DataTable()

        Try
            Using conTitles As New MySqlConnection(GlobalVarsModule.connectionString)
                conTitles.Open()
                Dim titlesSql As String =
                    "SELECT TRIM(BookTitle) AS BookTitle, COUNT(*) AS Cnt FROM `reservecopiess_tbl` " &
                    "WHERE Status = 'Reserved' GROUP BY TRIM(BookTitle) ORDER BY TRIM(BookTitle)"
                Using da As New MySqlDataAdapter(titlesSql, conTitles)
                    da.Fill(books)
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error loading reserved books: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End Try

        If books.Rows.Count = 0 Then
            MessageBox.Show("There are no reserved copies to push.", "No Reserved Copies", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        books.Columns.Add("Display", GetType(String))
        For Each r As DataRow In books.Rows
            r("Display") = $"{r("BookTitle")}  ({r("Cnt")} reserved)"
        Next

        Dim preselect As String = ""
        If DataGridView1.SelectedRows.Count > 0 Then
            preselect = Convert.ToString(DataGridView1.SelectedRows(0).Cells("BookTitle").Value).Trim()
        End If

        Dim request As PushRequest = AskPushRequest(books, preselect)
        If request Is Nothing Then Return

        Dim bookTitle As String = request.BookTitle
        Dim qty As Integer = request.Quantity
        Dim defaultStatus As String = "Available"
        Dim pushedIds As New List(Of String)

        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim transaction As MySqlTransaction = Nothing

        Try
            con.Open()
            transaction = con.BeginTransaction()

            Dim copies As New DataTable()
            Dim selectSql As String =
                "SELECT ID, TransactionNo, AccessionID, ISBN, Barcode, BookTitle, Shelf, SupplierName, Donor " &
                "FROM `reservecopiess_tbl` WHERE Status = 'Reserved' AND TRIM(BookTitle) = TRIM(@t) " &
                "ORDER BY ID ASC LIMIT " & qty.ToString()

            Using selCmd As New MySqlCommand(selectSql, con, transaction)
                selCmd.Parameters.AddWithValue("@t", bookTitle)
                Using da As New MySqlDataAdapter(selCmd)
                    da.Fill(copies)
                End Using
            End Using

            If copies.Rows.Count < qty Then
                Throw New Exception($"Only {copies.Rows.Count} reserved copy(ies) of this book are available now. Please try again.")
            End If

            For Each copy As DataRow In copies.Rows
                Dim reserveID As Integer = Convert.ToInt32(copy("ID"))
                Dim accID As String = Convert.ToString(copy("AccessionID"))
                Dim tranNo As String = Convert.ToString(copy("TransactionNo"))
                Dim isbn As Object = copy("ISBN")
                Dim barcode As Object = copy("Barcode")
                Dim copyTitle As String = Convert.ToString(copy("BookTitle"))
                Dim shelf As String = Convert.ToString(copy("Shelf"))
                Dim supplierName As String = Convert.ToString(copy("SupplierName"))
                Dim donor As String = Convert.ToString(copy("Donor"))

                Dim insertAcs As String = "INSERT INTO `acession_tbl` (`TransactionNo`, `AccessionID`, `ISBN`, `Barcode`, `BookTitle`, `Shelf`, `SupplierName`,`Donor`, `Status`) " &
                                          "VALUES (@TransactionNo, @AccessionID, @ISBN, @Barcode, @BookTitle, @Shelf, @SupplierName, @donor, @Status)"

                Using ins As New MySqlCommand(insertAcs, con, transaction)
                    ins.Parameters.AddWithValue("@TransactionNo", tranNo)
                    ins.Parameters.AddWithValue("@AccessionID", accID)
                    ins.Parameters.AddWithValue("@ISBN", If(IsDBNull(isbn), CType(DBNull.Value, Object), isbn))
                    ins.Parameters.AddWithValue("@Barcode", If(IsDBNull(barcode), CType(DBNull.Value, Object), barcode))
                    ins.Parameters.AddWithValue("@BookTitle", copyTitle)
                    ins.Parameters.AddWithValue("@Shelf", shelf)
                    ins.Parameters.AddWithValue("@SupplierName", supplierName)
                    ins.Parameters.AddWithValue("@donor", donor)
                    ins.Parameters.AddWithValue("@Status", defaultStatus)
                    ins.ExecuteNonQuery()
                End Using

                Dim insertAvailable As String = "INSERT INTO available_tbl (`ISBN`, `Barcode`, `AccessionID`, `BookTitle`, `Shelf`, `Status`) " &
                                               "VALUES (@ISBN_Avail, @Barcode_Avail, @AccessionID_Avail, @BookTitle_Avail, @Shelf_Avail, @Status_Avail)"

                Using insertAvailCmd As New MySqlCommand(insertAvailable, con, transaction)
                    insertAvailCmd.Parameters.AddWithValue("@AccessionID_Avail", accID)
                    insertAvailCmd.Parameters.AddWithValue("@ISBN_Avail", If(IsDBNull(isbn), CType(DBNull.Value, Object), isbn))
                    insertAvailCmd.Parameters.AddWithValue("@Barcode_Avail", If(IsDBNull(barcode), CType(DBNull.Value, Object), barcode))
                    insertAvailCmd.Parameters.AddWithValue("@BookTitle_Avail", copyTitle)
                    insertAvailCmd.Parameters.AddWithValue("@Shelf_Avail", shelf)
                    insertAvailCmd.Parameters.AddWithValue("@Status_Avail", defaultStatus)
                    insertAvailCmd.ExecuteNonQuery()
                End Using

                Dim dilit As String = "DELETE FROM `reservecopiess_tbl` WHERE ID = @ReserveID"
                Using com As New MySqlCommand(dilit, con, transaction)
                    com.Parameters.AddWithValue("@ReserveID", reserveID)
                    com.ExecuteNonQuery()
                End Using

                pushedIds.Add(accID)
            Next

            transaction.Commit()


            For Each pushedId As String In pushedIds
                GlobalVarsModule.LogAudit(
                    actionType:="UPDATE",
                    formName:="RESERVE COPIES FORM",
                    description:=$"Pushed reserved copy (Acc. ID: {pushedId}, Title: {bookTitle}) back to Available status.",
                    recordID:=pushedId,
                    oldValue:="Reserved",
                    newValue:="Available"
                )
            Next

            For Each form In Application.OpenForms
                If TypeOf form Is AuditTrail Then
                    DirectCast(form, AuditTrail).refreshaudit()
                End If
            Next

            MessageBox.Show($"{qty} copy(ies) of '{bookTitle}' have been successfully pushed back to the accession form and are now Available.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)
            reserveload()
            counts()


            For Each form In Application.OpenForms
                If TypeOf form Is AvailableBooks Then
                    Dim avail = DirectCast(form, AvailableBooks)
                    avail.refreshavail()
                    avail.counts()
                End If

                If TypeOf form Is Accession Then
                    Dim accessionForm = DirectCast(form, Accession)
                    accessionForm.RefreshAccessionData()

                    accessionForm.btnview.Visible = True
                    accessionForm.CheckBox1.Checked = False
                End If
            Next





        Catch ex As Exception
            If transaction IsNot Nothing Then
                Try
                    transaction.Rollback()
                Catch rollEx As Exception

                End Try
            End If
            MessageBox.Show("Error pushing back copy: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)

        Finally
            If con.State = ConnectionState.Open Then
                con.Close()
            End If
        End Try

    End Sub



    Private Sub txtsearch_TextChanged(sender As Object, e As EventArgs) Handles txtsearch.TextChanged

        HandleAutoRefreshPause(DataGridView1, txtsearch)

        Dim dt As DataTable = DirectCast(DataGridView1.DataSource, DataTable)
        If dt IsNot Nothing Then
            If txtsearch.Text.Trim() <> "" Then
                Dim filter As String = String.Format("BookTitle LIKE '*{0}*'", txtsearch.Text.Trim())
                dt.DefaultView.RowFilter = filter
            Else
                dt.DefaultView.RowFilter = ""
            End If
        End If

    End Sub

    Private Sub ReserveCopies_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing

        For Each form In Application.OpenForms
            If TypeOf form Is MainForm Then
                Dim load = DirectCast(form, MainForm)
                load.loadsu()
            End If
        Next

        Accession.CheckBox1.Checked = False
        Accession.btnview.Visible = True

    End Sub

    Private Sub btnpush_MouseHover(sender As Object, e As EventArgs) Handles btnpush.MouseHover
        Me.Cursor = Cursors.Hand
    End Sub

    Private Sub btnpush_MouseLeave(sender As Object, e As EventArgs) Handles btnpush.MouseLeave
        Me.Cursor = Cursors.Default
    End Sub

    Private Sub DataGridView1_MouseHover(sender As Object, e As EventArgs) Handles DataGridView1.MouseHover
        PauseAutoRefresh(DataGridView1)
    End Sub

    Private Sub datagridview1_mouseleave(sender As Object, e As EventArgs) Handles DataGridView1.MouseLeave
        ResumeAutoRefresh(DataGridView1)
    End Sub

End Class