Imports MySql.Data.MySqlClient
Imports System.Drawing
Imports System.Windows.Forms

Public Class AuditTrail

    Private Const PAGE_SIZE As Integer = 50

    Private isFormReady As Boolean = False
    Private currentPage As Integer = 1
    Private totalPages As Integer = 1
    Private currentRole As String = "All"

    Private Sub AuditTrail_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Try
            cbfilter.Items.Clear()
            cbfilter.Items.Add("All")
            cbfilter.Items.Add("Librarian")
            cbfilter.Items.Add("Assistant Librarian")
            cbfilter.Items.Add("Staff")
            cbfilter.SelectedIndex = 0

            refreshaudit()

        Catch ex As Exception
            MessageBox.Show("Error during form load: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub



    Private Async Sub AuditTrail_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        Try
            Await Task.Delay(300)

            GlobalVarsModule.AutoRefreshGrid(DataGridView1, BuildPageQuery(currentRole, currentPage), 2000)
            AddHandler GlobalVarsModule.DatabaseUpdated, AddressOf OnDatabaseUpdated_Audit

            isFormReady = True

        Catch ex As Exception

        End Try
    End Sub


    Private Function BuildPageQuery(role As String, page As Integer) As String
        Dim query As String = "SELECT * FROM `audit_trail_tbl`"
        If role <> "All" Then
            query &= " WHERE Role = '" & role.Replace("'", "''") & "'"
        End If
        query &= " ORDER BY DateTime DESC LIMIT " & PAGE_SIZE.ToString() & " OFFSET " & ((page - 1) * PAGE_SIZE).ToString()
        Return query
    End Function

    Private Function GetTotalRows(role As String) As Integer
        Using con As New MySqlConnection(GlobalVarsModule.connectionString)
            con.Open()
            Dim sql As String = "SELECT COUNT(*) FROM `audit_trail_tbl`"
            If role <> "All" Then sql &= " WHERE Role = @Role"

            Using cmd As New MySqlCommand(sql, con)
                If role <> "All" Then cmd.Parameters.AddWithValue("@Role", role)
                Return Convert.ToInt32(cmd.ExecuteScalar())
            End Using
        End Using
    End Function

    Private Sub SetTotalRows(total As Integer)
        totalPages = Math.Max(1, (total + PAGE_SIZE - 1) \ PAGE_SIZE)
        If currentPage > totalPages Then currentPage = totalPages
        If currentPage < 1 Then currentPage = 1
    End Sub

    Private Sub UpdatePager()
        lblpage.Text = "Page " & currentPage.ToString() & " of " & totalPages.ToString()
        btnprev.Enabled = currentPage > 1
        btnnext.Enabled = currentPage < totalPages
    End Sub


    Public Sub refreshaudit(Optional ByVal selectedRole As String = "All")
        If selectedRole <> currentRole Then currentPage = 1
        currentRole = selectedRole

        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim ds As New DataSet

        Try
            SetTotalRows(GetTotalRows(currentRole))

            Dim adap As New MySqlDataAdapter()
            adap.SelectCommand = New MySqlCommand(BuildPageQuery(currentRole, currentPage), con)

            adap.Fill(ds, "INFO")
            DataGridView1.DataSource = ds.Tables("INFO")

            If DataGridView1.Columns.Contains("ID") Then
                DataGridView1.Columns("ID").Visible = False
            End If

            If DataGridView1.Columns.Contains("DateTime") Then
                DataGridView1.Sort(DataGridView1.Columns("DateTime"), System.ComponentModel.ListSortDirection.Descending)
            End If

            DataGridView1.EnableHeadersVisualStyles = False
            DataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(207, 58, 109)
            DataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            DataGridView1.ClearSelection()

            UpdatePager()

        Catch ex As Exception
            MessageBox.Show("Error loading audit trail: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub


    Private Async Sub OnDatabaseUpdated_Audit()
        Try
            If Not IsHandleCreated OrElse Not isFormReady Then Exit Sub

            Dim role As String = currentRole
            Dim total As Integer = Await Task.Run(Function() GetTotalRows(role))
            SetTotalRows(total)
            UpdatePager()

            Await GlobalVarsModule.LoadToGridAsync(DataGridView1, BuildPageQuery(currentRole, currentPage))
            DataGridView1.ClearSelection()
        Catch
        End Try
    End Sub


    Private Sub GoToPage()
        refreshaudit(currentRole)

        If IsHandleCreated Then
            GlobalVarsModule.AutoRefreshGrid(DataGridView1, BuildPageQuery(currentRole, currentPage), 2000)
        End If
    End Sub

    Private Sub btnprev_Click(sender As Object, e As EventArgs) Handles btnprev.Click
        If currentPage <= 1 Then Exit Sub
        currentPage -= 1
        GoToPage()
    End Sub

    Private Sub btnnext_Click(sender As Object, e As EventArgs) Handles btnnext.Click
        If currentPage >= totalPages Then Exit Sub
        currentPage += 1
        GoToPage()
    End Sub


    Private Sub cbfilter_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cbfilter.SelectedIndexChanged
        If Not isFormReady Then Exit Sub
        If cbfilter.SelectedItem IsNot Nothing Then
            Dim selectedValue As String = cbfilter.SelectedItem.ToString()
            refreshaudit(selectedValue)

            If IsHandleCreated Then
                GlobalVarsModule.AutoRefreshGrid(DataGridView1, BuildPageQuery(currentRole, currentPage), 2000)
            End If
        End If
    End Sub

    Private Sub DataGridView1_MouseHover(sender As Object, e As EventArgs) Handles DataGridView1.MouseHover
        PauseAutoRefresh(DataGridView1)
    End Sub

    Private Sub datagridview1_mouseleave(sender As Object, e As EventArgs) Handles DataGridView1.MouseLeave
        ResumeAutoRefresh(DataGridView1)
    End Sub

End Class