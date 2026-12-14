Imports System.Drawing
Imports System.IO
Imports System.Net
Imports System.Security.Cryptography
Imports System.Text.RegularExpressions
Imports System.Threading.Tasks
Imports MySql.Data.MySqlClient

Public Class ServerConnection

    Private Const APP_DB_USER As String = "mdalms_app"
    Private Const APP_DB_PASS As String = "Mda-Lms#7qK2vX9pRt4w"
    Private Const DEFAULT_DB As String = "laybsisu_dbs"
    Private Const MYSQL_PORT As Integer = 3306

    Private Const MIN_PIN_LENGTH As Integer = 6
    Private Const PIN_ITERATIONS As Integer = 100000
    Private Const MAX_PIN_ATTEMPTS As Integer = 3

    Private Const COLLAPSED_HEIGHT As Integer = 326
    Private Const EXPANDED_HEIGHT As Integer = 462

    Private ReadOnly okColor As Color = Color.FromArgb(0, 128, 0)
    Private ReadOnly errColor As Color = Color.Firebrick
    Private ReadOnly infoColor As Color = Color.DimGray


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

        If Not AuthenticateAdmin() Then
            Close()
            Return
        End If

        txtserver.Text = My.Settings.Server

        Dim savedUser As String = If(My.Settings.Username, "").Trim()
        If savedUser = "" OrElse String.Equals(savedUser, "root", StringComparison.OrdinalIgnoreCase) Then
            txtusername.Text = APP_DB_USER
            txtpassword.Text = APP_DB_PASS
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
            If Await IsPortOpenAsync("127.0.0.1", MYSQL_PORT, 400) Then
                Dim ownIp As String = GetOwnIPv4()
                If ownIp <> "" Then txtserver.Text = ownIp
                SetStatus("This computer looks like the server. Click TEST CONNECTION.", infoColor)
            Else
                SetStatus("Click FIND SERVER to search for the server computer.", infoColor)
            End If
        Catch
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

    Private Function GetPinFilePath() As String
        Dim dirs() As String = {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "MDA-LMS"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MDA-LMS")
        }

        For Each d As String In dirs
            Dim f As String = Path.Combine(d, "admin.pin")
            If File.Exists(f) Then Return f
        Next

        Return Path.Combine(GetDataFolder(), "admin.pin")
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

    Private Function AuthenticateAdmin() As Boolean
        Dim pinFile As String = GetPinFilePath()

        If Not File.Exists(pinFile) Then
            Return CreateAdminPin(pinFile)
        End If

        For attempt As Integer = 1 To MAX_PIN_ATTEMPTS
            Dim pin As String = AskSecret("Administrator Access", "Enter the administrator PIN to open the connection settings.")
            If pin Is Nothing Then Return False

            If VerifyPin(pinFile, pin) Then Return True

            LogChange("Wrong administrator PIN entered")
            MessageBox.Show($"Incorrect PIN. {MAX_PIN_ATTEMPTS - attempt} attempt(s) left.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Next

        Return False
    End Function

    Private Function CreateAdminPin(pinFile As String) As Boolean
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

            Try
                Dim salt As Byte() = RandomNumberGenerator.GetBytes(16)
                Dim hash As Byte() = Rfc2898DeriveBytes.Pbkdf2(p1, salt, PIN_ITERATIONS, HashAlgorithmName.SHA256, 32)
                File.WriteAllText(pinFile, Convert.ToBase64String(salt) & ":" & Convert.ToBase64String(hash))
                LogChange("Administrator PIN created")
                Return True
            Catch ex As Exception
                MessageBox.Show("Could not save the PIN: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return False
            End Try
        Loop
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


    Private Sub SetStatus(text As String, color As Color)
        lblstatus.Text = text
        lblstatus.ForeColor = color
    End Sub

    Private Sub SetBusy(busy As Boolean)
        Dim enable As Boolean = Not busy
        btnfind.Enabled = enable
        btntest.Enabled = enable
        btnconnect.Enabled = enable
        btnsetup.Enabled = enable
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

        Dim parts() As String = ownIp.Split("."c)
        Dim prefix As String = parts(0) & "." & parts(1) & "." & parts(2) & "."

        SetBusy(True)
        SetStatus("Searching for the server computer... please wait.", infoColor)

        Dim found As List(Of String) = Await ScanSubnetAsync(prefix)

        SetBusy(False)

        If found.Count = 0 Then
            SetStatus("No server found. Make sure the server computer is turned on and on the same network, then try again.", errColor)
            Return
        End If

        Dim pick As String = found(0)
        For Each h As String In found
            If h <> ownIp Then
                pick = h
                Exit For
            End If
        Next

        txtserver.Text = pick

        If found.Count > 1 Then
            SetStatus($"✔ {found.Count} servers found. Using {pick}. Click TEST CONNECTION.", okColor)
        Else
            SetStatus($"✔ Server found at {pick}. Click TEST CONNECTION.", okColor)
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
            "It will prepare the system's database account so other computers on the network can connect." & vbCrLf & vbCrLf &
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

        Dim errMsg As String = Await Task.Run(Function() SetupServerAccount(rootPwd, APP_DB_USER, APP_DB_PASS, db, hostPattern))

        SetBusy(False)

        If errMsg <> "" Then
            SetStatus("✘ " & errMsg, errColor)
            Return
        End If

        txtserver.Text = ownIp
        txtusername.Text = APP_DB_USER
        txtpassword.Text = APP_DB_PASS

        LogChange($"Server database account set up (User={APP_DB_USER}, Database={db}, Allowed={hostPattern})")

        SetStatus("✔ Server is ready. Click SAVE AND CONNECT.", okColor)
    End Sub

    Private Function EscapeSql(value As String) As String
        Return value.Replace("\", "\\").Replace("'", "''")
    End Function

    Private Sub ExecSql(con As MySqlConnection, sql As String)
        Using cmd As New MySqlCommand(sql, con)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Function SetupServerAccount(rootPwd As String, user As String, pass As String, db As String, hostPattern As String) As String
        Try
            Dim b As New MySqlConnectionStringBuilder() With {
                .Server = "127.0.0.1",
                .UserID = "root",
                .Password = rootPwd,
                .ConnectionTimeout = CUInt(5)
            }

            Using con As New MySqlConnection(b.ConnectionString)
                con.Open()

                Dim u As String = EscapeSql(user)
                Dim p As String = EscapeSql(pass)

                For Each host As String In New String() {"localhost", hostPattern}
                    Dim acct As String = $"'{u}'@'{EscapeSql(host)}'"
                    ExecSql(con, $"CREATE USER IF NOT EXISTS {acct} IDENTIFIED BY '{p}'")
                    ExecSql(con, $"ALTER USER {acct} IDENTIFIED BY '{p}'")
                    ExecSql(con, $"GRANT ALL PRIVILEGES ON `{db}`.* TO {acct}")
                Next

                ExecSql(con, "FLUSH PRIVILEGES")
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