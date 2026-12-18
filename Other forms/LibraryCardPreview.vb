Imports System.Drawing.Printing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Text
Imports System.Drawing.Imaging
Imports System.Linq
Imports System.Threading.Tasks
Imports MySql.Data.MySqlClient
Imports ZXing
Imports ZXing.Common


Public Class LibraryCardPreview

    Private _imageToPrint As Image = Nothing

    Private WithEvents pd As New PrintDocument()

    Public Property AutoCloseAfterPrint As Boolean = False

    Public ReadOnly Property RenderedCardImage As Image
        Get
            Return _imageToPrint
        End Get
    End Property

    Private isPrinting As Boolean = False

    Private Const CARD_WIDTH_HUNDREDTH_INCH As Integer = 394
    Private Const CARD_HEIGHT_HUNDREDTH_INCH As Integer = 551

    Private Const CARD_OFFSET_X As Integer = -8
    Private Const CARD_OFFSET_Y As Integer = -325



    Private Const BOTTOM_BORDER_SAFETY As Integer = 8



    Public Sub LoadPreview(
        borrowerType As String,
        img As Image,
        fullname As String,
        lrn As String,
        department As String,
        librarianName As String,
        Optional grade As String = "N/A",
        Optional section As String = "N/A",
        Optional strand As String = "N/A")

        Try


            If Not String.IsNullOrWhiteSpace(fullname) Then

                Try

                    Dim parts =
                        fullname.Split(
                            New Char() {" "c},
                            StringSplitOptions.RemoveEmptyEntries)

                    parts =
                        parts.Where(
                            Function(s)

                                Return Not s.Equals(
                                    "N/A",
                                    StringComparison.OrdinalIgnoreCase)

                            End Function
                        ).ToArray()

                    fullname =
                        String.Join(" ", parts).Trim()

                Catch
                End Try

            End If

            fullname =
                If(
                    String.IsNullOrWhiteSpace(fullname),
                    "..",
                    fullname)

            lrn =
                If(
                    String.IsNullOrWhiteSpace(lrn),
                    "..",
                    lrn)

            department =
                If(
                    String.IsNullOrWhiteSpace(department),
                    "..",
                    department)

            librarianName =
                If(
                    String.IsNullOrWhiteSpace(librarianName),
                    "Librarian Name",
                    librarianName)

            grade =
                If(
                    String.IsNullOrWhiteSpace(grade),
                    "N/A",
                    grade)

            section =
                If(
                    String.IsNullOrWhiteSpace(section),
                    "N/A",
                    section)

            strand =
                If(
                    String.IsNullOrWhiteSpace(strand),
                    "N/A",
                    strand)


            lblfullname.Text = fullname
            lbllrnsu.Text = lrn
            lbldepartment.Text = department
            lbllabrian.Text = librarianName
            lblgrade.Text = grade
            lblsection.Text = section
            lblstrand.Text = strand


            If img IsNot Nothing Then

                If PictureBox1.Image IsNot Nothing Then

                    Try
                        PictureBox1.Image.Dispose()
                    Catch
                    End Try

                End If

                PictureBox1.Image =
                    New Bitmap(img)

                PictureBox1.SizeMode =
                    PictureBoxSizeMode.StretchImage

            End If


            Try

                If PictureBox2.Image IsNot Nothing Then

                    Try
                        PictureBox2.Image.Dispose()
                    Catch
                    End Try

                End If


                Dim codeText As String =
                    If(
                        String.IsNullOrWhiteSpace(lrn) OrElse
                        lrn = "..",
                        "00000",
                        lrn)


                Dim writer As New ZXing.Windows.Compatibility.BarcodeWriter()

                writer.Format =
                    BarcodeFormat.CODE_128

                writer.Options =
                    New ZXing.Common.EncodingOptions With {
                        .Height = Math.Max(
                            40,
                            PictureBox2.Height),
                        .Width = Math.Max(
                            150,
                            PictureBox2.Width),
                        .PureBarcode = True
                    }


                Dim barBmp As Bitmap =
                    writer.Write(codeText)


                Try

                    Dim textFont As Font =
                        New Font(
                            SystemFonts.DefaultFont.FontFamily,
                            9,
                            FontStyle.Regular)


                    Dim textHeight As Integer =
                        CInt(
                            Math.Ceiling(
                                textFont.GetHeight()
                            )
                        ) + 4


                    Dim combined As New Bitmap(
                        Math.Max(
                            barBmp.Width,
                            120),
                        barBmp.Height +
                        textHeight)


                    Using g As Graphics =
                        Graphics.FromImage(combined)

                        g.Clear(Color.White)

                        g.InterpolationMode =
                            InterpolationMode.HighQualityBicubic

                        g.SmoothingMode =
                            SmoothingMode.HighQuality

                        g.PixelOffsetMode =
                            PixelOffsetMode.HighQuality


                        Dim bx As Integer =
                            (combined.Width -
                             barBmp.Width) \ 2


                        g.DrawImage(
                            barBmp,
                            bx,
                            0,
                            barBmp.Width,
                            barBmp.Height)


                        Dim txt As String =
                            codeText


                        Dim sf As New StringFormat() With {
                            .Alignment =
                                StringAlignment.Center,
                            .LineAlignment =
                                StringAlignment.Center
                        }


                        Dim txtRect As New RectangleF(
                            0,
                            barBmp.Height,
                            combined.Width,
                            textHeight)


                        Using br As New SolidBrush(
                            Color.Black)

                            g.DrawString(
                                txt,
                                textFont,
                                br,
                                txtRect,
                                sf)

                        End Using

                    End Using


                    PictureBox2.Image =
                        combined

                    PictureBox2.SizeMode =
                        PictureBoxSizeMode.StretchImage

                Finally

                    Try
                        barBmp.Dispose()
                    Catch
                    End Try

                End Try

            Catch


            End Try


            Try

                If _imageToPrint IsNot Nothing Then

                    Try
                        _imageToPrint.Dispose()
                    Catch
                    End Try

                    _imageToPrint = Nothing

                End If


                Guna2Panel1.Refresh()

                Application.DoEvents()


                _imageToPrint =
                    RenderPanelToBitmap(
                        Guna2Panel1)

            Catch

                _imageToPrint = Nothing

            End Try

        Catch


        End Try

    End Sub


    Public Async Sub PrintPreviewImage()

        If isPrinting Then
            Return
        End If


        Dim printingStatusForm As Form = Nothing


        Try

            isPrinting = True


            If _imageToPrint Is Nothing Then

                Try

                    Guna2Panel1.Refresh()
                    Application.DoEvents()

                    _imageToPrint =
                    RenderPanelToBitmap(
                        Guna2Panel1)

                Catch

                    _imageToPrint = Nothing

                End Try

            End If


            If _imageToPrint Is Nothing Then

                MessageBox.Show(
                "Nothing to print.",
                "Print",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)

                Return

            End If


            Try

                If _imageToPrint IsNot Nothing Then

                    Try
                        _imageToPrint.Dispose()
                    Catch
                    End Try

                    _imageToPrint = Nothing

                End If


                Guna2Panel1.Refresh()
                Application.DoEvents()


                _imageToPrint =
                RenderPanelToBitmap(
                    Guna2Panel1)

            Catch

                _imageToPrint = Nothing

            End Try


            If _imageToPrint Is Nothing Then

                MessageBox.Show(
                "Unable to prepare the Library Card for printing.",
                "Print",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

                Return

            End If


            Try

                pd.DocumentName =
                "Library Card"

                pd.OriginAtMargins =
                False

                pd.DefaultPageSettings.Landscape =
                False

                pd.PrintController =
                New StandardPrintController()

            Catch
            End Try

            Using printDialog As New PrintDialog()

                printDialog.Document = pd

                printDialog.AllowPrintToFile = True

                printDialog.UseEXDialog = False


                Dim result As DialogResult =
                printDialog.ShowDialog(Me)



                If result <> DialogResult.OK Then
                    Return
                End If


                Try

                    pd.PrinterSettings =
                    printDialog.PrinterSettings

                Catch ex As Exception

                    MessageBox.Show(
                    "Unable to use the selected printer." &
                    Environment.NewLine &
                    Environment.NewLine &
                    ex.Message,
                    "Printer Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error)

                    Return

                End Try



                Try

                    pd.DefaultPageSettings.Landscape =
                    False

                Catch
                End Try


                Try

                    printingStatusForm =
                        CreatePrintingStatusForm()

                    printingStatusForm.Show(Me)

                    Application.DoEvents()

                Catch

                    printingStatusForm = Nothing

                End Try

                Try

                    pd.Print()

                Catch ex As Exception

                    CloseFormSafely(printingStatusForm)
                    printingStatusForm = Nothing

                    MessageBox.Show(
                    "The Library Card could not be printed." &
                    Environment.NewLine &
                    Environment.NewLine &
                    ex.Message,
                    "Print Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error)

                    Return

                End Try

            End Using


            Dim printerNameForWait As String =
                pd.PrinterSettings.PrinterName

            Dim documentNameForWait As String =
                pd.DocumentName

            Await WaitForPrintJobCompletionAsync(
                printerNameForWait,
                documentNameForWait)


            CloseFormSafely(printingStatusForm)
            printingStatusForm = Nothing


            Try

                SaveReprintRecord()

            Catch
            End Try


            MessageBox.Show(
            "Library Card successfully printed!",
            "Print Successful",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)


        Catch ex As Exception

            CloseFormSafely(printingStatusForm)
            printingStatusForm = Nothing

            MessageBox.Show(
            "Print error: " &
            ex.Message,
            "Print Error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error)

        Finally


            CloseFormSafely(printingStatusForm)
            printingStatusForm = Nothing


            isPrinting = False


            Try

                RestoreFormsAfterPrint()

            Catch
            End Try

            Try

                If AutoCloseAfterPrint Then
                    CloseSelfAfterPrint()
                End If

            Catch
            End Try

        End Try

    End Sub


    Private Sub CloseSelfAfterPrint()

        Try

            If Me.IsDisposed OrElse Me.Disposing Then
                Return
            End If

            If Me.IsHandleCreated Then

                Me.BeginInvoke(
                    New Action(
                        Sub()

                            Try

                                If Not Me.IsDisposed Then
                                    Me.Close()
                                End If

                            Catch
                            End Try

                        End Sub))

            Else

                Me.Close()

            End If

        Catch
        End Try

    End Sub

    Private Sub SaveReprintRecord()

        Try

            Dim nameVal As String =
                If(lblfullname IsNot Nothing, lblfullname.Text, "")

            Dim lrnVal As String =
                If(lbllrnsu IsNot Nothing, lbllrnsu.Text, "")

            Dim deptVal As String =
                If(lbldepartment IsNot Nothing, lbldepartment.Text, "")


            Dim photoBytes As Byte() = Nothing

            If PictureBox1.Image IsNot Nothing Then

                Try

                    photoBytes =
                        CompressPhotoForStorage(
                            PictureBox1.Image)

                Catch

                    photoBytes = Nothing

                End Try

            End If


            Using con As New MySqlConnection(connectionString)

                con.Open()

                Using cmd As New MySqlCommand(
                    "INSERT INTO reprint_tbl (Name, Lrn, Department, Photo) " &
                    "VALUES (@name, @lrn, @dept, @photo)",
                    con)

                    cmd.CommandTimeout = 60

                    cmd.Parameters.AddWithValue(
                        "@name", nameVal)

                    cmd.Parameters.AddWithValue(
                        "@lrn", lrnVal)

                    cmd.Parameters.AddWithValue(
                        "@dept", deptVal)

                    If photoBytes IsNot Nothing Then

                        cmd.Parameters.AddWithValue(
                            "@photo", photoBytes)

                    Else

                        cmd.Parameters.AddWithValue(
                            "@photo", DBNull.Value)

                    End If

                    cmd.ExecuteNonQuery()

                End Using

            End Using

        Catch ex As Exception

            Try

                MessageBox.Show(
                "The Library Card was printed, but saving the reprint record failed." &
                Environment.NewLine &
                Environment.NewLine &
                ex.Message,
                "Database Warning",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)

            Catch
            End Try

        End Try

    End Sub


    Private Function CompressPhotoForStorage(
        img As Image,
        Optional maxBytes As Integer = 500000) As Byte()

        If img Is Nothing Then
            Return Nothing
        End If

        Try

            Dim dimension As Integer = 500
            Dim quality As Long = 80L

            Dim result As Byte() = Nothing

            Dim attempts As Integer = 0

            While attempts < 8

                result =
                    EncodeAsJpeg(img, dimension, quality)

                If result Is Nothing Then
                    Exit While
                End If

                If result.Length <= maxBytes Then
                    Return result
                End If

                If quality > 30L Then

                    quality -= 15L

                Else

                    dimension = CInt(dimension * 0.75)
                    quality = 60L

                End If

                If dimension < 80 Then
                    Exit While
                End If

                attempts += 1

            End While

            Return result

        Catch

            Return Nothing

        End Try

    End Function

    Private Function EncodeAsJpeg(
        img As Image,
        maxDimension As Integer,
        quality As Long) As Byte()

        Try

            Dim srcW As Integer = img.Width
            Dim srcH As Integer = img.Height

            If srcW <= 0 OrElse srcH <= 0 Then
                Return Nothing
            End If

            Dim scale As Double =
                Math.Min(
                    1.0,
                    maxDimension / CDbl(Math.Max(srcW, srcH)))

            Dim newW As Integer =
                Math.Max(1, CInt(Math.Round(srcW * scale)))

            Dim newH As Integer =
                Math.Max(1, CInt(Math.Round(srcH * scale)))

            Using resized As New Bitmap(newW, newH)

                Using g As Graphics = Graphics.FromImage(resized)

                    g.InterpolationMode = InterpolationMode.HighQualityBicubic
                    g.SmoothingMode = SmoothingMode.HighQuality
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality

                    g.DrawImage(img, 0, 0, newW, newH)

                End Using

                Dim jpegCodec As ImageCodecInfo =
                    ImageCodecInfo.GetImageEncoders().FirstOrDefault(
                        Function(c) c.FormatID = ImageFormat.Jpeg.Guid)

                Using ms As New IO.MemoryStream()

                    If jpegCodec IsNot Nothing Then

                        Using encParams As New EncoderParameters(1)

                            encParams.Param(0) =
                                New EncoderParameter(
                                    Encoder.Quality,
                                    quality)

                            resized.Save(ms, jpegCodec, encParams)

                        End Using

                    Else

                        resized.Save(ms, ImageFormat.Jpeg)

                    End If

                    Return ms.ToArray()

                End Using

            End Using

        Catch

            Return Nothing

        End Try

    End Function


    Private Function CreatePrintingStatusForm() As Form

        Dim frm As New Form()

        frm.Text = "Printing"
        frm.FormBorderStyle = FormBorderStyle.FixedDialog
        frm.ControlBox = False
        frm.MinimizeBox = False
        frm.MaximizeBox = False
        frm.ShowInTaskbar = False
        frm.StartPosition = FormStartPosition.CenterParent
        frm.Size = New Size(340, 140)
        frm.TopMost = True


        Dim lbl As New Label()

        lbl.Text =
            "Printing, please wait..." &
            Environment.NewLine &
            "Do not remove the paper or turn off the printer."

        lbl.TextAlign = ContentAlignment.MiddleCenter
        lbl.Dock = DockStyle.Top
        lbl.Height = 65
        lbl.Padding = New Padding(12, 10, 12, 0)


        Dim prog As New ProgressBar()

        prog.Style = ProgressBarStyle.Marquee
        prog.MarqueeAnimationSpeed = 30
        prog.Height = 22


        Dim progPanel As New Panel()

        progPanel.Dock = DockStyle.Fill
        progPanel.Padding = New Padding(15, 5, 15, 15)
        progPanel.Controls.Add(prog)

        prog.Dock = DockStyle.Bottom


        frm.Controls.Add(progPanel)
        frm.Controls.Add(lbl)

        Return frm

    End Function

    Private Sub CloseFormSafely(f As Form)

        Try

            If f IsNot Nothing AndAlso
               Not f.IsDisposed Then

                f.Close()
                f.Dispose()

            End If

        Catch
        End Try

    End Sub


    Private Function WaitForPrintJobCompletionAsync(
        printerName As String,
        documentName As String) As Task(Of Boolean)

        Return Task.Run(
            Function() As Boolean

                Try

                    Dim scope As New Management.ManagementScope(
                        "\\.\root\cimv2")

                    scope.Connect()


                    Dim safePrinterName As String =
                        printerName.Replace(
                            "\", "\\").Replace(
                            "'", "''")


                    Const maxWaitMs As Integer = 45000
                    Const pollInterval As Integer = 500

                    Dim elapsed As Integer = 0
                    Dim jobSeenAtLeastOnce As Boolean = False
                    Dim notFoundStreak As Integer = 0


                    Threading.Thread.Sleep(500)


                    While elapsed < maxWaitMs

                        Dim hasMatchingJob As Boolean = False

                        Try

                            Dim query As New Management.ObjectQuery(
                                "SELECT Document FROM Win32_PrintJob WHERE Name LIKE '" &
                                safePrinterName &
                                ",%'")


                            Using searcher As New Management.ManagementObjectSearcher(
                                scope,
                                query)

                                Using results =
                                    searcher.Get()

                                    For Each mo As Management.ManagementObject In
                                        results

                                        Dim jobDocName As String = ""

                                        Try
                                            jobDocName =
                                                CStr(
                                                    mo("Document"))
                                        Catch
                                        End Try

                                        If Not String.IsNullOrEmpty(
                                            jobDocName) AndAlso
                                           jobDocName.Equals(
                                            documentName,
                                            StringComparison.OrdinalIgnoreCase) Then

                                            hasMatchingJob = True

                                        End If

                                        Try
                                            mo.Dispose()
                                        Catch
                                        End Try

                                    Next

                                End Using

                            End Using

                        Catch

                            Return True

                        End Try


                        If hasMatchingJob Then

                            jobSeenAtLeastOnce = True
                            notFoundStreak = 0

                        Else

                            If jobSeenAtLeastOnce Then


                                Return True

                            Else

                                notFoundStreak += 1


                                If notFoundStreak >= 3 Then

                                    Return True

                                End If

                            End If

                        End If


                        Threading.Thread.Sleep(pollInterval)

                        elapsed += pollInterval

                    End While


                    Return True

                Catch

                    Return False

                End Try

            End Function)

    End Function


    Private Sub RestoreFormsAfterPrint()

        Dim restoreAction As Action =
            Sub()


                Try

                    If Not Me.IsDisposed Then

                        If Not Me.Visible Then
                            Me.Show()
                        End If

                        If Me.WindowState = FormWindowState.Minimized Then
                            Me.WindowState = FormWindowState.Normal
                        End If

                    End If

                Catch
                End Try


                Try

                    Dim mf =
                        Application.OpenForms.OfType(Of MainForm)().FirstOrDefault()

                    If mf IsNot Nothing AndAlso Not mf.IsDisposed Then

                        If Not mf.Visible Then
                            mf.Show()
                        End If

                        If mf.WindowState = FormWindowState.Minimized Then
                            mf.WindowState = FormWindowState.Normal
                        End If

                        Try
                            mf.BringToFront()
                            mf.Activate()
                        Catch
                        End Try

                    End If

                Catch
                End Try



                Try

                    If Not Me.IsDisposed Then
                        Me.BringToFront()
                        Me.Activate()
                    End If

                Catch
                End Try

            End Sub


        If Me.IsHandleCreated Then


            Me.BeginInvoke(restoreAction)


            Dim safetyTimer As New Timer()
            safetyTimer.Interval = 400

            AddHandler safetyTimer.Tick,
                Sub(s, e)
                    safetyTimer.Stop()
                    safetyTimer.Dispose()

                    Try
                        If Not Me.IsDisposed AndAlso Me.IsHandleCreated Then
                            Me.BeginInvoke(restoreAction)
                        End If
                    Catch
                    End Try
                End Sub

            safetyTimer.Start()

        Else

            restoreAction()

        End If

    End Sub


    Private Function CreateCardPaperSize() As PaperSize

        Return New PaperSize(
            "Library Card - 100 x 140 mm",
            CARD_WIDTH_HUNDREDTH_INCH,
            CARD_HEIGHT_HUNDREDTH_INCH)

    End Function


    Private Sub pd_PrintPage(
        sender As Object,
        e As PrintPageEventArgs) Handles pd.PrintPage

        Try

            e.HasMorePages = False


            If _imageToPrint Is Nothing Then

                Return

            End If


            Dim requestedCardWidth As Integer =
                CARD_WIDTH_HUNDREDTH_INCH

            Dim requestedCardHeight As Integer =
                CARD_HEIGHT_HUNDREDTH_INCH

            Dim pageWidth As Integer =
                e.PageBounds.Width

            Dim pageHeight As Integer =
                e.PageBounds.Height


            If pageWidth <= 0 OrElse
               pageHeight <= 0 Then

                Return

            End If

            Dim hardMarginX As Integer = 0
            Dim hardMarginY As Integer = 0


            Try

                hardMarginX =
                    CInt(
                        Math.Ceiling(
                            e.PageSettings.HardMarginX))

                hardMarginY =
                    CInt(
                        Math.Ceiling(
                            e.PageSettings.HardMarginY))

            Catch

                hardMarginX = 0
                hardMarginY = 0

            End Try

            Dim safety As Integer = 5

            Dim printableLeft As Integer =
                Math.Max(
                    0,
                    hardMarginX + safety)


            Dim printableTop As Integer =
                Math.Max(
                    0,
                    hardMarginY + safety)


            Dim printableRight As Integer =
                Math.Min(
                    pageWidth,
                    pageWidth -
                    hardMarginX -
                    safety)


            Dim printableBottom As Integer =
                Math.Min(
                    pageHeight,
                    pageHeight -
                    hardMarginY -
                    safety)


            If printableRight <= printableLeft OrElse
               printableBottom <= printableTop Then

                printableLeft = 0
                printableTop = 0
                printableRight = pageWidth
                printableBottom = pageHeight

            End If


            Dim printableWidth As Integer =
                printableRight -
                printableLeft


            Dim printableHeight As Integer =
                printableBottom -
                printableTop


            Dim finalWidth As Integer =
                requestedCardWidth

            Dim finalHeight As Integer =
                requestedCardHeight



            If finalWidth > printableWidth OrElse
               finalHeight > printableHeight Then

                Dim scaleX As Double =
                    printableWidth /
                    CDbl(finalWidth)


                Dim scaleY As Double =
                    printableHeight /
                    CDbl(finalHeight)


                Dim scale As Double =
                    Math.Min(
                        scaleX,
                        scaleY)


                finalWidth =
                    Math.Max(
                        1,
                        CInt(
                            Math.Floor(
                                finalWidth *
                                scale)))


                finalHeight =
                    Math.Max(
                        1,
                        CInt(
                            Math.Floor(
                                finalHeight *
                                scale)))

            End If



            Dim drawX As Integer =
                printableLeft +
                CInt(
                    Math.Round(
                        (printableWidth -
                         finalWidth) /
                        2.0))


            Dim drawY As Integer =
                printableTop +
                CInt(
                    Math.Round(
                        (printableHeight -
                         finalHeight) /
                        2.0))


            drawX += CARD_OFFSET_X
            drawY += CARD_OFFSET_Y



            Dim availableBottom As Integer =
                printableBottom -
                BOTTOM_BORDER_SAFETY


            If drawY + finalHeight >
               availableBottom Then

                Dim allowedHeight As Integer =
                    availableBottom -
                    drawY


                If allowedHeight > 0 AndAlso
                   allowedHeight < finalHeight Then

                    Dim scale As Double =
                        allowedHeight /
                        CDbl(finalHeight)


                    finalHeight =
                        Math.Max(
                            1,
                            CInt(
                                Math.Floor(
                                    finalHeight *
                                    scale)))


                    finalWidth =
                        Math.Max(
                            1,
                            CInt(
                                Math.Floor(
                                    finalWidth *
                                    scale)))

                End If

            End If


            If drawX < printableLeft Then

                drawX =
                    printableLeft

            End If


            If drawX + finalWidth >
               printableRight Then

                drawX =
                    printableRight -
                    finalWidth

            End If

            If drawY < 0 Then

                drawY = 0

            End If



            If drawY + finalHeight >
               printableBottom Then

                Dim availableHeight As Integer =
                    printableBottom -
                    drawY


                If availableHeight > 0 Then

                    Dim scale As Double =
                        availableHeight /
                        CDbl(finalHeight)


                    finalHeight =
                        Math.Max(
                            1,
                            CInt(
                                Math.Floor(
                                    finalHeight *
                                    scale)))


                    finalWidth =
                        Math.Max(
                            1,
                            CInt(
                                Math.Floor(
                                    finalWidth *
                                    scale)))

                Else

                    Return

                End If

            End If


            If finalHeight < 1 OrElse
               finalWidth < 1 Then

                Return

            End If



            e.Graphics.InterpolationMode =
                InterpolationMode.HighQualityBicubic

            e.Graphics.SmoothingMode =
                SmoothingMode.HighQuality

            e.Graphics.PixelOffsetMode =
                PixelOffsetMode.HighQuality

            e.Graphics.CompositingQuality =
                CompositingQuality.HighQuality

            e.Graphics.TextRenderingHint =
                TextRenderingHint.ClearTypeGridFit



            Dim destinationRect As New Rectangle(
                drawX,
                drawY,
                finalWidth,
                finalHeight)


            Using whiteBrush As New SolidBrush(
                Color.White)

                e.Graphics.FillRectangle(
                    whiteBrush,
                    destinationRect)

            End Using



            Dim sourceRect As New Rectangle(
                0,
                0,
                _imageToPrint.Width,
                _imageToPrint.Height)


            e.Graphics.DrawImage(
                _imageToPrint,
                destinationRect,
                sourceRect,
                GraphicsUnit.Pixel)


            Dim borderInset As Integer = 3


            If finalWidth >
               (borderInset * 2 + 4) AndAlso
               finalHeight >
               (borderInset * 2 + 4) Then


                Dim borderRect As New Rectangle(
                    drawX + borderInset,
                    drawY + borderInset,
                    finalWidth -
                    (borderInset * 2) -
                    1,
                    finalHeight -
                    (borderInset * 2) -
                    1)


                Using borderPen As New Pen(
                    Color.Black,
                    1.0F)

                    borderPen.Alignment =
                        PenAlignment.Inset

                    e.Graphics.DrawRectangle(
                        borderPen,
                        borderRect)

                End Using

            End If

            e.HasMorePages = False


        Catch ex As Exception

            e.HasMorePages = False

            MessageBox.Show(
                "Unable to print the Library Card." &
                Environment.NewLine &
                Environment.NewLine &
                ex.Message,
                "Print Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)

        End Try

    End Sub


    Private Function RenderPanelToBitmap(
        p As Control) As Bitmap

        If p Is Nothing Then

            Return Nothing

        End If


        Try

            If p.IsHandleCreated AndAlso
               p.Visible AndAlso
               p.Width > 0 AndAlso
               p.Height > 0 Then


                Dim bmpScreen As New Bitmap(
                    Math.Max(
                        1,
                        p.Width),
                    Math.Max(
                        1,
                        p.Height))


                Dim screenPos As Point =
                    p.PointToScreen(
                        Point.Empty)


                Using g As Graphics =
                    Graphics.FromImage(
                        bmpScreen)

                    g.CopyFromScreen(
                        screenPos,
                        New Point(0, 0),
                        p.Size,
                        CopyPixelOperation.SourceCopy)

                End Using


                Return bmpScreen

            End If

        Catch

        End Try



        Try

            Dim bmp As New Bitmap(
                Math.Max(
                    1,
                    p.Width),
                Math.Max(
                    1,
                    p.Height))


            Using g As Graphics =
                Graphics.FromImage(bmp)


                g.InterpolationMode =
                    InterpolationMode.HighQualityBicubic

                g.SmoothingMode =
                    SmoothingMode.AntiAlias

                g.PixelOffsetMode =
                    PixelOffsetMode.HighQuality


                ' ------------------------------------------------
                ' BACKGROUND
                ' ------------------------------------------------
                Using b As New SolidBrush(
                    p.BackColor)

                    g.FillRectangle(
                        b,
                        0,
                        0,
                        p.Width,
                        p.Height)

                End Using


                ' ------------------------------------------------
                ' RECURSIVE DRAW
                ' ------------------------------------------------
                Dim SubDraw As Action(
                    Of Control,
                    Integer,
                    Integer) = Nothing


                SubDraw =
                    Sub(
                        ctrl As Control,
                        offsetX As Integer,
                        offsetY As Integer)


                        If Not ctrl.Visible Then

                            Return

                        End If


                        Dim rect As New Rectangle(
                            offsetX + ctrl.Left,
                            offsetY + ctrl.Top,
                            ctrl.Width,
                            ctrl.Height)


                        ' ----------------------------------------
                        ' TRY DrawToBitmap
                        ' ----------------------------------------
                        Try

                            If ctrl.Width > 0 AndAlso
                               ctrl.Height > 0 Then


                                Using tb As New Bitmap(
                                    Math.Max(
                                        1,
                                        ctrl.Width),
                                    Math.Max(
                                        1,
                                        ctrl.Height))


                                    ctrl.DrawToBitmap(
                                        tb,
                                        New Rectangle(
                                            0,
                                            0,
                                            tb.Width,
                                            tb.Height))


                                    g.DrawImage(
                                        tb,
                                        rect)


                                    Return

                                End Using

                            End If

                        Catch

                        End Try


                        ' ----------------------------------------
                        ' TRY IMAGE PROPERTY
                        ' ----------------------------------------
                        Try

                            Dim imgProp =
                                ctrl.GetType().GetProperty(
                                    "Image")


                            If imgProp IsNot Nothing Then


                                Dim imgObj =
                                    imgProp.GetValue(
                                        ctrl)


                                If TypeOf imgObj Is Image Then


                                    Dim img As Image =
                                        CType(
                                            imgObj,
                                            Image)


                                    If img IsNot Nothing Then


                                        g.DrawImage(
                                            img,
                                            rect)


                                        Return

                                    End If

                                End If

                            End If

                        Catch

                        End Try



                        Try

                            Dim textProp =
                                ctrl.GetType().GetProperty(
                                    "Text")


                            If textProp IsNot Nothing Then


                                Dim txt As String =
                                    CStr(
                                        textProp.GetValue(
                                            ctrl))


                                If Not String.IsNullOrEmpty(
                                    txt) Then


                                    Dim f As Font =
                                        ctrl.Font


                                    Dim fc As Color =
                                        ctrl.ForeColor


                                    Dim format As New StringFormat()


                                    format.Alignment =
                                        StringAlignment.Near

                                    format.LineAlignment =
                                        StringAlignment.Near


                                    Using br As New SolidBrush(
                                        fc)

                                        g.DrawString(
                                            txt,
                                            f,
                                            br,
                                            rect,
                                            format)

                                    End Using

                                End If

                            End If

                        Catch

                        End Try


                        ' ----------------------------------------
                        ' DRAW CHILD CONTROLS
                        ' ----------------------------------------
                        For Each ch As Control In
                            ctrl.Controls

                            SubDraw(
                                ch,
                                rect.Left,
                                rect.Top)

                        Next

                    End Sub



                For Each child As Control In
                    p.Controls

                    SubDraw(
                        child,
                        0,
                        0)

                Next

            End Using


            Return bmp


        Catch

        End Try


        Return Nothing

    End Function



    Private Sub LibraryCardPreview_Load(
        sender As Object,
        e As EventArgs) Handles MyBase.Load



    End Sub

    Private Sub Label20_Click(sender As Object, e As EventArgs) Handles Label20.Click

    End Sub

    Private Sub Label9_Click(sender As Object, e As EventArgs) Handles Label9.Click

    End Sub
End Class