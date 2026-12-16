Imports Microsoft.Reporting.WinForms
Imports MySql.Data.MySqlClient
Imports System.Reflection
Imports System.Data

Public Class LogHistoryForm
    Inherits Form

    Private Const PAGE_SIZE As Integer = 50
    Private Const FROM_JOIN As String =
        "FROM oras_tbl o " &
        "LEFT JOIN borrower_tbl b ON o.LRN = b.LRN OR o.EmployeeNo = b.EmployeeNo "

    Private WithEvents reportViewer As New ReportViewer()
    Private ReadOnly filterBar As New ReportFilterBar()
    Private currentPage As Integer = 1
    Private totalPages As Integer = 1
    Private isLoading As Boolean = False

    Public Sub New()
        InitializeComponent()
        Me.Text = "ORAS Log History Report"
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.ClientSize = New Size(900, 600)

        reportViewer.Dock = DockStyle.Fill
        reportViewer.Name = "ReportViewer1"
        Me.Controls.Add(reportViewer)
        reportViewer.BringToFront()

        Me.Controls.Add(filterBar)
        AddHandler filterBar.FiltersChanged, AddressOf OnFiltersChanged
    End Sub

    Private Async Sub LogHistoryForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Try
            Dim asm As Assembly = Assembly.GetExecutingAssembly()
            Dim rdlcResource As String =
                "Library_Management_Systemssss.rptActivityLogs.rdlc"

            Using stream = asm.GetManifestResourceStream(rdlcResource)
                If stream Is Nothing Then
                    Throw New Exception("Embedded RDLC not found: " & rdlcResource)
                End If
                reportViewer.LocalReport.LoadReportDefinition(stream)
            End Using

            Await LoadPageAsync()

        Catch ex As Exception
            MessageBox.Show("Error loading Log History report: " & ex.Message,
                            "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Async Function LoadPageAsync() As Task
        isLoading = True
        UpdatePager()

        Try
            Dim dt As New DataTable()
            Dim logWhere As String = "WHERE " &
                ReportFilterBar.Conditions("COALESCE(o.Borrower, b.Borrower, '')",
                                           "COALESCE(o.FirstName, b.FirstName), COALESCE(o.LastName, b.LastName), " &
                                           "COALESCE(o.LRN, b.LRN), COALESCE(o.EmployeeNo, b.EmployeeNo), " &
                                           "COALESCE(o.Department, b.Department)",
                                           ReportFilterBar.ParseDate("o.TimeIn"))

            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                Await con.OpenAsync()

                Using countCmd As New MySqlCommand("SELECT COUNT(*) " & FROM_JOIN & logWhere & ";", con)
                    filterBar.AddParameters(countCmd)
                    Dim total As Integer = Convert.ToInt32(Await countCmd.ExecuteScalarAsync())
                    totalPages = Math.Max(1, (total + PAGE_SIZE - 1) \ PAGE_SIZE)
                End Using

                If currentPage > totalPages Then currentPage = totalPages
                If currentPage < 1 Then currentPage = 1

                Dim query As String =
                    "SELECT " &
                    "COALESCE(o.Borrower, b.Borrower, '') AS Borrower, " &
                    "COALESCE(o.LRN, b.LRN, '') AS LRN, " &
                    "COALESCE(o.EmployeeNo, b.EmployeeNo, '') AS EmployeeNo, " &
                    "COALESCE(o.FirstName, b.FirstName, '') AS FirstName, " &
                    "COALESCE(o.LastName, b.LastName, '') AS LastName, " &
                    "CASE WHEN (COALESCE(o.MiddleInitial, b.MiddleInitial) IS NULL OR TRIM(COALESCE(o.MiddleInitial, b.MiddleInitial)) = '') THEN 'N/A' ELSE COALESCE(o.MiddleInitial, b.MiddleInitial) END AS MiddleInitial, " &
                    "COALESCE(o.Department, b.Department, '') AS Department, " &
                    "o.TimeIn AS TimeIn, o.TimeOut AS TimeOut " &
                    FROM_JOIN &
                    logWhere &
                    "ORDER BY o.TimeIn DESC " &
                    "LIMIT " & PAGE_SIZE.ToString() & " OFFSET " & ((currentPage - 1) * PAGE_SIZE).ToString() & ";"

                Using cmd As New MySqlCommand(query, con)
                    filterBar.AddParameters(cmd)

                    Using adapter As New MySqlDataAdapter(cmd)
                        adapter.Fill(dt)
                    End Using
                End Using
            End Using

            reportViewer.LocalReport.DataSources.Clear()

            Dim rds As New ReportDataSource("DataSet_ActivityLogs", dt)
            reportViewer.LocalReport.DataSources.Add(rds)

            reportViewer.RefreshReport()

        Catch ex As Exception
            MessageBox.Show("Error loading Log History report: " & ex.Message,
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