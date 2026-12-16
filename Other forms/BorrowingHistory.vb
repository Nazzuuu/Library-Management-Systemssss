Imports System.Data
Imports MySql.Data.MySqlClient

Public Class BorrowingHistory

    Private Const PAGE_SIZE As Integer = 50

    Private currentPage As Integer = 1
    Private totalPages As Integer = 1

    Private pnlPager As Panel
    Private ReadOnly btnPrev As New Button()
    Private ReadOnly btnNext As New Button()
    Private ReadOnly lblPage As New Label()
    Private ReadOnly refreshTimer As New System.Windows.Forms.Timer() With {.Interval = 2000}

    Private Sub BorrowingHistory_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        SetupPager()
        SetupGridStyle()

        RemoveHandler refreshTimer.Tick, AddressOf RefreshTick
        AddHandler refreshTimer.Tick, AddressOf RefreshTick
        RemoveHandler GlobalVarsModule.DatabaseUpdated, AddressOf OnDatabaseUpdated
        AddHandler GlobalVarsModule.DatabaseUpdated, AddressOf OnDatabaseUpdated

        refreshhistory()
    End Sub

    Public Sub refreshhistory()
        refreshTimer.Stop()
        If LoadPage() Then refreshTimer.Start()
    End Sub

    Private Function LoadPage() As Boolean
        Try
            Dim dt As New DataTable()
            Dim search As String = txtsearch.Text.Trim().Replace("\", "\\").Replace("%", "\%").Replace("_", "\_")
            Dim where As String = "WHERE CONCAT_WS(' ', Borrower, BookTitle, Name, Status) LIKE @Search "

            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()

                Using countCmd As New MySqlCommand("SELECT COUNT(*) FROM borrowinghistory_tbl " & where, con)
                    countCmd.Parameters.AddWithValue("@Search", "%" & search & "%")
                    Dim total As Integer = Convert.ToInt32(countCmd.ExecuteScalar())
                    totalPages = Math.Max(1, (total + PAGE_SIZE - 1) \ PAGE_SIZE)
                End Using

                currentPage = Math.Max(1, Math.Min(currentPage, totalPages))

                Dim query As String =
                    "SELECT * FROM borrowinghistory_tbl " & where &
                    "ORDER BY " & ReportFilterBar.ParseDate("BorrowedDate") & " DESC, TransactionReceipt DESC, BookTitle " &
                    "LIMIT " & PAGE_SIZE.ToString() & " OFFSET " & ((currentPage - 1) * PAGE_SIZE).ToString()

                Using cmd As New MySqlCommand(query, con)
                    cmd.Parameters.AddWithValue("@Search", "%" & search & "%")

                    Using adapter As New MySqlDataAdapter(cmd)
                        adapter.Fill(dt)
                    End Using
                End Using
            End Using


            Dim current As DataTable = TryCast(DataGridView1.DataSource, DataTable)

            If current Is Nothing OrElse Not current.AsEnumerable().SequenceEqual(dt.AsEnumerable(), DataRowComparer.Default) Then
                DataGridView1.DataSource = dt
                DataGridView1.ClearSelection()
            End If

            lblPage.Text = "Page " & currentPage.ToString() & " of " & totalPages.ToString()
            btnPrev.Enabled = currentPage > 1
            btnNext.Enabled = currentPage < totalPages
            Return True

        Catch ex As Exception
            refreshTimer.Stop()
            MessageBox.Show("Error loading Borrowing History: " & ex.Message,
                            "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function

    Private Sub SetupPager()
        If pnlPager IsNot Nothing Then Return

        pnlPager = New Panel() With {.Height = 40}

        Dim flow As New FlowLayoutPanel() With {.AutoSize = True, .WrapContents = False}

        For Each btn As Button In New Button() {btnPrev, btnNext}
            btn.Size = New Size(40, 30)
            btn.BackColor = Color.FromArgb(207, 58, 109)
            btn.ForeColor = Color.White
            btn.FlatStyle = FlatStyle.Flat
            btn.Cursor = Cursors.Hand
        Next

        btnPrev.Text = "<"
        btnNext.Text = ">"
        lblPage.Size = New Size(120, 30)
        lblPage.TextAlign = ContentAlignment.MiddleCenter
        lblPage.ForeColor = Color.FromArgb(207, 58, 109)
        lblPage.Font = New Font("Tahoma", 9.75F, FontStyle.Bold)

        flow.Controls.AddRange(New Control() {btnPrev, lblPage, btnNext})
        pnlPager.Controls.Add(flow)


        AddHandler pnlPager.Resize, Sub() flow.Location = New Point((pnlPager.Width - flow.Width) \ 2, 2)
        AddHandler flow.SizeChanged, Sub() flow.Location = New Point((pnlPager.Width - flow.Width) \ 2, 2)

        AddHandler btnPrev.Click, AddressOf PreviousPage
        AddHandler btnNext.Click, AddressOf NextPage

        Dim host As Control = DataGridView1.Parent

        If DataGridView1.Dock = DockStyle.Fill Then
            pnlPager.Dock = DockStyle.Bottom
            host.Controls.Add(pnlPager)
            DataGridView1.BringToFront()
        Else

            DataGridView1.Height -= pnlPager.Height
            pnlPager.SetBounds(DataGridView1.Left, DataGridView1.Bottom, DataGridView1.Width, pnlPager.Height)

            Dim anchors As AnchorStyles = DataGridView1.Anchor
            If (anchors And AnchorStyles.Bottom) = AnchorStyles.Bottom Then
                anchors = anchors And Not AnchorStyles.Top
            End If
            pnlPager.Anchor = anchors

            host.Controls.Add(pnlPager)
            pnlPager.BringToFront()
        End If
    End Sub

    Private Sub PreviousPage(sender As Object, e As EventArgs)
        currentPage -= 1
        refreshhistory()
    End Sub

    Private Sub NextPage(sender As Object, e As EventArgs)
        currentPage += 1
        refreshhistory()
    End Sub

    Private Sub RefreshTick(sender As Object, e As EventArgs)

        If Not Me.Visible Then Return
        If DataGridView1.ClientRectangle.Contains(DataGridView1.PointToClient(Cursor.Position)) Then Return

        LoadPage()
    End Sub

    Private Sub OnDatabaseUpdated()
        LoadPage()
    End Sub

    Private Sub SetupGridStyle()
        With DataGridView1
            .EnableHeadersVisualStyles = False
            .ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(207, 58, 109)
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 10, FontStyle.Bold)
        End With
    End Sub

    Private Sub BorrowingHistory_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        DataGridView1.ClearSelection()
    End Sub

    Private Sub txtsearch_TextChanged(sender As Object, e As EventArgs) Handles txtsearch.TextChanged
        currentPage = 1
        refreshhistory()
    End Sub

    Private Sub BorrowingHistory_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
        refreshTimer.Stop()
        RemoveHandler GlobalVarsModule.DatabaseUpdated, AddressOf OnDatabaseUpdated
    End Sub

End Class