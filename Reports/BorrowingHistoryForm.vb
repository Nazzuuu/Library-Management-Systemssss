Imports Microsoft.Reporting.WinForms
Imports MySql.Data.MySqlClient
Imports System.Reflection
Imports System.Data

Public Class BorrowingHistoryForm
    Inherits Form

    Private Const PAGE_SIZE As Integer = 50
    Private WithEvents reportViewer As New ReportViewer()
    Private ReadOnly filterBar As New ReportFilterBar()
    Private currentPage As Integer = 1
    Private totalPages As Integer = 1
    Private isLoading As Boolean = False

    Public Sub New()
        InitializeComponent()
        Me.Text = "Borrowing History Report"
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.ClientSize = New Size(900, 600)
        reportViewer.Dock = DockStyle.Fill
        reportViewer.Name = "ReportViewer1"
        Me.Controls.Add(reportViewer)
        reportViewer.BringToFront()

        Me.Controls.Add(filterBar)
        AddHandler filterBar.FiltersChanged, AddressOf OnFiltersChanged
    End Sub

    Private Async Sub BorrowingHistoryForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Try
            Dim assembly As Assembly = Assembly.GetExecutingAssembly()
            Dim rdlcResource As String = "Library_Management_Systemssss.rptBorrowing.rdlc"

            Using stream = assembly.GetManifestResourceStream(rdlcResource)
                If stream Is Nothing Then
                    Throw New Exception($"Embedded RDLC not found: {rdlcResource}")
                End If
                reportViewer.LocalReport.LoadReportDefinition(stream)
            End Using

            Await LoadPageAsync()

        Catch ex As Exception
            MessageBox.Show("Error loading Borrowing History report: " & ex.Message,
                            "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Async Function LoadPageAsync() As Task
        isLoading = True
        UpdatePager()

        Try
            Dim dt As New DataTable()
            Dim historyWhere As String = "WHERE Status = 'Granted' AND " &
                ReportFilterBar.Conditions("Borrower",
                                           "Name, BookTitle, TransactionReceipt, ISBN, Barcode, AccessionID",
                                           ReportFilterBar.ParseDate("BorrowedDate"))

            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                Await con.OpenAsync()

                Using countCmd As New MySqlCommand("SELECT COUNT(*) FROM borrowinghistory_tbl " & historyWhere & ";", con)
                    filterBar.AddParameters(countCmd)
                    Dim total As Integer = Convert.ToInt32(Await countCmd.ExecuteScalarAsync())
                    totalPages = Math.Max(1, (total + PAGE_SIZE - 1) \ PAGE_SIZE)
                End Using

                If currentPage > totalPages Then currentPage = totalPages
                If currentPage < 1 Then currentPage = 1

                Dim query As String =
                    "SELECT Borrower, ISBN, Barcode, AccessionID, BookTitle, Name, BorrowedDate, DueDate, TransactionReceipt " &
                    "FROM borrowinghistory_tbl " &
                    historyWhere &
                    "ORDER BY BorrowedDate DESC " &
                    "LIMIT " & PAGE_SIZE.ToString() & " OFFSET " & ((currentPage - 1) * PAGE_SIZE).ToString() & ";"

                Using cmd As New MySqlCommand(query, con)
                    filterBar.AddParameters(cmd)

                    Using adapter As New MySqlDataAdapter(cmd)
                        adapter.Fill(dt)
                    End Using
                End Using
            End Using

            reportViewer.LocalReport.DataSources.Clear()

            Dim rds As New ReportDataSource("DataSet_Borrow", dt)
            reportViewer.LocalReport.DataSources.Add(rds)

            reportViewer.RefreshReport()

        Catch ex As Exception
            MessageBox.Show("Error loading Borrowing History report: " & ex.Message,
                            "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            isLoading = False
            UpdatePager()
        End Try
    End Function

    Private Sub UpdatePager()
        lblpage.Text = "Page " & currentPage.ToString() & " of " & totalPages.ToString()
        btnprev.Enabled = Not isLoading AndAlso currentPage > 1
        btnnext.Enabled = Not isLoading AndAlso currentPage < totalPages
    End Sub

    Private Async Sub OnFiltersChanged(sender As Object, e As EventArgs)
        If isLoading Then
            filterBar.Restart()
            Exit Sub
        End If

        currentPage = 1
        Await LoadPageAsync()
    End Sub

    Private Async Sub btnprev_Click(sender As Object, e As EventArgs) Handles btnprev.Click
        If isLoading OrElse currentPage <= 1 Then Exit Sub
        currentPage -= 1
        Await LoadPageAsync()
    End Sub

    Private Async Sub btnnext_Click(sender As Object, e As EventArgs) Handles btnnext.Click
        If isLoading OrElse currentPage >= totalPages Then Exit Sub
        currentPage += 1
        Await LoadPageAsync()
    End Sub
End Class