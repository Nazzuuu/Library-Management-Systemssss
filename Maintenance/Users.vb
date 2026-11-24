Imports System.Data
Imports System.IO
Imports System.Net
Imports System.Net.Mail
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.RegularExpressions
Imports MySql.Data.MySqlClient

Public Class Users

    Private isBackspacing As Boolean = False


    Private isEditMode As Boolean = False
    Private editUserID As Integer = 0
    Private oldEmail As String = ""
    Private oldRole As String = ""
    Private oldValueString As String = ""


    Private addOriginalLocation As Point
    Private clearOriginalLocation As Point


    Private ReadOnly EditIcon As String = ChrW(&HD83D) & ChrW(&HDD89)
    Private ReadOnly DeleteIcon As String = ChrW(&HD83D) & ChrW(&HDDD1)

    Public Sub LoadStaffData()
        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Dim com As String = "SELECT * FROM `user_staff_tbl`"
        Dim adapp As New MySqlDataAdapter(com, con)
        Dim dt As New DataSet
        Try
            con.Open()
            adapp.Fill(dt, "INFO")
            DataGridView1.DataSource = dt.Tables("INFO")
            con.Close()
            DataGridView1.Columns("ID").Visible = False
            DataGridView1.Columns("Password").Visible = False
            DataGridView1.EnableHeadersVisualStyles = False
            DataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(207, 58, 109)
            DataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            ApplyRoleColumns()
            DataGridView1.ClearSelection()
            DataGridView1.CurrentCell = Nothing
        Catch ex As Exception
            MsgBox("Error loading staff data: " & ex.Message, vbCritical, "Database Error")
        Finally
            If con.State = ConnectionState.Open Then
                con.Close()
            End If
        End Try
        LoadUserData()
    End Sub

    Private Sub Users_Staffs_Load(sender As Object, e As EventArgs) Handles MyBase.Load

        addOriginalLocation = btnadd.Location
        clearOriginalLocation = btnclear.Location

        DisablePaste_AllTextBoxes()
        'GlobalVarsModule.EnableCapitalizeFirstLetterForControls(Me)
        txtpassword.PasswordChar = "•"

        Try
            Dim filePath As String = Application.StartupPath & "\Resources\pikit.png"
            If File.Exists(filePath) Then
                Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read)
                    PictureBox2.Image = New Bitmap(fs)
                End Using
            Else
                MessageBox.Show("Image file not found: pikit.png sa Users_Staffs.", "Image Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End If
        Catch ex As Exception
            MessageBox.Show("Error loading pikit.png for Users_Staffs Form: " & ex.Message, "Image Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

        LoadStaffData()
        LoadUserData()
        GlobalVarsModule.AutoRefreshGrid(DataGridView1, "SELECT * FROM `user_staff_tbl`", 2000)
        AddHandler GlobalVarsModule.DatabaseUpdated, AddressOf OnDatabaseUpdated
        AddHandler DataGridView1.CellFormatting, AddressOf Me.DataGridView1_CellFormatting
        lblpassword.Visible = False
    End Sub

    Private Async Sub OnDatabaseUpdated()
        Try
            Await GlobalVarsModule.LoadToGridAsync(DataGridView1, "SELECT * FROM `user_staff_tbl`")
            If DataGridView1.Columns.Contains("ID") Then DataGridView1.Columns("ID").Visible = False
            If DataGridView1.Columns.Contains("Password") Then DataGridView1.Columns("Password").Visible = False
            ApplyRoleColumns()
            DataGridView1.ClearSelection()
            DataGridView1.CurrentCell = Nothing
            DataGridView1.EnableHeadersVisualStyles = False
            DataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(207, 58, 109)
            DataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        Catch
        End Try
    End Sub


    Private Sub User_staff(sender As Object, e As EventArgs) Handles MyBase.Shown

        DataGridView1.ClearSelection()

    End Sub

    Private Function IsStaffRole() As Boolean
        Return GlobalVarsModule.GlobalRole = "Staff" OrElse GlobalVarsModule.GlobalRole = "Assistant Librarian"
    End Function


    Private Sub ApplyRoleColumns()
        Try
            If DataGridView1.Columns.Count = 0 Then Exit Sub

            EnsureButtonColumn("Edit", EditIcon)
            EnsureButtonColumn("Delete", DeleteIcon)

            Dim lastIndex As Integer = DataGridView1.Columns.Count - 1
            DataGridView1.Columns("Edit").DisplayIndex = lastIndex - 1
            DataGridView1.Columns("Delete").DisplayIndex = lastIndex

            DataGridView1.Columns("Edit").Visible = True
            DataGridView1.Columns("Delete").Visible = Not IsStaffRole()

            For Each row As DataGridViewRow In DataGridView1.Rows

                If DataGridView1.Columns.Contains("Edit") Then
                    row.Cells("Edit").Style.Alignment =
                        DataGridViewContentAlignment.MiddleCenter
                End If

                If DataGridView1.Columns.Contains("Delete") Then
                    row.Cells("Delete").Style.Alignment =
                        DataGridViewContentAlignment.MiddleCenter
                End If

            Next

        Catch
        End Try
    End Sub

    Private Sub EnsureButtonColumn(colName As String, icon As String)

        Dim col As DataGridViewButtonColumn

        If DataGridView1.Columns.Contains(colName) Then
            col = TryCast(DataGridView1.Columns(colName), DataGridViewButtonColumn)
            If col Is Nothing Then Exit Sub
        Else
            col = New DataGridViewButtonColumn()
            col.Name = colName
            col.HeaderText = colName
            DataGridView1.Columns.Add(col)
        End If

        col.Text = icon
        col.UseColumnTextForButtonValue = True
        col.FlatStyle = FlatStyle.Standard
        col.SortMode = DataGridViewColumnSortMode.NotSortable
        col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        col.Width = 55
        col.Resizable = DataGridViewTriState.False
        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

        If col.DefaultCellStyle.Font Is Nothing OrElse col.DefaultCellStyle.Font.Name <> "Segoe UI Emoji" Then
            col.DefaultCellStyle.Font = New Font("Segoe UI Emoji", 9)
        End If

    End Sub

    Private Sub DataGridView1_DataBindingComplete(sender As Object, e As DataGridViewBindingCompleteEventArgs) Handles DataGridView1.DataBindingComplete
        ApplyRoleColumns()
    End Sub

    Public Sub LoadUserData()
        Try
            Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                Dim SQLQuery As String =
                "SELECT ID, FirstName, LastName, MiddleInitial, Username, Password, Email, Address, ContactNumber, Gender, Role " &
                "FROM user_staff_tbl"

                If GlobalVarsModule.GlobalRole = "Staff" OrElse GlobalVarsModule.GlobalRole = "Assistant Librarian" Then
                    SQLQuery &= " WHERE ID = @EmployeeID"
                    uidisplay()
                Else
                    uireset()
                End If

                Using cmd As New MySqlCommand(SQLQuery, con)
                    If GlobalVarsModule.GlobalRole = "Staff" OrElse GlobalVarsModule.GlobalRole = "Assistant Librarian" Then
                        cmd.Parameters.AddWithValue("@EmployeeID", GlobalVarsModule.CurrentEmployeeID)
                    End If

                    Dim da As New MySqlDataAdapter(cmd)
                    Dim dt As New DataTable()

                    con.Open()
                    da.Fill(dt)

                    DataGridView1.AutoGenerateColumns = True
                    DataGridView1.DataSource = Nothing
                    DataGridView1.DataSource = dt
                    ApplyRoleColumns()
                End Using
            End Using

        Catch ex As Exception
            MessageBox.Show("Error loading user data: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub Users_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        Try
            Dim refreshQuery As String = ""


            Select Case GlobalVarsModule.GlobalRole
                Case "Staff", "Assistant Librarian"
                    refreshQuery =
                    "SELECT ID, FirstName, LastName, MiddleInitial, Username, Password, Email, Address, ContactNumber, Gender, Role " &
                    "FROM user_staff_tbl WHERE ID = '" & GlobalVarsModule.CurrentEmployeeID & "'"

                Case Else
                    refreshQuery =
                    "SELECT ID, FirstName, LastName, MiddleInitial, Username, Password, Email, Address, ContactNumber, Gender, Role " &
                    "FROM user_staff_tbl"
            End Select

            Me.Tag = refreshQuery


            GlobalVarsModule.AutoRefreshGrid(DataGridView1, Me.Tag.ToString(), 2000)

        Catch ex As Exception
            MessageBox.Show("Error initializing Users form: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub


    Public Sub uidisplay()


        btnadd.Location = New Point(30, 227)
        btnclear.Location = New Point(158, 227)
        btnadd.Visible = True

        rbassistant.Visible = False
        rbstaff.Visible = False

        lblrolesu.Visible = False

        lblnote.Visible = False
        lblmessagesu.Visible = False
    End Sub

    Public Sub uireset()

        If Not addOriginalLocation.IsEmpty Then btnadd.Location = addOriginalLocation
        If Not clearOriginalLocation.IsEmpty Then btnclear.Location = clearOriginalLocation

        btnadd.Visible = True

        rbassistant.Visible = True
        rbstaff.Visible = True

        lblrolesu.Visible = True

        lblnote.Visible = True
        lblmessagesu.Visible = True

    End Sub

    Private Sub DataGridView1_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs)

        If DataGridView1.Columns(e.ColumnIndex).Name = "Password" AndAlso e.Value IsNot Nothing Then
            Dim passText As String = e.Value.ToString()
            Dim formattedString As String = New String("*"c, passText.Length)
            e.Value = formattedString
            e.FormattingApplied = True
        End If
    End Sub


    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick

        If e.RowIndex < 0 Then Exit Sub

        Dim row As DataGridViewRow = DataGridView1.Rows(e.RowIndex)
        Dim colName As String = DataGridView1.Columns(e.ColumnIndex).Name

        If colName = "Edit" Then

            GlobalVarsModule.PauseAutoRefresh(DataGridView1)

            editUserID = CInt(row.Cells("ID").Value)

            oldEmail = row.Cells("Email").Value.ToString().Trim()
            oldRole = row.Cells("Role").Value.ToString().Trim()

            oldValueString =
                $"{row.Cells("FirstName").Value.ToString().Trim()}|{row.Cells("LastName").Value.ToString().Trim()}|{row.Cells("MiddleInitial").Value.ToString().Trim()}|{row.Cells("Username").Value.ToString().Trim()}|{row.Cells("Password").Value.ToString().Trim()}|{row.Cells("Email").Value.ToString().Trim()}|{row.Cells("ContactNumber").Value.ToString().Trim()}|{row.Cells("Address").Value.ToString().Trim()}|{row.Cells("Gender").Value.ToString().Trim()}|{row.Cells("Role").Value.ToString().Trim()}"

            FillFieldsFromRow(row)

            isEditMode = True

            btnadd.Text = "SAVE"

            DataGridView1.ClearSelection()
            row.Selected = True

            txtfname.Focus()


        ElseIf colName = "Delete" Then

            If IsStaffRole() Then Exit Sub

            Dim ID As Integer = CInt(row.Cells("ID").Value)
            Dim role As String = row.Cells("Role").Value.ToString()
            Dim staffName As String = $"{row.Cells("LastName").Value}, {row.Cells("FirstName").Value} ({role})"

            Dim isLoggedIn As Boolean = False

            Try
                Using conCheck As New MySqlConnection(GlobalVarsModule.connectionString)
                    conCheck.Open()
                    Dim checkCmd As New MySqlCommand("SELECT is_logged_in FROM user_staff_tbl WHERE ID = @id", conCheck)
                    checkCmd.Parameters.AddWithValue("@id", ID)

                    Dim result = checkCmd.ExecuteScalar()
                    If result IsNot Nothing AndAlso result IsNot DBNull.Value AndAlso Convert.ToInt32(result) = 1 Then
                        isLoggedIn = True
                    End If
                End Using
            Catch ex As Exception
                MsgBox("Error checking login status: " & ex.Message, vbCritical)
                Return
            End Try

            If isLoggedIn Then
                MsgBox($"Cannot delete {staffName}. This account is currently logged in on another device.", vbExclamation, "Delete Blocked")
                Exit Sub
            End If

            Dim dialogResult As DialogResult = MessageBox.Show(
                "Are you sure you want to delete this staff member?",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning)

            If dialogResult = DialogResult.Yes Then

                Try
                    Using con As New MySqlConnection(GlobalVarsModule.connectionString)
                        con.Open()

                        Dim delete As New MySqlCommand("DELETE FROM `user_staff_tbl` WHERE `ID` = @id", con)
                        delete.Parameters.AddWithValue("@id", ID)
                        delete.ExecuteNonQuery()

                        LogAudit(
                            actionType:="DELETE",
                            formName:="USER STAFF FORM",
                            description:=$"Deleted staff member: {staffName}",
                            recordID:=ID.ToString()
                        )

                        For Each form In Application.OpenForms
                            If TypeOf form Is AuditTrail Then
                                DirectCast(form, AuditTrail).refreshaudit()
                            End If
                        Next

                        MsgBox("User deleted successfully.", vbInformation)

                        Dim count As New MySqlCommand("SELECT COUNT(*) FROM `user_staff_tbl`", con)
                        Dim rowCount As Long = Convert.ToInt64(count.ExecuteScalar())

                        If rowCount = 0 Then
                            Dim reset As New MySqlCommand("ALTER TABLE `user_staff_tbl` AUTO_INCREMENT = 1", con)
                            reset.ExecuteNonQuery()
                        End If
                    End Using

                    LoadStaffData()
                    clearfields()
                    ResumeAutoRefresh(DataGridView1)

                Catch ex As Exception
                    MsgBox(ex.Message, vbCritical)
                End Try
            End If

        End If

    End Sub

    Private Sub FillFieldsFromRow(row As DataGridViewRow)

        txtfname.Text = If(IsDBNull(row.Cells("FirstName").Value), String.Empty, row.Cells("FirstName").Value.ToString())
        txtlname.Text = If(IsDBNull(row.Cells("LastName").Value), String.Empty, row.Cells("LastName").Value.ToString())
        txtusername.Text = If(IsDBNull(row.Cells("Username").Value), String.Empty, row.Cells("Username").Value.ToString())
        txtemail.Text = If(IsDBNull(row.Cells("Email").Value), String.Empty, row.Cells("Email").Value.ToString())
        txtcontactnumber.Text = If(IsDBNull(row.Cells("ContactNumber").Value), String.Empty, row.Cells("ContactNumber").Value.ToString())
        txtpassword.Text = If(IsDBNull(row.Cells("Password").Value), String.Empty, row.Cells("Password").Value.ToString())

        txtaddress.Text = If(IsDBNull(row.Cells("Address").Value), String.Empty, row.Cells("Address").Value.ToString())

        Dim gender As String = If(IsDBNull(row.Cells("Gender").Value), String.Empty, row.Cells("Gender").Value.ToString())
        rbmale.Checked = (gender = "Male")
        rbfemale.Checked = (gender = "Female")


        Dim role As String = If(IsDBNull(row.Cells("Role").Value), String.Empty, row.Cells("Role").Value.ToString())

        rbassistant.Checked = (role = "Assistant Librarian")
        rbstaff.Checked = (role = "Staff")

        Dim middleName As String = If(IsDBNull(row.Cells("MiddleInitial").Value), String.Empty, row.Cells("MiddleInitial").Value.ToString())

        If middleName = "N/A" Then
            CheckBox2.Checked = True
            txtmname.Text = ""
            txtmname.Enabled = False
        Else
            CheckBox2.Checked = False
            txtmname.Text = middleName
            txtmname.Enabled = True
        End If

        txtemail_TextChanged(txtemail, EventArgs.Empty)
        txtpass(txtpassword, EventArgs.Empty)

    End Sub


    Private Sub UpdateSaveButtonText()

        If Not isEditMode Then
            btnadd.Text = "SAVE"
            Exit Sub
        End If

        Dim curGender As String = ""
        If rbmale.Checked Then
            curGender = "Male"
        ElseIf rbfemale.Checked Then
            curGender = "Female"
        End If

        Dim curRole As String = ""
        If rbassistant.Checked Then
            curRole = "Assistant Librarian"
        ElseIf rbstaff.Checked Then
            curRole = "Staff"
        End If

        Dim curMiddle As String
        If CheckBox2.Checked Then
            curMiddle = "N/A"
        Else
            curMiddle = txtmname.Text.Trim()
        End If

        Dim currentValueString As String =
            $"{txtfname.Text.Trim()}|{txtlname.Text.Trim()}|{curMiddle}|{txtusername.Text.Trim()}|{txtpassword.Text.Trim()}|{txtemail.Text.Trim()}|{txtcontactnumber.Text.Trim()}|{txtaddress.Text.Trim()}|{curGender}|{curRole}"

        If currentValueString <> oldValueString Then
            btnadd.Text = "SAVE UPDATE"
        Else
            btnadd.Text = "SAVE"
        End If

    End Sub


    Private Sub FieldsChanged_UpdateButton(sender As Object, e As EventArgs) Handles txtfname.TextChanged, txtlname.TextChanged, txtmname.TextChanged, txtusername.TextChanged, txtpassword.TextChanged, txtemail.TextChanged, txtcontactnumber.TextChanged, txtaddress.TextChanged, rbmale.CheckedChanged, rbfemale.CheckedChanged, rbassistant.CheckedChanged, rbstaff.CheckedChanged, CheckBox2.CheckedChanged
        UpdateSaveButtonText()
    End Sub

    Private Sub btnadd_Click(sender As Object, e As EventArgs) Handles btnadd.Click

        Dim firstName As String = txtfname.Text.Trim()
        Dim lastName As String = txtlname.Text.Trim()
        Dim user As String = txtusername.Text.Trim()
        Dim pass As String = txtpassword.Text.Trim()
        Dim email As String = txtemail.Text.Trim()
        Dim contact As String = txtcontactnumber.Text.Trim()
        Dim address As String = txtaddress.Text.Trim()
        Dim newID As Integer = 0

        If firstName.Length < 2 Then
            MsgBox("First Name must be 2 characters or more.", vbExclamation, "Input Error")
            Exit Sub
        End If

        If lastName.Length < 2 Then
            MsgBox("Last Name must be 2 characters or more.", vbExclamation, "Input Error")
            Exit Sub
        End If

        If user.Length < 5 Then
            MsgBox("Username must be 5 characters or more.", vbExclamation, "Input Error")
            Exit Sub
        End If

        If String.IsNullOrWhiteSpace(firstName) OrElse String.IsNullOrWhiteSpace(lastName) OrElse String.IsNullOrWhiteSpace(user) OrElse String.IsNullOrWhiteSpace(pass) OrElse String.IsNullOrWhiteSpace(email) OrElse String.IsNullOrWhiteSpace(address) Then
            MsgBox("Please fill in all the required fields.", vbExclamation, "Missing Information")
            Exit Sub
        End If

        If Not IsPasswordValid() Then
            Return
        End If

        If contact.Length < 11 OrElse (contact.StartsWith("09") AndAlso contact.Length = 2) Then
            MsgBox("Contact Number must be a valid length (e.g., 11 digits).", vbExclamation, "Invalid Contact Number")
            Exit Sub
        End If

        Dim emailRegex As New System.Text.RegularExpressions.Regex("^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,63}$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
        If Not emailRegex.IsMatch(email) Then
            MsgBox("Invalid email format. Please enter a valid email address (e.g., example@gmail.com).", vbExclamation, "Invalid Email")
            Exit Sub
        End If

        Dim gender As String = ""
        If rbmale.Checked Then
            gender = "Male"
        ElseIf rbfemale.Checked Then
            gender = "Female"
        Else
            MsgBox("Please select a gender before email verification.", vbExclamation, "Missing Information")
            Exit Sub
        End If

        Dim role As String = ""
        If rbassistant.Checked Then
            role = "Assistant Librarian"
        ElseIf rbstaff.Checked Then
            role = "Staff"
        Else
            MsgBox("Please select a role before email verification.", vbExclamation, "Missing Information")
            Exit Sub
        End If

        Dim needOTP As Boolean = (Not isEditMode) OrElse (Not oldEmail.Equals(email, StringComparison.OrdinalIgnoreCase))

        If needOTP Then
            Dim generatedOTP As String = GenerateOTP()

            If SendVerificationEmail(email, generatedOTP) Then
                Dim userOTP As String = InputBox("A verification code has been sent to " & email & ". Please enter the 6-digit code below:", "Email Verification")
                If String.IsNullOrWhiteSpace(userOTP) Then
                    MessageBox.Show("Verification cancelled.", "Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return
                End If
                If userOTP <> generatedOTP Then
                    MessageBox.Show(If(isEditMode, "Invalid verification code. Update cancelled.", "Invalid verification code. Registration cancelled."), "Verification Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    Return
                End If
            Else
                Return
            End If
        End If

        Dim middleName As String
        If CheckBox2.Checked Then
            middleName = "N/A"
        Else
            middleName = txtmname.Text.Trim()
        End If

        Dim con As New MySqlConnection(GlobalVarsModule.connectionString)
        Try
            con.Open()


            If isEditMode Then
                Dim loginCheck As New MySqlCommand("SELECT is_logged_in FROM user_staff_tbl WHERE ID = @id", con)
                loginCheck.Parameters.AddWithValue("@id", editUserID)

                Dim loginStatusObj = loginCheck.ExecuteScalar()

                If loginStatusObj IsNot Nothing AndAlso loginStatusObj IsNot DBNull.Value AndAlso Convert.ToInt32(loginStatusObj) = 1 AndAlso editUserID.ToString() <> CurrentUserID.ToString() Then
                    MsgBox("This account is currently logged in on another device. You cannot edit this user while they are active.", vbExclamation, "Edit Not Allowed")
                    Exit Sub
                End If
            End If


            Dim Coms As New MySqlCommand("SELECT COUNT(*) FROM `user_staff_tbl` WHERE (`Username` = @username OR `Email` = @email) AND `ID` <> @id", con)
            Coms.Parameters.AddWithValue("@username", user)
            Coms.Parameters.AddWithValue("@email", email)
            Coms.Parameters.AddWithValue("@id", editUserID)
            Dim count As Integer = Convert.ToInt32(Coms.ExecuteScalar())

            If count > 0 Then
                MsgBox("The username or email already exists. Please use a different one.", vbExclamation, "Duplication Not Allowed")
                Exit Sub
            End If

            Dim checkSuper As New MySqlCommand("SELECT COUNT(*) FROM superadmin_tbl WHERE Username = @username OR Email = @email", con)
            checkSuper.Parameters.AddWithValue("@username", user)
            checkSuper.Parameters.AddWithValue("@email", email)
            Dim superCount As Integer = Convert.ToInt32(checkSuper.ExecuteScalar())
            If superCount > 0 Then
                MsgBox("The username or email already exists. Please use a different one.", vbExclamation, "Duplication Not Allowed")
                Exit Sub
            End If

            Dim checkBorrower As New MySqlCommand("SELECT COUNT(*) FROM borroweredit_tbl WHERE Username = @username OR Email = @email", con)
            checkBorrower.Parameters.AddWithValue("@username", user)
            checkBorrower.Parameters.AddWithValue("@email", email)
            Dim borrowerCount As Integer = Convert.ToInt32(checkBorrower.ExecuteScalar())
            If borrowerCount > 0 Then
                MsgBox("The username or email already exists. Please use a different one.", vbExclamation, "Duplication Not Allowed")
                Exit Sub
            End If


            Dim needLimitCheck As Boolean = (Not isEditMode) OrElse (role <> oldRole AndAlso editUserID.ToString() <> CurrentUserID.ToString())

            Dim maxLimit As Integer = 0
            If role = "Assistant Librarian" Then
                maxLimit = 2
            ElseIf role = "Staff" Then
                maxLimit = 3
            End If

            If needLimitCheck AndAlso maxLimit > 0 Then
                Dim limitCheck As New MySqlCommand("SELECT COUNT(*) FROM `user_staff_tbl` WHERE `Role` = @role", con)
                limitCheck.Parameters.AddWithValue("@role", role)
                Dim currentCount As Integer = Convert.ToInt32(limitCheck.ExecuteScalar())

                If currentCount >= maxLimit Then
                    If isEditMode Then
                        MsgBox($"Cannot change role to {role}. The maximum limit of {maxLimit} {role}s has been reached.", vbExclamation, "Role Limit Reached")
                    Else
                        MsgBox($"Cannot add new {role}. The maximum limit of {maxLimit} {role}s has been reached.", vbExclamation, "Role Limit Reached")
                    End If
                    Exit Sub
                End If
            End If

            If isEditMode Then


                Dim updateCom As New MySqlCommand("UPDATE `user_staff_tbl` SET `FirstName` = @firstName, `LastName` = @lastName, `MiddleInitial` = @middleName, `Username` = @username, `Password` = @password, `Email` = @email, `ContactNumber` = @contact, `Address` = @address, `Gender` = @gender, `Role` = @role WHERE `ID` = @id", con)
                updateCom.Parameters.AddWithValue("@firstName", firstName)
                updateCom.Parameters.AddWithValue("@lastName", lastName)
                updateCom.Parameters.AddWithValue("@middleName", middleName)
                updateCom.Parameters.AddWithValue("@username", user)
                updateCom.Parameters.AddWithValue("@password", pass)
                updateCom.Parameters.AddWithValue("@email", email)
                updateCom.Parameters.AddWithValue("@contact", contact)
                updateCom.Parameters.AddWithValue("@address", address)
                updateCom.Parameters.AddWithValue("@gender", gender)
                updateCom.Parameters.AddWithValue("@role", role)
                updateCom.Parameters.AddWithValue("@id", editUserID)
                updateCom.ExecuteNonQuery()

                Dim newValueString As String = $"{firstName}|{lastName}|{middleName}|{user}|{pass}|{email}|{contact}|{address}|{gender}|{role}"

                LogAudit(
                    actionType:="UPDATE",
                    formName:="USER STAFF FORM",
                    description:=$"Updated staff ID {editUserID}: {lastName}, {firstName} ({role})",
                    recordID:=editUserID.ToString(),
                    oldValue:=oldValueString,
                    newValue:=newValueString
                )

                For Each form In Application.OpenForms
                    If TypeOf form Is AuditTrail Then
                        DirectCast(form, AuditTrail).refreshaudit()
                    End If
                Next

                If GlobalEmail.Equals(email, StringComparison.OrdinalIgnoreCase) Then

                    GlobalFullname = $"{firstName} {lastName}".Trim()

                    For Each form As Form In Application.OpenForms
                        If TypeOf form Is MainForm Then

                            Dim mainForm = DirectCast(form, MainForm)
                            mainForm.lblgmail.Text = GlobalFullname
                        End If
                    Next
                End If

                If MainForm.lblgmail.Text = oldEmail Then
                    MainForm.lblgmail.Text = email
                End If

                MsgBox("User updated successfully!", vbInformation)

            Else


                Dim com As New MySqlCommand("INSERT INTO `user_staff_tbl`(`FirstName`, `LastName`, `MiddleInitial`, `Username`, `Password`, `Email`, `ContactNumber`, `Address`, `Gender`, `Role`) VALUES (@firstName, @lastName, @middleName, @username, @password, @email, @contact, @address, @gender, @role); SELECT LAST_INSERT_ID();", con)
                com.Parameters.AddWithValue("@firstName", firstName)
                com.Parameters.AddWithValue("@lastName", lastName)
                com.Parameters.AddWithValue("@middleName", middleName)
                com.Parameters.AddWithValue("@username", user)
                com.Parameters.AddWithValue("@password", pass)
                com.Parameters.AddWithValue("@email", email)
                com.Parameters.AddWithValue("@contact", contact)
                com.Parameters.AddWithValue("@address", address)
                com.Parameters.AddWithValue("@gender", gender)
                com.Parameters.AddWithValue("@role", role)
                newID = Convert.ToInt32(com.ExecuteScalar())

                GlobalVarsModule.LogAudit(
                    actionType:="ADD",
                    formName:="USER STAFF FORM",
                    description:=$"Added new staff: {lastName}, {firstName} ({role})",
                    recordID:=newID.ToString()
                )

                For Each form In Application.OpenForms
                    If TypeOf form Is AuditTrail Then
                        DirectCast(form, AuditTrail).refreshaudit()
                    End If
                Next

                MsgBox("User added successfully!", vbInformation)

            End If

            LoadStaffData()
            clearfields()

        Catch ex As Exception
            MsgBox(ex.Message, vbCritical, "Database Error")
        Finally
            If con.State = ConnectionState.Open Then
                con.Close()
            End If
        End Try
    End Sub


    Private Sub DataGridView1_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellClick

        If e.RowIndex >= 0 Then
            Dim row As DataGridViewRow = DataGridView1.Rows(e.RowIndex)

            GlobalVarsModule.PauseAutoRefresh(DataGridView1)

            FillFieldsFromRow(row)

        End If
    End Sub


    Private Sub txtsearch_TextChanged(sender As Object, e As EventArgs) Handles txtsearch.TextChanged

        HandleAutoRefreshPause(DataGridView1, txtsearch)

        Dim dt As DataTable = DirectCast(DataGridView1.DataSource, DataTable)
        If dt IsNot Nothing Then
            If txtsearch.Text.Trim() <> "" Then
                Dim filter As String = String.Format("FirstName LIKE '*{0}*' OR LastName LIKE '*{0}*' OR ContactNumber LIKE '*{0}*'", txtsearch.Text.Trim())
                dt.DefaultView.RowFilter = filter
            Else
                dt.DefaultView.RowFilter = ""
            End If
        End If
    End Sub

    Private Sub btnclear_Click(sender As Object, e As EventArgs) Handles btnclear.Click
        clearfields()
    End Sub

    Public Sub clearfields()

        GlobalVarsModule.ResumeAutoRefresh(DataGridView1)


        isEditMode = False
        editUserID = 0
        oldEmail = ""
        oldRole = ""
        oldValueString = ""

        btnadd.Text = "SAVE"

        txtfname.Text = ""
        txtlname.Text = ""
        txtmname.Text = ""
        txtusername.Text = ""
        txtpassword.Text = ""
        txtemail.Text = ""
        txtcontactnumber.Text = ""
        txtaddress.Text = ""

        rbmale.Checked = False
        rbfemale.Checked = False
        rbassistant.Checked = False
        rbstaff.Checked = False
        CheckBox2.Checked = False

        txtmname.Enabled = True

        DataGridView1.ClearSelection()

        lblexample.ForeColor = Color.Black
        lblexample.Text = "Name@domain.tld"
        lblpassword.Visible = False

    End Sub

    Private Sub txtusername_KeyDown(sender As Object, e As KeyEventArgs) Handles txtusername.KeyDown
        If e.Control AndAlso (e.KeyCode = Keys.V Or e.KeyCode = Keys.C Or e.KeyCode = Keys.X) Then
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub txtpassword_KeyDown(sender As Object, e As KeyEventArgs) Handles txtpassword.KeyDown
        If e.Control AndAlso (e.KeyCode = Keys.V Or e.KeyCode = Keys.C Or e.KeyCode = Keys.X) Then
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub txtemail_KeyDown(sender As Object, e As KeyEventArgs) Handles txtemail.KeyDown
        If e.Control AndAlso (e.KeyCode = Keys.V Or e.KeyCode = Keys.C Or e.KeyCode = Keys.X) Then
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub txtcontactnumber_KeyDown(sender As Object, e As KeyEventArgs) Handles txtcontactnumber.KeyDown
        If e.Control AndAlso (e.KeyCode = Keys.V Or e.KeyCode = Keys.C Or e.KeyCode = Keys.X) Then
            e.SuppressKeyPress = True
        End If

        If e.KeyCode = Keys.Back Then
            RemoveHandler txtcontactnumber.TextChanged, AddressOf txtcontactnumber_TextChanged
        End If
    End Sub

    Private Sub txtcontactnumber_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtcontactnumber.KeyPress
        If Not Char.IsDigit(e.KeyChar) And Not Char.IsControl(e.KeyChar) Then
            e.Handled = True
        End If
    End Sub

    Private Sub txtemail_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtemail.KeyPress
        If Char.IsLetterOrDigit(e.KeyChar) OrElse Char.IsControl(e.KeyChar) Then
            e.Handled = False
            Return
        End If

        Select Case e.KeyChar
            Case "@"c, "."c, "-"c, "_"c
                e.Handled = False
                Return
        End Select

        If Char.IsWhiteSpace(e.KeyChar) Then
            e.Handled = True
            Return
        End If

        e.Handled = True
    End Sub


    Private Sub txtsearch_KeyDown(sender As Object, e As KeyEventArgs) Handles txtsearch.KeyDown
        If e.Control AndAlso (e.KeyCode = Keys.V Or e.KeyCode = Keys.C Or e.KeyCode = Keys.X) Then
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub txtcontactnumber_KeyUp(sender As Object, e As KeyEventArgs) Handles txtcontactnumber.KeyUp
        If e.KeyCode = Keys.Back Then
            AddHandler txtcontactnumber.TextChanged, AddressOf txtcontactnumber_TextChanged
        End If
    End Sub

    Private Sub txtcontactnumber_TextChanged(sender As Object, e As EventArgs) Handles txtcontactnumber.TextChanged

        Dim oreyjeynal As String = txtcontactnumber.Text

        If String.IsNullOrEmpty(oreyjeynal) Then
            Return
        End If

        If oreyjeynal.StartsWith("09") Then
            If oreyjeynal.Length > 11 Then
                txtcontactnumber.Text = oreyjeynal.Substring(0, 11)
                txtcontactnumber.SelectionStart = 11
            End If
        Else
            If oreyjeynal.Length > 0 Then
                txtcontactnumber.Clear()
                txtcontactnumber.Text = "09"
                txtcontactnumber.SelectionStart = 2
            End If
        End If

    End Sub

    Private Sub CheckBox2_CheckedChanged(sender As Object, e As EventArgs) Handles CheckBox2.CheckedChanged

        If CheckBox2.Checked Then
            txtmname.Enabled = False
            txtmname.Text = ""
        Else
            txtmname.Enabled = True
            txtmname.Text = ""
        End If

    End Sub

    Private Sub Users_Staffs_FormClosed(sender As Object, e As FormClosedEventArgs) Handles Me.FormClosed
        clearfields()
    End Sub

    Private Sub txtfname_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtfname.KeyPress

        If Not Char.IsLetter(e.KeyChar) AndAlso Not Char.IsControl(e.KeyChar) AndAlso Not Char.IsWhiteSpace(e.KeyChar) Then
            e.Handled = True
        End If

    End Sub

    Private Sub txtfname_KeyDown(sender As Object, e As KeyEventArgs) Handles txtfname.KeyDown

        If e.Control AndAlso (e.KeyCode = Keys.V Or e.KeyCode = Keys.C Or e.KeyCode = Keys.X) Then
            e.SuppressKeyPress = True
        End If

    End Sub

    Private Sub txtlname_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtlname.KeyPress

        If Not Char.IsLetter(e.KeyChar) AndAlso Not Char.IsControl(e.KeyChar) AndAlso Not Char.IsWhiteSpace(e.KeyChar) Then
            e.Handled = True
        End If

    End Sub

    Private Sub txtlname_KeyDown(sender As Object, e As KeyEventArgs) Handles txtlname.KeyDown

        If e.Control AndAlso (e.KeyCode = Keys.V Or e.KeyCode = Keys.C Or e.KeyCode = Keys.X) Then
            e.SuppressKeyPress = True
        End If

    End Sub


    Private Sub txtmname_KeyDown(sender As Object, e As KeyEventArgs) Handles txtmname.KeyDown

        If e.Control AndAlso (e.KeyCode = Keys.V Or e.KeyCode = Keys.C Or e.KeyCode = Keys.X) Then
            e.SuppressKeyPress = True
        End If

        If e.KeyCode = Keys.Back Then

            isBackspacing = True
        End If

    End Sub

    Private Sub txtemail_TextChanged(sender As Object, e As EventArgs) Handles txtemail.TextChanged

        Dim email As String = txtemail.Text.Trim()

        If String.IsNullOrWhiteSpace(email) Then

            lblexample.ForeColor = Color.Black
            lblexample.Text = "Name@domain.com"
            Exit Sub
        End If


        Dim emailRegex As New System.Text.RegularExpressions.Regex("^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,63}$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)

        If emailRegex.IsMatch(email) Then
            lblexample.ForeColor = Color.Green
            lblexample.Text = " Name@domain.tld ✓"
        Else
            lblexample.ForeColor = Color.Red
            lblexample.Text = " Name@domain.tld ✕"
        End If

    End Sub

    Private Sub txtemail_Validating(sender As Object, e As System.ComponentModel.CancelEventArgs) Handles txtemail.Validating

        Dim EmailText As String = txtemail.Text.Trim()

        Dim EmailPattern As String = "^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,63}$"

        If String.IsNullOrEmpty(EmailText) Then
            e.Cancel = False
            Return
        End If

        If Not System.Text.RegularExpressions.Regex.IsMatch(EmailText, EmailPattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase) Then

            MessageBox.Show("Invalid email format. Please check the structure (e.g., name@domain.tld) and ensure there are no double dots or invalid characters.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            e.Cancel = True
        Else
            e.Cancel = False
        End If

    End Sub

    Private Sub txtaddress_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtaddress.KeyPress

        If Char.IsLetterOrDigit(e.KeyChar) OrElse Char.IsControl(e.KeyChar) OrElse Char.IsWhiteSpace(e.KeyChar) Then
            e.Handled = False
            Return
        End If

        Select Case e.KeyChar
            Case "#"c, "."c, ","c, "-"c, "/"c, "'"c, ":"c, "("c, ")"c
                e.Handled = False
                Return
        End Select

        e.Handled = True

    End Sub

    Private Sub txtaddress_Validating(sender As Object, e As System.ComponentModel.CancelEventArgs) Handles txtaddress.Validating

        Dim AddressText As String = txtaddress.Text.Trim()
        Dim AddressPattern As String = "^(?=.*[a-zA-Z0-9])(?!.*[#.,/\-:'()\s]{2,})[a-zA-Z0-9\s#.,/\-:'()]+$"

        If String.IsNullOrEmpty(AddressText) Then
            e.Cancel = False
            Return
        End If

        If Not System.Text.RegularExpressions.Regex.IsMatch(AddressText, AddressPattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase) Then

            MessageBox.Show("Invalid address format. Please ensure it contains alphanumeric characters and avoids consecutive special symbols.", "Validation Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)

            e.Cancel = True
        Else
            e.Cancel = False
        End If

    End Sub

    Private Sub txtaddress_KeyDown(sender As Object, e As KeyEventArgs) Handles txtaddress.KeyDown
        If e.Control AndAlso (e.KeyCode = Keys.V Or e.KeyCode = Keys.C Or e.KeyCode = Keys.X) Then
            e.SuppressKeyPress = True
        End If
    End Sub


    Private Function paswurdstringth(ByVal Password As String) As Integer
        Dim Score As Integer = 0

        If Password.Length >= 8 Then
            Score += 1
        End If
        If Password.Length >= 12 Then
            Score += 1
        End If


        If System.Text.RegularExpressions.Regex.IsMatch(Password, "[a-z]") Then
            Score += 1
        End If

        If System.Text.RegularExpressions.Regex.IsMatch(Password, "[A-Z]") Then
            Score += 1
        End If

        If System.Text.RegularExpressions.Regex.IsMatch(Password, "\d") Then
            Score += 1
        End If

        If System.Text.RegularExpressions.Regex.IsMatch(Password, "[^a-zA-Z0-9\s]") Then
            Score += 2
        End If


        If String.IsNullOrWhiteSpace(Password) Then
            Return 0
        End If

        Return Score
    End Function


    Private Sub txtpass(sender As Object, e As EventArgs) Handles txtpassword.TextChanged

        Dim Password As String = txtpassword.Text
        Dim Length As Integer = Password.Length
        Const MIN_LENGTH As Integer = 10

        If String.IsNullOrEmpty(Password) Then
            lblpassword.Visible = False
            Exit Sub
        Else
            lblpassword.Visible = True
        End If


        If Length < MIN_LENGTH Then
            lblpassword.ForeColor = Color.Red
            lblpassword.Text = $"CRITICAL: Password must be at least {MIN_LENGTH} characters long."
            Exit Sub
        End If


        Dim StrengthScore As Integer = paswurdstringth(Password)

        Select Case StrengthScore
            Case 0, 1, 2
                lblpassword.ForeColor = Color.OrangeRed
                lblpassword.Text = "Weak: Need more character types (Uppercase, number, or symbol)."
            Case 3, 4
                lblpassword.ForeColor = Color.Orange
                lblpassword.Text = "Moderate: Try adding another character type."
            Case 5, 6
                lblpassword.ForeColor = Color.Blue
                lblpassword.Text = "Strong: Good combination of characters."
            Case Is >= 7
                lblpassword.ForeColor = Color.Green
                lblpassword.Text = "Excellent: Very strong password!"
        End Select

    End Sub

    Private Function IsPasswordValid() As Boolean

        Const MIN_LENGTH As Integer = 10

        Const MIN_STRENGTH_SCORE As Integer = 5

        Dim Password As String = txtpassword.Text.Trim()


        If Password.Length < MIN_LENGTH Then
            MessageBox.Show($"Password must be between {MIN_LENGTH} characters long.", "Password Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtpassword.Focus()
            Return False
        End If

        Dim StrengthScore As Integer = paswurdstringth(Password)

        If StrengthScore < MIN_STRENGTH_SCORE Then
            MessageBox.Show("Password is too weak.", "Password Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtpassword.Focus()
            Return False
        End If

        Return True
    End Function

    Private Sub btnadd_MouseHover(sender As Object, e As EventArgs) Handles btnadd.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub btnadd_MouseLeave(sender As Object, e As EventArgs) Handles btnadd.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub btnclear_MouseHover(sender As Object, e As EventArgs) Handles btnclear.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub btnclear_MouseLeave(sender As Object, e As EventArgs) Handles btnclear.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub CheckBox2_MouseHover(sender As Object, e As EventArgs) Handles CheckBox2.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub CheckBox2_MouseLeave(sender As Object, e As EventArgs) Handles CheckBox2.MouseLeave
        Cursor = Cursors.Default
    End Sub

    Private Sub PictureBox2_MouseHover(sender As Object, e As EventArgs) Handles PictureBox2.MouseHover
        Cursor = Cursors.Hand
    End Sub

    Private Sub PictureBox2_MouseLeave(sender As Object, e As EventArgs) Handles PictureBox2.MouseLeave
        Cursor = Cursors.Default
    End Sub


    Private Sub txtmname_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtmname.KeyPress


        If Char.IsControl(e.KeyChar) Then
            e.Handled = False
            Return
        End If

        Dim currentText As String = txtmname.Text
        Dim currentLengthWithoutPeriod As Integer = currentText.Replace(".", "").Length


        If Not Char.IsLetter(e.KeyChar) AndAlso e.KeyChar <> "."c Then
            e.Handled = True
            Return
        End If


        If e.KeyChar = "."c AndAlso currentText.Contains(".") Then
            e.Handled = True
            Return
        End If


        If Char.IsLetter(e.KeyChar) AndAlso currentLengthWithoutPeriod >= 1 Then
            e.Handled = True
            Return
        End If


        If currentText.Length >= 2 AndAlso currentText.EndsWith(".") Then
            e.Handled = True
            Return
        End If


        If Char.IsLetter(e.KeyChar) AndAlso currentText.Contains(".") Then
            e.Handled = True
            Return
        End If

    End Sub

    Private Sub txtmname_TextChanged(sender As Object, e As EventArgs) Handles txtmname.TextChanged
        Static isFormatting As Boolean = False

        If isFormatting Then Return

        Dim currentText As String = txtmname.Text


        Dim initial As String = ""
        For Each c As Char In currentText
            If Char.IsLetter(c) Then
                If initial.Length < 1 Then initial &= c
            ElseIf c = "."c AndAlso Not initial.Contains(".") Then
                initial &= c
            End If
        Next

        If initial.Length > 0 AndAlso Char.IsLetter(initial(0)) Then
            Dim letterPart As String = initial(0).ToString().ToUpper()
            Dim formattedText As String = letterPart

            If initial.Length > 1 AndAlso initial.EndsWith(".") Then
                formattedText &= "."
            End If

            isFormatting = True
            If txtmname.Text <> formattedText Then
                txtmname.Text = formattedText
                txtmname.SelectionStart = txtmname.Text.Length
            End If
            isFormatting = False
        ElseIf currentText.Length > 0 AndAlso Not Char.IsLetter(currentText(0)) Then

            isFormatting = True
            txtmname.Text = ""
            isFormatting = False
        End If

    End Sub

    Private Sub PictureBox1_Click(sender As Object, e As EventArgs) Handles PictureBox2.Click

        If txtpassword.PasswordChar = "•" Then

            Try
                Dim filePath As String = Application.StartupPath & "\Resources\dilat.png"
                If File.Exists(filePath) Then
                    Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read)
                        PictureBox2.Image = New Bitmap(fs)
                    End Using
                    txtpassword.PasswordChar = ""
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
                        PictureBox2.Image = New Bitmap(fs)
                    End Using
                    txtpassword.PasswordChar = "•"
                Else
                    MessageBox.Show("Image file not found: pikit.png", "Image Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            Catch ex As Exception
                MessageBox.Show("Error loading 'pikit.png': " & ex.Message, "Image Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End If

    End Sub

    Private Sub DisablePaste_AllTextBoxes()
        For Each ctrl As Control In Me.Controls
            AddHandlerToTextBoxes_NoPaste(ctrl)
        Next
    End Sub

    Private Sub AddHandlerToTextBoxes_NoPaste(parent As Control)
        For Each ctrl As Control In parent.Controls
            If TypeOf ctrl Is TextBox Then
                Dim tb As TextBox = CType(ctrl, TextBox)

                tb.ContextMenuStrip = New ContextMenuStrip()

                AddHandler tb.KeyDown, AddressOf BlockPasteKey
                AddHandler tb.MouseUp, AddressOf BlockRightClick

            End If

            If ctrl.HasChildren Then
                AddHandlerToTextBoxes_NoPaste(ctrl)
            End If
        Next

    End Sub


    Private Sub BlockPasteKey(sender As Object, e As KeyEventArgs)

        If (e.Control AndAlso e.KeyCode = Keys.V) OrElse (e.Shift AndAlso e.KeyCode = Keys.Insert) Then
            e.SuppressKeyPress = True
        End If

    End Sub

    Private Sub BlockRightClick(sender As Object, e As MouseEventArgs)

        If e.Button = MouseButtons.Right Then

            Dim tb As TextBox = TryCast(sender, TextBox)
            If tb IsNot Nothing Then
                tb.ContextMenuStrip = New ContextMenuStrip()
            End If
        End If

    End Sub

    Private Sub GetEmailConfig(ByRef email As String, ByRef password As String)
        Dim sql As String = "SELECT Email, AppPassword FROM email_config LIMIT 1"

        Using con As New MySqlConnection(GlobalVarsModule.connectionString)
            Using cmd As New MySqlCommand(sql, con)
                con.Open()
                Using rdr = cmd.ExecuteReader()
                    If rdr.Read() Then
                        email = rdr("Email").ToString()
                        password = rdr("AppPassword").ToString()
                    End If
                End Using
            End Using
        End Using
    End Sub

    Private Function GenerateOTP() As String
        Dim rand As New Random()
        Return rand.Next(100000, 999999).ToString()
    End Function

    Private Function SendVerificationEmail(targetEmail As String, otpCode As String) As Boolean
        Try
            Dim fromEmail As String = ""
            Dim appPassword As String = ""

            GetEmailConfig(fromEmail, appPassword)

            Dim mail As New MailMessage()
            mail.From = New MailAddress(fromEmail, "MDA-LMS Support")
            mail.To.Add(targetEmail)
            mail.Subject = "MDA-LMS Account Verification Code"
            mail.Body = "Your verification code is: " & otpCode & vbCrLf & vbCrLf & "Please enter this code to complete your account update."

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12

            Dim smtp As New SmtpClient("smtp.gmail.com")
            smtp.Port = 587
            smtp.EnableSsl = True
            smtp.UseDefaultCredentials = False
            smtp.Credentials = New NetworkCredential(fromEmail, appPassword)
            smtp.DeliveryMethod = SmtpDeliveryMethod.Network

            smtp.Send(mail)
            Return True

        Catch ex As Exception
            MessageBox.Show("Failed to send email: " & ex.Message)
            Return False
        End Try
    End Function

    Private Sub DataGridView1_MouseHover(sender As Object, e As EventArgs) Handles DataGridView1.MouseHover
        PauseAutoRefresh(DataGridView1)
    End Sub

    Private Sub datagridview1_mouseleave(sender As Object, e As EventArgs) Handles DataGridView1.MouseLeave
        ResumeAutoRefresh(DataGridView1)
    End Sub

End Class