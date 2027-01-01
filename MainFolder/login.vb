Imports System.IO
Imports System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel
Imports Guna.UI2.WinForms
Imports MySql.Data.MySqlClient
Imports System.ComponentModel

Public Class login

    Private allowExit As Boolean = False

    Private Const MAX_LOGIN_ATTEMPTS As Integer = 3
    Private Const LOGIN_LOCKOUT_SECONDS As Integer = 15
    Private Const LOGIN_LOCK_FILE As String = "login.lock"

    Private Sub ReadLoginLock(ByRef failedCount As Integer, ByRef lockedUntil As Long)
        failedCount = 0
        lockedUntil = 0
        Try
            Dim parts() As String = File.ReadAllText(ServerTransfer.GetDataFilePath(LOGIN_LOCK_FILE)).Split("|"c)
            If parts.Length <> 2 Then Return
            Integer.TryParse(parts(0), failedCount)
            Long.TryParse(parts(1), lockedUntil)
        Catch
        End Try
    End Sub

    Private Sub WriteLoginLock(failedCount As Integer, lockedUntil As Long)
        Try
            File.WriteAllText(ServerTransfer.GetDataFilePath(LOGIN_LOCK_FILE), $"{failedCount}|{lockedUntil}")
        Catch ex As Exception
            ServerTransfer.LogChange("Login lock was not saved: " & ex.Message)
        End Try
    End Sub

    Private Function LoginLockSecondsLeft() As Integer
        Dim failedCount As Integer = 0
        Dim lockedUntil As Long = 0
        ReadLoginLock(failedCount, lockedUntil)

        Dim seconds As Double = TimeSpan.FromTicks(lockedUntil - DateTime.UtcNow.Ticks).TotalSeconds
        If seconds <= 0 Then Return 0
        Return CInt(Math.Min(Math.Ceiling(seconds), LOGIN_LOCKOUT_SECONDS))
    End Function

    Private Sub UpdateCountdown()
        Dim secondsLeft As Integer = LoginLockSecondsLeft()
        Dim locked As Boolean = secondsLeft > 0

        txtuser.Enabled = Not locked
        txtpass.Enabled = Not locked
        btnlogin.Enabled = Not locked
        lblcountdown.Visible = locked
        PictureBox1.Enabled = Not locked

        If locked Then
            lblcountdown.Text = $"Too many wrong attempts. Try again in {secondsLeft} second(s)."
            logintimer.Start()
        ElseIf logintimer.Enabled Then
            logintimer.Stop()
            txtuser.Focus()
        End If
    End Sub

    Private Sub RegisterFailedLogin()
        Dim failedCount As Integer = 0
        Dim lockedUntil As Long = 0
        ReadLoginLock(failedCount, lockedUntil)
        failedCount += 1

        If failedCount >= MAX_LOGIN_ATTEMPTS Then
            WriteLoginLock(0, DateTime.UtcNow.AddSeconds(LOGIN_LOCKOUT_SECONDS).Ticks)
            txtpass.Clear()
            UpdateCountdown()
        Else
            WriteLoginLock(failedCount, 0)
            MessageBox.Show($"Invalid Username or Password. {MAX_LOGIN_ATTEMPTS - failedCount} attempt(s) left.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
            txtpass.Clear()
        End If
    End Sub

    Private Sub logintimer_Tick(sender As Object, e As EventArgs) Handles logintimer.Tick
        UpdateCountdown()
    End Sub

    Public Sub clear()
        txtpass.Text = ""
        txtuser.Text = ""
    End Sub

    Private Sub btnlogin_Click(sender As Object, e As EventArgs) Handles btnlogin.Click
        If LoginLockSecondsLeft() > 0 Then
            UpdateCountdown()
            Return
        End If

        Dim currentDeviceIP As String = GlobalVarsModule.GetLocalIPAddress()

        If Not String.IsNullOrEmpty(GlobalVarsModule.CurrentUserID) Then
            GlobalVarsModule.UpdateUserIP(currentDeviceIP, GlobalVarsModule.CurrentUserID, GlobalVarsModule.GlobalRole)
        End If

        For i As Integer = Application.OpenForms.Count - 1 To 0 Step -1
            Dim formInApp As Form = Application.OpenForms(i)
            If formInApp IsNot Me AndAlso formInApp.Name <> "MainForm" Then
                formInApp.Hide()
            End If
        Next

        Dim User As String = txtuser.Text.Trim()
        Dim Pass As String = txtpass.Text.Trim()

        If User = "" OrElse Pass = "" Then
            MessageBox.Show("Please enter both Username and Password.", "Login Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If

        Using con As New MySqlConnection(GlobalVarsModule.connectionString)
            Dim comsus As String =
              "SELECT ID, Username, Password, Email, Role, CurrentIP, is_logged_in, FirstName, LastName, 'superadmin_tbl' AS SourceTable " &
             "FROM superadmin_tbl WHERE Username = @username AND Password = @password " &
             "UNION ALL " &
             "SELECT ID, Username, Password, Email, Role, CurrentIP, is_logged_in, FirstName, LastName, 'user_staff_tbl' AS SourceTable " &
             "FROM user_staff_tbl WHERE Username = @username AND Password = @password"

            Using com As New MySqlCommand(comsus, con)
                com.Parameters.AddWithValue("@username", User)
                com.Parameters.AddWithValue("@password", Pass)

                Try
                    con.Open()

                    Dim role As String = ""
                    Dim userFullName As String = ""
                    Dim userEmail As String = ""
                    Dim employeeID As String = ""
                    Dim activeIP As String = ""
                    Dim isLoggedInStatus As Integer = 0
                    Dim updateTable As String = ""

                    Using lahatngrole As MySqlDataReader = com.ExecuteReader()
                        If lahatngrole.Read() Then
                            role = lahatngrole("Role").ToString()
                            userEmail = lahatngrole("Email").ToString()
                            employeeID = lahatngrole("ID").ToString()
                            activeIP = If(IsDBNull(lahatngrole("CurrentIP")), "", lahatngrole("CurrentIP").ToString()).Trim()
                            isLoggedInStatus = If(IsDBNull(lahatngrole("is_logged_in")), 0, Convert.ToInt32(lahatngrole("is_logged_in")))
                            updateTable = lahatngrole("SourceTable").ToString()

                            Dim firstName As String = If(IsDBNull(lahatngrole("FirstName")), "", lahatngrole("FirstName").ToString()).Trim()
                            Dim lastName As String = If(IsDBNull(lahatngrole("LastName")), "", lahatngrole("LastName").ToString()).Trim()
                            userFullName = $"{firstName} {lastName}".Trim()

                        Else
                            lahatngrole.Close()
                            con.Close()
                            GoTo TryBorrower
                        End If
                    End Using

                    WriteLoginLock(0, 0)

                    If isLoggedInStatus = 1 Then
                        GlobalVarsModule.LogAudit("LOGIN BLOCKED (Is Logged In)", "LOGIN FORM",
                            $"User '{User}' ({role}) blocked. Account is already active. Current IP: {currentDeviceIP}.")
                        MessageBox.Show($"Account '{User}' ({role}) is already active.", "Login Blocked", MessageBoxButtons.OK, MessageBoxIcon.Stop)
                        Exit Sub
                    End If

                    If Not String.IsNullOrWhiteSpace(activeIP) AndAlso activeIP <> "0.0.0.0" AndAlso activeIP <> currentDeviceIP Then
                        GlobalVarsModule.LogAudit("LOGIN BLOCKED (Conflict)", "LOGIN FORM",
                            $"User '{User}' ({role}) blocked. Already logged in on IP: {activeIP}. Attempted IP: {currentDeviceIP}.")
                        MessageBox.Show($"Account '{User}' ({role}) is already logged in on another device with IP: {activeIP}.", "Login Blocked", MessageBoxButtons.OK, MessageBoxIcon.Stop)
                        Exit Sub
                    End If

                    Dim updateQuery As String = $"UPDATE {updateTable} SET CurrentIP = @newIP, is_logged_in = 1 WHERE Username = @username"
                    Using updateCmd As New MySqlCommand(updateQuery, con)
                        updateCmd.Parameters.AddWithValue("@newIP", currentDeviceIP)
                        updateCmd.Parameters.AddWithValue("@username", User)
                        updateCmd.ExecuteNonQuery()
                    End Using

                    GlobalVarsModule.GlobalRole = role
                    GlobalVarsModule.GlobalUsername = User
                    GlobalVarsModule.GlobalEmail = userEmail
                    GlobalVarsModule.CurrentUserID = employeeID
                    GlobalVarsModule.CurrentEmployeeID = employeeID
                    GlobalVarsModule.GlobalFullname = userFullName

                    GlobalVarsModule.LogAudit("LOGIN SUCCESS", "LOGIN FORM",
                        $"User '{User}' ({role}) successfully logged in from IP: {currentDeviceIP}.")

                    MessageBox.Show($"Welcome, {User}! You are logged in as {role}.", "Login Successful", MessageBoxButtons.OK, MessageBoxIcon.Information)

                    If GlobalVarsModule.ActiveMainForm IsNot Nothing Then
                        If Not GlobalVarsModule.ActiveMainForm.IsDisposed Then
                            GlobalVarsModule.ActiveMainForm.Close()
                        End If
                        GlobalVarsModule.ActiveMainForm = Nothing
                    End If

                    Dim activeMain As New MainForm()
                    GlobalVarsModule.ActiveMainForm = activeMain
                    activeMain.Show()
                    activeMain.ResetToMainDashboard()

                    Me.Hide()

                    activeMain.lblgmail.Text = userFullName
                    activeMain.lblform.Text = "MAIN FORM"

                    Select Case role
                        Case "Librarian"
                            activeMain.lbl_currentuser.Text = "Librarian"
                            activeMain.AcquisitionToolStripMenuItem.Visible = True
                            activeMain.AccessionToolStripMenuItem.Visible = True
                            activeMain.UserMaintenanceToolStripMenuItem.Visible = True
                            activeMain.Audit_Trail.Visible = True
                            activeMain.MyAccountToolStripMenuItem.Visible = True
                            activeMain.BorrowerAccountToolStripMenuItem.Visible = True
                            activeMain.BorrowerAccountToolStripMenuItem1.Visible = False
                            activeMain.BorrowToolStripMenuItem.Visible = True
                            activeMain.StudentLogsToolStripMenuItem.Visible = True
                            activeMain.Panel_Studentlogs.Visible = True
                            activeMain.PenaltyManagementToolStripMenuItem.Visible = True
                            activeMain.PenaltyToolStripMenuItem.Visible = True
                            Borrowing.view_link.Visible = False

                        Case "Staff"
                            activeMain.lbl_currentuser.Text = "Staff"
                            activeMain.AcquisitionToolStripMenuItem.Visible = False
                            activeMain.AccessionToolStripMenuItem.Visible = False
                            activeMain.Audit_Trail.Visible = False
                            activeMain.MyAccountToolStripMenuItem.Visible = False
                            activeMain.BorrowerAccountToolStripMenuItem.Visible = False
                            activeMain.BorrowerAccountToolStripMenuItem1.Visible = False
                            activeMain.BorrowToolStripMenuItem.Visible = False
                            activeMain.PenaltyToolStripMenuItem.Visible = False
                            activeMain.PenaltyManagementToolStripMenuItem.Visible = False
                            activeMain.BorrowLimitToolStripMenuItem.Visible = False
                            Borrowing.view_link.Visible = False

                        Case "Assistant Librarian"
                            activeMain.lbl_currentuser.Text = "Asst. Librarian"
                            activeMain.Audit_Trail.Visible = False
                            activeMain.MyAccountToolStripMenuItem.Visible = False
                            activeMain.BorrowerAccountToolStripMenuItem.Visible = False
                            activeMain.BorrowerAccountToolStripMenuItem1.Visible = False
                            activeMain.BorrowerAccountToolStripMenuItem.Visible = True
                            activeMain.BorrowLimitToolStripMenuItem.Visible = False
                            Borrowing.view_link.Visible = False

                            For Each form In Application.OpenForms
                                If TypeOf form Is Penalty Then
                                    DirectCast(form, Penalty).refreshpenalty()
                                End If
                            Next

                        Case Else
                            MessageBox.Show("Invalid role detected.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
                            Exit Sub
                    End Select

                    For Each formInApp As Form In Application.OpenForms
                        If TypeOf formInApp Is Users Then
                            DirectCast(formInApp, Users).LoadUserData()
                        End If
                    Next

                    Try
                        System.Threading.Tasks.Task.Run(Sub()
                                                        End Sub)
                    Catch
                    End Try

                    Me.Hide()
                    clear()
                    Exit Sub

                Catch ex As MySqlException
                    MessageBox.Show("Database Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Catch ex As Exception
                    MessageBox.Show("Unexpected error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Finally
                    If con.State = ConnectionState.Open Then con.Close()
                End Try
            End Using
        End Using

TryBorrower:

        Dim activeMain_borrower As MainForm = GlobalVarsModule.ActiveMainForm

        If activeMain_borrower Is Nothing Then
            activeMain_borrower = Application.OpenForms.OfType(Of MainForm)().FirstOrDefault()
            If activeMain_borrower Is Nothing Then
                activeMain_borrower = New MainForm()
                GlobalVarsModule.ActiveMainForm = activeMain_borrower
                activeMain_borrower.Show()
                activeMain_borrower.Hide()
            End If
        End If

        Dim Username_borrower As String = txtuser.Text.Trim()
        Dim Password_borrower As String = txtpass.Text.Trim()

        If String.IsNullOrWhiteSpace(Username_borrower) OrElse String.IsNullOrWhiteSpace(Password_borrower) Then
            MessageBox.Show("Please enter both Username and Password.", "Required Fields", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim currentDeviceIP_borrower As String = GlobalVarsModule.GetLocalIPAddress()

        Using con_borrower As New MySqlConnection(GlobalVarsModule.connectionString)

            Dim sql_borrower As String =
            "SELECT Username, Password, Email, " &
            "CASE WHEN LRN IS NOT NULL AND LRN <> '0' AND LRN <> '' THEN 'Student' " &
            "     WHEN EmployeeNo IS NOT NULL AND EmployeeNo <> '0' AND EmployeeNo <> '' THEN 'Teacher' " &
            "     ELSE 'Unknown' END AS BorrowerType, " &
            "IFNULL(LRN, EmployeeNo) AS BorrowerID, " &
            "IFNULL(CurrentIP, '0.0.0.0') AS CurrentIP, " &
            "IFNULL(is_logged_in, 0) AS is_logged_in " &
            "FROM borroweredit_tbl " &
            "WHERE BINARY TRIM(Username)=@User AND BINARY TRIM(Password)=@Pass LIMIT 1"

            Using cmd_borrower As New MySqlCommand(sql_borrower, con_borrower)
                cmd_borrower.Parameters.AddWithValue("@User", Username_borrower)
                cmd_borrower.Parameters.AddWithValue("@Pass", Password_borrower)

                Dim reader_borrower As MySqlDataReader = Nothing

                Try
                    con_borrower.Open()
                    reader_borrower = cmd_borrower.ExecuteReader()

                    If reader_borrower.Read() Then
                        WriteLoginLock(0, 0)

                        Dim userEmail_borrower As String = reader_borrower("Email").ToString()
                        Dim borrowerID As String = reader_borrower("BorrowerID").ToString()
                        Dim borrowerType As String = reader_borrower("BorrowerType").ToString()
                        Dim activeIP_borrower As String = reader_borrower("CurrentIP").ToString().Trim()
                        Dim isLoggedInStatus_borrower As Integer = Convert.ToInt32(reader_borrower("is_logged_in"))

                        If isLoggedInStatus_borrower = 1 AndAlso activeIP_borrower <> currentDeviceIP_borrower Then
                            MessageBox.Show($"Account '{Username_borrower}' is already logged in on another device (IP: {activeIP_borrower}).", "Login Blocked", MessageBoxButtons.OK, MessageBoxIcon.Stop)
                            Exit Sub
                        End If

                        reader_borrower.Close()

                        Dim updateQuery_borrower As String = "UPDATE borroweredit_tbl SET CurrentIP=@newIP, is_logged_in=1 WHERE Username=@username"
                        Using updateCmd_borrower As New MySqlCommand(updateQuery_borrower, con_borrower)
                            updateCmd_borrower.Parameters.AddWithValue("@newIP", currentDeviceIP_borrower)
                            updateCmd_borrower.Parameters.AddWithValue("@username", Username_borrower)
                            updateCmd_borrower.ExecuteNonQuery()
                        End Using

                        GlobalVarsModule.CurrentUserRole = "Borrower"
                        GlobalVarsModule.CurrentBorrowerType = borrowerType
                        GlobalVarsModule.CurrentBorrowerID = borrowerID
                        GlobalVarsModule.CurrentUserID = borrowerID
                        GlobalVarsModule.GlobalRole = "Borrower"
                        GlobalVarsModule.GlobalEmail = userEmail_borrower

                        activeMain_borrower.SetupBorrowerUI(borrowerType)

                        If borrowerType = "Unknown" Then
                            MessageBox.Show("Login successful, but borrower type (LRN or Employee No) is missing in the record. Please check your account details.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        End If

                        If Not GlobalVarsModule.IsBorrowerStillTimedIn(borrowerID) Then

                            If String.IsNullOrWhiteSpace(borrowerID) Then
                                MessageBox.Show("Borrower ID is missing. Auto Time-In cancelled to prevent NULL record.", "System Protection", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                Exit Sub
                            End If

                            If borrowerType <> "Student" And borrowerType <> "Teacher" Then
                                MessageBox.Show("Borrower type is invalid. Auto Time-In cancelled to prevent NULL record.", "System Protection", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                Exit Sub
                            End If

                            Dim lrn As Object = If(borrowerType = "Student", borrowerID, CType(DBNull.Value, Object))
                            Dim employeeNo As Object = If(borrowerType = "Teacher", borrowerID, CType(DBNull.Value, Object))

                            Dim comInsert_borrower As String = "INSERT INTO oras_tbl (LRN, EmployeeNo, TimeIn) VALUES (@lrn, @emp, NOW())"
                            Using cmdInsert_borrower As New MySqlCommand(comInsert_borrower, con_borrower)
                                cmdInsert_borrower.Parameters.AddWithValue("@lrn", lrn)
                                cmdInsert_borrower.Parameters.AddWithValue("@emp", employeeNo)
                                cmdInsert_borrower.ExecuteNonQuery()
                            End Using

                            MessageBox.Show($"Welcome, {Username_borrower}!", "Time In Complete", MessageBoxButtons.OK, MessageBoxIcon.Information)
                        Else
                            Dim reminderMessage As String = $"Welcome back, {Username_borrower}! You are currently Timed In." & Environment.NewLine &
                        "Please Time Out before leaving the library."
                            MessageBox.Show(reminderMessage, "Time Out Reminder 🔔", MessageBoxButtons.OK, MessageBoxIcon.Information)
                        End If

                        Dim orasForm_borrower As oras = Application.OpenForms.OfType(Of oras)().FirstOrDefault()
                        If orasForm_borrower IsNot Nothing Then
                            orasForm_borrower.ludeyngoras()
                        End If

                        activeMain_borrower.PrintReceiptToolStripMenuItem.Visible = False

                        If activeMain_borrower.BorrowerEditsInfoForm Is Nothing Then
                            activeMain_borrower.BorrowerEditsInfoForm = New Borrowereditsinfo()
                        End If
                        activeMain_borrower.BorrowerEditsInfoForm.visibilitysus(borrowerType)

                        activeMain_borrower.lbl_currentuser.Text = borrowerType
                        activeMain_borrower.lblgmail.Text = userEmail_borrower

                        If activeMain_borrower.MaintenanceToolStripMenuItem IsNot Nothing Then
                            activeMain_borrower.MaintenanceToolStripMenuItem.Visible = False
                            activeMain_borrower.btnlogoutt.Visible = False
                        End If
                        If activeMain_borrower.SettingsStripMenuItem IsNot Nothing Then
                            activeMain_borrower.SettingsStripMenuItem.Visible = False
                        End If

                        If activeMain_borrower.ProcessStripMenuItem IsNot Nothing Then
                            activeMain_borrower.ProcessStripMenuItem.Visible = True
                            For Each item As ToolStripItem In activeMain_borrower.ProcessStripMenuItem.DropDownItems
                                item.Visible = False
                            Next

                            If activeMain_borrower.StudentLogsToolStripMenuItem IsNot Nothing Then
                                activeMain_borrower.StudentLogsToolStripMenuItem.Visible = True
                                If activeMain_borrower.TimeInToolStripMenuItem IsNot Nothing Then
                                    activeMain_borrower.TimeInToolStripMenuItem.Visible = True
                                End If
                            End If

                            If activeMain_borrower.BorrowerAccountToolStripMenuItem1 IsNot Nothing Then
                                activeMain_borrower.BorrowerAccountToolStripMenuItem1.Visible = True
                            End If

                            If activeMain_borrower.CirculationToolStripMenuItem IsNot Nothing Then
                                activeMain_borrower.CirculationToolStripMenuItem.Visible = True
                                For Each circItem As ToolStripItem In activeMain_borrower.CirculationToolStripMenuItem.DropDownItems
                                    If circItem Is activeMain_borrower.BorrowToolStripMenuItem Then
                                        circItem.Visible = True
                                    Else
                                        circItem.Visible = False
                                    End If
                                Next
                            End If
                        End If

                        activeMain_borrower.Panel_dash.Controls.Clear()
                        Dim borrowingForm_borrower As New BorrowBook()
                        borrowingForm_borrower.TopLevel = False
                        borrowingForm_borrower.BringToFront()
                        activeMain_borrower.Panel_dash.Controls.Add(borrowingForm_borrower)
                        borrowingForm_borrower.Show()

                        Try
                            borrowingForm_borrower.view_link.Visible = True
                        Catch
                        End Try

                        activeMain_borrower.lblform.Text = "BORROWING FORM"
                        activeMain_borrower.Show()
                        Me.Hide()

                        Try
                            System.Threading.Tasks.Task.Run(Sub()
                                                            End Sub)
                        Catch
                        End Try

                    Else
                        RegisterFailedLogin()
                    End If

                Catch ex As MySqlException
                    MessageBox.Show("Database Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Catch ex As Exception
                    If ex.Message.Contains("MdiParent") Then
                        MessageBox.Show("An unexpected error occurred: The MdiParent form is not an MdiContainer." & vbCrLf &
                        "Please ensure Borrowing form loads correctly into MainForm's Panel_dash.",
                        "Form Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    Else
                        MessageBox.Show("An unexpected error occurred: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    End If
                Finally
                    If reader_borrower IsNot Nothing AndAlso Not reader_borrower.IsClosed Then reader_borrower.Close()
                    If con_borrower.State = ConnectionState.Open Then con_borrower.Close()
                End Try

            End Using
        End Using

    End Sub

    Private Async Sub login_Load(sender As Object, e As EventArgs) Handles MyBase.Load

        If GlobalVarsModule.IsInDesignMode(Me) Then Return

        UpdateCountdown()

        Await ServerTransfer.StartupCheckAsync()

        MainForm.Refresh()
        Me.KeyPreview = True
        txtpass.PasswordChar = "•"

        Try

            Dim filePath As String = Application.StartupPath & "\Resources\pikit.png"
            If File.Exists(filePath) Then
                Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read)
                    PictureBox1.Image = New Bitmap(fs)
                End Using
            Else

                MessageBox.Show("Image file not found: pikit.png", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End If
        Catch ex As Exception
            MessageBox.Show("Error loading pikit.png: " & ex.Message, "Image Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim com As New MySqlCommand("SELECT COUNT(*) FROM superadmin_tbl WHERE Role = 'Librarian'", con)

        Try
            con.Open()
            Dim count As Integer = CInt(com.ExecuteScalar())

            If count = 0 Then

                MessageBox.Show("No Librarian account found. Please create one.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Superadmin.ShowDialog()

            End If
        Catch ex As Exception

            ServerTransfer.ShowDatabaseError(ex)

        Finally
            If con.State = ConnectionState.Open Then
                con.Close()
            End If
        End Try

    End Sub

    Private Sub PictureBox1_Click(sender As Object, e As EventArgs) Handles PictureBox1.Click

        If txtpass.PasswordChar = "•" Then

            Try
                Dim filePath As String = Application.StartupPath & "\Resources\dilat.png"
                If File.Exists(filePath) Then
                    Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read)
                        PictureBox1.Image = New Bitmap(fs)
                    End Using
                    txtpass.PasswordChar = ""
                Else
                    MessageBox.Show("Image file not found: dilat.png", "Image Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            Catch ex As Exception
                MessageBox.Show("Error loading 'dilat.png': " & ex.Message, "Image Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        Else

            Try
                Dim filePath As String = Application.StartupPath & "\Resources\pikit.png"
                If File.Exists(filePath) Then
                    Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read)
                        PictureBox1.Image = New Bitmap(fs)
                    End Using
                    txtpass.PasswordChar = "•"
                Else
                    MessageBox.Show("Image file not found: pikit.png", "Image Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            Catch ex As Exception
                MessageBox.Show("Error loading 'pikit.png': " & ex.Message, "Image Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End If

    End Sub

    Private Sub txtpass_KeyDown(sender As Object, e As KeyEventArgs) Handles txtpass.KeyDown
        If e.KeyCode = Keys.Enter Then
            btnlogin_Click(sender, e)
            e.Handled = True
        End If
    End Sub

    Private Sub btnlogin_KeyDown(sender As Object, e As KeyEventArgs) Handles btnlogin.KeyDown

        If e.KeyCode = Keys.Enter Then
            btnlogin_Click(sender, e)
            e.Handled = True
        End If

    End Sub

    Private Sub btnlogin_MouseHover(sender As Object, e As EventArgs) Handles btnlogin.MouseHover

        Cursor = Cursors.Hand

    End Sub

    Private Sub btnlogin_MouseLeave(sender As Object, e As EventArgs) Handles btnlogin.MouseLeave

        Cursor = Cursors.Default

    End Sub

    Private Sub PictureBox1_MouseHover_1(sender As Object, e As EventArgs) Handles PictureBox1.MouseHover

        Cursor = Cursors.Hand

    End Sub

    Private Sub PictureBox1_MouseLeave_1(sender As Object, e As EventArgs) Handles PictureBox1.MouseLeave

        Cursor = Cursors.Default

    End Sub

    Private Sub LinkLabel2_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs)

        Dim frm As New BorrowerCreateAccount
        frm.Show()
        Hide()

    End Sub

    Private isOpeningServerForm As Boolean = False

    Private Async Sub login_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
        If e.Control AndAlso e.Shift AndAlso e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True

            If isOpeningServerForm Then Return

            Dim openForm As ServerConnection = Application.OpenForms.OfType(Of ServerConnection)().FirstOrDefault()
            If openForm IsNot Nothing Then
                openForm.BringToFront()
                Return
            End If

            isOpeningServerForm = True
            Dim serverForm As ServerConnection = Nothing

            Try
                serverForm = New ServerConnection()

                If Await serverForm.AuthenticateAdminAsync() Then
                    serverForm.Show()
                    serverForm.BringToFront()
                Else
                    serverForm.Dispose()
                End If
            Catch ex As Exception
                If serverForm IsNot Nothing Then serverForm.Dispose()
                MessageBox.Show("Unable to open Server Connection form: " & ex.Message,
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                Application.UseWaitCursor = False
                isOpeningServerForm = False
            End Try
        End If
    End Sub

    Private Sub Guna2ControlBox1_Click(sender As Object, e As EventArgs) Handles Guna2ControlBox1.Click

        Dim passwordForm As New LibrarianPassword()

        If passwordForm.ShowDialog() = DialogResult.OK Then
            allowExit = True
            Application.Exit()
        End If

    End Sub

    Private Sub login_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing

        If allowExit = False Then
            e.Cancel = True
            Me.Hide()
        End If

    End Sub

    Private Const GMAIL_SENDER As String = "mdalms.bsit01@gmail.com"
    Private Const GMAIL_APP_PASSWORD As String = "sdsx acwh twht jnba"

    Private Sub LinkLabel1_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles LinkLabel1.LinkClicked

        Dim identifier As String = Microsoft.VisualBasic.Interaction.InputBox("Enter your LRN / Employee No / Email.", "Forgot Password", "").Trim()
        If identifier = "" Then Exit Sub

        If Not FindResetAccount(identifier) Then
            MessageBox.Show("Account not found.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Exit Sub
        End If

        Dim targetEmail As String = ResetPassword1.userEmail

        Cursor = Cursors.WaitCursor
        Dim otp As String = SendResetCode(targetEmail)
        Cursor = Cursors.Default

        If otp Is Nothing Then Exit Sub

        MessageBox.Show("Account found. A 6-digit verification code was sent to " & MaskEmail(targetEmail) & ".", "Code Sent", MessageBoxButtons.OK, MessageBoxIcon.Information)

        If EmailVerificationForm.Verify(Me, targetEmail, otp, Function() SendResetCode(targetEmail)) Then
            NewPassword.Show()
            Hide()
        End If

    End Sub

    Private Function MaskEmail(email As String) As String
        Dim at As Integer = email.IndexOf("@"c)
        If at <= 0 Then Return email

        Dim visible As Integer = If(at > 2, 2, 1)
        Return email.Substring(0, visible) & "***" & email.Substring(at)
    End Function

    Private Function FindResetAccount(identifier As String) As Boolean
        Try
            Using con As New MySql.Data.MySqlClient.MySqlConnection(connectionString)
                con.Open()

                If identifier.Contains("@") Then
                    If TryFindAccount(con, "SELECT LRN, email FROM borroweredit_tbl WHERE email=@id", identifier, "borroweredit_tbl", "LRN", "LRN") Then Return True
                    If TryFindAccount(con, "SELECT email FROM user_staff_tbl WHERE email=@id", identifier, "user_staff_tbl", "email", "") Then Return True
                    If TryFindAccount(con, "SELECT email FROM superadmin_tbl WHERE email=@id", identifier, "superadmin_tbl", "email", "") Then Return True
                Else
                    If TryFindAccount(con, "SELECT LRN, email FROM borroweredit_tbl WHERE LRN=@id", identifier, "borroweredit_tbl", "LRN", "") Then Return True
                    If TryFindAccount(con, "SELECT EmployeeNo, email FROM borroweredit_tbl WHERE EmployeeNo=@id", identifier, "borroweredit_tbl", "EmployeeNo", "") Then Return True
                End If
            End Using
        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message)
        End Try

        Return False
    End Function

    Private Function TryFindAccount(con As MySql.Data.MySqlClient.MySqlConnection, sql As String, identifier As String,
                                tableName As String, idColumn As String, valueFromRow As String) As Boolean
        Using cmd As New MySql.Data.MySqlClient.MySqlCommand(sql, con)
            cmd.Parameters.AddWithValue("@id", identifier)
            Using reader As MySql.Data.MySqlClient.MySqlDataReader = cmd.ExecuteReader()
                If reader.Read() Then
                    ResetPassword1.userTable = tableName
                    ResetPassword1.userIdColumn = idColumn
                    ResetPassword1.userEmail = reader("email").ToString()
                    ResetPassword1.userIdentifierValue = If(valueFromRow <> "", reader(valueFromRow).ToString(), identifier)
                    Return True
                End If
            End Using
        End Using
        Return False
    End Function

    Private Function SendResetCode(toEmail As String) As String
        Try
            Dim code As String = New Random().Next(100000, 999999).ToString()

            Dim smtp As New System.Net.Mail.SmtpClient("smtp.gmail.com")
            smtp.Port = 587
            smtp.Credentials = New System.Net.NetworkCredential(GMAIL_SENDER, GMAIL_APP_PASSWORD)
            smtp.EnableSsl = True

            Dim mail As New System.Net.Mail.MailMessage()
            mail.From = New System.Net.Mail.MailAddress(GMAIL_SENDER)
            mail.To.Add(toEmail)
            mail.Subject = "Password Reset Code"
            mail.Body = "Your 6-digit reset code is: " & code

            smtp.Send(mail)

            ResetPassword1.resetCode = code
            Return code
        Catch ex As Exception
            Cursor = Cursors.Default
            MessageBox.Show("Error: " & ex.Message)
            Return Nothing
        End Try
    End Function

    Private Sub LinkLabel3_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles LinkLabel3.LinkClicked
        Dim frm As New TimeInOutScan
        frm.Show()
        Me.Hide()
    End Sub
End Class