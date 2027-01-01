Imports System.Drawing
Imports System.IO
Imports System.Net
Imports System.Net.NetworkInformation
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading.Tasks
Imports MySql.Data.MySqlClient

Public Class ServerConnection

    Private Const DEFAULT_DB As String = "laybsisu_dbs"

    Private Const MIN_PIN_LENGTH As Integer = 6
    Private Const MAX_PIN_ATTEMPTS As Integer = 3

    Private Const COLLAPSED_HEIGHT As Integer = 372
    Private Const EXPANDED_HEIGHT As Integer = 508

    Private Const REQUEST_TEXT As String = "REQUEST TO MAKE THIS PC THE SERVER"

    Private ReadOnly okColor As Color = Color.FromArgb(0, 128, 0)
    Private ReadOnly errColor As Color = Color.Firebrick
    Private ReadOnly infoColor As Color = Color.DimGray

    Private adminPin As String = ""
    Private isClient As Boolean = False
    Private pairedInfo As PairInfo = Nothing
    Private lastPairError As Integer = 0
    Private lastPairMessage As String = ""
    Private transferWaiting As Boolean = False
    Private transferCancel As Boolean = False
    Private transferCanCancel As Boolean = False

    Private Class PairInfo
        Public Property Host As String
        Public Property User As String
        Public Property Password As String
        Public Property Database As String
    End Class

    Private Sub UpdateIPInDatabase(connectionString As String)
        Try

            Dim currentIP As String = GlobalVarsModule.GetLocalIPAddress()

            If Not String.IsNullOrEmpty(GlobalVarsModule.CurrentUserID) Then
                GlobalVarsModule.UpdateUserIP(currentIP, GlobalVarsModule.CurrentUserID, GlobalVarsModule.GlobalRole)
            End If

        Catch ex As Exception

            MessageBox.Show("Warning: Failed to update user IPs in the database. " & ex.Message, "IP Update Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub ServerConnection_Load(sender As Object, e As EventArgs) Handles MyBase.Load

        TopMost = True

        ServerTransfer.UseLocalAddressIfServer()

        txtserver.Text = My.Settings.Server

        Dim savedUser As String = If(My.Settings.Username, "").Trim()
        If savedUser = "" OrElse String.Equals(savedUser, "root", StringComparison.OrdinalIgnoreCase) Then
            txtusername.Text = ""
            txtpassword.Text = ""
        Else
            txtusername.Text = savedUser
            txtpassword.Text = My.Settings.Password
        End If

        Dim savedDb As String = If(My.Settings.Database, "").Trim()
        txtdatabase.Text = If(savedDb = "", DEFAULT_DB, savedDb)

        txtpassword.PasswordChar = "•"

        chkedit.Checked = False
        ApplyEditState()
        SetStatus("Not tested yet.", infoColor)
        btnrequest.Enabled = False
        ServerTransfer.StartMonitor()

        Try
            Dim filePath As String = Application.StartupPath & "\Resources\pikit.png"
            If File.Exists(filePath) Then

                Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read)
                    PictureBox1.Image = New Bitmap(fs)
                End Using
            Else
                MessageBox.Show("Image file not found: pikit.png in ServerConnection.", "Image Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End If
        Catch ex As Exception
            MessageBox.Show("Error loading pikit.png for ServerConnection Form: " & ex.Message, "Image Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

    End Sub

    Private Async Sub ServerConnection_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        Try
            SetBusy(True)
            SetStatus("Checking the server... please wait.", infoColor)
            Await ServerTransfer.StartupCheckAsync()
            SetBusy(False)
            txtserver.Text = My.Settings.Server
            SetStatus("Not tested yet.", infoColor)

            If adminPin = "" AndAlso Not Await AuthenticateAdminAsync() Then
                Close()
                Return
            End If

            Await ShowDeviceRoleAsync()
        Catch ex As Exception
            SetBusy(False)
            SetStatus("✘ " & ex.Message, errColor)
        End Try
    End Sub

    Private Sub ApplyEditState()
        pnladvanced.Visible = chkedit.Checked
        ClientSize = New Size(ClientSize.Width, If(chkedit.Checked, EXPANDED_HEIGHT, COLLAPSED_HEIGHT))
    End Sub

    Private Sub chkedit_CheckedChanged(sender As Object, e As EventArgs) Handles chkedit.CheckedChanged
        ApplyEditState()
    End Sub

    Public Async Function AuthenticateAdminAsync() As Task(Of Boolean)

        If IsServerDevice() Then Return VerifyLocalAdmin()

        Dim hasPin As Boolean = File.Exists(GetDataFilePath(PIN_FILE))

        If Not hasPin AndAlso Await EnsureMySqlRunningAsync() Then
            Dim ask As DialogResult = MessageBox.Show(
                "MySQL is running on this computer." & vbCrLf & vbCrLf &
                "Will THIS computer be the SERVER?" & vbCrLf & vbCrLf &
                "Click NO if you only want to connect to another server computer.",
                "Server or Client", MessageBoxButtons.YesNo, MessageBoxIcon.Question)

            If ask = DialogResult.Yes Then Return CreateAdminPin()
        End If

        Application.UseWaitCursor = True
        Dim hosts As List(Of String) = Await FindOtherServersAsync()
        Application.UseWaitCursor = False

        If hosts.Count > 0 Then Return Await PairWithServerAsync(hosts)

        If hasPin Then Return VerifyLocalAdmin()

        MessageBox.Show(
            "No server computer was found." & vbCrLf & vbCrLf &
            "Make sure the server computer is turned on, MySQL is running, its firewall allows port 3306, and both computers are on the same Wi-Fi or router.",
            "Server Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Return False
    End Function

    Private Function VerifyLocalAdmin() As Boolean
        Dim pinFile As String = GetDataFilePath(PIN_FILE)

        If Not File.Exists(pinFile) Then Return CreateAdminPin()

        Do
            If Not WaitForPinLockout() Then Return False

            Dim pin As String = AskSecret("Administrator Access", "Enter the administrator PIN to open the connection settings.", True)
            If pin Is Nothing Then Return False
            If pin = FORGOT_PIN Then Return ResetForgottenPin()

            If VerifyPin(pinFile, pin) Then
                ClearWrongPins()
                adminPin = pin
                Return True
            End If

            LogChange("Wrong administrator PIN entered")
            Dim attemptsLeft As Integer = RegisterWrongPin(MAX_PIN_ATTEMPTS)
            If attemptsLeft > 0 Then
                MessageBox.Show($"Incorrect PIN. {attemptsLeft} attempt(s) left.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        Loop
    End Function

    Private Async Function PairWithServerAsync(hosts As List(Of String)) As Task(Of Boolean)
        Do
            If Not WaitForPinLockout() Then Return False

            Dim pin As String = AskSecret("Administrator Access", "Enter the administrator PIN of the SERVER computer.", True)
            If pin Is Nothing Then Return False
            If pin = FORGOT_PIN Then
                MessageBox.Show("Reset the PIN on the SERVER computer first, then type the new PIN here.",
                                "Forgot PIN", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return False
            End If

            Application.UseWaitCursor = True
            Dim info As PairInfo = Await TryPairAsync(hosts, pin)
            Application.UseWaitCursor = False

            If info IsNot Nothing Then
                ClearWrongPins()
                adminPin = pin
                pairedInfo = info
                isClient = True
                SavePin(pin)
                LogChange($"Connected to server {info.Host} using the server administrator PIN")
                MessageBox.Show($"Success! Server found at {info.Host}.", "Access Granted", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return True
            End If

            Dim pinFile As String = GetDataFilePath(PIN_FILE)
            If IsLocalMySqlRunning() AndAlso File.Exists(pinFile) AndAlso VerifyPin(pinFile, pin) Then
                ClearWrongPins()
                adminPin = pin
                Return True
            End If

            LogChange("Wrong server administrator PIN entered")

            If lastPairError = 1129 OrElse lastPairError = 1130 Then
                MessageBox.Show("The server does not allow this computer. On the server computer, click SET UP THIS COMPUTER AS SERVER again.",
                                "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Else
                Dim attemptsLeft As Integer = RegisterWrongPin(MAX_PIN_ATTEMPTS)
                If attemptsLeft > 0 Then
                    MessageBox.Show("Incorrect PIN. It must be the same as the administrator PIN of the server computer." & vbCrLf &
                                    $"{attemptsLeft} attempt(s) left.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If
            End If
        Loop
    End Function

    Private Function CreateAdminPin() As Boolean
        Do
            Dim p1 As String = AskSecret("Create Administrator PIN",
                                         "Create a new administrator PIN." & vbCrLf &
                                         $"Create a PIN (at least {MIN_PIN_LENGTH} characters). You will need it every time you open this window.")
            If p1 Is Nothing Then Return False

            If p1.Length < MIN_PIN_LENGTH Then
                MessageBox.Show($"The PIN must be at least {MIN_PIN_LENGTH} characters.", "PIN Too Short", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Continue Do
            End If

            Dim p2 As String = AskSecret("Confirm PIN", "Type the PIN again to confirm.")
            If p2 Is Nothing Then Return False

            If p1 <> p2 Then
                MessageBox.Show("The PINs do not match. Please try again.", "PIN Mismatch", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Continue Do
            End If

            If Not SavePin(p1) Then Return False

            adminPin = p1
            ClearWrongPins()
            LogChange("Administrator PIN created")
            SyncPairPassword(p1)
            Return True
        Loop
    End Function

    Private Function ResetForgottenPin() As Boolean
        Dim ask As DialogResult = MessageBox.Show(Me,
            "Create a new administrator PIN?" & vbCrLf & vbCrLf &
            "Click YES on the Windows message that appears.",
            "Forgot PIN", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If ask <> DialogResult.Yes Then Return False

        If Not ConfirmWindowsAdmin() Then Return False

        LogChange("Forgotten PIN: creating a new one")
        Return CreateAdminPin()
    End Function

    Private Sub SyncPairPassword(pin As String)
        Dim rootPwd As String = ""

        If CheckLocalRoot("") <> "" Then
            If Not IsServerDevice() Then Return
            rootPwd = AskSecret("MySQL Administrator",
                                "Enter the MySQL root password to finish the PIN change.")
        End If

        If rootPwd Is Nothing OrElse UpdatePairPassword(rootPwd, pin) <> "" Then
            If IsServerDevice() Then
                MessageBox.Show(Me, "The PIN was saved. Please click SET UP AGAIN so other computers can use it.",
                                "Set Up Again", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        End If
    End Sub

    Private Function SavePin(pin As String) As Boolean
        Try
            Dim salt As Byte() = RandomNumberGenerator.GetBytes(16)
            Dim hash As Byte() = Rfc2898DeriveBytes.Pbkdf2(pin, salt, PIN_ITERATIONS, HashAlgorithmName.SHA256, 32)
            File.WriteAllText(GetDataFilePath(PIN_FILE), Convert.ToBase64String(salt) & ":" & Convert.ToBase64String(hash))
            Return True
        Catch ex As Exception
            MessageBox.Show("Could not save the PIN: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function

    Private Function ReadPairing(host As String, pin As String) As PairInfo
        Try
            Dim b As New MySqlConnectionStringBuilder() With {
                .Server = host,
                .UserID = PAIR_USER,
                .Password = PairPassword(pin),
                .ConnectionTimeout = CUInt(5),
                .Pooling = False
            }

            Using con As New MySqlConnection(b.ConnectionString)
                con.Open()
                Using cmd As New MySqlCommand($"SELECT username, password, db_name FROM `{PAIR_DB}`.app_account WHERE id = 1", con)
                    Using r As MySqlDataReader = cmd.ExecuteReader()
                        If r.Read() Then
                            Return New PairInfo With {
                                .Host = host,
                                .User = r.GetString(0),
                                .Password = r.GetString(1),
                                .Database = r.GetString(2)
                            }
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            Debug.WriteLine("Pairing error: " & ex.Message)
            lastPairMessage = ex.Message
            Dim number As Integer = GetMySqlErrorNumber(ex)
            If number <> 0 Then lastPairError = number
        End Try

        Return Nothing
    End Function

    Private Async Function TryPairAsync(hosts As List(Of String), pin As String) As Task(Of PairInfo)
        lastPairError = 0

        For Each h As String In hosts
            Dim target As String = h
            Dim info As PairInfo = Await Task.Run(Function() ReadPairing(target, pin))
            If info IsNot Nothing Then Return info
        Next

        Return Nothing
    End Function

    Private Async Function FindOtherServersAsync() As Task(Of List(Of String))
        Dim result As New List(Of String)
        Dim ownIp As String = GetOwnIPv4()

        Dim saved As String = If(My.Settings.Server, "").Trim()
        If saved <> "" AndAlso saved <> ownIp AndAlso saved <> "127.0.0.1" AndAlso saved.ToLower() <> "localhost" Then
            If Await IsPortOpenAsync(saved, MYSQL_PORT, 600) Then result.Add(saved)
        End If

        If ownIp <> "" Then
            Dim parts() As String = ownIp.Split("."c)
            Dim prefix As String = parts(0) & "." & parts(1) & "." & parts(2) & "."

            For Each h As String In Await ScanSubnetAsync(prefix)
                If h <> ownIp AndAlso Not result.Contains(h) Then result.Add(h)
            Next
        End If

        Return result
    End Function

    Private Sub FillFields(host As String, info As PairInfo)
        txtserver.Text = host
        txtusername.Text = info.User
        txtpassword.Text = info.Password
        txtdatabase.Text = info.Database
    End Sub

    Private Sub ApplyRoleLabels()
        btnrequest.Enabled = isClient AndAlso Not IsServerDevice()

        If IsServerDevice() Then
            Text = "Server Connection - THIS DEVICE IS THE SERVER"
            btnsetup.Text = "✔ THIS DEVICE IS THE SERVER (SET UP AGAIN)"
        ElseIf isClient Then
            Text = "Server Connection - CLIENT"
            btnsetup.Text = "THIS DEVICE IS A CLIENT OF THE SERVER"
            btnsetup.Enabled = False
        End If
    End Sub

    Private Async Function ShowDeviceRoleAsync() As Task
        ApplyRoleLabels()

        If isClient Then
            FillFields(pairedInfo.Host, pairedInfo)
            SetStatus($"✔ Connected to server {pairedInfo.Host}. Click SAVE AND CONNECT.", okColor)
            Return
        End If

        If IsServerDevice() Then
            Dim ownIp As String = GetOwnIPv4()
            If ownIp <> "" Then txtserver.Text = ownIp

            If Not Await EnsureMySqlRunningAsync() Then
                SetStatus("This device is the server, but MySQL is not running. Start MySQL in XAMPP.", errColor)
                Return
            End If

            Dim pin As String = adminPin
            Dim info As PairInfo = Await Task.Run(Function() ReadPairing("127.0.0.1", pin))

            If info IsNot Nothing Then
                FillFields(txtserver.Text, info)
                SetStatus("✔ This device is the SERVER. Click SAVE AND CONNECT.", okColor)
            Else
                LogChange("Server account could not be read: " & lastPairMessage)
                SetStatus("This device is the server. Click SET UP AGAIN to make a new database account.", errColor)
            End If
            Return
        End If

        If IsLocalMySqlRunning() Then
            Dim ownIp As String = GetOwnIPv4()
            If ownIp <> "" Then txtserver.Text = ownIp

            Dim pin As String = adminPin
            Dim info As PairInfo = Await Task.Run(Function() ReadPairing("127.0.0.1", pin))
            If info IsNot Nothing Then
                Dim ask As DialogResult = MessageBox.Show(Me,
                    "This computer has a server database account." & vbCrLf & vbCrLf &
                    "Was THIS computer the SERVER? Click NO if another computer is the server.",
                    "Restore Server", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)

                If ask = DialogResult.Yes Then
                    SetServerRole(True)
                    My.Settings.Server = "127.0.0.1"
                    My.Settings.Username = info.User
                    My.Settings.Password = info.Password
                    My.Settings.Database = info.Database
                    My.Settings.Save()
                    GlobalVarsModule.RefreshConnectionString()
                    ApplyRoleLabels()
                    FillFields(ownIp, info)
                    SetStatus("✔ This device is the SERVER. Click SAVE AND CONNECT.", okColor)
                    Return
                End If
            End If

            SetStatus("Click SET UP THIS COMPUTER AS SERVER.", infoColor)
        Else
            SetStatus("Click FIND SERVER to search for the server computer.", infoColor)
        End If
    End Function

    Private Sub SetStatus(text As String, color As Color)
        lblstatus.Text = text
        lblstatus.ForeColor = color
    End Sub

    Private Sub SetBusy(busy As Boolean)
        Dim enable As Boolean = Not busy
        btnfind.Enabled = enable
        btntest.Enabled = enable
        btnconnect.Enabled = enable
        btnsetup.Enabled = enable AndAlso Not isClient
        btnrequest.Enabled = enable AndAlso isClient AndAlso Not IsServerDevice()
        txtserver.Enabled = enable
        Cursor = If(busy, Cursors.WaitCursor, Cursors.Default)
    End Sub

    Private Function HasServerAddress() As Boolean
        If txtserver.Text.Trim() = "" Then
            SetStatus("Please enter the server IP address or click FIND SERVER.", errColor)
            Return False
        End If
        Return True
    End Function

    Private Function BuildConnString(server As String, user As String, pass As String, db As String) As String
        Dim b As New MySqlConnectionStringBuilder() With {
            .Server = server,
            .UserID = user,
            .Password = pass,
            .Database = db,
            .ConnectionTimeout = CUInt(5)
        }
        Return b.ConnectionString
    End Function

    Private Function FriendlyError(ex As Exception) As String
        Debug.WriteLine("Connection error: " & ex.Message)

        Select Case GetMySqlErrorNumber(ex)
            Case 1045
                Return "The database account or password is not correct. Please ask the administrator."
            Case 1044, 1049
                Return "The system database was not found on the server."
            Case 1129, 1130
                Return "The server does not allow this computer yet. Run SET UP THIS COMPUTER AS SERVER on the server computer."
        End Select

        Return "Cannot connect to the server. Make sure the server computer is turned on, on the same network, and the IP address is correct."
    End Function

    Private Function TryConnect(server As String, user As String, pass As String, db As String) As String
        Try
            Using con As New MySqlConnection(BuildConnString(server, user, pass, db))
                con.Open()
            End Using
            Return ""
        Catch ex As Exception
            Return FriendlyError(ex)
        End Try
    End Function

    Private Async Function ScanSubnetAsync(prefix As String) As Task(Of List(Of String))
        Dim hosts(253) As String
        Dim probes(253) As Task(Of Boolean)
        For i As Integer = 0 To 253
            hosts(i) = prefix & (i + 1).ToString()
            probes(i) = IsPortOpenAsync(hosts(i), MYSQL_PORT, 600)
        Next

        Dim results As Boolean() = Await Task.WhenAll(probes)

        Dim found As New List(Of String)
        For i As Integer = 0 To 253
            If results(i) Then found.Add(hosts(i))
        Next

        Return found
    End Function

    Private Async Sub btnfind_Click(sender As Object, e As EventArgs) Handles btnfind.Click
        Dim ownIp As String = GetOwnIPv4()
        If ownIp = "" Then
            SetStatus("Cannot detect this computer's network. Please connect to the network first.", errColor)
            Return
        End If

        If IsServerDevice() Then
            txtserver.Text = ownIp
            SetStatus($"✔ This device is the SERVER ({ownIp}).", okColor)
            MessageBox.Show(Me, $"This device is the server. Its IP address is {ownIp}.", "Server Found", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        SetBusy(True)
        SetStatus("Searching for the server computer... please wait.", infoColor)

        Dim found As List(Of String) = Await FindOtherServersAsync()
        Dim info As PairInfo = Await TryPairAsync(found, adminPin)

        If info IsNot Nothing Then
            isClient = True
            pairedInfo = info
        End If

        SetBusy(False)

        If info IsNot Nothing Then
            ApplyRoleLabels()
            FillFields(info.Host, info)
            SetStatus($"✔ Server found at {info.Host}. Click SAVE AND CONNECT.", okColor)
            MessageBox.Show(Me, $"Success! The IP address {info.Host} is the server you want to connect to." & vbCrLf & vbCrLf & "Click SAVE AND CONNECT.", "Server Found", MessageBoxButtons.OK, MessageBoxIcon.Information)
        ElseIf found.Count > 0 Then
            SetStatus("✘ A computer with MySQL was found, but your admin PIN does not match it.", errColor)
            MessageBox.Show(Me, "A computer with MySQL was found, but your admin PIN does not match it.", "PIN Does Not Match", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Else
            SetStatus("✘ No server found. Make sure the server computer is turned on and on the same network.", errColor)
            MessageBox.Show(Me, "No server found. Make sure the server computer is turned on and on the same network.", "Server Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End If
    End Sub

    Private Function IsThisComputer(server As String) As Boolean
        Return server = "127.0.0.1" OrElse
               String.Equals(server, "localhost", StringComparison.OrdinalIgnoreCase) OrElse
               server = GetOwnIPv4()
    End Function

    Private Sub OfferServerRepair(errMsg As String)
        If Not IsLocalMySqlRunning() Then
            Dim notRunning As String = "This PC is the SERVER, but MySQL is not running. Open XAMPP and start MySQL."
            SetStatus("✘ " & notRunning, errColor)
            MessageBox.Show(Me, notRunning, "This PC Is The Server", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        SetStatus("✘ This PC is the server. Click SET UP AGAIN to repair the database account.", errColor)

        Dim ask As DialogResult = MessageBox.Show(Me,
            "This PC is the SERVER, but it could not connect to its own database." & vbCrLf & vbCrLf &
            errMsg & vbCrLf & vbCrLf &
            "Set up the server again now?",
            "This PC Is The Server", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)

        If ask = DialogResult.Yes Then btnsetup.PerformClick()
    End Sub

    Private Async Sub btntest_Click(sender As Object, e As EventArgs) Handles btntest.Click
        If Not HasServerAddress() Then Return

        Dim server As String = txtserver.Text.Trim()
        Dim username As String = txtusername.Text.Trim()
        Dim password As String = txtpassword.Text.Trim()
        Dim database As String = txtdatabase.Text.Trim()

        Dim isSelfServer As Boolean = IsServerDevice() AndAlso IsThisComputer(server)
        If isSelfServer Then server = "127.0.0.1"

        SetBusy(True)
        SetStatus("Testing connection...", infoColor)
        If isSelfServer Then Await EnsureMySqlRunningAsync()

        Dim errMsg As String = Await Task.Run(Function() TryConnect(server, username, password, database))

        SetBusy(False)

        If errMsg = "" AndAlso isSelfServer Then
            SetStatus("✔ Connected! This PC is the SERVER. Click SAVE AND CONNECT.", okColor)
            MessageBox.Show(Me, "Connected successfully. This PC is the SERVER.", "This PC Is The Server", MessageBoxButtons.OK, MessageBoxIcon.Information)
        ElseIf errMsg = "" Then
            SetStatus("✔ Connected! You can now click SAVE AND CONNECT.", okColor)
        ElseIf isSelfServer Then
            OfferServerRepair(errMsg)
        Else
            SetStatus("✘ " & errMsg, errColor)
        End If
    End Sub

    Private Async Sub btnconnect_Click(sender As Object, e As EventArgs) Handles btnconnect.Click
        If Not HasServerAddress() Then Return

        Dim server As String = txtserver.Text.Trim()
        Dim username As String = txtusername.Text.Trim()
        Dim password As String = txtpassword.Text.Trim()
        Dim database As String = txtdatabase.Text.Trim()

        Dim isSelfServer As Boolean = IsServerDevice() AndAlso IsThisComputer(server)
        If isSelfServer Then server = "127.0.0.1"

        SetBusy(True)
        SetStatus("Connecting...", infoColor)
        If isSelfServer Then Await EnsureMySqlRunningAsync()

        Dim errMsg As String = Await Task.Run(Function() TryConnect(server, username, password, database))

        SetBusy(False)

        If errMsg <> "" AndAlso isSelfServer Then
            OfferServerRepair(errMsg)
            Return
        End If

        If errMsg <> "" Then
            SetStatus("✘ " & errMsg, errColor)
            MessageBox.Show(errMsg, "Connection Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End If

        My.Settings.Server = server
        My.Settings.Username = username
        My.Settings.Password = password
        My.Settings.Database = database
        My.Settings.Save()

        GlobalVarsModule.RefreshConnectionString()

        LogChange($"Connection settings saved (Server={server}, User={username}, Database={database})")

        SetStatus("✔ Connected!", okColor)

        Dim successText As String = "Connected successfully! The settings were saved."
        If isSelfServer Then successText &= vbCrLf & vbCrLf & "This PC is the SERVER."

        MessageBox.Show(successText, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)

        UpdateIPInDatabase(GlobalVarsModule.connectionString)

        Me.Hide()

        login.Show()
    End Sub

    Private Async Sub btnsetup_Click(sender As Object, e As EventArgs) Handles btnsetup.Click
        Dim ask As DialogResult = MessageBox.Show(
            "Use this ONLY on the server computer (the one running MySQL / XAMPP)." & vbCrLf & vbCrLf &
            "The existing database account is kept. If a new one has to be made, other computers must click FIND SERVER again." & vbCrLf & vbCrLf &
            "Continue?",
            "Set Up Server", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If ask <> DialogResult.Yes Then Return

        Dim db As String = txtdatabase.Text.Trim()
        If Not Regex.IsMatch(db, "^[A-Za-z0-9_]+$") Then
            SetStatus("✘ The database name is not valid.", errColor)
            Return
        End If

        Dim ownIp As String = GetOwnIPv4()
        If ownIp = "" Then
            SetStatus("✘ Cannot detect this computer's network. Please connect to the network first.", errColor)
            Return
        End If

        Dim ipParts() As String = ownIp.Split("."c)
        Dim hostPattern As String = ipParts(0) & "." & ipParts(1) & ".%"
        Dim prefix As String = ipParts(0) & "." & ipParts(1) & "." & ipParts(2) & "."

        SetBusy(True)
        SetStatus("Checking if a server already exists on the network... please wait.", infoColor)

        Dim existing As List(Of String) = Await ScanSubnetAsync(prefix)

        SetBusy(False)

        Dim others As New List(Of String)
        For Each h As String In existing
            If h <> ownIp Then others.Add(h)
        Next

        If others.Count > 0 Then
            Dim otherList As String = String.Join(", ", others)

            Dim warn As DialogResult = MessageBox.Show(
                $"A server was already found on the network at {otherList}." & vbCrLf & vbCrLf &
                "Setting up this computer as another server will create a separate database, and the data will no longer be shared between computers." & vbCrLf & vbCrLf &
                "Do you really want to continue?",
                "Server Already Exists", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)

            If warn <> DialogResult.Yes Then
                SetStatus("Setup cancelled. Click FIND SERVER to connect to the existing server.", infoColor)
                Return
            End If

            LogChange($"Server setup continued even though a server already exists at {otherList}")
            SetStatus("Continuing setup...", infoColor)
        Else
            SetStatus("✔ No other server found on the network. Continuing setup...", okColor)
        End If

        lblstatus.Refresh()

        Dim rootPwd As String = AskSecret("MySQL Administrator",
                                          "Enter the MySQL root password." & vbCrLf &
                                          "Leave it blank if you never set one (XAMPP default).")
        If rootPwd Is Nothing Then Return

        SetBusy(True)
        SetStatus("Setting up the server... please wait.", infoColor)
        Await EnsureMySqlRunningAsync()

        Dim keepUser As String = ""
        Dim keepPass As String = ""
        If IsServerDevice() AndAlso If(My.Settings.Username, "").StartsWith("mda_") Then
            keepUser = My.Settings.Username
            keepPass = My.Settings.Password
        End If

        Dim pin As String = adminPin
        Dim errMsg As String = Await Task.Run(Function() SetupServerAccount(rootPwd, pin, db, hostPattern, keepUser, keepPass))

        Dim info As PairInfo = Nothing
        If errMsg = "" Then info = Await Task.Run(Function() ReadPairing("127.0.0.1", pin))

        SetBusy(False)

        If errMsg = "" AndAlso info Is Nothing Then
            errMsg = "Setup finished but the account could not be read: " & lastPairMessage
        End If

        If errMsg <> "" Then
            LogChange("Server setup failed: " & errMsg)
            SetStatus("✘ Setup failed. " & errMsg, errColor)
            MessageBox.Show(Me, errMsg, "Setup Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End If

        Try
            SetServerRole(True)
            ClearTransferLock()
        Catch ex As Exception
            SetStatus("✘ Could not mark this device as server: " & ex.Message, errColor)
            Return
        End Try

        FillFields(ownIp, info)
        ApplyRoleLabels()

        LogChange($"Server database account set up (User={info.User}, Database={db}, Allowed={hostPattern})")

        My.Settings.Server = "127.0.0.1"
        My.Settings.Username = info.User
        My.Settings.Password = info.Password
        My.Settings.Database = info.Database
        My.Settings.Save()
        GlobalVarsModule.RefreshConnectionString()

        SetStatus("✔ This device is now the SERVER. Click SAVE AND CONNECT.", okColor)
        MessageBox.Show(Me, $"Setup complete. Database username: {info.User}" & vbCrLf & vbCrLf &
                        "This PC is the SERVER. Click SAVE AND CONNECT.", "Setup Complete", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Async Sub btnrequest_Click(sender As Object, e As EventArgs) Handles btnrequest.Click
        If transferWaiting Then
            transferCancel = True
            Return
        End If

        If Not isClient OrElse pairedInfo Is Nothing Then Return

        SetStatus("Starting MySQL... please wait.", infoColor)
        btnrequest.Enabled = False
        Dim mysqlReady As Boolean = Await EnsureMySqlRunningAsync()
        btnrequest.Enabled = True

        If Not mysqlReady Then
            SetStatus("✘ Open XAMPP on this computer and start MySQL first.", errColor)
            Return
        End If

        Dim ownIp As String = GetOwnIPv4()
        If ownIp = "" Then
            SetStatus("✘ Cannot detect this computer's network. Please connect to the network first.", errColor)
            Return
        End If

        Dim ask As DialogResult = MessageBox.Show(
            "Send a request to move the server to THIS computer?" & vbCrLf & vbCrLf &
            "The system must be open on the server computer so it can accept the request.",
            "Request To Be Server", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If ask <> DialogResult.Yes Then Return

        Dim rootPwd As String = AskSecret("MySQL Administrator",
                                          "Enter the MySQL root password of THIS computer." & vbCrLf &
                                          "Leave it blank if you never set one (XAMPP default).")
        If rootPwd Is Nothing Then Return

        SetBusy(True)
        SetStatus("Sending request...", infoColor)

        Try
            Dim rootError As String = Await Task.Run(Function() CheckLocalRoot(rootPwd))
            If rootError <> "" Then
                SetStatus("✘ " & rootError, errColor)
                Return
            End If

            Dim info As PairInfo = pairedInfo
            Dim id As Integer = Await Task.Run(Function() CreateRequest(info.Host, info.User, info.Password, info.Database, ownIp))

            transferWaiting = True
            transferCancel = False
            transferCanCancel = True
            btnrequest.Enabled = True
            btnrequest.Text = "CANCEL REQUEST"
            Cursor = Cursors.Default
            SetStatus("Waiting for the server computer to accept...", infoColor)

            Dim deadline As DateTime = DateTime.Now.AddMinutes(10)

            Do
                Await Task.Delay(3000)

                If transferCanCancel AndAlso (transferCancel OrElse DateTime.Now > deadline) Then
                    If Await Task.Run(Function() CancelRequest(info.Host, info.User, info.Password, info.Database, id)) Then
                        SetStatus(If(transferCancel, "Request cancelled.", "✘ The server computer did not answer."), errColor)
                        Return
                    End If
                    transferCancel = False
                End If

                Dim state As String = Await Task.Run(Function() ReadStatus(info.Host, info.User, info.Password, info.Database, id))
                If state = "" Then
                    If DateTime.Now > deadline.AddMinutes(10) Then
                        SetStatus("✘ Lost connection to the server computer.", errColor)
                        Return
                    End If
                    Continue Do
                End If

                Dim parts() As String = state.Split(New Char() {"|"c}, 2)

                Select Case parts(0)
                    Case "PREPARING"
                        transferCanCancel = False
                        btnrequest.Enabled = False
                        SetStatus("Accepted! The server is preparing the database...", okColor)

                    Case "READY"
                        transferCanCancel = False
                        btnrequest.Enabled = False
                        Cursor = Cursors.WaitCursor
                        SetStatus("Copying the database to this computer... do not close.", infoColor)
                        lblstatus.Refresh()

                        Dim pin As String = adminPin
                        Dim errMsg As String = Await Task.Run(Function() ReceiveServer(info.Host, info.User, info.Password, info.Database, id, rootPwd, pin, ownIp))

                        If errMsg <> "" Then
                            SetStatus("✘ " & errMsg, errColor)
                            MessageBox.Show(errMsg, "Transfer Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
                            Return
                        End If

                        My.Settings.Server = "127.0.0.1"
                        My.Settings.Username = info.User
                        My.Settings.Password = info.Password
                        My.Settings.Database = info.Database
                        My.Settings.Save()
                        GlobalVarsModule.RefreshConnectionString()

                        transferWaiting = False
                        SetStatus("✔ This computer is now the SERVER.", okColor)
                        MessageBox.Show("This computer is now the SERVER. The system will restart.", "Transfer Complete", MessageBoxButtons.OK, MessageBoxIcon.Information)
                        Application.Restart()
                        Return

                    Case "REJECTED", "FAILED", "CANCELLED"
                        Dim reason As String = If(parts.Length > 1 AndAlso parts(1) <> "", parts(1), "The request was cancelled.")
                        SetStatus("✘ " & reason, errColor)
                        MessageBox.Show(reason, "Request Not Completed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        Return
                End Select
            Loop

        Catch ex As Exception
            SetStatus("✘ " & ex.Message, errColor)
        Finally
            transferWaiting = False
            btnrequest.Text = REQUEST_TEXT
            SetBusy(False)
        End Try
    End Sub

    Private Sub ServerConnection_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If transferWaiting AndAlso e.CloseReason = CloseReason.UserClosing Then
            e.Cancel = True
            MessageBox.Show("A server transfer is in progress. Click CANCEL REQUEST or wait for it to finish.",
                            "Please Wait", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End If
    End Sub

    Private Sub btncancel_Click(sender As Object, e As EventArgs) Handles btncancel.Click
        Me.Close()
    End Sub

    Private Sub PictureBox1_Click(sender As Object, e As EventArgs) Handles PictureBox1.Click

        If txtpassword.PasswordChar = "•" Then

            Try
                Dim filePath As String = Application.StartupPath & "\Resources\dilat.png"
                If File.Exists(filePath) Then
                    Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read)
                        PictureBox1.Image = New Bitmap(fs)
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
                        PictureBox1.Image = New Bitmap(fs)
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

    Private Sub PictureBox1_MouseHover_1(sender As Object, e As EventArgs) Handles PictureBox1.MouseHover

        Cursor = Cursors.Hand

    End Sub

    Private Sub PictureBox1_MouseLeave_1(sender As Object, e As EventArgs) Handles PictureBox1.MouseLeave

        Cursor = Cursors.Default

    End Sub

End Class