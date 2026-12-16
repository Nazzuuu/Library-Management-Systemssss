Imports Microsoft.Reporting.WinForms
Imports MySql.Data.MySqlClient
Imports System.Reflection
Imports System.Data

Public Class LostDamagedBooksForm
    Inherits Form

    Private Const PAGE_SIZE As Integer = 50

    Private ReadOnly reportType As String
    Private WithEvents reportViewer As New ReportViewer()
    Private ReadOnly filterBar As New ReportFilterBar()
    Private currentPage As Integer = 1
    Private totalPages As Integer = 1
    Private isLoading As Boolean = False

    Public Sub New(reportType As String)
        InitializeComponent()
        Me.reportType = reportType
        Me.Text = If(reportType = "LostBooks", "Lost Books Report", "Damaged Books Report")
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.ClientSize = New Size(900, 700)
        reportViewer.Dock = DockStyle.Fill
        reportViewer.Name = "ReportViewer1"
        Me.Controls.Add(reportViewer)
        reportViewer.BringToFront()

        Me.Controls.Add(filterBar)
        AddHandler filterBar.FiltersChanged, AddressOf OnFiltersChanged
    End Sub

    Private Async Sub LostDamagedBooksForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Try
            Dim assembly As Assembly = Assembly.GetExecutingAssembly()
            Dim rdlcResource As String = If(reportType = "LostBooks",
                                            "Library_Management_Systemssss.rptLostBooks.rdlc",
                                            "Library_Management_Systemssss.rptDamagedBooks.rdlc")

            Using stream = assembly.GetManifestResourceStream(rdlcResource)
                If stream Is Nothing Then
                    Throw New Exception($"Embedded RDLC not found: {rdlcResource}")
                End If
                reportViewer.LocalReport.LoadReportDefinition(stream)
            End Using

            Await LoadPageAsync()

        Catch ex As Exception
            MessageBox.Show("Error loading report: " & ex.Message, "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Async Function LoadPageAsync() As Task
        isLoading = True
        UpdatePager()

        Try
            Dim dt As New DataTable()
            Dim statusFilter As String = If(reportType = "LostBooks", "%Lost%", "%Damage%")

            Dim source As String = "(SELECT Borrower, FullName, ReturnedBook, BorrowedDate, DueDate, ReturnDate, TransactionReceipt, Status " &
                                   "FROM returning_tbl WHERE Status LIKE @Status " &
                                   "UNION ALL " &
                                   "SELECT p.Borrower, p.Name, NULL, NULL, p.DueDate, NULL, p.TransactionNumber, p.BookStatus " &
                                   "FROM pstudent_tbl p WHERE p.BookStatus LIKE @Status " &
                                   "AND NOT EXISTS (SELECT 1 FROM returning_tbl r " &
                                   "WHERE r.TransactionReceipt = p.TransactionNumber AND r.Status LIKE @Status)) AS report"

            source &= " WHERE " &
                ReportFilterBar.Conditions("report.Borrower",
                                           "report.FullName, report.ReturnedBook, report.TransactionReceipt",
                                           "COALESCE(" & ReportFilterBar.ParseDate("report.ReturnDate") & ", " &
                                           ReportFilterBar.ParseDate("report.DueDate") & ")")

            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                Await con.OpenAsync()

                Using countCmd As New MySqlCommand("SELECT COUNT(*) FROM " & source & ";", con)
                    countCmd.Parameters.AddWithValue("@Status", statusFilter)
                    filterBar.AddParameters(countCmd)
                    Dim total As Integer = Convert.ToInt32(Await countCmd.ExecuteScalarAsync())
                    totalPages = Math.Max(1, (total + PAGE_SIZE - 1) \ PAGE_SIZE)
                End Using

                If currentPage > totalPages Then currentPage = totalPages
                If currentPage < 1 Then currentPage = 1

                Dim query As String = "SELECT * FROM " & source & " ORDER BY TransactionReceipt DESC " &
                                      "LIMIT " & PAGE_SIZE.ToString() & " OFFSET " & ((currentPage - 1) * PAGE_SIZE).ToString() & ";"

                Using cmd As New MySqlCommand(query, con)
                    cmd.Parameters.AddWithValue("@Status", statusFilter)
                    filterBar.AddParameters(cmd)

                    Using adapter As New MySqlDataAdapter(cmd)
                        adapter.Fill(dt)
                    End Using
                End Using
            End Using

            reportViewer.LocalReport.DataSources.Clear()

            Dim rds As New ReportDataSource("DataSet_Penalty", dt)
            reportViewer.LocalReport.DataSources.Add(rds)

            reportViewer.RefreshReport()

        Catch ex As Exception
            MessageBox.Show("Error loading report: " & ex.Message, "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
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