Partial Class EmailVerificationForm
    Inherits System.Windows.Forms.Form


    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        pv_pnlHeader = New Panel()
        pv_lblHeader = New Label()
        pv_lblMessage = New Label()
        pv_txtCode = New TextBox()
        pv_lblTimer = New Label()
        pv_lblError = New Label()
        pv_btnVerify = New Button()
        pv_btnResend = New Button()
        pv_btnCancel = New Button()
        pv_pnlHeader.SuspendLayout()
        SuspendLayout()
        ' 
        ' pv_pnlHeader
        ' 
        pv_pnlHeader.BackColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        pv_pnlHeader.Controls.Add(pv_lblHeader)
        pv_pnlHeader.Dock = DockStyle.Top
        pv_pnlHeader.Location = New Point(0, 0)
        pv_pnlHeader.Name = "pv_pnlHeader"
        pv_pnlHeader.Size = New Size(420, 50)
        pv_pnlHeader.TabIndex = 6
        ' 
        ' pv_lblHeader
        ' 
        pv_lblHeader.Dock = DockStyle.Fill
        pv_lblHeader.Font = New Font("Segoe UI", 13F, FontStyle.Bold)
        pv_lblHeader.ForeColor = Color.White
        pv_lblHeader.Location = New Point(0, 0)
        pv_lblHeader.Name = "pv_lblHeader"
        pv_lblHeader.Size = New Size(420, 50)
        pv_lblHeader.TabIndex = 0
        pv_lblHeader.Text = "Email Verification"
        pv_lblHeader.TextAlign = ContentAlignment.MiddleCenter
        ' 
        ' pv_lblMessage
        ' 
        pv_lblMessage.Location = New Point(20, 62)
        pv_lblMessage.Name = "pv_lblMessage"
        pv_lblMessage.Size = New Size(380, 48)
        pv_lblMessage.TabIndex = 7
        pv_lblMessage.Text = "A verification code has been sent to example@gmail.com." & vbCrLf & "Please enter the 6-digit code below:"
        ' 
        ' pv_txtCode
        ' 
        pv_txtCode.Font = New Font("Segoe UI", 16F, FontStyle.Bold)
        pv_txtCode.Location = New Point(20, 116)
        pv_txtCode.MaxLength = 6
        pv_txtCode.Name = "pv_txtCode"
        pv_txtCode.Size = New Size(380, 36)
        pv_txtCode.TabIndex = 0
        pv_txtCode.Text = "000000"
        pv_txtCode.TextAlign = HorizontalAlignment.Center
        ' 
        ' pv_lblTimer
        ' 
        pv_lblTimer.Font = New Font("Segoe UI", 10F, FontStyle.Bold)
        pv_lblTimer.ForeColor = Color.Red
        pv_lblTimer.Location = New Point(20, 164)
        pv_lblTimer.Name = "pv_lblTimer"
        pv_lblTimer.Size = New Size(380, 22)
        pv_lblTimer.TabIndex = 4
        pv_lblTimer.Text = "Code expires in 00:09"
        pv_lblTimer.TextAlign = ContentAlignment.MiddleCenter
        ' 
        ' pv_lblError
        ' 
        pv_lblError.ForeColor = Color.Red
        pv_lblError.Location = New Point(20, 190)
        pv_lblError.Name = "pv_lblError"
        pv_lblError.Size = New Size(380, 22)
        pv_lblError.TabIndex = 5
        pv_lblError.TextAlign = ContentAlignment.MiddleCenter
        ' 
        ' pv_btnVerify
        ' 
        pv_btnVerify.BackColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        pv_btnVerify.Cursor = Cursors.Hand
        pv_btnVerify.FlatAppearance.BorderColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        pv_btnVerify.FlatStyle = FlatStyle.Flat
        pv_btnVerify.Font = New Font("Segoe UI", 9F, FontStyle.Bold)
        pv_btnVerify.ForeColor = Color.White
        pv_btnVerify.Location = New Point(20, 232)
        pv_btnVerify.Name = "pv_btnVerify"
        pv_btnVerify.Size = New Size(120, 36)
        pv_btnVerify.TabIndex = 1
        pv_btnVerify.Text = "VERIFY"
        pv_btnVerify.UseVisualStyleBackColor = False
        ' 
        ' pv_btnResend
        ' 
        pv_btnResend.BackColor = Color.White
        pv_btnResend.Cursor = Cursors.Hand
        pv_btnResend.Enabled = False
        pv_btnResend.FlatAppearance.BorderColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        pv_btnResend.FlatStyle = FlatStyle.Flat
        pv_btnResend.Font = New Font("Segoe UI", 9F, FontStyle.Bold)
        pv_btnResend.ForeColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        pv_btnResend.Location = New Point(150, 232)
        pv_btnResend.Name = "pv_btnResend"
        pv_btnResend.Size = New Size(120, 36)
        pv_btnResend.TabIndex = 2
        pv_btnResend.Text = "RESEND CODE"
        pv_btnResend.UseVisualStyleBackColor = False
        ' 
        ' pv_btnCancel
        ' 
        pv_btnCancel.BackColor = Color.White
        pv_btnCancel.Cursor = Cursors.Hand
        pv_btnCancel.DialogResult = DialogResult.Cancel
        pv_btnCancel.FlatAppearance.BorderColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        pv_btnCancel.FlatStyle = FlatStyle.Flat
        pv_btnCancel.Font = New Font("Segoe UI", 9F, FontStyle.Bold)
        pv_btnCancel.ForeColor = Color.FromArgb(CByte(207), CByte(58), CByte(109))
        pv_btnCancel.Location = New Point(280, 232)
        pv_btnCancel.Name = "pv_btnCancel"
        pv_btnCancel.Size = New Size(120, 36)
        pv_btnCancel.TabIndex = 3
        pv_btnCancel.Text = "CANCEL"
        pv_btnCancel.UseVisualStyleBackColor = False
        ' 
        ' EmailVerificationForm
        ' 
        AcceptButton = pv_btnVerify
        AutoScaleMode = AutoScaleMode.None
        BackColor = Color.White
        CancelButton = pv_btnCancel
        ClientSize = New Size(420, 290)
        Controls.Add(pv_lblMessage)
        Controls.Add(pv_txtCode)
        Controls.Add(pv_lblTimer)
        Controls.Add(pv_lblError)
        Controls.Add(pv_btnVerify)
        Controls.Add(pv_btnResend)
        Controls.Add(pv_btnCancel)
        Controls.Add(pv_pnlHeader)
        Font = New Font("Segoe UI", 9.5F)
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        Name = "EmailVerificationForm"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Email Verification"
        pv_pnlHeader.ResumeLayout(False)
        ResumeLayout(False)
        PerformLayout()
    End Sub

    Friend pv_pnlHeader As System.Windows.Forms.Panel
    Friend pv_lblHeader As System.Windows.Forms.Label
    Friend pv_lblMessage As System.Windows.Forms.Label
    Friend pv_txtCode As System.Windows.Forms.TextBox
    Friend pv_lblTimer As System.Windows.Forms.Label
    Friend pv_lblError As System.Windows.Forms.Label
    Friend pv_btnVerify As System.Windows.Forms.Button
    Friend pv_btnResend As System.Windows.Forms.Button
    Friend pv_btnCancel As System.Windows.Forms.Button
End Class