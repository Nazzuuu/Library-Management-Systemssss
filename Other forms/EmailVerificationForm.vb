Imports System.Drawing
Imports System.Windows.Forms

Public Class EmailVerificationForm
    Inherits Form


    Private Const CODE_LIFETIME_SECONDS As Integer = 60
    Private Const MAX_ATTEMPTS As Integer = 5

    Private ReadOnly _email As String
    Private ReadOnly _resend As Func(Of String)
    Private _otp As String
    Private _remaining As Integer
    Private _attempts As Integer

    Private ReadOnly pnlHeader As New Panel()
    Private ReadOnly lblHeader As New Label()
    Private ReadOnly lblMessage As New Label()
    Private ReadOnly txtCode As New TextBox()
    Private ReadOnly lblTimer As New Label()
    Private ReadOnly lblError As New Label()
    Private ReadOnly btnVerify As New Button()
    Private ReadOnly btnResend As New Button()
    Private ReadOnly btnCancel As New Button()
    Private WithEvents tmrCountdown As New Timer() With {.Interval = 1000}

    Private ReadOnly pinkColor As Color = Color.FromArgb(207, 58, 109)

    Public Shared Function Verify(owner As IWin32Window, email As String, otp As String, resend As Func(Of String)) As Boolean
        Using f As New EmailVerificationForm(email, otp, resend)
            Return f.ShowDialog(owner) = DialogResult.OK
        End Using
    End Function

    Public Sub New(email As String, otp As String, resend As Func(Of String))
        _email = email
        _otp = otp
        _resend = resend

        BuildUI()
        StartCountdown()
    End Sub

    Private Sub BuildUI()
        Me.Text = "Email Verification"
        Me.FormBorderStyle = FormBorderStyle.FixedDialog
        Me.StartPosition = FormStartPosition.CenterParent
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.ShowInTaskbar = False
        Me.ClientSize = New Size(420, 290)
        Me.BackColor = Color.White
        Me.Font = New Font("Segoe UI", 9.5F)

        pnlHeader.Dock = DockStyle.Top
        pnlHeader.Height = 50
        pnlHeader.BackColor = pinkColor

        lblHeader.Text = "Email Verification"
        lblHeader.ForeColor = Color.White
        lblHeader.Font = New Font("Segoe UI", 13.0F, FontStyle.Bold)
        lblHeader.Dock = DockStyle.Fill
        lblHeader.TextAlign = ContentAlignment.MiddleCenter
        pnlHeader.Controls.Add(lblHeader)

        lblMessage.Text = "A verification code has been sent to " & _email & "." & vbCrLf &
                          "Please enter the 6-digit code below:"
        lblMessage.AutoSize = False
        lblMessage.Location = New Point(20, 62)
        lblMessage.Size = New Size(380, 48)

        txtCode.Font = New Font("Segoe UI", 16.0F, FontStyle.Bold)
        txtCode.TextAlign = HorizontalAlignment.Center
        txtCode.MaxLength = 6
        txtCode.Location = New Point(20, 116)
        txtCode.Size = New Size(380, 38)
        txtCode.ContextMenuStrip = New ContextMenuStrip()
        AddHandler txtCode.KeyPress, AddressOf txtCode_KeyPress
        AddHandler txtCode.KeyDown, AddressOf txtCode_KeyDown

        lblTimer.AutoSize = False
        lblTimer.Location = New Point(20, 164)
        lblTimer.Size = New Size(380, 22)
        lblTimer.TextAlign = ContentAlignment.MiddleCenter
        lblTimer.Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)

        lblError.AutoSize = False
        lblError.Location = New Point(20, 190)
        lblError.Size = New Size(380, 22)
        lblError.TextAlign = ContentAlignment.MiddleCenter
        lblError.ForeColor = Color.Red

        StyleButton(btnVerify, "VERIFY", New Point(20, 232), True)
        StyleButton(btnResend, "RESEND CODE", New Point(150, 232), False)
        StyleButton(btnCancel, "CANCEL", New Point(280, 232), False)
        btnCancel.DialogResult = DialogResult.Cancel

        AddHandler btnVerify.Click, AddressOf btnVerify_Click
        AddHandler btnResend.Click, AddressOf btnResend_Click

        Me.Controls.Add(lblMessage)
        Me.Controls.Add(txtCode)
        Me.Controls.Add(lblTimer)
        Me.Controls.Add(lblError)
        Me.Controls.Add(btnVerify)
        Me.Controls.Add(btnResend)
        Me.Controls.Add(btnCancel)
        Me.Controls.Add(pnlHeader)

        Me.AcceptButton = btnVerify
        Me.CancelButton = btnCancel
        Me.ActiveControl = txtCode
    End Sub

    Private Sub StyleButton(btn As Button, text As String, location As Point, filled As Boolean)
        btn.Text = text
        btn.Location = location
        btn.Size = New Size(120, 36)
        btn.FlatStyle = FlatStyle.Flat
        btn.Cursor = Cursors.Hand
        btn.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        btn.FlatAppearance.BorderColor = pinkColor
        btn.FlatAppearance.BorderSize = 1
        If filled Then
            btn.BackColor = pinkColor
            btn.ForeColor = Color.White
        Else
            btn.BackColor = Color.White
            btn.ForeColor = pinkColor
        End If
    End Sub

    Private Sub StartCountdown()
        _remaining = CODE_LIFETIME_SECONDS
        _attempts = 0

        txtCode.Clear()
        txtCode.Enabled = True
        btnVerify.Enabled = True
        btnResend.Enabled = False
        lblError.Text = ""

        UpdateTimerLabel()
        tmrCountdown.Start()
        txtCode.Focus()
    End Sub

    Private Sub UpdateTimerLabel()
        Dim mins As Integer = _remaining \ 60
        Dim secs As Integer = _remaining Mod 60
        lblTimer.ForeColor = If(_remaining <= 10, Color.Red, pinkColor)
        lblTimer.Text = "Code expires in " & mins.ToString("00") & ":" & secs.ToString("00")
    End Sub

    Private Sub LockForResend(timerText As String)
        tmrCountdown.Stop()
        lblTimer.ForeColor = Color.Red
        lblTimer.Text = timerText
        txtCode.Enabled = False
        btnVerify.Enabled = False
        btnResend.Enabled = True
        lblError.ForeColor = Color.Red
        lblError.Text = "Click RESEND CODE to get a new code."
    End Sub

    Private Sub tmrCountdown_Tick(sender As Object, e As EventArgs) Handles tmrCountdown.Tick
        _remaining -= 1
        If _remaining <= 0 Then
            _remaining = 0
            LockForResend("Verification code expired.")
        Else
            UpdateTimerLabel()
        End If
    End Sub

    Private Sub btnVerify_Click(sender As Object, e As EventArgs)
        Dim entered As String = txtCode.Text.Trim()

        If entered.Length <> 6 Then
            lblError.ForeColor = Color.Red
            lblError.Text = "Please enter the complete 6-digit code."
            txtCode.Focus()
            Return
        End If

        If entered = _otp Then
            tmrCountdown.Stop()
            Me.DialogResult = DialogResult.OK
            Return
        End If

        _attempts += 1
        Dim attemptsLeft As Integer = MAX_ATTEMPTS - _attempts

        If attemptsLeft <= 0 Then
            LockForResend("Too many incorrect attempts.")
        Else
            lblError.ForeColor = Color.Red
            lblError.Text = "Incorrect code. Please try again. (" & attemptsLeft.ToString() & " attempt(s) left)"
            txtCode.Clear()
            txtCode.Focus()
        End If
    End Sub

    Private Sub btnResend_Click(sender As Object, e As EventArgs)
        btnResend.Enabled = False
        Me.Cursor = Cursors.WaitCursor
        lblError.ForeColor = Color.Gray
        lblError.Text = "Sending new code..."
        lblError.Refresh()

        Dim newOtp As String = Nothing
        Try
            If _resend IsNot Nothing Then newOtp = _resend()
        Catch
            newOtp = Nothing
        End Try

        Me.Cursor = Cursors.Default

        If String.IsNullOrEmpty(newOtp) Then
            lblError.ForeColor = Color.Red
            lblError.Text = "Failed to resend code. Please try again."
            btnResend.Enabled = True
            Return
        End If

        _otp = newOtp
        StartCountdown()
        lblError.ForeColor = Color.Green
        lblError.Text = "A new code has been sent."
    End Sub

    Private Sub txtCode_KeyPress(sender As Object, e As KeyPressEventArgs)
        If Not Char.IsDigit(e.KeyChar) AndAlso Not Char.IsControl(e.KeyChar) Then
            e.Handled = True
        End If
    End Sub

    Private Sub txtCode_KeyDown(sender As Object, e As KeyEventArgs)
        If (e.Control AndAlso (e.KeyCode = Keys.V OrElse e.KeyCode = Keys.C OrElse e.KeyCode = Keys.X)) OrElse
           (e.Shift AndAlso e.KeyCode = Keys.Insert) Then
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub EmailVerificationForm_FormClosed(sender As Object, e As FormClosedEventArgs) Handles Me.FormClosed
        tmrCountdown.Stop()
        tmrCountdown.Dispose()
    End Sub

End Class