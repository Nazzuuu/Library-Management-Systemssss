Imports Microsoft.VisualBasic.ApplicationServices
Imports System.Drawing
Imports MySql.Data.MySqlClient
Imports System.ComponentModel

Public Class MainForm
    Public BorrowerEditsInfoForm As Borrowereditsinfo
    Private lastCheckedDate As Date = Date.Today
    Private allowRealClose As Boolean = False


    Private ackOverdue As Integer = 0
    Private ackDamaged As Integer = 0
    Private ackLost As Integer = 0
    Private ackDueSoon As Integer = 0
    Private ackPending As Integer = 0
    Private ackPenalty As Integer = 0
    Private ackLowStock As Integer = 0
    Private ackStaffOnline As Integer = 0


    Private uOverdue As Integer = 0
    Private uDamaged As Integer = 0
    Private uLost As Integer = 0
    Private uDueSoon As Integer = 0
    Private uPending As Integer = 0
    Private uPenalty As Integer = 0
    Private uLowStock As Integer = 0
    Private uStaffOnline As Integer = 0


    Private notifOverdue As Integer = 0
    Private notifDamaged As Integer = 0
    Private notifLost As Integer = 0
    Private notifDueSoon As Integer = 0
    Private notifInbox As Integer = 0
    Private notifPending As Integer = 0
    Private notifPenalty As Integer = 0
    Private notifLowStock As Integer = 0
    Private notifStaffOnline As Integer = 0
    Private lastNotifRefresh As DateTime = DateTime.MinValue


    Private inboxIsReadEnsured As Boolean = False


    Private Const SQL_DUE_SOON As String = "SELECT COUNT(*) FROM borrowinghistory_tbl WHERE Status = 'Borrowed' AND DueDate BETWEEN CURDATE() AND DATE_ADD(CURDATE(), INTERVAL 1 DAY)"
    Private Const SQL_INBOX_UNREAD As String = "SELECT COUNT(*) FROM inbox_tbl WHERE IsRead = 0"
    Private Const SQL_PENDING_BORROWER As String = "SELECT COUNT(*) FROM borrower_tbl WHERE Status = 'Pending'"
    Private Const SQL_UNPAID_PENALTY As String = "SELECT COUNT(DISTINCT TRIM(TransactionReceipt)) FROM pur_tbl WHERE UPPER(TRIM(Status)) = 'NOT PAID'"
    Private Const SQL_LOW_STOCK As String = "SELECT COUNT(*) FROM acquisition_tbl WHERE Quantity <= 1"
    Private Const SQL_STAFF_ONLINE As String = "SELECT COUNT(*) FROM user_staff_tbl WHERE is_logged_in = 1 AND Username <> @u"

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load

        If GlobalVarsModule.IsInDesignMode(Me) Then Return

        GlobalVarsModule.ActiveMainForm = Me

        Me.WindowState = FormWindowState.Maximized



        GlobalVarsModule.CurrentUserRole = "Guest"

        lblborrowcount()
        lblreturncount()
        lbldamagecount()
        lbllostcount()
        lbloverduecount()
        lblresercopies()
        lbltotalbookscount()
        btnexit.Visible = False

        InitNotificationBadge()
        RefreshNotifications()

        loadsu()

        GlobalVarsModule.StartAutoRefresh()
        GlobalVarsModule.InitializeDatabaseMonitor()
        LoadDurationSettings()

        Dim t As New System.Threading.Thread(AddressOf SendOverdueBorrowerNotifications)
        t.IsBackground = True
        t.Start()

        Try
            Dim autoNotificationTimer As New Timer()
            autoNotificationTimer.Interval = 1000
            AddHandler autoNotificationTimer.Tick, Sub(senderObj As Object, args As EventArgs)
                                                       Try

                                                           loadsu()
                                                           ' Background na ito para hindi mag-freeze ang UI habang nagse-send ng email
                                                           System.Threading.Tasks.Task.Run(Sub() SendOverdueBorrowerNotifications())
                                                       Catch
                                                       End Try
                                                   End Sub
            autoNotificationTimer.Start()
        Catch
        End Try

    End Sub



    Private Sub tmrDateChecker_Tick(sender As Object, e As EventArgs) Handles tmrDateChecker.Tick

        'Task.Run(Sub() SendOverdueBorrowerNotifications())
        System.Threading.Tasks.Task.Run(Sub() SendOverdueBorrowerNotifications())

    End Sub

    Private Sub Form1_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown


        sizelocation()

    End Sub


    Private Function UnseenCount(ByVal current As Integer, ByRef ack As Integer) As Integer
        If current < ack Then ack = current
        Return current - ack
    End Function

    Private Sub MainForm_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        Try

            GlobalVarsModule.ShutdownCleanup()
        Catch
        End Try
    End Sub
    Public Sub loadsu()

        Dim main As MainForm = Application.OpenForms.OfType(Of MainForm)().FirstOrDefault()
        If main IsNot Nothing AndAlso Not main.IsDisposed Then
            Try
                main.lbldamagecount()
                main.lbllostcount()
                main.lbloverduecount()
                main.lblreturncount()
                main.lblresercopies()
                main.lbltotalbookscount()
                main.RefreshNotifications()
            Catch ex As Exception
                MessageBox.Show("Error updating MainForm data: " & ex.Message, "Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End If


        Dim penaltyForm As Penalty = Application.OpenForms.OfType(Of Penalty)().FirstOrDefault()
        If penaltyForm IsNot Nothing AndAlso Not penaltyForm.IsDisposed Then
            Try
                penaltyForm.refreshpenalty()
            Catch ex As Exception
                MessageBox.Show("Error refreshing Penalty form: " & ex.Message, "Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End If

        Dim returningForm As Returning = Application.OpenForms.OfType(Of Returning)().FirstOrDefault()
        If returningForm IsNot Nothing AndAlso Not returningForm.IsDisposed Then
            Try
                returningForm.RefreshReturningData()
            Catch ex As Exception
                MessageBox.Show("Error refreshing Returning form: " & ex.Message, "Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End If


        'Dim bookForm As Book = Application.OpenForms.OfType(Of Book)().FirstOrDefault()
        'If bookForm IsNot Nothing AndAlso Not bookForm.IsDisposed Then
        '    Try
        '        bookForm.refreshbook()
        '    Catch ex As Exception
        '        MessageBox.Show("Error refreshing Book form: " & ex.Message, "Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        '    End Try
        'End If
    End Sub



    Private Sub Form1_Resize(sender As Object, e As EventArgs) Handles MyBase.Resize
        sizelocation()
    End Sub

    Public Sub sizelocation()

        If Me.WindowState = FormWindowState.Maximized Then
            lbl_borrow.Location = New Point(150, 90)
            lbl_return.Location = New Point(150, 90)
            lbl_overdue.Location = New Point(150, 90)
            lbl_damage.Location = New Point(150, 90)
            lbl_lost.Location = New Point(150, 90)
            lbl_reserve.Location = New Point(150, 90)

        ElseIf Me.WindowState = FormWindowState.Normal Then

            Panel_dash.Size = New Size(1015, 391)

            lbl_borrow.Location = New Point(95, 39)
            lbl_return.Location = New Point(95, 39)
            lbl_overdue.Location = New Point(95, 39)
            lbl_damage.Location = New Point(95, 39)
            lbl_lost.Location = New Point(95, 39)
            lbl_reserve.Location = New Point(95, 39)

        End If
    End Sub


    Public Sub SetupBorrowerUI(ByVal userType As String)

        Dim newProcessLocation As New Point(25, 13)


        If Panel_Process IsNot Nothing Then
            Panel_Process.Location = newProcessLocation
        End If


        If Panel_maintenance IsNot Nothing Then
            Panel_maintenance.Visible = False
        End If


        If Panel_Studentlogs IsNot Nothing Then
            Panel_Studentlogs.Visible = False
        End If

        If btnexit IsNot Nothing Then
            btnexit.Visible = True
        End If


        btnnotif.Visible = False
        lblnotifcount.Visible = False

    End Sub

    'Private Sub MainForm_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing


    '    If Not allowRealClose AndAlso e.CloseReason = CloseReason.UserClosing Then
    '        e.Cancel = True
    '        btnlogoutt.PerformClick()
    '    End If

    'End Sub


    Private Sub btnlogoutt_Click(sender As Object, e As EventArgs) Handles btnlogoutt.Click

        'allowRealClose = True

        Try

            Dim dialogResult As DialogResult = MessageBox.Show(
            "Are you sure you want to logout?",
            "Confirmation",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question
        )


            If dialogResult <> DialogResult.Yes Then
                Exit Sub
            End If


            Dim previousRole As String = GlobalVarsModule.GlobalRole
            Dim userEmail As String = GlobalVarsModule.GlobalEmail
            Dim userName As String = GlobalVarsModule.GlobalUsername

            If Not String.IsNullOrWhiteSpace(userName) AndAlso
           (previousRole.Equals("Librarian", StringComparison.OrdinalIgnoreCase) OrElse
            previousRole.Equals("Assistant Librarian", StringComparison.OrdinalIgnoreCase) OrElse
            previousRole.Equals("Staff", StringComparison.OrdinalIgnoreCase)) Then

                Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                    Dim updateTable As String = If(previousRole.Equals("Librarian", StringComparison.OrdinalIgnoreCase),
                                               "superadmin_tbl",
                                               "user_staff_tbl")

                    Dim updateQuery As String =
                    $"UPDATE {updateTable} SET CurrentIP = '0.0.0.0', is_logged_in = 0 WHERE Username = @username"

                    Using updateCmd As New MySqlCommand(updateQuery, con)
                        updateCmd.Parameters.AddWithValue("@username", userName)
                        con.Open()
                        updateCmd.ExecuteNonQuery()
                    End Using
                End Using
            End If


            If previousRole.Equals("Librarian", StringComparison.OrdinalIgnoreCase) OrElse
           previousRole.Equals("Assistant Librarian", StringComparison.OrdinalIgnoreCase) OrElse
           previousRole.Equals("Staff", StringComparison.OrdinalIgnoreCase) Then

                GlobalVarsModule.LogAudit(
                actionType:="LOGOUT SUCCESS",
                formName:="MAIN FORM",
                description:=$"User '{userName}' ({previousRole}) successfully logged out.",
                recordID:="N/A"
            )
            End If


            GlobalVarsModule.GlobalRole = "Guest"
            GlobalVarsModule.GlobalEmail = ""
            GlobalVarsModule.GlobalUsername = ""
            GlobalVarsModule.CurrentUserRole = "Guest"
            GlobalVarsModule.CurrentBorrowerType = ""
            GlobalVarsModule.CurrentBorrowerID = ""
            GlobalVarsModule.CurrentUserID = ""
            GlobalVarsModule.CurrentEmployeeID = ""
            GlobalVarsModule.StopAutoRefresh()



            If Borrowing IsNot Nothing AndAlso Not Borrowing.IsDisposed Then Borrowing.Close()

            If GlobalVarsModule.ActiveMainForm IsNot Nothing AndAlso Not GlobalVarsModule.ActiveMainForm.IsDisposed Then

                GlobalVarsModule.SuppressShutdownCleanup = True
                GlobalVarsModule.ActiveMainForm.Close()
                GlobalVarsModule.ActiveMainForm.Dispose()
                GlobalVarsModule.ActiveMainForm = Nothing
                GlobalVarsModule.SuppressShutdownCleanup = False
            End If


            Me.Hide()
            If GlobalVarsModule.loginform Is Nothing OrElse GlobalVarsModule.loginform.IsDisposed Then
                GlobalVarsModule.loginform = New login()
            End If

            GlobalVarsModule.loginform.txtuser.Clear()
            GlobalVarsModule.loginform.txtpass.Clear()
            GlobalVarsModule.loginform.Show()
            GlobalVarsModule.loginform.BringToFront()

        Catch ex As Exception
            MessageBox.Show("Logout failed: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub






    Public Sub ResetToMainDashboard()

        Panel_dash.BringToFront()
        lblform.Text = "MAIN FORM"


        Dim lumabasna As Boolean = False
        If lumabasna = False Then

            Me.Panel_dash.Controls.Add(dshboard)
            Me.Panel_dash.Controls.Add(Panel_User)
            Me.Panel_dash.Controls.Add(Panel_welcome)

            lumabasna = True
        End If

    End Sub

    Private Sub MaintenanceToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles MaintenanceToolStripMenuItem.Click

        loadsu()
        System.Threading.Tasks.Task.Run(Sub() SendOverdueBorrowerNotifications())


        MaintenanceToolStripMenuItem.ForeColor = Color.DarkGray

        Dim lumabasna As Boolean = False
        Book.Close()

        Panel_dash.Controls.Remove(Book)
        Panel_dash.Controls.Remove(Borrower)
        Panel_dash.Controls.Remove(Users)
        Panel_dash.Controls.Remove(Acquisition2)
        Panel_dash.Controls.Remove(Accession)
        Panel_dash.Controls.Remove(oras)
        Panel_dash.Controls.Remove(Borrowing)
        Panel_dash.Controls.Remove(PrintReceiptForm)
        Panel_dash.Controls.Remove(TimeInOutRecord)
        Panel_dash.Controls.Remove(BorrowingHistory)
        Panel_dash.Controls.Remove(Penalty)
        Panel_dash.Controls.Remove(BookBorrowingConfirmation)
        Panel_dash.Controls.Remove(Returning)
        Panel_dash.Controls.Remove(AuditTrail)
        Panel_dash.Controls.Remove(ReportsForm)
        Panel_dash.Controls.Remove(BorrowBook)

        Panel_User.Show()

        If lumabasna = False Then
            Panel_dash.Controls.Add(dshboard)
            Panel_dash.Controls.Add(Panel_User)
            Panel_dash.Controls.Add(Panel_welcome)

            lumabasna = True
        End If

        lblform.Text = "MAIN FORM"

    End Sub

    Private Sub MaintenanceToolStripMenuItem_DropDownClosed(sender As Object, e As EventArgs) Handles MaintenanceToolStripMenuItem.DropDownClosed
        MaintenanceToolStripMenuItem.ForeColor = Color.White
    End Sub

    Private Sub ToolStripMenuItem2_Click(sender As Object, e As EventArgs) Handles SettingsStripMenuItem.Click

        loadsu()

        SettingsStripMenuItem.ForeColor = Color.DarkGray

        Dim lumabasna As Boolean = False
        Book.Close()

        Panel_dash.Controls.Remove(Book)
        Panel_dash.Controls.Remove(Borrower)
        Panel_dash.Controls.Remove(Users)
        Panel_dash.Controls.Remove(Acquisition2)
        Panel_dash.Controls.Remove(Accession)
        Panel_dash.Controls.Remove(oras)
        Panel_dash.Controls.Remove(Borrowing)
        Panel_dash.Controls.Remove(PrintReceiptForm)
        Panel_dash.Controls.Remove(TimeInOutRecord)
        Panel_dash.Controls.Remove(BorrowingHistory)
        Panel_dash.Controls.Remove(Penalty)
        Panel_dash.Controls.Remove(BookBorrowingConfirmation)
        Panel_dash.Controls.Remove(Returning)
        Panel_dash.Controls.Remove(AuditTrail)
        Panel_dash.Controls.Remove(ReportsForm)
        Panel_dash.Controls.Remove(LibraryCard)
        Panel_dash.Controls.Remove(BorrowBook)


        If lumabasna = False Then
            Panel_dash.Controls.Add(dshboard)
            Panel_dash.Controls.Add(Panel_User)
            Panel_dash.Controls.Add(Panel_welcome)

            lumabasna = True
        End If

        lblform.Text = "MAIN FORM"
        ''
    End Sub

    Private Sub ToolStripMenuItem2_DropDownClosed(sender As Object, e As EventArgs) Handles SettingsStripMenuItem.DropDownClosed
        SettingsStripMenuItem.ForeColor = Color.White
    End Sub

    Private Sub ActiveToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles Audit_Trail.Click

        loadsu()
        System.Threading.Tasks.Task.Run(Sub() SendOverdueBorrowerNotifications())

        SettingsStripMenuItem.ForeColor = Color.White

        Dim lumabasna As Boolean = False
        Book.Close()

        Panel_dash.Controls.Remove(Book)
        Panel_dash.Controls.Remove(Borrower)
        Panel_dash.Controls.Remove(Users)
        Panel_dash.Controls.Remove(Acquisition2)
        Panel_dash.Controls.Remove(Accession)
        Panel_dash.Controls.Remove(oras)
        Panel_dash.Controls.Remove(Borrowing)
        Panel_dash.Controls.Remove(PrintReceiptForm)
        Panel_dash.Controls.Remove(TimeInOutRecord)
        Panel_dash.Controls.Remove(BorrowingHistory)
        Panel_dash.Controls.Remove(Penalty)
        Panel_dash.Controls.Remove(BookBorrowingConfirmation)
        Panel_dash.Controls.Remove(Returning)
        Panel_dash.Controls.Remove(ReportsForm)


        If lumabasna = False Then
            Panel_dash.Controls.Add(dshboard)
            Panel_dash.Controls.Add(Panel_User)
            Panel_dash.Controls.Add(Panel_welcome)

            lumabasna = True
        End If


        Panel_dash.Controls.Clear()

        With AuditTrail
            .TopLevel = False
            .TopMost = True
            .BringToFront()
            Panel_dash.Controls.Add(AuditTrail)

            .Show()

            Book.DataGridView1.ClearSelection()
            Book.DataGridView1.CurrentCell = Nothing
        End With

        lblform.Text = "AUDIT-TRAIL FORM"

    End Sub

    Private Sub ToolStripMenuItem1_DropDownClosed(sender As Object, e As EventArgs) Handles ProcessStripMenuItem.DropDownClosed
        ProcessStripMenuItem.ForeColor = Color.White
    End Sub

    Private Sub ToolStripMenuItem1_Click(sender As Object, e As EventArgs) Handles ProcessStripMenuItem.Click

        loadsu()
        System.Threading.Tasks.Task.Run(Sub() SendOverdueBorrowerNotifications())


        ProcessStripMenuItem.ShowDropDown()

        ProcessStripMenuItem.ForeColor = Color.DarkGray


        Panel_dash.Controls.Clear()
        Book.Close()
        Panel_dash.Controls.Remove(Book)
        Panel_dash.Controls.Remove(Borrower)
        Panel_dash.Controls.Remove(Users)
        Panel_dash.Controls.Remove(Acquisition2)
        Panel_dash.Controls.Remove(Accession)
        Panel_dash.Controls.Remove(oras)
        Panel_dash.Controls.Remove(Borrowing)
        Panel_dash.Controls.Remove(PrintReceiptForm)
        Panel_dash.Controls.Remove(TimeInOutRecord)
        Panel_dash.Controls.Remove(BorrowingHistory)
        Panel_dash.Controls.Remove(Penalty)
        Panel_dash.Controls.Remove(BookBorrowingConfirmation)
        Panel_dash.Controls.Remove(Returning)
        Panel_dash.Controls.Remove(AuditTrail)
        Panel_dash.Controls.Remove(ReportsForm)

        Panel_User.Show()



        If GlobalVarsModule.CurrentUserRole = "Borrower" Then

            'If BorrowBook Is Nothing Then
            '    BorrowBook = New BorrowBook()
            'End If

            With BorrowBook
                .TopMost = True
                .TopLevel = False

                .BringToFront()
                Panel_dash.Controls.Add(BorrowBook)
                Accession.btnview.Visible = True

                '.SetupBorrowerFields()
                .Show()

                .DataGridView1.ClearSelection()
                .DataGridView1.CurrentCell = Nothing
            End With

            lblform.Text = "BORROWING FORM"

        Else


            Dim lumabasna As Boolean = False
            If lumabasna = False Then
                Panel_dash.Controls.Add(dshboard)
                Panel_dash.Controls.Add(Panel_User)
                Panel_dash.Controls.Add(Panel_welcome)

                lumabasna = True
            End If

            Accession.btnview.Visible = True

            Accession.DataGridView1.ClearSelection()
            Acquisition2.DataGridView1.ClearSelection()
            oras.DataGridView1.ClearSelection()

            lblform.Text = "MAIN FORM"

        End If


    End Sub


    Private Sub ToolStripMenuItem2_MouseHover(sender As Object, e As EventArgs) Handles SettingsStripMenuItem.MouseHover

        Cursor = Cursors.Hand
    End Sub

    Private Sub ToolStripMenuItem2_MouseLeave(sender As Object, e As EventArgs) Handles SettingsStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub MaintenanceToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles MaintenanceToolStripMenuItem.MouseHover
        Me.Cursor = Cursors.Hand
    End Sub

    Private Sub MaintenanceToolStripMenuItem_Mouseleave(sender As Object, e As EventArgs) Handles MaintenanceToolStripMenuItem.MouseLeave
        Me.Cursor = Cursors.Default
    End Sub




    Private Sub btn_borrowed_MouseHover(sender As Object, e As EventArgs) Handles btn_borrowed.MouseHover
        Cursor = Cursors.Hand

    End Sub

    Private Sub btn_rtn_MouseHover(sender As Object, e As EventArgs) Handles btn_rtn.MouseHover
        Me.Cursor = Cursors.Hand
    End Sub

    Private Sub btn_overdue_MouseHover(sender As Object, e As EventArgs) Handles btn_overdue.MouseHover
        Me.Cursor = Cursors.Hand
    End Sub

    Private Sub btn_dmg_MouseHover(sender As Object, e As EventArgs) Handles btn_dmg.MouseHover
        Me.Cursor = Cursors.Hand
    End Sub

    Private Sub btn_lost_MouseHover(sender As Object, e As EventArgs) Handles btn_lost.MouseHover
        Cursor = Cursors.Hand

    End Sub

    Private Sub btn_borrowed_MouseLeave(sender As Object, e As EventArgs) Handles btn_borrowed.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub btn_rtn_MouseLeave(sender As Object, e As EventArgs) Handles btn_rtn.MouseLeave
        Me.Cursor = Cursors.Default
    End Sub

    Private Sub btn_overdue_MouseLeave(sender As Object, e As EventArgs) Handles btn_overdue.MouseLeave
        Me.Cursor = Cursors.Default
    End Sub

    Private Sub btn_dmg_MouseLeave(sender As Object, e As EventArgs) Handles btn_dmg.MouseLeave
        Me.Cursor = Cursors.Default
    End Sub

    Private Sub btn_lost_MouseLeave(sender As Object, e As EventArgs) Handles btn_lost.MouseLeave
        Cursor = Cursors.Default
    End Sub



    Private Sub SectionToolStripMenuItem2_Click(sender As Object, e As EventArgs) Handles SectionToolStripMenuItem2.Click
        Section.ShowDialog()
    End Sub


    Private Sub BookMaintenanceToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles BookMaintenanceToolStripMenuItem.Click
        Panel_dash.Controls.Clear()

        With Book
            .TopLevel = False
            .TopMost = True
            .BringToFront()
            Panel_dash.Controls.Add(Book)
            Book.Size = New Size(1370, 700)

            .Show()

            Book.DataGridView1.ClearSelection()
            Book.DataGridView1.CurrentCell = Nothing
        End With

        lblform.Text = "BOOK FORM"

    End Sub

    Private Sub SectionToolStripMenuItem1_Click(sender As Object, e As EventArgs) Handles SectionToolStripMenuItem1.Click
        Department.ShowDialog()
    End Sub

    Private Sub RegisterToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles RegisterToolStripMenuItem.Click

        Panel_dash.Controls.Clear()


        With Borrower
            .TopLevel = False
            .TopMost = True
            Panel_dash.Controls.Add(Borrower)
            Borrower.Size = New Size(1370, 700)

            .Show()

            Borrower.DataGridView1.ClearSelection()
            Borrower.DataGridView1.CurrentCell = Nothing

        End With

        lblform.Text = "BORROWER FORM"
    End Sub

    Private Sub UserMaintenanceToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles UserMaintenanceToolStripMenuItem.Click

        For Each formInApp As Form In Application.OpenForms
            If TypeOf formInApp Is Users Then
                Dim Users As Users = CType(formInApp, Users)
                Users.LoadUserData()
            End If
        Next

        Panel_dash.Controls.Clear()

        With Users
            .TopLevel = False
            .TopMost = True
            Panel_dash.Controls.Add(Users)
            Users.Size = New Size(1370, 700)

            .Show()

            Users.DataGridView1.ClearSelection()
            Users.DataGridView1.CurrentCell = Nothing
        End With

        lblform.Text = "USER FORM"
    End Sub


    Private Sub GradeToolStripMenuItem1_Click(sender As Object, e As EventArgs) Handles GradeToolStripMenuItem1.Click
        Grade.ShowDialog()
    End Sub

    Private Sub StrandToolStripMenuItem1_Click(sender As Object, e As EventArgs) Handles StrandToolStripMenuItem1.Click
        Strand.ShowDialog()
    End Sub

    Private Sub AcquisitionToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles AcquisitionToolStripMenuItem.Click

        Panel_dash.Controls.Clear()

        With Acquisition2
            .TopMost = True
            .TopLevel = False
            .BringToFront()
            Panel_dash.Controls.Add(Acquisition2)


            .Show()

            Acquisition2.DataGridView1.ClearSelection()
            Acquisition2.DataGridView1.CurrentCell = Nothing


        End With

        lblform.Text = "ACQUISITION FORM"
    End Sub

    Private Sub AccessionToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles AccessionToolStripMenuItem.Click

        Panel_dash.Controls.Clear()

        With Accession
            .TopMost = True
            .TopLevel = False
            .BringToFront()
            Panel_dash.Controls.Add(Accession)

            .Show()

            Accession.DataGridView1.ClearSelection()
            Accession.DataGridView1.CurrentCell = Nothing

        End With

        lblform.Text = "ACCESSION FORM"

        For Each form In Application.OpenForms
            If TypeOf form Is MainForm Then
                Dim load = DirectCast(form, MainForm)
                load.lbldamagecount()
                load.lbllostcount()
                load.lbloverduecount()
            End If
        Next

    End Sub

    'dim con as new mysqlconnection (connectionstring)
    'dim com as new mysqlcommand ("")

    Private Sub TimeInToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles TimeInToolStripMenuItem.Click

        Panel_dash.Controls.Clear()

        With oras

            .TopMost = True
            .TopLevel = False
            .BringToFront()
            Panel_dash.Controls.Add(oras)

            .Show()

            oras.DataGridView1.ClearSelection()
            oras.DataGridView1.CurrentCell = Nothing


        End With

        lblform.Text = "TIME-IN/OUT FORM"
    End Sub

    Private Sub ShelfToolStripMenuItem_Click(sender As Object, e As EventArgs)
        Shelf.ShowDialog()
    End Sub

    Private Sub PenaltyManagementToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles PenaltyManagementToolStripMenuItem.Click
        Penalty_Management.ShowDialog()
    End Sub

    Private Sub BorrowToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles BorrowToolStripMenuItem.Click

        With BorrowBook

            Panel_dash.Controls.Clear()
            .TopMost = True
            .TopLevel = False
            .BringToFront()
            Panel_dash.Controls.Add(BorrowBook)

            '.SetupBorrowerFields()
            .Show()

            Borrowing.DataGridView1.ClearSelection()
            Borrowing.DataGridView1.CurrentCell = Nothing

        End With

        lblform.Text = "BORROWING FORM"

        'Borrowing.SetupBorrowerFields()


    End Sub

    Private Sub btninfo_MouseHover(sender As Object, e As EventArgs)

        Cursor = Cursors.Hand

    End Sub

    Private Sub btninfo_Mouseleave(sender As Object, e As EventArgs)

        Cursor = Cursors.Default

    End Sub


    Private Sub btn_reserve_MouseHover(sender As Object, e As EventArgs) Handles btn_reserve.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub btn_reserve_Mouseleave(sender As Object, e As EventArgs) Handles btn_reserve.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub BookMaintenanceToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles BookMaintenanceToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand

    End Sub

    Private Sub BookMaintenanceToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles BookMaintenanceToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default

    End Sub

    Private Sub PenaltyManagementToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles PenaltyManagementToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand

    End Sub

    Private Sub PenaltyManagementToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles PenaltyManagementToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub DepartmentToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles DepartmentToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand

    End Sub

    Private Sub DepartmentToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles DepartmentToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub SectionToolStripMenuItem1_MouseHover(sender As Object, e As EventArgs) Handles SectionToolStripMenuItem1.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub SectionToolStripMenuItem1_MouseLeave(sender As Object, e As EventArgs) Handles SectionToolStripMenuItem1.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub SectionToolStripMenuItem2_MouseHover(sender As Object, e As EventArgs) Handles SectionToolStripMenuItem2.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub SectionToolStripMenuItem2_MouseLeave(sender As Object, e As EventArgs) Handles SectionToolStripMenuItem2.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub GradeToolStripMenuItem1_MouseHover(sender As Object, e As EventArgs) Handles GradeToolStripMenuItem1.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub GradeToolStripMenuItem1_MouseLeave(sender As Object, e As EventArgs) Handles GradeToolStripMenuItem1.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub StrandToolStripMenuItem1_MouseHover(sender As Object, e As EventArgs) Handles StrandToolStripMenuItem1.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub StrandToolStripMenuItem1_MouseLeave(sender As Object, e As EventArgs) Handles StrandToolStripMenuItem1.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub RegisterToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles RegisterToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub RegisterToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles RegisterToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub UserMaintenanceToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles UserMaintenanceToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub UserMaintenanceToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles UserMaintenanceToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub AcquisitionToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles AcquisitionToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub AcquisitionToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles AcquisitionToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub AccessionToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles AccessionToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub AccessionToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles AccessionToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub StudentLogsToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles StudentLogsToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub StudentLogsToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles StudentLogsToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub TimeInToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles TimeInToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub TimeInToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles TimeInToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub BorrowToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles BorrowToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub CirculationToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles CirculationToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub CirculationToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles CirculationToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub BorrowToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles BorrowToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub ReturnToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles ReturnToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub ReturnToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles ReturnToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub PenaltyToolStripMenuItem_MouseHover(sender As Object, e As EventArgs) Handles PenaltyToolStripMenuItem.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub PenaltyToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs) Handles PenaltyToolStripMenuItem.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub Audit_Trail_MouseHover(sender As Object, e As EventArgs) Handles Audit_Trail.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub Audit_Trail_MouseLeave(sender As Object, e As EventArgs) Handles Audit_Trail.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub EditInfoToolStripMenuItem_MouseHover(sender As Object, e As EventArgs)
        Cursor = Cursors.Hand
    End Sub

    Private Sub EditInfoToolStripMenuItem_MouseLeave(sender As Object, e As EventArgs)
        Cursor = Cursors.Default
    End Sub

    Private Sub btnlogoutt_MouseHover(sender As Object, e As EventArgs) Handles btnlogoutt.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub btnlogoutt_MouseLeave(sender As Object, e As EventArgs) Handles btnlogoutt.MouseLeave
        Cursor = Cursors.Default
    End Sub



    Public Sub lblborrowcount()
        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim count As Integer = 0

        Try
            con.Open()


            Dim query As String = "SELECT COUNT(AccessionID) FROM acession_tbl WHERE Status = 'Borrowed'"


            Using cmd As New MySqlCommand(query, con)
                Dim result As Object = cmd.ExecuteScalar()

                If result IsNot DBNull.Value AndAlso result IsNot Nothing Then
                    count = Convert.ToInt32(result)
                Else
                    count = 0
                End If
            End Using

            lbl_borrow.Text = count.ToString()

        Catch ex As Exception
            MessageBox.Show("Error counting currently borrowed books: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            If con.State = ConnectionState.Open Then
                con.Close()
            End If
        End Try
    End Sub


    Public Sub lblreturncount()
        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim finalReturnCount As Integer = 0

        Try
            con.Open()


            Dim returnedQuery As String = "SELECT COALESCE(SUM(BookTotal), 0) FROM returning_tbl WHERE Status NOT LIKE 'Lost%'"

            Using cmd As New MySqlCommand(returnedQuery, con)
                Dim result As Object = cmd.ExecuteScalar()
                finalReturnCount = Convert.ToInt32(result)
            End Using

            lbl_return.Text = finalReturnCount.ToString("0")

        Catch ex As Exception
            MessageBox.Show("Error getting the final count of returned books: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            If con.State = ConnectionState.Open Then
                con.Close()
            End If
        End Try
    End Sub

    Public Sub lbldamagecount()
        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim count As Integer = 0

        Try
            con.Open()

            Dim query As String = "SELECT COUNT(*) FROM acession_tbl WHERE Status LIKE 'Damaged%'"

            Using cmd As New MySqlCommand(query, con)
                Dim result As Object = cmd.ExecuteScalar()

                If result IsNot DBNull.Value AndAlso result IsNot Nothing Then
                    count = Convert.ToInt32(result)
                Else
                    count = 0
                End If
            End Using

            lbl_damage.Text = count.ToString("0")

        Catch ex As Exception
            MessageBox.Show("Error counting damaged books: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            If con.State = ConnectionState.Open Then
                con.Close()
            End If
        End Try
    End Sub

    Public Sub lbllostcount()
        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim count As Integer = 0

        Try
            con.Open()

            Dim query As String = "SELECT COUNT(*) FROM acession_tbl WHERE Status LIKE 'Lost%'"

            Using cmd As New MySqlCommand(query, con)
                Dim result As Object = cmd.ExecuteScalar()

                If result IsNot DBNull.Value AndAlso result IsNot Nothing Then
                    count = Convert.ToInt32(result)
                Else
                    count = 0
                End If
            End Using

            lbl_lost.Text = count.ToString("0")

        Catch ex As Exception
            MessageBox.Show("Error counting lost books: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            If con.State = ConnectionState.Open Then
                con.Close()
            End If
        End Try
    End Sub

    Public Sub lbloverduecount()
        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim count As Integer = 0

        Try
            con.Open()


            Dim query As String = "SELECT SUM(BookTotal) FROM returning_tbl WHERE Status = 'Overdue'"

            Using cmd As New MySqlCommand(query, con)
                Dim result As Object = cmd.ExecuteScalar()

                If result IsNot DBNull.Value AndAlso result IsNot Nothing Then

                    count = Convert.ToInt32(result)
                Else
                    count = 0
                End If
            End Using

            lbl_overdue.Text = count.ToString("0")

        Catch ex As Exception
            MessageBox.Show("Error counting overdue books: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            If con.State = ConnectionState.Open Then
                con.Close()
            End If
        End Try
    End Sub

    Public Sub lblresercopies()

        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim count As Integer = 0

        Try
            con.Open()

            Dim query As String = "SELECT COUNT(*) FROM reservecopiess_tbl"

            Using cmd As New MySqlCommand(query, con)
                Dim result As Object = cmd.ExecuteScalar()

                If result IsNot DBNull.Value AndAlso result IsNot Nothing Then
                    count = Convert.ToInt32(result)
                Else
                    count = 0
                End If
            End Using

            lbl_reserve.Text = count.ToString("0")

        Catch ex As Exception
            MessageBox.Show("Error counting reserved copies: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            If con.State = ConnectionState.Open Then
                con.Close()
            End If
        End Try
    End Sub


    Public Sub lbltotalbookscount()
        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim cmd As New MySqlCommand("SELECT SUM(Quantity) FROM acquisition_tbl", con)
        Dim count As Object = 0

        Try
            con.Open()
            count = cmd.ExecuteScalar()

            If IsDBNull(count) Or IsNothing(count) Then

                lbltotalbooks.Text = "0"
            Else

                lbltotalbooks.Text = count.ToString()
            End If
        Catch ex As Exception
            MsgBox(ex.Message, vbCritical)
        Finally
            If con.State = ConnectionState.Open Then con.Close()
        End Try
    End Sub

    Private Sub PrintReceiptToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles PrintReceiptToolStripMenuItem.Click

        Panel_dash.Controls.Clear()

        With PrintReceiptForm

            .TopMost = True
            .TopLevel = False
            .BringToFront()
            Panel_dash.Controls.Add(PrintReceiptForm)

            .Show()


        End With

        lblform.Text = "PRINT RECEIPT FORM"

        For Each form In Application.OpenForms
            If TypeOf form Is PrintReceiptForm Then
                Dim lblload = DirectCast(form, PrintReceiptForm)
                lblload.refreshreceipt()
            End If
        Next

    End Sub

    Private Sub AttendanceRecordToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles AttendanceRecordToolStripMenuItem.Click
        Panel_dash.Controls.Clear()

        With TimeInOutRecord
            .TopLevel = False
            .TopMost = True
            .BringToFront()
            Panel_dash.Controls.Add(TimeInOutRecord)

            .Show()

            TimeInOutRecord.DataGridView1.ClearSelection()
            TimeInOutRecord.DataGridView1.CurrentCell = Nothing
            TimeInOutRecord.chkSelectAll.Checked = False
        End With

        lblform.Text = "TIME-IN/OUT RECORD FORM"

        For Each form In Application.OpenForms
            If TypeOf form Is TimeInOutRecord Then
                Dim haysu = DirectCast(form, TimeInOutRecord)
                haysu.refreshtimeoutrecrod()
            End If
        Next
    End Sub



    Private Sub btnexit_Click(sender As Object, e As EventArgs) Handles btnexit.Click

        Dim isBorrowerTimedIn As Boolean = False
        Dim borrowerID As String = GlobalVarsModule.CurrentBorrowerID

        If GlobalVarsModule.CurrentUserRole = "Borrower" Then

            isBorrowerTimedIn = GlobalVarsModule.IsBorrowerStillTimedIn(borrowerID)
        End If

        Using exitForm As New StayLogoutFormm()

            exitForm.IsTimedIn = isBorrowerTimedIn

            Dim dialogResult = exitForm.ShowDialog()

            If dialogResult = DialogResult.Yes Then

                If GlobalVarsModule.CurrentUserRole = "Borrower" Then

                    Me.Hide()
                    login.Show()
                Else
                    Return
                End If

            ElseIf dialogResult = DialogResult.Retry Then

                If GlobalVarsModule.CurrentUserRole = "Borrower" Then

                    TimeInToolStripMenuItem_Click(sender, e)
                End If
                Exit Sub

            ElseIf dialogResult = DialogResult.No Then

                btnlogoutt_Click(sender, e)

            ElseIf dialogResult = DialogResult.Cancel Then

                Return
            End If
        End Using

    End Sub

    Private Sub ReturnToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles ReturnToolStripMenuItem.Click

        Panel_dash.Controls.Clear()

        With Returning
            .TopLevel = False
            .TopMost = True
            .BringToFront()
            Panel_dash.Controls.Add(Returning)

            .Show()

            Book.DataGridView1.ClearSelection()
            Book.DataGridView1.CurrentCell = Nothing
        End With

        lblform.Text = "RETURNING FORM"

    End Sub

    Private Sub BorrowingHistoryToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles BorrowingHistoryToolStripMenuItem.Click

        Panel_dash.Controls.Clear()

        With BorrowingHistory
            .TopMost = True
            .TopLevel = False
            .BringToFront()
            Panel_dash.Controls.Add(BorrowingHistory)


            .Show()

            Acquisition2.DataGridView1.ClearSelection()
            Acquisition2.DataGridView1.CurrentCell = Nothing


        End With

        lblform.Text = "BORROWING HISTORY FORM"

        For Each form In Application.OpenForms
            If TypeOf form Is BorrowingHistory Then
                Dim load = DirectCast(form, BorrowingHistory)
                load.refreshhistory()
            End If
        Next

    End Sub

    Private Sub BorrowingConfirmationToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles BorrowingConfirmationToolStripMenuItem.Click

        For Each form In Application.OpenForms
            If TypeOf form Is BookBorrowingConfirmation Then
                Dim confForm = DirectCast(form, BookBorrowingConfirmation)
                Application.DoEvents()
                System.Threading.Thread.Sleep(150)
                confForm.refreshconfirmation()
                Exit For
            End If
        Next

        Panel_dash.Controls.Clear()

        With BookBorrowingConfirmation
            .TopLevel = False
            .TopMost = True
            .BringToFront()
            Panel_dash.Controls.Add(BookBorrowingConfirmation)

            .Show()

            Book.DataGridView1.ClearSelection()
            Book.DataGridView1.CurrentCell = Nothing
        End With

        lblform.Text = "CONFIRMATION FORM"

    End Sub

    Private Sub PenaltyToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles PenaltyToolStripMenuItem.Click

        Panel_dash.Controls.Clear()

        'With Penalty
        '    .TopLevel = False
        '    .TopMost = True
        '    .BringToFront()
        '    Panel_dash.Controls.Add(Penalty)

        '    .Show()

        '    Book.DataGridView1.ClearSelection()
        '    Book.DataGridView1.CurrentCell = Nothing
        'End With

        PenaltyFormm.ShowDialog()

        lblform.Text = "PENALTY FORM"

    End Sub

    Private Sub btn_borrowed_Click(sender As Object, e As EventArgs) Handles btn_borrowed.Click

        For Each form In Application.OpenForms
            If TypeOf form Is BorrowedView Then
                Dim load = DirectCast(form, BorrowedView)
                load.refreshbrw()
            End If
        Next

        BorrowedView.ShowDialog()
    End Sub

    Private Sub btn_rtn_Click(sender As Object, e As EventArgs) Handles btn_rtn.Click

        For Each form In Application.OpenForms
            If TypeOf form Is ReturnedView Then
                Dim load = DirectCast(form, ReturnedView)
                load.refreshreturned()
            End If
        Next

        ReturnedView.ShowDialog()
    End Sub

    Private Sub btn_overdue_Click(sender As Object, e As EventArgs) Handles btn_overdue.Click
        OverdueView.ShowDialog()
    End Sub

    Private Sub btn_dmg_Click(sender As Object, e As EventArgs) Handles btn_dmg.Click
        For Each form In Application.OpenForms
            If TypeOf form Is DamagedView Then
                Dim load = DirectCast(form, DamagedView)
                load.refreshdamage()
            End If
        Next
        DamagedView.ShowDialog()
    End Sub

    Private Sub btn_lost_Click(sender As Object, e As EventArgs) Handles btn_lost.Click

        For Each form In Application.OpenForms
            If TypeOf form Is LostView Then
                Dim load = DirectCast(form, LostView)
                load.refreshlost()
            End If
        Next

        LostView.ShowDialog()
    End Sub

    Private Sub btn_reserve_Click(sender As Object, e As EventArgs) Handles btn_reserve.Click

        For Each form In Application.OpenForms
            If TypeOf form Is ReserveCopiesView Then
                Dim load = DirectCast(form, ReserveCopies)
                load.reserveload()
            End If
        Next

        ReserveCopiesView.ShowDialog()
    End Sub

    Private Sub btntotalbooks_Click(sender As Object, e As EventArgs) Handles btntotalbooks.Click

        For Each form In Application.OpenForms
            If TypeOf form Is TotalBooksView Then
                Dim load = DirectCast(form, TotalBooksView)
                load.refreshtotalbooks()
            End If
        Next
        TotalBooksView.ShowDialog()
    End Sub

    Private Sub btntotalbooks_MouseHover(sender As Object, e As EventArgs) Handles btntotalbooks.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub btntotalbooks_MouseLeave(sender As Object, e As EventArgs) Handles btntotalbooks.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub BorrowerAccountToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles BorrowerAccountToolStripMenuItem.Click
        Borrowereditsinfo.ShowDialog()
    End Sub

    Private Sub MyAccountToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles MyAccountToolStripMenuItem.Click
        Superadmin.ShowDialog()
    End Sub

    Private Sub BorrowerAccountToolStripMenuItem1_Click(sender As Object, e As EventArgs) Handles BorrowerAccountToolStripMenuItem1.Click
        Borrowereditsinfo.ShowDialog()
    End Sub

    Private Sub AuthorToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles AuthorToolStripMenuItem.Click
        Author.ShowDialog()
    End Sub

    Private Sub genre_click(sender As Object, e As EventArgs) Handles GenreToolStripMenuItem.Click
        Genre.ShowDialog()
    End Sub

    Private Sub publisher_click(sender As Object, e As EventArgs) Handles PublisherToolStripMenuItem.Click
        Publisher.ShowDialog()
    End Sub

    Private Sub language_click(sender As Object, e As EventArgs) Handles LanguageToolStripMenuItem.Click
        Language.ShowDialog()
    End Sub

    Private Sub bookshelves_click(sender As Object, e As EventArgs) Handles BookShelvesToolStripMenuItem.Click
        Shelf.ShowDialog()
    End Sub

    Private Sub supplier_click(sender As Object, e As EventArgs) Handles SupplierToolStripMenuItem.Click
        Supplier.ShowDialog()
    End Sub

    Private Sub BorrowLimitToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles BorrowLimitToolStripMenuItem.Click
        DurationForm.ShowDialog()
    End Sub

    Private Sub ReportsToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles ReportsToolStripMenuItem.Click
        Panel_dash.Controls.Clear()

        With ReportsForm
            .TopLevel = False
            .FormBorderStyle = FormBorderStyle.None
            .Dock = DockStyle.Fill
            Panel_dash.Controls.Add(ReportsForm)
            .BringToFront()
            .Show()
        End With

        lblform.Text = "REPORTS"
    End Sub

    Private Sub LibraryCardToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles LibraryCardToolStripMenuItem.Click
        Panel_dash.Controls.Clear()

        LibraryCardss.Show()

        lblform.Text = "LIBRARY CARD FORM"

        Try
            Dim mf As MainForm = Nothing

            If GlobalVarsModule.ActiveMainForm IsNot Nothing AndAlso Not GlobalVarsModule.ActiveMainForm.IsDisposed Then
                mf = GlobalVarsModule.ActiveMainForm
            Else
                mf = Application.OpenForms.OfType(Of MainForm)().FirstOrDefault()
            End If

            If mf IsNot Nothing Then
                Try
                    If mf.InvokeRequired Then
                        mf.BeginInvoke(New Action(Sub() mf.ProcessStripMenuItem.PerformClick()))
                    Else
                        mf.ProcessStripMenuItem.PerformClick()
                        mf.ProcessStripMenuItem.HideDropDown()
                    End If
                Catch

                End Try
            End If
        Catch
        End Try


        'With LibraryCard
        '    .TopLevel = False
        '    .TopMost = True
        '    .BringToFront()
        '    Panel_dash.Controls.Add(LibraryCard)

        '    .Show()

        '    Book.DataGridView1.ClearSelection()
        '    Book.DataGridView1.CurrentCell = Nothing
        'End With

        'lblform.Text = "LIBRARY FORM"

    End Sub

    Private Sub InboxToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles InboxToolStripMenuItem.Click
        Inbox.ShowDialog()


        MarkAllInboxRead()
        RefreshNotifications(True)
    End Sub

    'Private Sub LibraryCardssToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles LibraryCardssToolStripMenuItem.Click

    '    Panel_dash.Controls.Clear()

    '    LibraryCardss.Show()

    '    lblform.Text = "LIBRARY CARD FORM"

    '    Try
    '        Dim mf As MainForm = Nothing

    '        If GlobalVarsModule.ActiveMainForm IsNot Nothing AndAlso Not GlobalVarsModule.ActiveMainForm.IsDisposed Then
    '            mf = GlobalVarsModule.ActiveMainForm
    '        Else
    '            mf = Application.OpenForms.OfType(Of MainForm)().FirstOrDefault()
    '        End If

    '        If mf IsNot Nothing Then
    '            Try
    '                If mf.InvokeRequired Then
    '                    mf.BeginInvoke(New Action(Sub() mf.ProcessStripMenuItem.PerformClick()))
    '                Else
    '                    mf.ProcessStripMenuItem.PerformClick()
    '                    mf.ProcessStripMenuItem.HideDropDown()
    '                End If
    '            Catch

    '            End Try
    '        End If
    '    Catch
    '    End Try
    'End Sub



    Private Sub InitNotificationBadge()
        Try
            Dim gp As New System.Drawing.Drawing2D.GraphicsPath()
            gp.AddEllipse(0, 0, lblnotifcount.Width, lblnotifcount.Height)
            lblnotifcount.Region = New Region(gp)
            lblnotifcount.BringToFront()
        Catch
        End Try
    End Sub


    Private Sub EnsureInboxIsReadColumn(con As MySqlConnection)
        If inboxIsReadEnsured Then Return

        Try
            Dim exists As Integer = 0

            Using chk As New MySqlCommand("SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'inbox_tbl' AND COLUMN_NAME = 'IsRead'", con)
                exists = Convert.ToInt32(chk.ExecuteScalar())
            End Using

            If exists = 0 Then

                Using alt As New MySqlCommand("ALTER TABLE `inbox_tbl` ADD COLUMN `IsRead` TINYINT(1) NOT NULL DEFAULT 0", con)
                    alt.ExecuteNonQuery()
                End Using
            End If

            inboxIsReadEnsured = True
        Catch ex As Exception
            Debug.WriteLine("EnsureInboxIsReadColumn failed: " & ex.Message)
        End Try
    End Sub

    Public Sub MarkAllInboxRead()
        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()
                EnsureInboxIsReadColumn(con)

                Using cmd As New MySqlCommand("UPDATE inbox_tbl SET IsRead = 1 WHERE IsRead = 0", con)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            Debug.WriteLine("MarkAllInboxRead failed: " & ex.Message)
        End Try
    End Sub

    Public Sub MarkInboxMessageRead(ByVal messageId As Integer)
        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()
                EnsureInboxIsReadColumn(con)

                Using cmd As New MySqlCommand("UPDATE inbox_tbl SET IsRead = 1 WHERE ID = @id", con)
                    cmd.Parameters.AddWithValue("@id", messageId)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            Debug.WriteLine("MarkInboxMessageRead failed: " & ex.Message)
        End Try

        RefreshNotifications(True)
    End Sub


    Private Function SafeScalar(con As MySqlConnection, sql As String, Optional paramName As String = "", Optional paramValue As String = "") As Integer
        Try
            Using cmd As New MySqlCommand(sql, con)
                If paramName <> "" Then
                    cmd.Parameters.AddWithValue(paramName, paramValue)
                End If

                Dim r As Object = cmd.ExecuteScalar()

                If r Is Nothing OrElse r Is DBNull.Value Then
                    Return 0
                End If

                Return Convert.ToInt32(r)
            End Using
        Catch ex As Exception
            Debug.WriteLine("Notification query failed: " & ex.Message & " | " & sql)
            Return 0
        End Try
    End Function


    Public Sub RefreshNotifications(Optional force As Boolean = False)

        Try
            If GlobalVarsModule.CurrentUserRole = "Borrower" Then
                btnnotif.Visible = False
                lblnotifcount.Visible = False
                Return
            End If

            If Not force AndAlso (DateTime.Now - lastNotifRefresh).TotalSeconds < 5 Then
                Return
            End If
            lastNotifRefresh = DateTime.Now

            Dim overdue As Integer = 0
            Dim damaged As Integer = 0
            Dim lost As Integer = 0

            Dim currentUser As String = If(GlobalVarsModule.GlobalUsername, "")

            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                con.Open()

                Using cmd As New MySqlCommand("SELECT COALESCE(SUM(BookTotal), 0) FROM returning_tbl WHERE Status = 'Overdue'", con)
                    overdue = Convert.ToInt32(cmd.ExecuteScalar())
                End Using

                Using cmd As New MySqlCommand("SELECT COUNT(*) FROM acession_tbl WHERE Status LIKE 'Damaged%'", con)
                    damaged = Convert.ToInt32(cmd.ExecuteScalar())
                End Using

                Using cmd As New MySqlCommand("SELECT COUNT(*) FROM acession_tbl WHERE Status LIKE 'Lost%'", con)
                    lost = Convert.ToInt32(cmd.ExecuteScalar())
                End Using

                EnsureInboxIsReadColumn(con)

                notifDueSoon = SafeScalar(con, SQL_DUE_SOON)
                notifInbox = SafeScalar(con, SQL_INBOX_UNREAD)
                notifPending = SafeScalar(con, SQL_PENDING_BORROWER)
                notifPenalty = SafeScalar(con, SQL_UNPAID_PENALTY)
                notifLowStock = SafeScalar(con, SQL_LOW_STOCK)
                notifStaffOnline = SafeScalar(con, SQL_STAFF_ONLINE, "@u", currentUser)
            End Using

            notifOverdue = overdue
            notifDamaged = damaged
            notifLost = lost


            uOverdue = UnseenCount(notifOverdue, ackOverdue)
            uDamaged = UnseenCount(notifDamaged, ackDamaged)
            uLost = UnseenCount(notifLost, ackLost)
            uDueSoon = UnseenCount(notifDueSoon, ackDueSoon)
            uPending = UnseenCount(notifPending, ackPending)
            uPenalty = UnseenCount(notifPenalty, ackPenalty)
            uLowStock = UnseenCount(notifLowStock, ackLowStock)
            uStaffOnline = UnseenCount(notifStaffOnline, ackStaffOnline)

            Dim total As Integer = uOverdue + uDamaged + uLost +
                                   uDueSoon + notifInbox + uPending +
                                   uPenalty + uLowStock + uStaffOnline

            btnnotif.Visible = True

            If total > 0 Then
                lblnotifcount.Text = If(total > 99, "99+", total.ToString())
                lblnotifcount.Visible = True
                lblnotifcount.BringToFront()
            Else
                lblnotifcount.Visible = False
            End If

        Catch

        End Try

    End Sub


    Private Sub btnnotif_Click(sender As Object, e As EventArgs) Handles btnnotif.Click

        RefreshNotifications(True)

        Dim cms As New ContextMenuStrip()
        cms.Font = New Font("Tahoma", 10.0F, FontStyle.Bold)
        cms.ShowImageMargin = False

        Dim header As ToolStripMenuItem = CType(cms.Items.Add("🔔 Notifications"), ToolStripMenuItem)
        header.Enabled = False
        cms.Items.Add(New ToolStripSeparator())

        Dim pink As Color = Color.FromArgb(207, 58, 109)
        Dim hasAny As Boolean = False

        If uOverdue > 0 Then
            hasAny = True
            Dim it As ToolStripItem = cms.Items.Add("⏰ " & uOverdue.ToString() & " overdue book(s)")
            it.ForeColor = pink
            AddHandler it.Click,
                Sub(s As Object, ev As EventArgs)
                    ackOverdue = notifOverdue
                    RefreshNotifications(True)
                    btn_overdue.PerformClick()
                End Sub
        End If

        If uDueSoon > 0 Then
            hasAny = True
            Dim it As ToolStripItem = cms.Items.Add("📅 " & uDueSoon.ToString() & " book(s) due today/tomorrow")
            it.ForeColor = pink
            AddHandler it.Click,
                Sub(s As Object, ev As EventArgs)
                    ackDueSoon = notifDueSoon
                    RefreshNotifications(True)
                    BorrowingHistoryToolStripMenuItem.PerformClick()
                End Sub
        End If

        If uDamaged > 0 Then
            hasAny = True
            Dim it As ToolStripItem = cms.Items.Add("🛠️ " & uDamaged.ToString() & " damaged book(s)")
            it.ForeColor = pink
            AddHandler it.Click,
                Sub(s As Object, ev As EventArgs)
                    ackDamaged = notifDamaged
                    RefreshNotifications(True)
                    btn_dmg.PerformClick()
                End Sub
        End If

        If uLost > 0 Then
            hasAny = True
            Dim it As ToolStripItem = cms.Items.Add("❌ " & uLost.ToString() & " lost book(s)")
            it.ForeColor = pink
            AddHandler it.Click,
                Sub(s As Object, ev As EventArgs)
                    ackLost = notifLost
                    RefreshNotifications(True)
                    btn_lost.PerformClick()
                End Sub
        End If

        If uPenalty > 0 Then
            hasAny = True
            Dim it As ToolStripItem = cms.Items.Add("💰 " & uPenalty.ToString() & " unpaid penalty(ies)")
            it.ForeColor = pink
            AddHandler it.Click,
                Sub(s As Object, ev As EventArgs)
                    ackPenalty = notifPenalty
                    RefreshNotifications(True)
                    Try
                        Dim purForm As PUR = Application.OpenForms.OfType(Of PUR)().FirstOrDefault()

                        If purForm Is Nothing OrElse purForm.IsDisposed Then
                            purForm = New PUR()
                        End If

                        purForm.refreshPUR("NOT PAID")

                        If purForm.Visible Then
                            purForm.BringToFront()
                        Else
                            purForm.ShowDialog(Me)
                        End If
                    Catch ex As Exception
                        MessageBox.Show("Error opening PUR view: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    End Try
                End Sub
        End If

        If uLowStock > 0 Then
            hasAny = True
            Dim it As ToolStripItem = cms.Items.Add("📉 " & uLowStock.ToString() & " title(s) low/out of stock")
            it.ForeColor = pink
            AddHandler it.Click,
                Sub(s As Object, ev As EventArgs)
                    ackLowStock = notifLowStock
                    RefreshNotifications(True)
                    AcquisitionToolStripMenuItem.PerformClick()
                End Sub
        End If

        If notifInbox > 0 Then
            hasAny = True
            Dim it As ToolStripItem = cms.Items.Add("📩 " & notifInbox.ToString() & " unread message(s)")
            it.ForeColor = pink
            AddHandler it.Click, Sub(s As Object, ev As EventArgs) InboxToolStripMenuItem.PerformClick()
        End If

        If uPending > 0 Then
            hasAny = True
            Dim it As ToolStripItem = cms.Items.Add("📝 " & uPending.ToString() & " pending borrower registration(s)")
            it.ForeColor = pink
            AddHandler it.Click,
                Sub(s As Object, ev As EventArgs)
                    ackPending = notifPending
                    RefreshNotifications(True)
                    RegisterToolStripMenuItem.PerformClick()
                End Sub
        End If

        If uStaffOnline > 0 Then
            hasAny = True
            Dim it As ToolStripItem = cms.Items.Add("🟢 " & uStaffOnline.ToString() & " staff currently logged in")
            it.ForeColor = pink
            AddHandler it.Click,
                Sub(s As Object, ev As EventArgs)
                    ackStaffOnline = notifStaffOnline
                    RefreshNotifications(True)
                    UserMaintenanceToolStripMenuItem.PerformClick()
                End Sub
        End If

        If Not hasAny Then
            Dim none As ToolStripMenuItem = CType(cms.Items.Add("✅ No new notifications"), ToolStripMenuItem)
            none.Enabled = False
        End If

        cms.Show(btnnotif, New Point(0, btnnotif.Height))

    End Sub

    Private Sub btnnotif_MouseHover(sender As Object, e As EventArgs) Handles btnnotif.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub btnnotif_MouseLeave(sender As Object, e As EventArgs) Handles btnnotif.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub BorrowingBookLimitToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles BorrowingBookLimitToolStripMenuItem.Click
        BorrowingLimit.ShowDialog()
    End Sub
End Class