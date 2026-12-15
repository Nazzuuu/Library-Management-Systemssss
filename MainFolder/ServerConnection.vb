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
    Private Const MYSQL_PORT As Integer = 3306


    Private Const PAIR_USER As String = "mdalms_pair"
    Private Const PAIR_DB As String = "mdalms_pairing"

    Private Const PIN_FILE As String = "admin.pin"
    Private Const SERVER_FILE As String = "server.role"

    Private Const MIN_PIN_LENGTH As Integer = 6
    Private Const PIN_ITERATIONS As Integer = 100000
    Private Const MAX_PIN_ATTEMPTS As Integer = 3

    Private Const COLLAPSED_HEIGHT As Integer = 326
    Private Const EXPANDED_HEIGHT As Integer = 462

    Private ReadOnly okColor As Color = Color.FromArgb(0, 128, 0)
    Private ReadOnly errColor As Color = Color.Firebrick
    Private ReadOnly infoColor As Color = Color.DimGray

    Private adminPin As String = ""
    Private isClient As Boolean = False
    Private pairedInfo As PairInfo = Nothing
    Private lastPairError As Integer = 0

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
            If adminPin = "" AndAlso Not Await AuthenticateAdminAsync() Then
                Close()
                Return
            End If

            Await ShowDeviceRoleAsync()
        Catch ex As Exception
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


    Private Function GetDataFolder() As String
        Dim candidates() As String = {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "MDA-LMS"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MDA-LMS")
        }

        For Each d As String In candidates
            Try
                Directory.CreateDirectory(d)
                Dim probe As String = Path.Combine(d, "write.test")
                File.WriteAllText(probe, "ok")
                File.Delete(probe)
                Return d
            Catch
            End Try
        Next

        Return candidates(1)
    End Function

    Private Function GetDataFilePath(fileName As String) As String
        Dim dirs() As String = {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "MDA-LMS"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MDA-LMS")
        }

        For Each d As String In dirs
            Dim f As String = Path.Combine(d, fileName)
            If File.Exists(f) Then Return f
        Next

        Return Path.Combine(GetDataFolder(), fileName)
    End Function

    Private Function IsServerDevice() As Boolean
        Return File.Exists(GetDataFilePath(SERVER_FILE))
    End Function

    Private Sub LogChange(action As String)
        Try
            Dim line As String = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") & " | " & Environment.UserName & " | " & action
            File.AppendAllText(Path.Combine(GetDataFolder(), "connection-changes.log"), line & Environment.NewLine)
        Catch
        End Try
    End Sub

    Private Function AskSecret(title As String, prompt As String) As String
        Using f As New Form()
            f.Text = title
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.StartPosition = FormStartPosition.CenterScreen
            f.MaximizeBox = False
            f.MinimizeBox = False
            f.ShowInTaskbar = False
            f.TopMost = True
            f.ClientSize = New Size(320, 170)

            Dim lbl As New Label() With {
                .Text = prompt,
                .AutoSize = False,
                .Location = New Point(15, 12),
                .Size = New Size(290, 60)
            }

            Dim txt As New TextBox() With {
                .UseSystemPasswordChar = True,
                .Location = New Point(15, 80),
                .Width = 290
            }

            Dim ok As New Button() With {
                .Text = "OK",
                .DialogResult = DialogResult.OK,
                .Location = New Point(145, 122),
                .Size = New Size(75, 28)
            }

            Dim cancel As New Button() With {
                .Text = "Cancel",
                .DialogResult = DialogResult.Cancel,
                .Location = New Point(230, 122),
                .Size = New Size(75, 28)
            }

            f.Controls.Add(lbl)
            f.Controls.Add(txt)
            f.Controls.Add(ok)
            f.Controls.Add(cancel)
            f.AcceptButton = ok
            f.CancelButton = cancel

            If f.ShowDialog() = DialogResult.OK Then
                Return txt.Text
            End If
            Return Nothing
        End Using
    End Function




    Public Async Function AuthenticateAdminAsync() As Task(Of Boolean)

        If IsServerDevice() Then Return VerifyLocalAdmin()

        Dim hasPin As Boolean = File.Exists(GetDataFilePath(PIN_FILE))


        If Not hasPin AndAlso IsLocalMySqlRunning() Then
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

        For attempt As Integer = 1 To MAX_PIN_ATTEMPTS
            Dim pin As String = AskSecret("Administrator Access", "Enter the administrator PIN to open the connection settings.")
            If pin Is Nothing Then Return False

            If VerifyPin(pinFile, pin) Then
                adminPin = pin
                Return True
            End If

            LogChange("Wrong administrator PIN entered")
            MessageBox.Show($"Incorrect PIN. {MAX_PIN_ATTEMPTS - attempt} attempt(s) left.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Next

        Return False
    End Function

    Private Async Function PairWithServerAsync(hosts As List(Of String)) As Task(Of Boolean)
        For attempt As Integer = 1 To MAX_PIN_ATTEMPTS
            Dim pin As String = AskSecret("Administrator Access", "Enter the administrator PIN of the SERVER computer.")
            If pin Is Nothing Then Return False

            Application.UseWaitCursor = True
            Dim info As PairInfo = Await TryPairAsync(hosts, pin)
            Application.UseWaitCursor = False

            If info IsNot Nothing Then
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
                adminPin = pin
                Return True
            End If

            LogChange("Wrong server administrator PIN entered")

            Dim msg As String = "Incorrect PIN. It must be the same as the administrator PIN of the server computer."
            If lastPairError = 1129 OrElse lastPairError = 1130 Then
                msg = "The server does not allow this computer. On the server computer, click SET UP THIS COMPUTER AS SERVER again."
            End If

            MessageBox.Show($"{msg}{vbCrLf}{MAX_PIN_ATTEMPTS - attempt} attempt(s) left.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Next

        Return False
    End Function

    Private Function CreateAdminPin() As Boolean
        Do
            Dim p1 As String = AskSecret("Create Administrator PIN",
                                         "No administrator PIN is set yet." & vbCrLf &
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
            LogChange("Administrator PIN created")
            Return True
        Loop
    End Function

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

    Private Function VerifyPin(pinFile As String, pin As String) As Boolean
        Try
            Dim parts() As String = File.ReadAllText(pinFile).Trim().Split(":"c)
            If parts.Length <> 2 Then Return False

            Dim salt As Byte() = Convert.FromBase64String(parts(0))
            Dim expected As Byte() = Convert.FromBase64String(parts(1))
            Dim actual As Byte() = Rfc2898DeriveBytes.Pbkdf2(pin, salt, PIN_ITERATIONS, HashAlgorithmName.SHA256, expected.Length)

            Dim diff As Integer = 0
            For i As Integer = 0 To expected.Length - 1
                diff = diff Or (CInt(actual(i)) Xor CInt(expected(i)))
            Next
            Return diff = 0
        Catch
            Return False
        End Try
    End Function




    Private Function PairPassword(pin As String) As String
        Dim salt As Byte() = Encoding.UTF8.GetBytes("MDA-LMS-PAIRING")
        Dim hash As Byte() = Rfc2898DeriveBytes.Pbkdf2(pin, salt, PIN_ITERATIONS, HashAlgorithmName.SHA256, 20)
        Return Convert.ToHexString(hash)
    End Function

    Private Function RandomText(length As Integer) As String
        Const CHARS As String = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789"
        Dim sb As New StringBuilder()
        For i As Integer = 1 To length
            sb.Append(CHARS(RandomNumberGenerator.GetInt32(CHARS.Length)))
        Next
        Return sb.ToString()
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

            Dim pin As String = adminPin
            Dim info As PairInfo = Await Task.Run(Function() ReadPairing("127.0.0.1", pin))

            If info IsNot Nothing Then
                FillFields(txtserver.Text, info)
                SetStatus("✔ This device is the SERVER. Click SAVE AND CONNECT.", okColor)
            Else
                SetStatus("This device is the server. Start MySQL in XAMPP, or click SET UP again.", errColor)
            End If
            Return
        End If

        If IsLocalMySqlRunning() Then
            Dim ownIp As String = GetOwnIPv4()
            If ownIp <> "" Then txtserver.Text = ownIp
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

    Private Function GetOwnIPv4() As String
        Try

            For Each nic As NetworkInterface In NetworkInterface.GetAllNetworkInterfaces()
                If nic.OperationalStatus <> OperationalStatus.Up Then Continue For

                Dim props As IPInterfaceProperties = nic.GetIPProperties()
                Dim hasGateway As Boolean = props.GatewayAddresses.Any(
                    Function(g) g.Address.AddressFamily = Sockets.AddressFamily.InterNetwork AndAlso Not g.Address.Equals(IPAddress.Any))
                If Not hasGateway Then Continue For

                For Each a As UnicastIPAddressInformation In props.UnicastAddresses
                    If a.Address.AddressFamily = Sockets.AddressFamily.InterNetwork Then Return a.Address.ToString()
                Next
            Next

            Dim s As String = GlobalVarsModule.GetLocalIPAddress()
            Dim ip As IPAddress = Nothing
            If IPAddress.TryParse(If(s, "").Trim(), ip) AndAlso ip.AddressFamily = Sockets.AddressFamily.InterNetwork Then
                Return ip.ToString()
            End If
        Catch
        End Try
        Return ""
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

    Private Function GetMySqlErrorNumber(ex As Exception) As Integer
        Dim cur As Exception = ex
        While cur IsNot Nothing
            Dim m As MySqlException = TryCast(cur, MySqlException)
            If m IsNot Nothing AndAlso m.Number <> 0 Then Return m.Number

            If cur.Message IsNot Nothing AndAlso cur.Message.IndexOf("Access denied", StringComparison.OrdinalIgnoreCase) >= 0 Then
                Return 1045
            End If

            cur = cur.InnerException
        End While
        Return 0
    End Function

    Private Function IsLocalMySqlRunning() As Boolean
        Try
            Using c As New Sockets.TcpClient()
                Dim r As IAsyncResult = c.BeginConnect("127.0.0.1", MYSQL_PORT, Nothing, Nothing)
                Dim ok As Boolean = r.AsyncWaitHandle.WaitOne(500)
                If ok Then c.EndConnect(r)
                Return ok AndAlso c.Connected
            End Using
        Catch
            Return False
        End Try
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

    Private Async Function IsPortOpenAsync(host As String, port As Integer, timeoutMs As Integer) As Task(Of Boolean)
        Try
            Using client As New Sockets.TcpClient()
                Using cts As New Threading.CancellationTokenSource(timeoutMs)
                    Await client.ConnectAsync(host, port, cts.Token)
                    Return True
                End Using
            End Using
        Catch
            Return False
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

    Private Async Sub btntest_Click(sender As Object, e As EventArgs) Handles btntest.Click
        If Not HasServerAddress() Then Return

        Dim server As String = txtserver.Text.Trim()
        Dim username As String = txtusername.Text.Trim()
        Dim password As String = txtpassword.Text.Trim()
        Dim database As String = txtdatabase.Text.Trim()

        SetBusy(True)
        SetStatus("Testing connection...", infoColor)

        Dim errMsg As String = Await Task.Run(Function() TryConnect(server, username, password, database))

        SetBusy(False)

        If errMsg = "" Then
            SetStatus("✔ Connected! You can now click SAVE AND CONNECT.", okColor)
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

        SetBusy(True)
        SetStatus("Connecting...", infoColor)

        Dim errMsg As String = Await Task.Run(Function() TryConnect(server, username, password, database))

        SetBusy(False)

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

        MessageBox.Show("Connected successfully! The settings were saved.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)

        UpdateIPInDatabase(GlobalVarsModule.connectionString)

        Me.Hide()

        login.Show()
    End Sub




    Private Async Sub btnsetup_Click(sender As Object, e As EventArgs) Handles btnsetup.Click
        Dim ask As DialogResult = MessageBox.Show(
            "Use this ONLY on the server computer (the one running MySQL / XAMPP)." & vbCrLf & vbCrLf &
            "It will generate the system's database username and password so other computers on the network can connect." & vbCrLf & vbCrLf &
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

        Dim pin As String = adminPin
        Dim errMsg As String = Await Task.Run(Function() SetupServerAccount(rootPwd, pin, db, hostPattern))

        Dim info As PairInfo = Nothing
        If errMsg = "" Then info = Await Task.Run(Function() ReadPairing("127.0.0.1", pin))

        SetBusy(False)

        If errMsg <> "" Then
            SetStatus("✘ " & errMsg, errColor)
            Return
        End If

        If info Is Nothing Then
            SetStatus("✘ Setup finished but the account could not be read. Restart MySQL and try again.", errColor)
            Return
        End If

        Try
            File.WriteAllText(GetDataFilePath(SERVER_FILE), "server")
        Catch ex As Exception
            SetStatus("✘ Could not mark this device as server: " & ex.Message, errColor)
            Return
        End Try

        FillFields(ownIp, info)
        ApplyRoleLabels()

        LogChange($"Server database account set up (User={info.User}, Database={db}, Allowed={hostPattern})")

        SetStatus("✔ This device is now the SERVER. Click SAVE AND CONNECT.", okColor)
    End Sub

    Private Function EscapeSql(value As String) As String
        Return value.Replace("\", "\\").Replace("'", "''")
    End Function

    Private Sub ExecSql(con As MySqlConnection, sql As String)
        Using cmd As New MySqlCommand(sql, con)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub CreateAccount(con As MySqlConnection, user As String, pass As String, host As String, grant As String)
        Dim acct As String = $"'{EscapeSql(user)}'@'{EscapeSql(host)}'"
        ExecSql(con, $"CREATE USER IF NOT EXISTS {acct} IDENTIFIED BY '{EscapeSql(pass)}'")
        ExecSql(con, $"ALTER USER {acct} IDENTIFIED BY '{EscapeSql(pass)}'")
        ExecSql(con, $"GRANT {grant} TO {acct}")
    End Sub

    Private Function SetupServerAccount(rootPwd As String, pin As String, db As String, hostPattern As String) As String
        Try
            Dim b As New MySqlConnectionStringBuilder() With {
                .Server = "127.0.0.1",
                .UserID = "root",
                .Password = rootPwd,
                .ConnectionTimeout = CUInt(5)
            }

            Using con As New MySqlConnection(b.ConnectionString)
                con.Open()

                ExecSql(con, $"CREATE DATABASE IF NOT EXISTS `{PAIR_DB}`")
                ExecSql(con, $"CREATE TABLE IF NOT EXISTS `{PAIR_DB}`.app_account (" &
                             "id INT PRIMARY KEY, username VARCHAR(32) NOT NULL, " &
                             "password VARCHAR(64) NOT NULL, db_name VARCHAR(64) NOT NULL)")

                Dim appUser As String = ""
                Dim appPass As String = ""
                Using cmd As New MySqlCommand($"SELECT username, password FROM `{PAIR_DB}`.app_account WHERE id = 1", con)
                    Using r As MySqlDataReader = cmd.ExecuteReader()
                        If r.Read() Then
                            appUser = r.GetString(0)
                            appPass = r.GetString(1)
                        End If
                    End Using
                End Using

                If appUser = "" Then
                    appUser = "mda_" & RandomText(8)
                    appPass = RandomText(20)
                End If

                For Each host As String In New String() {"localhost", hostPattern}
                    CreateAccount(con, appUser, appPass, host, $"ALL PRIVILEGES ON `{db}`.*")
                    CreateAccount(con, PAIR_USER, PairPassword(pin), host, $"SELECT ON `{PAIR_DB}`.*")
                Next

                ExecSql(con, $"REPLACE INTO `{PAIR_DB}`.app_account (id, username, password, db_name) " &
                             $"VALUES (1, '{EscapeSql(appUser)}', '{EscapeSql(appPass)}', '{EscapeSql(db)}')")

                ExecSql(con, "FLUSH PRIVILEGES")

                Try
                    ExecSql(con, "FLUSH HOSTS")
                Catch
                End Try
            End Using

            Return ""
        Catch ex As Exception
            Debug.WriteLine("Setup error: " & ex.Message)

            If GetMySqlErrorNumber(ex) = 1045 Then
                Return "The MySQL root password is not correct."
            End If

            If Not IsLocalMySqlRunning() Then
                Return "MySQL is not running on this computer. Open XAMPP and start MySQL first."
            End If

            Return "Could not set up the server: " & ex.Message
        End Try
    End Function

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