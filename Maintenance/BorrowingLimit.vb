Imports MySql.Data.MySqlClient

Public Class BorrowingLimit

    Private oldStudent As Integer = 3
    Private oldTeacher As Integer = 5

    Private Const DEFAULT_STUDENT_LIMIT As Integer = 3
    Private Const DEFAULT_TEACHER_LIMIT As Integer = 5

    Private Sub BorrowingLimit_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        EnsureLimitTable()
        LoadLimits()
    End Sub

    Private Sub EnsureLimitTable()
        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()

                Dim createSql As String = "CREATE TABLE IF NOT EXISTS `borrowing_limit_tbl` (" &
                                          "`Borrower` VARCHAR(20) NOT NULL, " &
                                          "`MaxBooks` INT NOT NULL DEFAULT 3, " &
                                          "PRIMARY KEY (`Borrower`))"
                Using cmd As New MySqlCommand(createSql, con)
                    cmd.ExecuteNonQuery()
                End Using

                Dim seedSql As String = "INSERT IGNORE INTO `borrowing_limit_tbl` (`Borrower`, `MaxBooks`) VALUES ('Student', @s), ('Teacher', @t)"
                Using cmd As New MySqlCommand(seedSql, con)
                    cmd.Parameters.AddWithValue("@s", DEFAULT_STUDENT_LIMIT)
                    cmd.Parameters.AddWithValue("@t", DEFAULT_TEACHER_LIMIT)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error preparing borrowing limit table: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub LoadLimits()
        Dim studentLimit As Integer = DEFAULT_STUDENT_LIMIT
        Dim teacherLimit As Integer = DEFAULT_TEACHER_LIMIT

        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()
                Using cmd As New MySqlCommand("SELECT `Borrower`, `MaxBooks` FROM `borrowing_limit_tbl`", con)
                    Using rdr As MySqlDataReader = cmd.ExecuteReader()
                        While rdr.Read()
                            Dim who As String = rdr("Borrower").ToString()
                            Dim val As Integer = Convert.ToInt32(rdr("MaxBooks"))
                            If String.Equals(who, "Student", StringComparison.OrdinalIgnoreCase) Then
                                studentLimit = val
                            ElseIf String.Equals(who, "Teacher", StringComparison.OrdinalIgnoreCase) Then
                                teacherLimit = val
                            End If
                        End While
                    End Using
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error loading borrowing limits: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

        nudStudent.Value = Math.Max(nudStudent.Minimum, Math.Min(nudStudent.Maximum, studentLimit))
        nudTeacher.Value = Math.Max(nudTeacher.Minimum, Math.Min(nudTeacher.Maximum, teacherLimit))

        oldStudent = CInt(nudStudent.Value)
        oldTeacher = CInt(nudTeacher.Value)
    End Sub

    Private Sub SaveLimit(con As MySqlConnection, borrowerType As String, maxBooks As Integer)
        Dim sql As String = "INSERT INTO `borrowing_limit_tbl` (`Borrower`, `MaxBooks`) VALUES (@b, @m) " &
                            "ON DUPLICATE KEY UPDATE `MaxBooks` = @m"
        Using cmd As New MySqlCommand(sql, con)
            cmd.Parameters.AddWithValue("@b", borrowerType)
            cmd.Parameters.AddWithValue("@m", maxBooks)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        Dim newStudent As Integer = CInt(nudStudent.Value)
        Dim newTeacher As Integer = CInt(nudTeacher.Value)

        If newStudent = oldStudent AndAlso newTeacher = oldTeacher Then
            MessageBox.Show("No changes to save.", "Borrowing Limit", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Exit Sub
        End If

        Dim confirm As DialogResult = MessageBox.Show(
            $"Save new borrowing limits?" & vbCrLf & vbCrLf &
            $"Student: {oldStudent} → {newStudent}" & vbCrLf &
            $"Teacher: {oldTeacher} → {newTeacher}",
            "Confirm Save", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If confirm <> DialogResult.Yes Then Exit Sub

        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()
                SaveLimit(con, "Student", newStudent)
                SaveLimit(con, "Teacher", newTeacher)
            End Using

            Try
                GlobalVarsModule.LogAudit(
                    actionType:="UPDATE",
                    formName:="BORROWING LIMIT MAINTENANCE",
                    description:="Borrowing limit was updated.",
                    recordID:="borrowing_limit_tbl",
                    oldValue:=$"Student: {oldStudent}, Teacher: {oldTeacher}",
                    newValue:=$"Student: {newStudent}, Teacher: {newTeacher}"
                )
            Catch
            End Try

            oldStudent = newStudent
            oldTeacher = newTeacher

            Try
                For Each form In Application.OpenForms
                    If TypeOf form Is BorrowBook Then
                        DirectCast(form, BorrowBook).RefreshMaxBooksNow()
                    End If
                Next
            Catch
            End Try

            MessageBox.Show("Borrowing limits successfully saved.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            MessageBox.Show("Error saving borrowing limits: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub btnDefault_Click(sender As Object, e As EventArgs) Handles btnDefault.Click
        nudStudent.Value = DEFAULT_STUDENT_LIMIT
        nudTeacher.Value = DEFAULT_TEACHER_LIMIT
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Me.Close()
    End Sub

End Class