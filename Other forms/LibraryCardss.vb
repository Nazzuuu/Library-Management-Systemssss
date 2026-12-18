Imports AForge.Video
Imports AForge.Video.DirectShow
Imports System.Threading.Tasks
Imports System.Collections.Generic
Imports System.Linq

Public Class LibraryCardss


    Private Class DeviceInfo
        Public Property Name As String
        Public Property MonikerString As String
    End Class

    Private Sub Guna2Panel2_Paint(sender As Object, e As PaintEventArgs) Handles Guna2Panel2.Paint

    End Sub

    Private Async Sub btnstart_Click(sender As Object, e As EventArgs) Handles btnstart.Click

        userRequestedStart = True
        Try

            Try
                btnstart.Enabled = False
            Catch
            End Try

            videoDevices = Await GetVideoDevicesAsync()

            If Me.IsDisposed OrElse Me.Disposing Then Return

            If videoDevices Is Nothing OrElse videoDevices.Count = 0 Then
                userRequestedStart = False

                Try
                    btnstart.Enabled = False
                Catch
                End Try
                MessageBox.Show("No webcam detected. Please connect a webcam before starting.", "Camera Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            StartCamera()
        Catch ex As Exception
            userRequestedStart = False
            MessageBox.Show("Error while attempting to start camera: " & ex.Message, "Camera Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Try
                btnstart.Enabled = True
            Catch
            End Try
        End Try
    End Sub

    Private Sub btncapture_Click(sender As Object, e As EventArgs) Handles btncapture.Click

        Try
            If Not lbllink.Visible OrElse String.IsNullOrWhiteSpace(lblname.Text) OrElse lblname.Text = ".." Then
                MessageBox.Show("Please select a borrower first before capturing.", "Select Borrower", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
        Catch
        End Try

        CapturePhoto()
    End Sub

    Private Sub btnretake_Click(sender As Object, e As EventArgs) Handles btnretake.Click
        RetakePhoto()
    End Sub

    Private Sub btnselect_Click(sender As Object, e As EventArgs) Handles btnselect.Click
        OpenChooseBorrower()
    End Sub

    Private Sub lbllink_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles lbllink.LinkClicked
        If PictureBox2.Image IsNot Nothing Then
            Try
                Dim borrowerType As String = "Student"

                Dim identifier As String = ".."
                Try
                    identifier = If(Not String.IsNullOrWhiteSpace(lblrn.Text) AndAlso lblrn.Text <> "..", lblrn.Text, If(Not String.IsNullOrWhiteSpace(selectedEmployeeNo) AndAlso selectedEmployeeNo <> "..", selectedEmployeeNo, ".."))
                Catch
                End Try

                Dim librarianName As String = GlobalVarsModule.GlobalFullname

                Dim frm As New LibraryCardPreview()
                frm.AutoCloseAfterPrint = True
                Try
                    Dim grade As String = If(String.IsNullOrWhiteSpace(lblgrade.Text) OrElse lblgrade.Text = "..", "N/A", lblgrade.Text.Trim())
                    Dim section As String = If(String.IsNullOrWhiteSpace(lblsection.Text) OrElse lblsection.Text = "..", "N/A", lblsection.Text.Trim())
                    Dim strand As String = If(String.IsNullOrWhiteSpace(lblstrand.Text) OrElse lblstrand.Text = "..", "N/A", lblstrand.Text.Trim())

                    frm.LoadPreview(borrowerType, PictureBox2.Image, lblname.Text, identifier, lbldepartment.Text, librarianName, grade, section, strand)


                    Try
                        Me.Hide()
                    Catch
                    End Try

                    AddHandler frm.FormClosed, Sub(s As Object, ev As FormClosedEventArgs)
                                                   Try
                                                       Me.Show()
                                                   Catch
                                                   End Try

                                                   Try

                                                       If Not isCameraRunning Then
                                                           Try
                                                               If knownDeviceCount > 0 Then
                                                                   userRequestedStart = True
                                                                   StartCamera()
                                                               End If
                                                           Catch
                                                           End Try
                                                       End If


                                                       Try
                                                           btnstart.Enabled = Not isCameraRunning
                                                           btncapture.Enabled = IsCameraHealthy() AndAlso (PictureBox2.Image Is Nothing)
                                                           btnretake.Enabled = (PictureBox2.Image IsNot Nothing)
                                                           btnselect.Enabled = True
                                                           lbllink.Enabled = True
                                                       Catch
                                                       End Try
                                                   Catch
                                                   End Try
                                               End Sub

                    frm.Show()


                    Dim dr As DialogResult = PreviewOptionsForm.ShowForOwner(frm, "Print card or Close preview?")

                    If dr = DialogResult.Yes Then
                        Try
                            frm.PrintPreviewImage()
                        Catch ex As Exception
                            MessageBox.Show("Print failed: " & ex.Message, "Print Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        End Try
                    Else
                        Try
                            frm.Close()
                        Catch
                        End Try
                    End If

                Catch ex As Exception
                    Try
                        frm.Dispose()
                    Catch
                    End Try
                    MessageBox.Show("Unable to open preview: " & ex.Message, "Preview Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try

            Catch ex As Exception
                MessageBox.Show("Unable to open preview: " & ex.Message, "Preview Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End If
    End Sub



    Private videoDevices As List(Of DeviceInfo) = Nothing
    Private videoSource As VideoCaptureDevice = Nothing

    Private isCameraRunning As Boolean = False

    Private watcherTimer As Timer = Nothing
    Private knownDeviceCount As Integer = -1

    Private userRequestedStart As Boolean = False

    Private noDeviceForm As Form = Nothing
    Private suppressNoDeviceForm As Boolean = False
    Private selectedEmployeeNo As String = ".."

    Private isStarting As Boolean = False
    Private isChecking As Boolean = False
    Private frameBusy As Integer = 0
    Private lastFrameTick As Long = 0
    Private frameReceivedSinceStart As Boolean = False
    Private pendingStop As Task = Nothing
    Private warningPending As Boolean = False
    Private startToken As Integer = 0
    Private lastEnumTick As Long = 0

    Private Const FIRST_FRAME_TIMEOUT_MS As Long = 6000
    Private Const NO_FRAME_TIMEOUT_MS As Long = 2500
    Private Const WARNING_NO_FRAME_MS As Long = 800


    Private Async Function GetVideoDevicesAsync() As Task(Of List(Of DeviceInfo))

        Dim tcs As New TaskCompletionSource(Of List(Of DeviceInfo))()

        Dim t As New System.Threading.Thread(
            Sub()
                Dim result As New List(Of DeviceInfo)()
                Try
                    Dim col As New FilterInfoCollection(FilterCategory.VideoInputDevice)
                    For Each fi As FilterInfo In col
                        result.Add(New DeviceInfo With {.Name = fi.Name, .MonikerString = fi.MonikerString})
                    Next
                Catch ex As Exception
                    Debug.WriteLine("Device enumeration failed: " & ex.Message)
                End Try
                tcs.TrySetResult(result)
            End Sub)

        t.SetApartmentState(System.Threading.ApartmentState.STA)
        t.IsBackground = True
        t.Start()

        Dim winner As Task = Await Task.WhenAny(tcs.Task, Task.Delay(3000))

        If Object.ReferenceEquals(winner, tcs.Task) Then
            Return tcs.Task.Result
        End If

        Debug.WriteLine("Device enumeration timed out.")

        Return New List(Of DeviceInfo)()

    End Function

    Private Sub ReleaseVideoSource()

        Dim src As VideoCaptureDevice = videoSource
        videoSource = Nothing

        If src Is Nothing Then Return

        Try
            RemoveHandler src.NewFrame, AddressOf Video_NewFrame
            RemoveHandler src.VideoSourceError, AddressOf VideoSource_Error
            RemoveHandler src.PlayingFinished, AddressOf Video_PlayingFinished
        Catch
        End Try

        pendingStop = Task.Run(
            Sub()
                Try
                    src.SignalToStop()

                    Dim sw As Stopwatch = Stopwatch.StartNew()

                    While src.IsRunning AndAlso sw.ElapsedMilliseconds < 1500
                        System.Threading.Thread.Sleep(50)
                    End While
                Catch
                End Try
            End Sub)

    End Sub

    Private Sub SetCameraControlsEnabled(enabled As Boolean)
        Try

            btnselect.Enabled = enabled

            btnstart.Enabled = enabled AndAlso Not isCameraRunning
            btncapture.Enabled = enabled AndAlso isCameraRunning
            btnretake.Enabled = enabled AndAlso (PictureBox2.Image IsNot Nothing)
            lbllink.Enabled = enabled
        Catch
        End Try
    End Sub

    Private Function IsCameraHealthy() As Boolean
        Return isCameraRunning AndAlso
               frameReceivedSinceStart AndAlso
               (Environment.TickCount64 - lastFrameTick) < WARNING_NO_FRAME_MS
    End Function


    Private Sub ClearPreview()
        Try
            If PictureBox1.Image IsNot Nothing Then
                Dim oldImage As Image = PictureBox1.Image
                PictureBox1.Image = Nothing
                oldImage.Dispose()
            End If
        Catch
        End Try
    End Sub

    Private Sub SetNoCameraState()
        Try
            isCameraRunning = False
            frameReceivedSinceStart = False

            ClearPreview()
            SetCameraControlsEnabled(False)

            ShowNoDeviceForm()
        Catch ex As Exception
            Debug.WriteLine("SetNoCameraState error: " & ex.Message)
        End Try
    End Sub


    Private Sub SetCameraReadyState()
        Try
            If Me.IsDisposed OrElse Me.Disposing Then Return

            CloseNoDeviceForm()

            btnselect.Enabled = True
            btnstart.Enabled = False
            btncapture.Enabled = (PictureBox2.Image Is Nothing)
            btnretake.Enabled = (PictureBox2.Image IsNot Nothing)
            lbllink.Enabled = True
        Catch ex As Exception
            Debug.WriteLine("SetCameraReadyState error: " & ex.Message)
        End Try
    End Sub

    ' Ginagamit kapag nawala / hindi nadetect ang camera
    Private Sub HandleCameraLost()
        Try
            StopCamera()
        Catch
        End Try

        SetNoCameraState()
    End Sub



    Private Async Sub StartCamera()

        If isStarting Then Return

        isStarting = True

        Try

            If videoSource IsNot Nothing AndAlso videoSource.IsRunning Then
                isCameraRunning = True
                Return
            End If

            If videoDevices Is Nothing OrElse
               Environment.TickCount64 - lastEnumTick > 1000 Then

                videoDevices = Await GetVideoDevicesAsync()
                lastEnumTick = Environment.TickCount64

            End If

            If Me.IsDisposed OrElse Me.Disposing Then Return

            knownDeviceCount = If(videoDevices Is Nothing, 0, videoDevices.Count)

            If videoDevices Is Nothing OrElse videoDevices.Count = 0 Then
                SetNoCameraState()
                Return
            End If

            Dim stopping As Task = pendingStop

            If stopping IsNot Nothing Then
                Await Task.WhenAny(stopping, Task.Delay(1000))
            End If

            If Me.IsDisposed OrElse Me.Disposing Then Return

            ReleaseVideoSource()


            Dim idx As Integer = GetPreferredDeviceIndex()

            Dim src As New VideoCaptureDevice(videoDevices(idx).MonikerString)

            AddHandler src.NewFrame, AddressOf Video_NewFrame
            AddHandler src.VideoSourceError, AddressOf VideoSource_Error
            AddHandler src.PlayingFinished, AddressOf Video_PlayingFinished

            videoSource = src

            frameReceivedSinceStart = False
            System.Threading.Interlocked.Exchange(frameBusy, 0)
            lastFrameTick = Environment.TickCount64

            src.Start()

            isCameraRunning = True
            userRequestedStart = True

            ' Hindi pa i-eenable ang CAPTURE hanggang walang unang frame.
            ' Hindi rin isinasara ang warning dito; isasara ito sa SetCameraReadyState
            ' kapag may totoong frame nang dumating.

            ' Kung 1.5 segundo na at wala pa ring unang frame (hal. naka-unplug pero
            ' nakalista pa ang "ghost" device), ilabas na agad ang warning.
            startToken += 1

            Dim myToken As Integer = startToken
            Dim graceTimer As New Timer()

            graceTimer.Interval = 800

            AddHandler graceTimer.Tick,
                Sub(gs As Object, ge As EventArgs)

                    Try
                        graceTimer.Stop()
                        graceTimer.Dispose()

                        If Me.IsDisposed OrElse Me.Disposing Then Return

                        If myToken = startToken AndAlso
                           isCameraRunning AndAlso
                           Not frameReceivedSinceStart Then

                            ShowNoDeviceForm()

                        End If
                    Catch
                    End Try

                End Sub

            graceTimer.Start()

            Try
                btnstart.Enabled = False
                btncapture.Enabled = False
            Catch
            End Try

        Catch ex As Exception

            Debug.WriteLine("StartCamera failed: " & ex.Message)

            SetNoCameraState()

        Finally

            isStarting = False

        End Try

    End Sub


    Private Sub VideoSource_Error(sender As Object, e As AForge.Video.VideoSourceErrorEventArgs)

        Try

            userRequestedStart = True

            If Me.IsDisposed OrElse Me.Disposing OrElse Not Me.IsHandleCreated Then Return

            Me.BeginInvoke(New Action(
                Sub()

                    Try
                        HandleCameraLost()
                    Catch
                    End Try

                    Try
                        For Each f As Form In Application.OpenForms
                            If TypeOf f Is MainForm Then
                                Dim mf = DirectCast(f, MainForm)
                                Try
                                    mf.ProcessStripMenuItem.ShowDropDown()
                                    mf.ProcessStripMenuItem.ForeColor = Color.Gray
                                Catch
                                End Try
                                Exit For
                            End If
                        Next
                    Catch
                    End Try

                End Sub))

        Catch
        End Try

    End Sub

    Private Sub Video_PlayingFinished(
        sender As Object,
        reason As AForge.Video.ReasonToFinishPlaying)

        Try

            If Me.IsDisposed OrElse Me.Disposing OrElse Not Me.IsHandleCreated Then Return

            If reason = AForge.Video.ReasonToFinishPlaying.DeviceLost Then

                userRequestedStart = True

                Me.BeginInvoke(New Action(
                        Sub()

                            Try
                                HandleCameraLost()
                            Catch
                            End Try

                        End Sub))

            End If

        Catch
        End Try

    End Sub


    ' ============================================================
    '  WATCHER: tumatakbo habang bukas ang form.
    '  Sinisigurado nitong:
    '    - walang camera / walang frames  -> warning (paulit-ulit lalabas) + disabled buttons
    '    - may camera at may frames       -> walang warning + enabled ang CAPTURE
    ' ============================================================
    Private Async Sub WatcherTimer_Tick(sender As Object, e As EventArgs)

        If isChecking OrElse isStarting Then Return

        isChecking = True

        Try

            Dim devs As List(Of DeviceInfo) =
                Await GetVideoDevicesAsync()

            If Me.IsDisposed OrElse Me.Disposing Then Return

            ' Kung pumalya ang enumeration, ituring na walang device
            Dim count As Integer = If(devs Is Nothing, 0, devs.Count)

            knownDeviceCount = count

            If devs IsNot Nothing Then
                videoDevices = devs
                lastEnumTick = Environment.TickCount64
            End If

            ' ---------- WALANG DEVICE ----------
            If count = 0 Then

                If isCameraRunning OrElse videoSource IsNot Nothing Then
                    StopCamera()
                End If

                SetNoCameraState()

                Return

            End If

            ' ---------- MAY DEVICE ----------
            If isCameraRunning Then

                Dim sinceLastFrame As Long = Environment.TickCount64 - lastFrameTick

                If frameReceivedSinceStart Then

                    If sinceLastFrame > NO_FRAME_TIMEOUT_MS Then
                        ' Huminto ang frames -> naka-unplug (kahit nakalista pa ang "ghost" device)
                        StopCamera()
                        SetNoCameraState()
                    ElseIf sinceLastFrame > WARNING_NO_FRAME_MS Then
                        ' Wala nang dumadating na frame -> warning agad + disabled ang CAPTURE
                        Try
                            btncapture.Enabled = False
                        Catch
                        End Try
                        ShowNoDeviceForm()
                    Else
                        SetCameraReadyState()
                    End If

                Else

                    ' Nag-start na pero wala pang unang frame
                    If sinceLastFrame > WARNING_NO_FRAME_MS Then
                        ShowNoDeviceForm()
                    End If

                    If sinceLastFrame > FIRST_FRAME_TIMEOUT_MS Then
                        StopCamera()
                        SetNoCameraState()
                    End If

                End If

            Else

                ' Hindi tumatakbo ang camera -> warning + disabled buttons,
                ' tapos subukang i-start ulit (awtomatiko kapag may device na)
                SetNoCameraState()

                If userRequestedStart Then
                    StartCamera()
                End If

            End If

        Catch ex As Exception
            Debug.WriteLine("WatcherTimer_Tick error: " & ex.Message)
        Finally

            isChecking = False

        End Try

    End Sub




    Private Sub ShowNoDeviceForm()

        Try

            If Me.IsDisposed OrElse Me.Disposing Then Return

            If Me.InvokeRequired Then
                Me.BeginInvoke(New Action(AddressOf ShowNoDeviceForm))
                Return
            End If

            ' Kung hindi pa visible ang form (hal. nasa Load pa o naka-Hide), ang watcher na ang bahalang magpakita mamaya
            If Not Me.IsHandleCreated OrElse Not Me.Visible Then
                warningPending = True
                Return
            End If

            If noDeviceForm IsNot Nothing AndAlso
               Not noDeviceForm.IsDisposed Then

                Return

            End If


            suppressNoDeviceForm = False

            warningPending = False

            Dim ownerForm As Form = Me.FindForm()

            Dim newForm As New Form()

            With newForm

                .FormBorderStyle = FormBorderStyle.FixedDialog

                .ControlBox = False

                .MinimizeBox = False
                .MaximizeBox = False

                .ShowInTaskbar = False

                .Size = New Size(420, 150)

                .Text = "Camera Disconnected"

                ' I-center sa ibabaw ng Library Card form
                .StartPosition = FormStartPosition.Manual

                Dim area As Rectangle

                If ownerForm IsNot Nothing Then
                    area = ownerForm.Bounds
                Else
                    area = Screen.PrimaryScreen.WorkingArea
                End If

                .Location = New Point(
                    area.Left + (area.Width - .Width) \ 2,
                    area.Top + (area.Height - .Height) \ 2)

            End With


            Dim lbl As New Label()

            With lbl

                .Dock = DockStyle.Fill

                .TextAlign = ContentAlignment.MiddleCenter

                .Font = New Font(
                    "Segoe UI",
                    9,
                    FontStyle.Regular)

                .Text =
                    "Camera disconnected or not detected." &
                    vbCrLf &
                    vbCrLf &
                    "Please plug in a webcam." &
                    vbCrLf &
                    "The camera will start automatically when available."

            End With


            newForm.Controls.Add(lbl)

            ' Hindi pwedeng isara (Alt+F4 etc.) hangga't walang gumaganang camera
            AddHandler newForm.FormClosing,
                Sub(s As Object, ev As FormClosingEventArgs)

                    Try
                        If ev.CloseReason = CloseReason.UserClosing AndAlso
                           Not suppressNoDeviceForm AndAlso
                           Not IsCameraHealthy() Then

                            ev.Cancel = True

                        End If
                    Catch
                    End Try

                End Sub

            AddHandler newForm.FormClosed,
                Sub(s As Object, ev As FormClosedEventArgs)

                    Try

                        If Object.ReferenceEquals(noDeviceForm, s) Then
                            noDeviceForm = Nothing
                        End If

                        If suppressNoDeviceForm Then Return

                        ' Kapag nawala ang form pero wala pa ring camera, ilabas ulit agad
                        Dim reshowTimer As New Timer()

                        reshowTimer.Interval = 100

                        AddHandler reshowTimer.Tick,
                            Sub(ts As Object, te As EventArgs)

                                Try
                                    reshowTimer.Stop()
                                    reshowTimer.Dispose()

                                    If Not Me.IsDisposed AndAlso
                                       Not Me.Disposing AndAlso
                                       Not suppressNoDeviceForm AndAlso
                                       Not IsCameraHealthy() Then

                                        ShowNoDeviceForm()

                                    End If
                                Catch
                                End Try

                            End Sub

                        reshowTimer.Start()

                    Catch
                    End Try

                End Sub

            noDeviceForm = newForm

            If ownerForm IsNot Nothing AndAlso ownerForm.Visible Then
                newForm.Show(ownerForm)
            Else
                newForm.Show()
            End If

        Catch ex As Exception
            Debug.WriteLine("ShowNoDeviceForm error: " & ex.Message)
        End Try

    End Sub


    Private Sub CloseNoDeviceForm()

        Try

            warningPending = False

            If noDeviceForm Is Nothing Then Return

            If noDeviceForm.IsDisposed Then

                noDeviceForm = Nothing
                Return

            End If


            suppressNoDeviceForm = True

            If noDeviceForm.InvokeRequired Then

                noDeviceForm.Invoke(
                    New Action(
                        Sub()

                            Try
                                noDeviceForm.Close()
                            Catch
                            End Try

                        End Sub))

            Else

                noDeviceForm.Close()

            End If


            noDeviceForm = Nothing

        Catch
        End Try

    End Sub


    Private Function GetPreferredDeviceIndex() As Integer

        If videoDevices Is Nothing OrElse
           videoDevices.Count = 0 Then

            Return 0

        End If


        Dim keywords As String() = {
            "USB",
            "EXTERNAL",
            "LOGITECH",
            "HD",
            "WEBCAM",
            "HIKVISION",
            "VID",
            "UVC"
        }


        For i As Integer = 0 To videoDevices.Count - 1

            Dim name As String =
                videoDevices(i).Name.ToUpperInvariant()


            For Each k As String In keywords

                If name.Contains(k.ToUpperInvariant()) Then

                    Return i

                End If

            Next

        Next

        If videoDevices.Count > 1 Then

            Return videoDevices.Count - 1

        End If


        Return 0

    End Function



    Private Sub StopCamera()

        Try

            ReleaseVideoSource()

        Catch

        Finally

            isCameraRunning = False

            btnstart.Enabled = True
            btncapture.Enabled = False

            btnretake.Enabled =
                (PictureBox2.Image IsNot Nothing)

        End Try

    End Sub


    Private Sub Video_NewFrame(
        sender As Object,
        eventArgs As NewFrameEventArgs)

        Try

            lastFrameTick = Environment.TickCount64


            If Not frameReceivedSinceStart Then

                frameReceivedSinceStart = True

                Try
                    If Not Me.IsDisposed AndAlso Not Me.Disposing AndAlso Me.IsHandleCreated Then
                        Me.BeginInvoke(New Action(AddressOf SetCameraReadyState))
                    End If
                Catch
                End Try

            End If

            If PictureBox1.IsDisposed Then
                Return
            End If


            If System.Threading.Interlocked.CompareExchange(frameBusy, 1, 0) <> 0 Then
                Return
            End If

            Try

                Dim frame As Bitmap =
                    CType(eventArgs.Frame.Clone(), Bitmap)


                If PictureBox1.InvokeRequired Then

                    PictureBox1.BeginInvoke(
                        New Action(
                            Sub()

                                Try

                                    If PictureBox1.Image IsNot Nothing Then

                                        Dim oldImage As Image =
                                            PictureBox1.Image

                                        PictureBox1.Image = Nothing

                                        oldImage.Dispose()

                                    End If


                                    PictureBox1.Image = frame

                                Catch

                                    frame.Dispose()

                                Finally

                                    System.Threading.Interlocked.Exchange(frameBusy, 0)

                                End Try

                            End Sub))

                Else

                    Try

                        If PictureBox1.Image IsNot Nothing Then

                            Dim oldImage As Image =
                                PictureBox1.Image

                            PictureBox1.Image = Nothing

                            oldImage.Dispose()

                        End If


                        PictureBox1.Image = frame

                    Finally

                        System.Threading.Interlocked.Exchange(frameBusy, 0)

                    End Try

                End If

            Catch

                System.Threading.Interlocked.Exchange(frameBusy, 0)

            End Try

        Catch
        End Try

    End Sub


    Private Sub CapturePhoto()

        Try

            If PictureBox1.Image Is Nothing Then

                MessageBox.Show(
                    "No live image to capture.",
                    "Capture",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning)

                Return

            End If


            Dim bmp As New Bitmap(PictureBox1.Image)

            If PictureBox2.Image IsNot Nothing Then

                Dim oldImage As Image =
                    PictureBox2.Image

                PictureBox2.Image = Nothing

                oldImage.Dispose()

            End If

            PictureBox2.Image = bmp


            Try
                btncapture.Enabled = False
            Catch
            End Try


            Try
                btnretake.Enabled = True
            Catch
            End Try

        Catch ex As Exception

            MessageBox.Show(
                "Error capturing photo: " & ex.Message,
                "Capture Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

        End Try

    End Sub



    Private Sub RetakePhoto()

        Try

            If PictureBox2.Image IsNot Nothing Then

                Dim oldImage As Image =
                    PictureBox2.Image

                PictureBox2.Image = Nothing

                oldImage.Dispose()

            End If

            If Not isCameraRunning Then

                If knownDeviceCount > 0 Then

                    userRequestedStart = True
                    StartCamera()

                End If

            End If


            ' I-enable lang ang CAPTURE kung may gumaganang camera talaga
            If IsCameraHealthy() Then

                SetCameraReadyState()

            Else

                Try
                    btncapture.Enabled = False
                    btnretake.Enabled = False
                Catch
                End Try

            End If

        Catch ex As Exception

            MessageBox.Show(
                "Error preparing camera: " & ex.Message,
                "Retake Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

        End Try

    End Sub



    Private Sub OpenChooseBorrower()


        Dim borrowerType As String = "Student"

        Using frm As New ChooseBrwr()
            frm.LoadBorrowers(borrowerType)

            If frm.ShowDialog() = DialogResult.OK Then
                lbllink.Visible = True

                lblrn.Text = If(String.IsNullOrWhiteSpace(frm.SelectedLRN), "..", frm.SelectedLRN)

                selectedEmployeeNo = If(String.IsNullOrWhiteSpace(frm.SelectedEmployeeNo), "..", frm.SelectedEmployeeNo)
                lbldepartment.Text = If(String.IsNullOrWhiteSpace(frm.SelectedDepartment), "..", frm.SelectedDepartment)
                lblgrade.Text = If(String.IsNullOrWhiteSpace(frm.SelectedGrade), "N/A", frm.SelectedGrade.Trim())
                lblsection.Text = If(String.IsNullOrWhiteSpace(frm.SelectedSection), "N/A", frm.SelectedSection.Trim())
                lblstrand.Text = If(String.IsNullOrWhiteSpace(frm.SelectedStrand), "N/A", frm.SelectedStrand.Trim())

                Dim fullname As String = String.Join(" ", New String() {frm.SelectedFirstName, frm.SelectedMiddleInitial, frm.SelectedLastName}.Where(Function(s) Not String.IsNullOrWhiteSpace(s))).Trim()
                If String.IsNullOrWhiteSpace(fullname) Then fullname = ".."
                lblname.Text = fullname


                lblgrades.Visible = True
                lblgrade.Visible = True
                lblsection.Visible = True
                lblstrand.Visible = True
                Label3.Visible = True
                Label4.Visible = True
            End If
        End Using

    End Sub




    Private Sub LibraryCardss_Load(
        sender As Object,
        e As EventArgs) Handles MyBase.Load


        btnselect.Enabled = True

        lbllink.Visible = False



        btncapture.Enabled = False
        btnretake.Enabled = False


        PictureBox1.SizeMode = PictureBoxSizeMode.StretchImage
        PictureBox2.SizeMode = PictureBoxSizeMode.StretchImage



        If watcherTimer Is Nothing Then

            watcherTimer = New Timer()

            watcherTimer.Interval = 300

            AddHandler watcherTimer.Tick,
                AddressOf WatcherTimer_Tick

            watcherTimer.Start()

        End If


        userRequestedStart = True


        Try


            StartCamera()

        Catch

            ShowNoDeviceForm()

        End Try

    End Sub


    Private Sub LibraryCardss_Shown(
        sender As Object,
        e As EventArgs) Handles MyBase.Shown

        Try

            ShowWarningIfNeeded()

            If Not IsCameraHealthy() AndAlso
               (noDeviceForm Is Nothing OrElse noDeviceForm.IsDisposed) Then

                If knownDeviceCount = 0 Then
                    SetNoCameraState()
                ElseIf Not isCameraRunning Then
                    StartCamera()
                End If

            End If

        Catch
        End Try

    End Sub


    Private Sub LibraryCardss_VisibleChanged(
        sender As Object,
        e As EventArgs) Handles MyBase.VisibleChanged

        ShowWarningIfNeeded()

    End Sub


    Private Sub ShowWarningIfNeeded()

        Try

            If Me.IsDisposed OrElse Me.Disposing Then Return

            If Not Me.IsHandleCreated OrElse Not Me.Visible Then Return

            If warningPending AndAlso Not IsCameraHealthy() Then
                ShowNoDeviceForm()
            End If

        Catch
        End Try

    End Sub


    Private Sub App_ThreadException(
        sender As Object,
        e As Threading.ThreadExceptionEventArgs)

        Try

            userRequestedStart = True

            StopCamera()

            ShowNoDeviceForm()

        Catch
        End Try

    End Sub


    Private Sub AppDomain_UnhandledException(
        sender As Object,
        e As UnhandledExceptionEventArgs)

        Try

            userRequestedStart = True

            StopCamera()

            If Not Me.IsDisposed AndAlso
               Not Me.Disposing Then

                Me.BeginInvoke(
                    New Action(
                        Sub()

                            Try

                                ShowNoDeviceForm()

                            Catch
                            End Try

                        End Sub))

            End If

        Catch
        End Try

    End Sub




    Private Sub LibraryCardss_FormClosing(
        sender As Object,
        e As FormClosingEventArgs) Handles MyBase.FormClosing

        Try

            If watcherTimer IsNot Nothing Then

                watcherTimer.Stop()

                watcherTimer.Dispose()

                watcherTimer = Nothing

            End If


            suppressNoDeviceForm = True

            CloseNoDeviceForm()


            If videoSource IsNot Nothing Then

                StopCamera()

            End If


        Catch
        End Try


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
    End Sub

    Private Sub lblreprint_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles lblreprint.LinkClicked
        reprintlibrarycard.ShowDialog()
    End Sub

End Class