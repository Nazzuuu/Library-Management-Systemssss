Imports System.Collections.Generic
Imports System.Data
Imports System.IO
Imports System.Linq
Imports System.Net
Imports System.Net.Mail
Imports System.Net.Security
Imports System.Net.Sockets
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient

Friend Module NoticeModule

    Private Const DAYS_BEFORE As Integer = 1
    Private Const SCAN_SECONDS As Integer = 30
    Private Const EMAIL_CHECK_MINUTES As Integer = 2

    Private ReadOnly runLock As New Object()
    Private nextRun As DateTime = DateTime.MinValue
    Private nextEmailCheck As DateTime = DateTime.MinValue
    Private ReadOnly noContactLogged As New HashSet(Of String)()

    Private Class Notice
        Public Receipt As String = ""
        Public Kind As String = ""
        Public Name As String = ""
        Public Lrn As String = ""
        Public EmpNo As String = ""
        Public DueText As String = ""
    End Class

    Public Sub RunNow()
        nextRun = DateTime.MinValue
        Threading.Tasks.Task.Run(Sub() RunNotices())
    End Sub

    Public Sub RunNotices()
        If Not Threading.Monitor.TryEnter(runLock) Then Return
        Try

            If DateTime.Now < nextRun Then Return
            If Not ServerTransfer.IsServerDevice() Then
                LogOnce("SERVER", "Hindi Server PC ang device na ito kaya walang ipapadala dito.")
                Return
            End If
            nextRun = DateTime.Now.AddSeconds(SCAN_SECONDS)

            GlobalVarsModule.EnsureInboxTableExists()

            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()
                EnsureNoticeTable(con)

                Dim sender As String = ""
                Dim password As String = ""
                ReadEmailConfig(con, sender, password)


                Dim notices As New List(Of Notice)
                AddBorrowNotices(con, notices)
                AddLostDamagedNotices(con, notices)


                Dim activeReceipts As New HashSet(Of String)(notices.Select(Function(x) x.Receipt))
                ReadSmsCompleted(con)
                If DateTime.Now >= nextEmailCheck Then
                    nextEmailCheck = DateTime.Now.AddMinutes(EMAIL_CHECK_MINUTES)
                    ReadEmailCompleted(con, sender, password, activeReceipts)
                End If

                Dim handled As New HashSet(Of String)

                notices = notices.OrderBy(Function(x) If(x.Kind = "BEFORE", 0, If(x.Kind = "DUE", 1, 2))).ToList()

                For Each n As Notice In notices
                    If Not handled.Add(n.Receipt & "|" & n.Kind) Then Continue For
                    Try
                        ProcessNotice(con, n, sender, password)
                    Catch ex As Exception
                        Log($"Notice error ({n.Receipt}): {ex.Message}")
                    End Try
                Next
            End Using
        Catch ex As Exception
            Log("RunNotices error: " & ex.Message)
        Finally
            Threading.Monitor.Exit(runLock)
        End Try
    End Sub

    Private Sub Log(message As String)
        Try
            File.AppendAllText(Path.Combine(Application.StartupPath, "overdue_notify.log"),
                               $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}")
        Catch
        End Try
    End Sub


    Private Sub LogOnce(key As String, message As String)
        If noContactLogged.Add($"{Date.Today:yyyyMMdd}|{key}") Then Log(message)
    End Sub

    Private Sub Execute(con As MySqlConnection, sql As String, ParamArray values() As Object)
        Using cmd As New MySqlCommand(sql, con)
            For i As Integer = 0 To values.Length - 1
                cmd.Parameters.AddWithValue("@p" & i.ToString(), values(i))
            Next
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Function Query(con As MySqlConnection, sql As String, ParamArray values() As Object) As DataTable
        Using cmd As New MySqlCommand(sql, con)
            For i As Integer = 0 To values.Length - 1
                cmd.Parameters.AddWithValue("@p" & i.ToString(), values(i))
            Next
            Using adapter As New MySqlDataAdapter(cmd)
                Dim table As New DataTable()
                adapter.Fill(table)
                Return table
            End Using
        End Using
    End Function

    Private Function Field(row As DataRow, ParamArray names() As String) As String
        For Each columnName As String In names
            If row.Table.Columns.Contains(columnName) AndAlso Not IsDBNull(row(columnName)) Then
                Dim value As String = Convert.ToString(row(columnName)).Trim()
                If value <> "" Then Return value
            End If
        Next
        Return ""
    End Function

    Private Function NewToken() As String
        Return Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant()
    End Function

    Private Sub EnsureNoticeTable(con As MySqlConnection)
        Execute(con, "CREATE TABLE IF NOT EXISTS notice_tbl (" &
                     "ID INT AUTO_INCREMENT PRIMARY KEY, TransactionReceipt VARCHAR(100) NOT NULL, " &
                     "Kind VARCHAR(20) NOT NULL, Token VARCHAR(16) NOT NULL, " &
                     "Phone VARCHAR(20) NOT NULL DEFAULT '', EmailSentOn DATE NULL, SmsSentOn DATE NULL, " &
                     "ClaimedAt DATETIME NULL, FollowUpOn DATE NULL, " &
                     "UNIQUE KEY uq_notice (TransactionReceipt, Kind)) ENGINE=InnoDB")

        AddColumnIfMissing(con, "ClaimedAt", "DATETIME NULL")
        AddColumnIfMissing(con, "FollowUpOn", "DATE NULL")
        AddColumnIfMissing(con, "BookCount", "INT NOT NULL DEFAULT 0")
    End Sub

    Private Sub AddColumnIfMissing(con As MySqlConnection, column As String, definition As String)
        Dim found = Query(con, "SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() " &
                               "AND TABLE_NAME = 'notice_tbl' AND COLUMN_NAME = @p0", column)
        If found.Rows.Count = 0 Then Execute(con, $"ALTER TABLE notice_tbl ADD COLUMN `{column}` {definition}")
    End Sub

    Private Sub ReadEmailConfig(con As MySqlConnection, ByRef email As String, ByRef password As String)
        Try
            Dim table As DataTable = Query(con, "SELECT Email, AppPassword FROM email_config LIMIT 1")
            If table.Rows.Count > 0 Then
                email = Field(table.Rows(0), "Email")
                password = Field(table.Rows(0), "AppPassword").Replace(" ", "")
            End If
        Catch ex As Exception
            Log("Email config error: " & ex.Message)
        End Try
    End Sub



    Private Sub AddBorrowNotices(con As MySqlConnection, list As List(Of Notice))
        AddDueNotices(con, list, False,
            "SELECT * FROM borrowing_tbl WHERE DueDate IS NOT NULL " &
            "AND TransactionReceipt IS NOT NULL AND TransactionReceipt <> ''")


        Try
            AddDueNotices(con, list, True,
                "SELECT h.* FROM borrowinghistory_tbl h WHERE h.Status = 'Granted' AND h.DueDate IS NOT NULL " &
                "AND h.TransactionReceipt IS NOT NULL AND h.TransactionReceipt <> '' " &
                "AND NOT EXISTS (SELECT 1 FROM returning_tbl r WHERE r.TransactionReceipt = h.TransactionReceipt)")
        Catch ex As Exception
            Log("Borrowing history check error: " & ex.Message)
        End Try
    End Sub

    Private Sub AddDueNotices(con As MySqlConnection, list As List(Of Notice), fromHistory As Boolean, sql As String)
        Dim formats() As String = {"MMMM-dd-yyyy", "MMMM-d-yyyy", "MMMM dd, yyyy", "MMMM d, yyyy",
                                   "yyyy-MM-dd", "MM/dd/yyyy", "M/d/yyyy", "MMMM-dd-yy"}

        Dim table As DataTable = Query(con, sql)
        For Each row As DataRow In table.Rows

            If Regex.IsMatch(Field(row, "Status"), "^(Returned|Completed)$", RegexOptions.IgnoreCase) Then Continue For

            Dim due As DateTime
            If TypeOf row("DueDate") Is DateTime Then
                due = CDate(row("DueDate"))
            Else
                Dim text As String = Field(row, "DueDate")
                If Not DateTime.TryParseExact(text, formats, Globalization.CultureInfo.InvariantCulture,
                                              Globalization.DateTimeStyles.None, due) AndAlso
                   Not DateTime.TryParse(text, Globalization.CultureInfo.InvariantCulture,
                                         Globalization.DateTimeStyles.None, due) Then
                    If noContactLogged.Add("DATE|" & text) Then Log($"Hindi mabasa ang DueDate: '{text}'")
                    Continue For
                End If
            End If

            Dim days As Integer = (due.Date - Date.Today).Days

            If fromHistory AndAlso days < 0 Then Continue For

            If days >= 0 Then
                LogOnce("READ|" & Field(row, "TransactionReceipt") & "|" & days,
                        $"Nabasa ({If(fromHistory, "history", "borrowing_tbl")}): {Field(row, "Name")} / {Field(row, "TransactionReceipt")} / DueDate={due:yyyy-MM-dd} / araw bago due={days}")
            End If

            If days > DAYS_BEFORE Then Continue For

            list.Add(New Notice With {
                .Receipt = Field(row, "TransactionReceipt"),
                .Kind = If(days > 0, "BEFORE", If(days = 0, "DUE", "OVERDUE")),
                .Name = Field(row, "Name"),
                .Lrn = Field(row, "LRN"),
                .EmpNo = Field(row, "EmployeeNo"),
                .DueText = due.ToString("yyyy-MM-dd")})
        Next
    End Sub

    Private Sub AddLostDamagedNotices(con As MySqlConnection, list As List(Of Notice))
        Try
            Dim table As DataTable = Query(con, "SELECT * FROM returning_tbl WHERE Status LIKE '%Lost%' OR Status LIKE '%Damage%'")

            For Each row As DataRow In table.Rows
                Dim receipt As String = Field(row, "TransactionReceipt")
                If receipt = "" Then Continue For
                If IsSettledText(Field(row, "Status")) OrElse IsPenaltySettled(con, receipt) Then Continue For

                Dim n As New Notice With {
                    .Receipt = receipt,
                    .Kind = If(Field(row, "Status").IndexOf("Lost", StringComparison.OrdinalIgnoreCase) >= 0, "LOST", "DAMAGED"),
                    .Name = Field(row, "Name", "FullName", "BorrowerName"),
                    .Lrn = Field(row, "LRN"),
                    .EmpNo = Field(row, "EmployeeNo")}

                If n.Lrn = "" AndAlso n.EmpNo = "" Then
                    Dim history As DataTable = Query(con, "SELECT * FROM borrowinghistory_tbl WHERE TransactionReceipt = @p0 LIMIT 1", receipt)
                    If history.Rows.Count > 0 Then
                        n.Lrn = Field(history.Rows(0), "LRN")
                        n.EmpNo = Field(history.Rows(0), "EmployeeNo")
                        If n.Name = "" Then n.Name = Field(history.Rows(0), "Name", "FullName", "BorrowerName")
                    End If
                End If

                list.Add(n)
            Next
        Catch ex As Exception
            Log("Lost/Damaged check error: " & ex.Message)
        End Try
    End Sub

    Private Function IsSettledText(text As String) As Boolean
        If Regex.IsMatch(text, "\bnot\b", RegexOptions.IgnoreCase) Then Return False
        Return Regex.IsMatch(text, "\b(Paid|Completed|Settled|Cleared)\b", RegexOptions.IgnoreCase)
    End Function

    Private Function IsPenaltySettled(con As MySqlConnection, receipt As String) As Boolean
        Try
            Dim table As DataTable = Query(con, "SELECT * FROM penalty_tbl WHERE TransactionReceipt = @p0", receipt)
            If table.Rows.Count = 0 Then Return False
            For Each row As DataRow In table.Rows
                If Not IsSettledText(Field(row, "PaymentStatus")) AndAlso
                   Not IsSettledText(Field(row, "Status")) AndAlso
                   Not IsSettledText(Field(row, "Remarks")) Then Return False
            Next
            Return True
        Catch ex As Exception
            Log("Penalty check error: " & ex.Message)
            Return False
        End Try
    End Function

    Private Sub FindContact(con As MySqlConnection, n As Notice, ByRef email As String, ByRef phone As String)
        Dim keyColumn As String = If(n.Lrn <> "" AndAlso n.Lrn <> "0", "LRN", "EmployeeNo")
        Dim keyValue As String = If(keyColumn = "LRN", n.Lrn, n.EmpNo)
        If keyValue = "" Then Return

        For Each tableName As String In {"borrower_tbl", "borroweredit_tbl"}
            Try
                Dim table As DataTable = Query(con, $"SELECT * FROM `{tableName}` WHERE `{keyColumn}` = @p0 LIMIT 1", keyValue)
                If table.Rows.Count = 0 Then Continue For

                If email = "" Then email = Field(table.Rows(0), "Email")

                For Each column As DataColumn In table.Columns
                    If phone <> "" Then Exit For
                    If Regex.IsMatch(column.ColumnName, "contact|phone|mobile|cell", RegexOptions.IgnoreCase) Then
                        phone = GlobalVarsModule.NormalizePhoneNumber(Field(table.Rows(0), column.ColumnName))
                    End If
                Next
            Catch ex As Exception
                Log($"Contact lookup error ({tableName}): {ex.Message}")
            End Try
        Next
    End Sub



    Private Sub ProcessNotice(con As MySqlConnection, n As Notice, sender As String, password As String)
        Execute(con, "INSERT IGNORE INTO notice_tbl (TransactionReceipt, Kind, Token) VALUES (@p0, @p1, @p2)",
                n.Receipt, n.Kind, NewToken())

        If n.Kind = "BEFORE" OrElse n.Kind = "DUE" Then
            Dim books As Integer = Convert.ToInt32(Query(con,
                "SELECT COUNT(*) FROM borrowinghistory_tbl WHERE TransactionReceipt = @p0", n.Receipt).Rows(0)(0))
            Execute(con, "UPDATE notice_tbl SET EmailSentOn = NULL, SmsSentOn = NULL, BookCount = @p2 " &
                         "WHERE TransactionReceipt = @p0 AND Kind = @p1 AND BookCount < @p2", n.Receipt, n.Kind, books)
        End If

        Execute(con, "UPDATE notice_tbl SET EmailSentOn = NULL, SmsSentOn = NULL, ClaimedAt = NULL, FollowUpOn = CURDATE() " &
                     "WHERE TransactionReceipt = @p0 AND Kind = @p1 AND ClaimedAt IS NOT NULL", n.Receipt, n.Kind)

        Dim state As DataRow = Query(con,
            "SELECT Token, IFNULL(EmailSentOn = CURDATE(), 0) AS EmailToday, " &
            "IFNULL(SmsSentOn = CURDATE(), 0) AS SmsToday, IFNULL(FollowUpOn = CURDATE(), 0) AS IsFollowUp, " &
            "EmailSentOn IS NULL AND SmsSentOn IS NULL AS IsNew " &
            "FROM notice_tbl WHERE TransactionReceipt = @p0 AND Kind = @p1", n.Receipt, n.Kind).Rows(0)

        Dim emailToday As Boolean = Convert.ToInt32(state("EmailToday")) = 1
        Dim smsToday As Boolean = Convert.ToInt32(state("SmsToday")) = 1
        If emailToday AndAlso smsToday Then
            If n.Kind = "BEFORE" Then LogOnce("SENT|" & n.Receipt, $"BEFORE naipadala na ngayong araw (email at SMS): {n.Receipt}")
            Return
        End If

        Dim isFollowUp As Boolean = Convert.ToInt32(state("IsFollowUp")) = 1
        Dim token As String = state("Token").ToString()

        Dim email As String = ""
        Dim phone As String = ""
        FindContact(con, n, email, phone)

        LogOnce("CONTACT|" & n.Receipt & "|" & n.Kind,
                $"{n.Kind} {n.Receipt}: email={If(email = "", "WALA", email)}, phone={If(phone = "", "WALA", phone)}, LRN={n.Lrn}, EmpNo={n.EmpNo}, sender={If(sender = "" OrElse password = "", "WALA", sender)}")

        If email = "" AndAlso phone = "" Then
            Return
        End If

        Dim subject As String = ""
        Dim message As String = ""
        Select Case n.Kind
            Case "BEFORE"
                subject = "Due Date Reminder"
                message = $"your borrowed book(s) will be due on {n.DueText}."
            Case "DUE"
                subject = "Due Date Notice"
                message = $"your borrowed book(s) are due today ({n.DueText})."
            Case "OVERDUE"
                subject = "Overdue Notice"
                message = $"your borrowed book(s) are overdue since {n.DueText}."
            Case "LOST"
                subject = "Lost Book Notice"
                message = "you have a lost book to settle at the library."
            Case Else
                subject = "Damaged Book Notice"
                message = "you have a damaged book to settle at the library."
        End Select

        If isFollowUp Then subject = "Not Yet Completed - " & subject
        Dim emailMessage As String = If(isFollowUp, "our records show this is NOT yet completed: " & message, message)
        Dim smsMessage As String = If(isFollowUp, "NOT YET COMPLETED: " & message, message)

        Dim name As String = If(n.Name = "", "Borrower", n.Name)
        Dim emailSent As Boolean = False
        Dim smsSent As Boolean = False

        If Not emailToday AndAlso email <> "" AndAlso sender <> "" AndAlso password <> "" Then
            If SendEmail(sender, password, email, "MDA-LMS " & subject, name, emailMessage, n.Receipt, token) Then
                Execute(con, "UPDATE notice_tbl SET EmailSentOn = CURDATE() WHERE TransactionReceipt = @p0 AND Kind = @p1", n.Receipt, n.Kind)
                emailSent = True
            End If
        End If

        If Not smsToday AndAlso phone <> "" Then
            Dim shortName As String = If(name.Length > 20, name.Substring(0, 20), name)
            If GlobalVarsModule.SendSmsViaGsm(phone, $"MDA-LMS: Hi {shortName}, {smsMessage} Reply COMPLETED {token} once settled.") Then
                Execute(con, "UPDATE notice_tbl SET SmsSentOn = CURDATE(), Phone = @p2 WHERE TransactionReceipt = @p0 AND Kind = @p1",
                        n.Receipt, n.Kind, phone)
                smsSent = True
            End If
        End If

        If emailSent OrElse smsSent Then Log($"{n.Kind} {n.Receipt}: naipadala (email={emailSent}, sms={smsSent})")

        ' Isang record sa Inbox sa unang padala at sa bawat follow-up
        If (emailSent OrElse smsSent) AndAlso Convert.ToInt32(state("IsNew")) = 1 Then
            Execute(con, "INSERT INTO inbox_tbl (TransactionReceipt, Email, FullName, Subject, Body, DueDate, `Date`, NoticeType, IsSent, SmsSent, SentAt) " &
                         "VALUES (@p0, @p1, @p2, @p3, @p4, @p5, NOW(), @p6, 1, 1, NOW())",
                    n.Receipt, email, name, "MDA-LMS " & subject, $"Hello {name}, {emailMessage}", n.DueText, n.Kind)
        End If
    End Sub

    Private Function SendEmail(sender As String, password As String, target As String, subject As String,
                               name As String, message As String, receipt As String, token As String) As Boolean
        Try
            Dim link As String = $"mailto:{sender}?subject=MDA-COMPLETED-{token}&body=COMPLETED"
            Dim html As String =
                $"<p>Hello {WebUtility.HtmlEncode(name)},</p>" &
                $"<p>This is to inform you that {WebUtility.HtmlEncode(message)}</p>" &
                $"<p>Transaction: {WebUtility.HtmlEncode(receipt)}</p>" &
                $"<p><a href=""{link}"" style=""background:#CF3A6D;color:#ffffff;padding:12px 28px;text-decoration:none;border-radius:6px;"">COMPLETED</a></p>" &
                "<p>After you have settled this at the library, click COMPLETED, then press <b>Send</b> on the email that opens. " &
                "The library system will verify it. You will keep receiving reminders until it is marked completed in our records.</p>" &
                "<p>Monlimar Development Academy Library Management System</p>"

            Using mail As New MailMessage(sender, target, subject, html)
                mail.IsBodyHtml = True
                Using smtp As New SmtpClient("smtp.gmail.com", 587)
                    smtp.EnableSsl = True
                    smtp.Timeout = 20000
                    smtp.Credentials = New NetworkCredential(sender, password)
                    smtp.Send(mail)
                End Using
            End Using
            Return True
        Catch ex As Exception
            Log($"SMTP error sending to {target}: {ex.Message}")
            Return False
        End Try
    End Function

    Private Sub RegisterClaim(con As MySqlConnection, rows As DataTable)
        For Each row As DataRow In rows.Rows
            Execute(con, "UPDATE notice_tbl SET ClaimedAt = NOW() WHERE TransactionReceipt = @p0",
                    row("TransactionReceipt").ToString())

            Execute(con, "UPDATE notice_tbl SET Token = @p0 WHERE ID = @p1", NewToken(), row("ID"))
        Next
    End Sub

    Private Sub ReadSmsCompleted(con As MySqlConnection)
        Try
            If Convert.ToInt32(Query(con, "SELECT COUNT(*) FROM notice_tbl WHERE Phone <> ''").Rows(0)(0)) = 0 Then Return

            For Each reply As (phone As String, text As String) In GlobalVarsModule.ReadSmsReplies()
                Dim phone As String = GlobalVarsModule.NormalizePhoneNumber(reply.phone)
                If phone = "" Then Continue For

                Dim code As Match = Regex.Match(reply.text, "\b[0-9A-F]{8}\b", RegexOptions.IgnoreCase)
                If code.Success Then
                    RegisterClaim(con, Query(con, "SELECT ID, TransactionReceipt FROM notice_tbl WHERE Phone = @p0 AND Token = @p1",
                                             phone, code.Value.ToUpperInvariant()))
                Else
                    RegisterClaim(con, Query(con, "SELECT ID, TransactionReceipt FROM notice_tbl WHERE Phone = @p0", phone))
                End If
            Next
        Catch ex As Exception
            Log("SMS reply error: " & ex.Message)
        End Try
    End Sub

    Private Sub ReadEmailCompleted(con As MySqlConnection, sender As String, password As String, activeReceipts As HashSet(Of String))
        If sender = "" OrElse password = "" OrElse activeReceipts.Count = 0 Then Return
        Try
            Dim pending As DataTable = Query(con, "SELECT ID, TransactionReceipt, Token FROM notice_tbl " &
                                                  "WHERE EmailSentOn IS NOT NULL OR FollowUpOn IS NOT NULL")
            Dim rows = pending.Rows.Cast(Of DataRow)().Where(Function(r) activeReceipts.Contains(r("TransactionReceipt").ToString())).ToList()
            If rows.Count = 0 Then Return

            Using client As New TcpClient("imap.gmail.com", 993)
                client.ReceiveTimeout = 20000
                Using ssl As New SslStream(client.GetStream())
                    ssl.AuthenticateAsClient("imap.gmail.com")
                    Using reader As New StreamReader(ssl, Encoding.ASCII)
                        Using writer As New StreamWriter(ssl, New ASCIIEncoding()) With {.NewLine = vbCrLf, .AutoFlush = True}
                            reader.ReadLine()
                            ImapCommand(writer, reader, $"LOGIN ""{sender}"" ""{password}""")
                            ImapCommand(writer, reader, "SELECT INBOX")

                            For Each row As DataRow In rows
                                Dim token As String = row("Token").ToString()
                                Dim result As String = ImapCommand(writer, reader, $"SEARCH SUBJECT ""MDA-COMPLETED-{token}""")
                                If Regex.IsMatch(result, "\* SEARCH \d") Then
                                    Dim claimed As DataTable = pending.Clone()
                                    claimed.ImportRow(row)
                                    RegisterClaim(con, claimed)
                                End If
                            Next

                            ImapCommand(writer, reader, "LOGOUT")
                        End Using
                    End Using
                End Using
            End Using
        Catch ex As Exception
            Log("Email reply error: " & ex.Message)
        End Try
    End Sub

    Private Function ImapCommand(writer As StreamWriter, reader As StreamReader, command As String) As String
        writer.WriteLine("A1 " & command)
        Dim response As New StringBuilder()
        Do
            Dim line As String = reader.ReadLine()
            If line Is Nothing Then Throw New IOException("IMAP connection closed")
            response.AppendLine(line)
            If line.StartsWith("A1 ") Then
                If Not line.StartsWith("A1 OK") Then Throw New IOException("IMAP: " & line)
                Return response.ToString()
            End If
        Loop
    End Function

End Module