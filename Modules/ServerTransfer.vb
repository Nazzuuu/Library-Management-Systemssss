Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Net
Imports System.Net.NetworkInformation
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient

Friend Module ServerTransfer

    Public Const MYSQL_PORT As Integer = 3306
    Public Const PAIR_USER As String = "mdalms_pair"
    Public Const PAIR_DB As String = "mdalms_pairing"
    Public Const PIN_FILE As String = "admin.pin"
    Public Const SERVER_FILE As String = "server.role"
    Public Const PIN_ITERATIONS As Integer = 100000

    Private Const REQUEST_TABLE As String = "server_transfer"
    Private Const CHUNK_TABLE As String = "server_transfer_chunk"
    Private Const CHUNK_SIZE As Integer = 262144

    Private monitorTimer As System.Windows.Forms.Timer = Nothing
    Private monitorBusy As Boolean = False

    Public Class TransferRequest
        Public Property Id As Integer
        Public Property ClientIp As String
        Public Property ClientName As String
    End Class


    Public Function GetDataFolder() As String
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

    Public Function GetDataFilePath(fileName As String) As String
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

    Public Function IsServerDevice() As Boolean
        Return File.Exists(GetDataFilePath(SERVER_FILE))
    End Function

    ' The server computer always connects to its own MySQL locally,
    ' so changing the Wi-Fi / IP address does not break the connection.
    Public Sub UseLocalAddressIfServer()
        Try
            If Not IsServerDevice() Then Return
            If My.Settings.Server = "127.0.0.1" Then Return

            My.Settings.Server = "127.0.0.1"
            My.Settings.Save()
            GlobalVarsModule.RefreshConnectionString()
            LogChange("Server address was reset to 127.0.0.1 because this computer is the server")
        Catch ex As Exception
            Debug.WriteLine("Local address fix: " & ex.Message)
        End Try
    End Sub

    Public Sub LogChange(action As String)
        Try
            Dim line As String = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") & " | " & Environment.UserName & " | " & action
            File.AppendAllText(Path.Combine(GetDataFolder(), "connection-changes.log"), line & Environment.NewLine)
        Catch
        End Try
    End Sub


    Public Function AskSecret(title As String, prompt As String) As String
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

            Dim okButton As New Button() With {
                .Text = "OK",
                .DialogResult = DialogResult.OK,
                .Location = New Point(145, 122),
                .Size = New Size(75, 28)
            }

            Dim cancelButton As New Button() With {
                .Text = "Cancel",
                .DialogResult = DialogResult.Cancel,
                .Location = New Point(230, 122),
                .Size = New Size(75, 28)
            }

            f.Controls.Add(lbl)
            f.Controls.Add(txt)
            f.Controls.Add(okButton)
            f.Controls.Add(cancelButton)
            f.AcceptButton = okButton
            f.CancelButton = cancelButton

            If f.ShowDialog() = DialogResult.OK Then
                Return txt.Text
            End If
            Return Nothing
        End Using
    End Function

    Private Function ShowTopMessage(text As String, title As String, buttons As MessageBoxButtons, icon As MessageBoxIcon) As DialogResult
        Using owner As New Form() With {.TopMost = True}
            Return MessageBox.Show(owner, text, title, buttons, icon)
        End Using
    End Function

    Public Function VerifyPin(pinFile As String, pin As String) As Boolean
        Try
            Dim parts() As String = File.ReadAllText(pinFile).Trim().Split(":"c)
            If parts.Length <> 2 Then Return False

            Dim salt As Byte() = Convert.FromBase64String(parts(0))
            Dim expected As Byte() = Convert.FromBase64String(parts(1))
            Dim actual As Byte() = Rfc2898DeriveBytes.Pbkdf2(pin, salt, PIN_ITERATIONS, HashAlgorithmName.SHA256, expected.Length)

            Return CryptographicOperations.FixedTimeEquals(actual, expected)
        Catch
            Return False
        End Try
    End Function

    Public Function PairPassword(pin As String) As String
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

    Public Function GetOwnIPv4() As String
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

    Public Function GetHostPattern(ip As String) As String
        Dim parts() As String = ip.Split("."c)
        Return parts(0) & "." & parts(1) & ".%"
    End Function

    Public Function IsLocalMySqlRunning() As Boolean
        Try
            Using c As New Sockets.TcpClient()
                Dim r As IAsyncResult = c.BeginConnect("127.0.0.1", MYSQL_PORT, Nothing, Nothing)
                Dim connected As Boolean = r.AsyncWaitHandle.WaitOne(500)
                If connected Then c.EndConnect(r)
                Return connected AndAlso c.Connected
            End Using
        Catch
            Return False
        End Try
    End Function

    Public Async Function IsPortOpenAsync(host As String, port As Integer, timeoutMs As Integer) As Task(Of Boolean)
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


    Public Function GetMySqlErrorNumber(ex As Exception) As Integer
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

    Private Function EscapeSql(value As String) As String
        Return value.Replace("\", "\\").Replace("'", "''")
    End Function

    Private Function ExecSql(con As MySqlConnection, sql As String, ParamArray values() As Object) As Integer
        Using cmd As New MySqlCommand(sql, con)
            cmd.CommandTimeout = 300
            For i As Integer = 0 To values.Length - 1
                cmd.Parameters.AddWithValue("@p" & i.ToString(), values(i))
            Next
            Return cmd.ExecuteNonQuery()
        End Using
    End Function

    Private Function ScalarText(con As MySqlConnection, sql As String, ParamArray values() As Object) As String
        Using cmd As New MySqlCommand(sql, con)
            For i As Integer = 0 To values.Length - 1
                cmd.Parameters.AddWithValue("@p" & i.ToString(), values(i))
            Next
            Return Convert.ToString(cmd.ExecuteScalar())
        End Using
    End Function

    Private Function OpenRoot(rootPwd As String) As MySqlConnection
        Dim b As New MySqlConnectionStringBuilder() With {
            .Server = "127.0.0.1",
            .UserID = "root",
            .Password = rootPwd,
            .ConnectionTimeout = CUInt(5),
            .Pooling = False
        }
        Dim con As New MySqlConnection(b.ConnectionString)
        con.Open()
        Return con
    End Function

    Private Function OpenApp(host As String, user As String, pass As String, db As String) As MySqlConnection
        Dim b As New MySqlConnectionStringBuilder() With {
            .Server = host,
            .UserID = user,
            .Password = pass,
            .Database = db,
            .ConnectionTimeout = CUInt(5),
            .Pooling = False
        }
        Dim con As New MySqlConnection(b.ConnectionString)
        con.Open()
        Return con
    End Function


    Private Sub CreateTableSafe(con As MySqlConnection, db As String, table As String, columns As String)
        Dim sql As String = $"CREATE TABLE IF NOT EXISTS `{db}`.`{table}` ({columns}) ENGINE=InnoDB"
        Try
            ExecSql(con, sql)
        Catch ex As Exception
            If GetMySqlErrorNumber(ex) <> 1813 Then Throw

            Dim dataDir As String = ScalarText(con, "SELECT @@datadir")
            Dim orphan As String = Path.Combine(dataDir, db, table & ".ibd")
            If Not File.Exists(orphan) Then Throw

            File.Move(orphan, orphan & ".old-" & DateTime.Now.ToString("yyyyMMddHHmmss"))
            LogChange($"Moved leftover tablespace file of {db}.{table}")
            ExecSql(con, sql)
        End Try
    End Sub

    Private Sub EnsureTransferTables(con As MySqlConnection, db As String)
        CreateTableSafe(con, db, REQUEST_TABLE,
            "id INT AUTO_INCREMENT PRIMARY KEY, client_ip VARCHAR(45) NOT NULL, client_name VARCHAR(100) NOT NULL, " &
            "status VARCHAR(20) NOT NULL, message VARCHAR(500) NOT NULL DEFAULT '', chunk_count INT NOT NULL DEFAULT 0, " &
            "file_hash VARCHAR(64) NOT NULL DEFAULT '', created_at DATETIME NOT NULL")
        CreateTableSafe(con, db, CHUNK_TABLE,
            "transfer_id INT NOT NULL, seq INT NOT NULL, data LONGBLOB NOT NULL, PRIMARY KEY (transfer_id, seq)")
    End Sub

    Private Sub CreateAccount(con As MySqlConnection, user As String, pass As String, host As String, grant As String)
        Dim acct As String = $"'{EscapeSql(user)}'@'{EscapeSql(host)}'"
        ExecSql(con, $"CREATE USER IF NOT EXISTS {acct} IDENTIFIED BY '{EscapeSql(pass)}'")
        ExecSql(con, $"ALTER USER {acct} IDENTIFIED BY '{EscapeSql(pass)}'")
        ExecSql(con, $"GRANT {grant} TO {acct}")
    End Sub

    Private Function GetUserHosts(con As MySqlConnection, user As String) As List(Of String)
        Dim hosts As New List(Of String)
        Using cmd As New MySqlCommand("SELECT Host FROM mysql.user WHERE User = @u", con)
            cmd.Parameters.AddWithValue("@u", user)
            Using r As MySqlDataReader = cmd.ExecuteReader()
                While r.Read()
                    hosts.Add(r.GetString(0))
                End While
            End Using
        End Using
        Return hosts
    End Function

    Private Sub RebuildAccountTable(con As MySqlConnection)
        Dim createSql As String = $"CREATE TABLE `{PAIR_DB}`.app_account (" &
                                  "id INT PRIMARY KEY, username VARCHAR(32) NOT NULL, " &
                                  "password VARCHAR(64) NOT NULL, db_name VARCHAR(64) NOT NULL) ENGINE=MyISAM"
        Try
            ExecSql(con, $"DROP TABLE IF EXISTS `{PAIR_DB}`.app_account")
            ExecSql(con, createSql)
        Catch ex As Exception
            LogChange("Rebuilding the pairing database: " & ex.Message)

            Try
                ExecSql(con, $"DROP DATABASE IF EXISTS `{PAIR_DB}`")
            Catch dropError As Exception
                Debug.WriteLine("Drop database: " & dropError.Message)
            End Try

            ExecSql(con, $"CREATE DATABASE IF NOT EXISTS `{PAIR_DB}`")
            ExecSql(con, createSql)
        End Try
    End Sub


    Private Function IsDamagedTableError(ex As Exception) As Boolean
        Dim text As String = ex.ToString().ToLower()
        Return text.Contains("storage engine aria") OrElse
               text.Contains("wrong checksum") OrElse
               text.Contains("marked as crashed") OrElse
               text.Contains("incorrect key file") OrElse
               text.Contains("index for table") OrElse
               text.Contains("can't find record")
    End Function


    Private Function RepairSystemTables(rootPwd As String) As Boolean
        Dim tables() As String = {"global_priv", "db", "tables_priv", "columns_priv", "procs_priv", "proxies_priv", "roles_mapping"}

        Try
            Using con As MySqlConnection = OpenRoot(rootPwd)
                Try
                    Dim source As String = Path.Combine(ScalarText(con, "SELECT @@datadir"), "mysql")
                    Dim backup As String = Path.Combine(GetDataFolder(), "mysql-backup-" & DateTime.Now.ToString("yyyyMMddHHmmss"))
                    Directory.CreateDirectory(backup)
                    For Each t As String In tables
                        For Each f As String In Directory.GetFiles(source, t & ".*")
                            File.Copy(f, Path.Combine(backup, Path.GetFileName(f)), True)
                        Next
                    Next
                Catch ex As Exception
                    LogChange("Backup of system tables failed: " & ex.Message)
                End Try

                Try
                    ExecSql(con, "SET SESSION aria_sort_buffer_size = 268435456")
                Catch ex As Exception
                    LogChange("Sort buffer was not changed: " & ex.Message)
                End Try

                For Each t As String In tables
                    Try
                        Using cmd As New MySqlCommand($"REPAIR TABLE mysql.`{t}`", con)
                            cmd.CommandTimeout = 300
                            Using r As MySqlDataReader = cmd.ExecuteReader()
                                While r.Read()
                                    If String.Equals(r("Msg_type").ToString(), "error", StringComparison.OrdinalIgnoreCase) Then
                                        LogChange($"Repair of mysql.{t} reported: {r("Msg_text")}")
                                    End If
                                End While
                            End Using
                        End Using
                    Catch ex As Exception
                        LogChange($"Repair of mysql.{t} failed: {ex.Message}")
                    End Try
                Next

                ExecSql(con, "FLUSH PRIVILEGES")
            End Using

            LogChange("Repair of the MySQL system tables was run")
            Return True
        Catch ex As Exception
            LogChange("Repair failed: " & ex.Message)
            Return False
        End Try
    End Function

    Public Function SetupServerAccount(rootPwd As String, pin As String, db As String, hostPattern As String,
                                       Optional fixedUser As String = "", Optional fixedPass As String = "",
                                       Optional alreadyRepaired As Boolean = False) As String
        Try
            Using con As MySqlConnection = OpenRoot(rootPwd)
                ExecSql(con, $"CREATE DATABASE IF NOT EXISTS `{PAIR_DB}`")

                Dim oldUser As String = ""
                Try
                    oldUser = ScalarText(con, $"SELECT username FROM `{PAIR_DB}`.app_account WHERE id = 1")
                Catch ex As Exception
                    Debug.WriteLine("No old account: " & ex.Message)
                End Try

                Dim appUser As String = fixedUser
                Dim appPass As String = fixedPass

                If appUser = "" Then
                    appUser = "mda_" & RandomText(8)
                    appPass = RandomText(20)
                End If


                For Each h As String In New String() {"localhost", "127.0.0.1", hostPattern}
                    CreateAccount(con, appUser, appPass, h, $"ALL PRIVILEGES ON `{db}`.*")
                    CreateAccount(con, PAIR_USER, PairPassword(pin), h, $"SELECT ON `{PAIR_DB}`.*")
                Next

                RebuildAccountTable(con)

                ExecSql(con, $"REPLACE INTO `{PAIR_DB}`.app_account (id, username, password, db_name) VALUES (1, @p0, @p1, @p2)",
                        appUser, appPass, db)

                If oldUser <> "" AndAlso oldUser <> appUser Then
                    Try
                        For Each h As String In GetUserHosts(con, oldUser)
                            ExecSql(con, $"DROP USER '{EscapeSql(oldUser)}'@'{EscapeSql(h)}'")
                        Next
                    Catch ex As Exception
                        LogChange("Old database account was not removed: " & ex.Message)
                    End Try
                End If

                ExecSql(con, "FLUSH PRIVILEGES")

                Try
                    ExecSql(con, "FLUSH HOSTS")
                Catch
                End Try
            End Using

            Return ""
        Catch ex As Exception
            Debug.WriteLine("Setup error: " & ex.Message)

            If IsDamagedTableError(ex) Then
                If Not alreadyRepaired AndAlso RepairSystemTables(rootPwd) Then
                    Return SetupServerAccount(rootPwd, pin, db, hostPattern, fixedUser, fixedPass, True)
                End If

                Return "The MySQL system files are damaged and could not be repaired automatically. " &
                       "Stop MySQL and replace the folder mysql\data\mysql with the copy in mysql\backup\mysql." & vbCrLf & vbCrLf & ex.Message
            End If

            If GetMySqlErrorNumber(ex) = 1045 Then
                Return "The MySQL root password is not correct."
            End If

            If GetMySqlErrorNumber(ex) = 1813 Then
                Return "Leftover database file. Stop MySQL, rename the folder xampp\mysql\data\mdalms_pairing, then start MySQL."
            End If

            If Not IsLocalMySqlRunning() Then
                Return "MySQL is not running on this computer. Open XAMPP and start MySQL first."
            End If

            Return "Could not set up the server: " & ex.Message
        End Try
    End Function



    Private Function FindTool(con As MySqlConnection, fileName As String) As String
        Dim baseDir As String = ScalarText(con, "SELECT @@basedir")
        Dim candidates() As String = {
            Path.Combine(baseDir, "bin", fileName),
            Path.Combine("C:\xampp\mysql\bin", fileName)
        }
        For Each c As String In candidates
            If File.Exists(c) Then Return c
        Next
        Throw New FileNotFoundException(fileName & " was not found in the MySQL bin folder.")
    End Function

    Private Sub RunTool(exe As String, args As IEnumerable(Of String), rootPwd As String, Optional inputFile As String = "")
        Dim psi As New ProcessStartInfo(exe) With {
            .UseShellExecute = False,
            .CreateNoWindow = True,
            .RedirectStandardError = True,
            .RedirectStandardInput = (inputFile <> "")
        }
        For Each a As String In args
            psi.ArgumentList.Add(a)
        Next
        If rootPwd <> "" Then psi.Environment("MYSQL_PWD") = rootPwd

        Using p As Process = Process.Start(psi)
            Dim errorTask As Task(Of String) = p.StandardError.ReadToEndAsync()

            If inputFile <> "" Then
                Try
                    Using fs As New FileStream(inputFile, FileMode.Open, FileAccess.Read)
                        fs.CopyTo(p.StandardInput.BaseStream)
                    End Using
                    p.StandardInput.Close()
                Catch ex As IOException
                    Debug.WriteLine("Tool input error: " & ex.Message)
                End Try
            End If

            p.WaitForExit()
            If p.ExitCode <> 0 Then Throw New Exception(Path.GetFileName(exe) & ": " & errorTask.Result)
        End Using
    End Sub

    Private Sub DumpDatabase(con As MySqlConnection, rootPwd As String, db As String, outFile As String)
        Dim args As New List(Of String) From {
            "--host=127.0.0.1",
            "--port=" & MYSQL_PORT.ToString(),
            "--user=root",
            "--single-transaction",
            "--routines",
            "--triggers",
            "--default-character-set=utf8mb4",
            $"--ignore-table={db}.{REQUEST_TABLE}",
            $"--ignore-table={db}.{CHUNK_TABLE}",
            "--result-file=" & outFile,
            db
        }
        RunTool(FindTool(con, "mysqldump.exe"), args, rootPwd)
    End Sub


    Public Function CheckLocalRoot(rootPwd As String) As String
        Try
            Using con As MySqlConnection = OpenRoot(rootPwd)
                FindTool(con, "mysql.exe")
                FindTool(con, "mysqldump.exe")
            End Using
            Return ""
        Catch ex As Exception
            If GetMySqlErrorNumber(ex) = 1045 Then Return "The MySQL root password of THIS computer is not correct."
            Return ex.Message
        End Try
    End Function

    Public Function CreateRequest(host As String, user As String, pass As String, db As String, ownIp As String) As Integer
        Using con As MySqlConnection = OpenApp(host, user, pass, db)
            EnsureTransferTables(con, db)
            ExecSql(con, $"UPDATE {REQUEST_TABLE} SET status = 'CANCELLED' WHERE status = 'PENDING'")
            ExecSql(con, $"INSERT INTO {REQUEST_TABLE} (client_ip, client_name, status, created_at) VALUES (@p0, @p1, 'PENDING', NOW())",
                    ownIp, Environment.MachineName)
            Return Convert.ToInt32(ScalarText(con, "SELECT LAST_INSERT_ID()"))
        End Using
    End Function


    Public Function ReadStatus(host As String, user As String, pass As String, db As String, id As Integer) As String
        Try
            Using con As MySqlConnection = OpenApp(host, user, pass, db)
                Return ScalarText(con, $"SELECT CONCAT(status, '|', message) FROM {REQUEST_TABLE} WHERE id = @p0", id)
            End Using
        Catch ex As Exception
            Debug.WriteLine("Status error: " & ex.Message)
            Return ""
        End Try
    End Function

    Public Function CancelRequest(host As String, user As String, pass As String, db As String, id As Integer) As Boolean
        Try
            Using con As MySqlConnection = OpenApp(host, user, pass, db)
                Return ExecSql(con, $"UPDATE {REQUEST_TABLE} SET status = 'CANCELLED' WHERE id = @p0 AND status = 'PENDING'", id) = 1
            End Using
        Catch ex As Exception
            Debug.WriteLine("Cancel error: " & ex.Message)
            Return False
        End Try
    End Function

    Public Function ReceiveServer(oldHost As String, user As String, pass As String, db As String, id As Integer,
                                  rootPwd As String, pin As String, ownIp As String) As String
        Dim dumpFile As String = Path.Combine(GetDataFolder(), "incoming-database.sql")
        Dim accountsCreated As Boolean = False

        Try
            If Not Regex.IsMatch(db, "^[A-Za-z0-9_]+$") Then Throw New Exception("The database name is not valid.")

            Using oldCon As MySqlConnection = OpenApp(oldHost, user, pass, db)
                Dim count As Integer = Convert.ToInt32(ScalarText(oldCon, $"SELECT chunk_count FROM {REQUEST_TABLE} WHERE id = @p0", id))
                Dim expected As String = ScalarText(oldCon, $"SELECT file_hash FROM {REQUEST_TABLE} WHERE id = @p0", id)

                Using fs As New FileStream(dumpFile, FileMode.Create, FileAccess.Write)
                    For seq As Integer = 0 To count - 1
                        Using cmd As New MySqlCommand($"SELECT data FROM {CHUNK_TABLE} WHERE transfer_id = @id AND seq = @seq", oldCon)
                            cmd.Parameters.AddWithValue("@id", id)
                            cmd.Parameters.AddWithValue("@seq", seq)
                            Dim data As Byte() = DirectCast(cmd.ExecuteScalar(), Byte())
                            fs.Write(data, 0, data.Length)
                        End Using
                    Next
                End Using

                If FileHash(dumpFile) <> expected Then Throw New Exception("The downloaded database is incomplete.")
            End Using


            Using con As MySqlConnection = OpenRoot(rootPwd)
                ExecSql(con, "SET GLOBAL max_allowed_packet = 67108864")

                Dim tables As Integer = Convert.ToInt32(ScalarText(con, "SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA = @p0", db))
                If tables > 0 Then
                    Dim backup As String = Path.Combine(GetDataFolder(), $"backup-{db}-{DateTime.Now:yyyyMMddHHmmss}.sql")
                    DumpDatabase(con, rootPwd, db, backup)
                End If

                ExecSql(con, $"CREATE DATABASE IF NOT EXISTS `{db}`")

                Dim args As New List(Of String) From {
                    "--host=127.0.0.1",
                    "--port=" & MYSQL_PORT.ToString(),
                    "--user=root",
                    "--default-character-set=utf8mb4",
                    "--max_allowed_packet=64M",
                    db
                }
                RunTool(FindTool(con, "mysql.exe"), args, rootPwd, dumpFile)
                EnsureTransferTables(con, db)
            End Using


            Dim errMsg As String = SetupServerAccount(rootPwd, pin, db, GetHostPattern(ownIp), user, pass)
            If errMsg <> "" Then Throw New Exception(errMsg)
            accountsCreated = True


            Using oldCon As MySqlConnection = OpenApp(oldHost, user, pass, db)
                If ExecSql(oldCon, $"UPDATE {REQUEST_TABLE} SET status = 'DONE' WHERE id = @p0 AND status = 'READY'", id) <> 1 Then
                    Throw New Exception("The old server cancelled the transfer.")
                End If
            End Using

            File.WriteAllText(GetDataFilePath(SERVER_FILE), "server")
            LogChange($"This computer became the SERVER (old server: {oldHost})")
            Return ""

        Catch ex As Exception
            Debug.WriteLine("Receive error: " & ex.Message)

            If accountsCreated Then DropLocalPairUser(rootPwd)

            Try
                Using oldCon As MySqlConnection = OpenApp(oldHost, user, pass, db)
                    Dim shortMsg As String = If(ex.Message.Length > 400, ex.Message.Substring(0, 400), ex.Message)
                    ExecSql(oldCon, $"UPDATE {REQUEST_TABLE} SET status = 'FAILED', message = @p0 WHERE id = @p1 AND status = 'READY'", shortMsg, id)
                End Using
            Catch
            End Try

            Return ex.Message
        Finally
            Try
                If File.Exists(dumpFile) Then File.Delete(dumpFile)
            Catch
            End Try
        End Try
    End Function

    Private Sub DropLocalPairUser(rootPwd As String)
        Try
            Using con As MySqlConnection = OpenRoot(rootPwd)
                For Each h As String In GetUserHosts(con, PAIR_USER)
                    ExecSql(con, $"DROP USER '{PAIR_USER}'@'{EscapeSql(h)}'")
                Next
            End Using
        Catch ex As Exception
            Debug.WriteLine("Cleanup error: " & ex.Message)
        End Try
    End Sub

    Private Function FileHash(filePath As String) As String
        Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read)
            Using sha As SHA256 = SHA256.Create()
                Return Convert.ToHexString(sha.ComputeHash(fs))
            End Using
        End Using
    End Function




    Public Sub StartMonitor()
        UseLocalAddressIfServer()

        If monitorTimer IsNot Nothing Then Return
        monitorTimer = New System.Windows.Forms.Timer() With {.Interval = 5000}
        AddHandler monitorTimer.Tick, AddressOf MonitorTick
        monitorTimer.Start()
    End Sub

    Private Async Sub MonitorTick(sender As Object, e As EventArgs)
        If monitorBusy OrElse Not IsServerDevice() Then Return
        monitorBusy = True

        Try
            Dim user As String = My.Settings.Username
            Dim pass As String = My.Settings.Password
            Dim db As String = My.Settings.Database

            Dim req As TransferRequest = Await Task.Run(Function() ReadPendingRequest(user, pass, db))
            If req IsNot Nothing Then Await HandleRequestAsync(req, user, pass, db)
        Catch ex As Exception
            Debug.WriteLine("Monitor error: " & ex.Message)
        End Try

        monitorBusy = False
    End Sub

    Private Function ReadPendingRequest(user As String, pass As String, db As String) As TransferRequest
        Try
            Using con As MySqlConnection = OpenApp("127.0.0.1", user, pass, db)
                Using cmd As New MySqlCommand($"SELECT id, client_ip, client_name FROM {REQUEST_TABLE} " &
                                              "WHERE status = 'PENDING' AND created_at > NOW() - INTERVAL 10 MINUTE " &
                                              "ORDER BY id DESC LIMIT 1", con)
                    Using r As MySqlDataReader = cmd.ExecuteReader()
                        If r.Read() Then
                            Return New TransferRequest With {.Id = r.GetInt32(0), .ClientIp = r.GetString(1), .ClientName = r.GetString(2)}
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception

            Debug.WriteLine("Request check: " & ex.Message)
        End Try
        Return Nothing
    End Function

    Private Sub RejectRequest(user As String, pass As String, db As String, id As Integer, reason As String)
        Using con As MySqlConnection = OpenApp("127.0.0.1", user, pass, db)
            ExecSql(con, $"UPDATE {REQUEST_TABLE} SET status = 'REJECTED', message = @p0 WHERE id = @p1 AND status = 'PENDING'", reason, id)
        End Using
    End Sub

    Private Async Function HandleRequestAsync(req As TransferRequest, user As String, pass As String, db As String) As Task
        Dim answer As DialogResult = ShowTopMessage(
            $"{req.ClientName} ({req.ClientIp}) wants to become the SERVER." & vbCrLf & vbCrLf &
            "If you accept, the database will be copied to that computer and THIS computer will become a client." & vbCrLf &
            "Nobody can save new records while the transfer is running." & vbCrLf & vbCrLf &
            "Accept?",
            "Server Transfer Request", MessageBoxButtons.YesNo, MessageBoxIcon.Question)

        If answer <> DialogResult.Yes Then
            RejectRequest(user, pass, db, req.Id, "The request was declined.")
            Return
        End If

        Dim pin As String = AskSecret("Administrator Access", "Enter the administrator PIN to approve the transfer.")
        If pin Is Nothing OrElse Not VerifyPin(GetDataFilePath(PIN_FILE), pin) Then
            RejectRequest(user, pass, db, req.Id, "The administrator PIN was not confirmed.")
            If pin IsNot Nothing Then ShowTopMessage("Incorrect PIN. The request was declined.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim rootPwd As String = AskSecret("MySQL Administrator",
                                          "Enter the MySQL root password of this computer." & vbCrLf &
                                          "Leave it blank if you never set one.")
        If rootPwd Is Nothing Then
            RejectRequest(user, pass, db, req.Id, "The request was declined.")
            Return
        End If

        Dim rootError As String = Await Task.Run(Function() CheckLocalRoot(rootPwd))
        If rootError <> "" Then
            RejectRequest(user, pass, db, req.Id, "The server could not start the transfer.")
            ShowTopMessage(rootError, "Transfer Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End If

        If Not Await IsPortOpenAsync(req.ClientIp, MYSQL_PORT, 2000) Then
            RejectRequest(user, pass, db, req.Id, "Port 3306 of the new computer is blocked. Allow it in Windows Firewall.")
            ShowTopMessage("Port 3306 of the new computer is blocked. Allow it in its Windows Firewall, then request again.",
                           "Transfer Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim progress As New Form() With {
            .Text = "Server Transfer",
            .ClientSize = New Size(360, 80),
            .StartPosition = FormStartPosition.CenterScreen,
            .FormBorderStyle = FormBorderStyle.FixedDialog,
            .ControlBox = False,
            .TopMost = True
        }
        progress.Controls.Add(New Label() With {
            .Text = "Moving the server... Please do not close the system.",
            .Dock = DockStyle.Fill,
            .TextAlign = ContentAlignment.MiddleCenter
        })
        progress.Show()

        Dim errMsg As String = Await Task.Run(Function() PrepareTransfer(rootPwd, req.Id))
        Dim done As Boolean = False

        If errMsg = "" Then
            Dim deadline As DateTime = DateTime.Now.AddMinutes(15)
            Do While DateTime.Now < deadline
                Await Task.Delay(3000)
                Dim state As String = Await Task.Run(Function() ReadRootStatus(rootPwd, db, req.Id))
                If state.StartsWith("DONE|") Then
                    done = True
                    Exit Do
                End If
                If state.StartsWith("FAILED|") Then
                    errMsg = state.Substring(7)
                    Exit Do
                End If
            Loop

            If Not done AndAlso errMsg = "" Then

                done = Not Await Task.Run(Function() ExpireRequest(rootPwd, db, req.Id))
                If Not done Then errMsg = "The new computer did not finish in time."
            End If
        End If

        If done Then
            Try
                File.Delete(GetDataFilePath(SERVER_FILE))
                My.Settings.Server = req.ClientIp
                My.Settings.Save()
                GlobalVarsModule.RefreshConnectionString()

                Await Task.Run(Sub() RetireOldServer(rootPwd, db, req.Id))
                LogChange($"Server moved to {req.ClientName} ({req.ClientIp}). This computer is now a client.")
            Catch ex As Exception
                LogChange("Cleanup after transfer failed: " & ex.Message)
            End Try

            progress.Close()
            ShowTopMessage($"The server is now {req.ClientName} ({req.ClientIp})." & vbCrLf &
                           "This computer is now a client. The system will restart.",
                           "Transfer Complete", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Application.Restart()
        Else
            Dim restoreError As String = Await Task.Run(Function() RestoreAccess(rootPwd))
            progress.Close()
            Dim note As String = If(restoreError = "", "This computer is still the server.",
                                    "Click SET UP THIS COMPUTER AS SERVER again to restore access. " & restoreError)
            ShowTopMessage(errMsg & vbCrLf & vbCrLf & note, "Transfer Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End If
    End Function

    Private Sub ReadAccount(con As MySqlConnection, ByRef user As String, ByRef db As String)
        user = ScalarText(con, $"SELECT username FROM `{PAIR_DB}`.app_account WHERE id = 1")
        db = ScalarText(con, $"SELECT db_name FROM `{PAIR_DB}`.app_account WHERE id = 1")
        If user = "" OrElse Not Regex.IsMatch(db, "^[A-Za-z0-9_]+$") Then
            Throw New Exception("The server account was not found. Set up the server again.")
        End If
    End Sub

    Private Function PrepareTransfer(rootPwd As String, id As Integer) As String
        Dim dumpFile As String = Path.Combine(GetDataFolder(), "outgoing-database.sql")

        Try
            Using con As MySqlConnection = OpenRoot(rootPwd)
                Dim appUser As String = ""
                Dim db As String = ""
                ReadAccount(con, appUser, db)
                EnsureTransferTables(con, db)

                If ExecSql(con, $"UPDATE `{db}`.{REQUEST_TABLE} SET status = 'PREPARING' WHERE id = @p0 AND status = 'PENDING'", id) <> 1 Then
                    Return "The request was cancelled by the other computer."
                End If


                For Each h As String In GetUserHosts(con, appUser)
                    Dim acct As String = $"'{EscapeSql(appUser)}'@'{EscapeSql(h)}'"
                    ExecSql(con, $"GRANT SELECT, INSERT, UPDATE ON `{db}`.{REQUEST_TABLE} TO {acct}")
                    ExecSql(con, $"REVOKE ALL PRIVILEGES ON `{db}`.* FROM {acct}")
                    ExecSql(con, $"GRANT SELECT ON `{db}`.* TO {acct}")
                Next
                ExecSql(con, "FLUSH PRIVILEGES")

                Dim sessions As New List(Of Long)
                Using cmd As New MySqlCommand("SELECT ID FROM information_schema.PROCESSLIST WHERE USER = @u", con)
                    cmd.Parameters.AddWithValue("@u", appUser)
                    Using r As MySqlDataReader = cmd.ExecuteReader()
                        While r.Read()
                            sessions.Add(Convert.ToInt64(r.GetValue(0)))
                        End While
                    End Using
                End Using
                For Each s As Long In sessions
                    Try
                        ExecSql(con, "KILL " & s.ToString())
                    Catch
                    End Try
                Next

                DumpDatabase(con, rootPwd, db, dumpFile)

                ExecSql(con, $"DELETE FROM `{db}`.{CHUNK_TABLE}")

                Dim count As Integer = 0
                Dim buffer(CHUNK_SIZE - 1) As Byte
                Using fs As New FileStream(dumpFile, FileMode.Open, FileAccess.Read)
                    Do
                        Dim size As Integer = fs.Read(buffer, 0, CHUNK_SIZE)
                        If size = 0 Then Exit Do
                        Dim part(size - 1) As Byte
                        Array.Copy(buffer, part, size)
                        ExecSql(con, $"INSERT INTO `{db}`.{CHUNK_TABLE} (transfer_id, seq, data) VALUES (@p0, @p1, @p2)", id, count, part)
                        count += 1
                    Loop
                End Using

                ExecSql(con, $"UPDATE `{db}`.{REQUEST_TABLE} SET status = 'READY', chunk_count = @p0, file_hash = @p1 WHERE id = @p2",
                        count, FileHash(dumpFile), id)
            End Using

            Return ""
        Catch ex As Exception
            Debug.WriteLine("Prepare error: " & ex.Message)
            MarkFailed(rootPwd, id, ex.Message)
            Return ex.Message
        Finally
            Try
                If File.Exists(dumpFile) Then File.Delete(dumpFile)
            Catch
            End Try
        End Try
    End Function

    Private Sub MarkFailed(rootPwd As String, id As Integer, reason As String)
        Try
            Using con As MySqlConnection = OpenRoot(rootPwd)
                Dim appUser As String = ""
                Dim db As String = ""
                ReadAccount(con, appUser, db)
                Dim shortMsg As String = If(reason.Length > 400, reason.Substring(0, 400), reason)
                ExecSql(con, $"UPDATE `{db}`.{REQUEST_TABLE} SET status = 'FAILED', message = @p0 WHERE id = @p1", shortMsg, id)
            End Using
        Catch ex As Exception
            Debug.WriteLine("Mark failed error: " & ex.Message)
        End Try
    End Sub

    Private Function ReadRootStatus(rootPwd As String, db As String, id As Integer) As String
        Try
            Using con As MySqlConnection = OpenRoot(rootPwd)
                Return ScalarText(con, $"SELECT CONCAT(status, '|', message) FROM `{db}`.{REQUEST_TABLE} WHERE id = @p0", id)
            End Using
        Catch ex As Exception
            Debug.WriteLine("Status error: " & ex.Message)
            Return ""
        End Try
    End Function

    Private Function ExpireRequest(rootPwd As String, db As String, id As Integer) As Boolean
        Try
            Using con As MySqlConnection = OpenRoot(rootPwd)
                Return ExecSql(con, $"UPDATE `{db}`.{REQUEST_TABLE} SET status = 'FAILED', message = 'Timed out' WHERE id = @p0 AND status = 'READY'", id) = 1
            End Using
        Catch ex As Exception
            Debug.WriteLine("Expire error: " & ex.Message)
            Return True
        End Try
    End Function

    Private Function RestoreAccess(rootPwd As String) As String
        Try
            Using con As MySqlConnection = OpenRoot(rootPwd)
                Dim appUser As String = ""
                Dim db As String = ""
                ReadAccount(con, appUser, db)
                For Each h As String In GetUserHosts(con, appUser)
                    ExecSql(con, $"GRANT ALL PRIVILEGES ON `{db}`.* TO '{EscapeSql(appUser)}'@'{EscapeSql(h)}'")
                Next
                ExecSql(con, "FLUSH PRIVILEGES")
                ExecSql(con, $"DELETE FROM `{db}`.{CHUNK_TABLE}")
            End Using
            Return ""
        Catch ex As Exception
            Return ex.Message
        End Try
    End Function


    Private Sub RetireOldServer(rootPwd As String, db As String, id As Integer)
        Using con As MySqlConnection = OpenRoot(rootPwd)
            Dim appUser As String = ""
            Dim dbName As String = ""
            ReadAccount(con, appUser, dbName)

            ExecSql(con, $"DELETE FROM `{db}`.{CHUNK_TABLE} WHERE transfer_id = @p0", id)

            For Each u As String In New String() {appUser, PAIR_USER}
                For Each h As String In GetUserHosts(con, u)
                    ExecSql(con, $"DROP USER '{EscapeSql(u)}'@'{EscapeSql(h)}'")
                Next
            Next
            ExecSql(con, "FLUSH PRIVILEGES")
        End Using
    End Sub

End Module