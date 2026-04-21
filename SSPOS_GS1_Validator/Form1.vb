Imports System.Data.Common
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Net
Imports System.Threading
Imports System.Web.Script.Serialization
Imports System.Windows.Forms.VisualStyles.VisualStyleElement
Imports System.Xml
Imports DevExpress.Utils
Imports HtmlAgilityPack
Imports Microsoft.SqlServer
Imports Microsoft.Web
Imports Microsoft.Web.WebView2.WinForms.WebView2
Imports Microsoft.Web.WebView2.Core
Imports Microsoft.Web.WebView2.WinForms

Imports ImageMagick
Imports System.Environment
Imports System.Data
Imports System.Data.SqlClient
Imports System.Data.Linq.SqlClient
Imports System.Threading.Tasks
Imports System.Diagnostics
Public Class Form1
    Private Shared conn_string As String
    Private Shared sql_conn As SqlConnection

    Private googlePickPreviewLoadCts As CancellationTokenSource

    ' True after user search navigation so init does not NavigateToString(idle) over the real URL.
    Private webViewSkipIdlePage As Boolean

    Private Shared ReadOnly HttpBrowserUserAgent As String = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36"
    Private Shared ReadOnly HttpBrowserReferer As String = "https://www.google.com/"
    Private Shared ReadOnly HttpBrowserAccept As String = "image/avif,image/webp,image/apng,image/*,*/*;q=0.8"

    ''' <summary>Downloads a URL with browser-like headers so image CDNs/stock hosts are less likely to return 403 than a bare WebClient.</summary>
    Private Shared Function DownloadUrlBytesWithBrowserHeaders(url As String) As Byte()
        Using wc As New WebClient()
            wc.Headers.Set("User-Agent", HttpBrowserUserAgent)
            wc.Headers.Set("Referer", HttpBrowserReferer)
            wc.Headers.Set("Accept", HttpBrowserAccept)
            Return wc.DownloadData(url)
        End Using
    End Function

    Private Declare Function GetAsyncKeyState Lib "user32" (ByVal vkey As Long) As Integer

    Const MOUSEEVENTF_LEFTDOWN As UInteger = &H2
    Const MOUSEEVENTF_LEFTUP As UInteger = &H4

    Public Declare Sub mouse_event Lib "user32" (ByVal dwFlags As UInteger, ByVal dx As UInteger, ByVal dy As UInteger, ByVal dwData As UInteger, ByVal dwExtraInfo As Integer)

    Public Sub New()

        ' This call is required by the designer.
        InitializeComponent()

        ' Add any initialization after the InitializeComponent() call.
        'AddHandler picCategoryImage.DragDrop, AddressOf picCategoryImage_DragDrop
        'AddHandler picCategoryImage.DragEnter, AddressOf picCategoryImage_DragEnter

    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs)

    End Sub





    Private Sub picCategoryImage_DragDrop(sender As System.Object, e As System.Windows.Forms.DragEventArgs)
        Dim picbox As PictureBox = CType(sender, PictureBox)

        Dim files() As String = CType(e.Data.GetData(DataFormats.FileDrop), String())

        If files.Length <> 0 Then
            Try
                picbox.Image = Image.FromFile(files(0))
            Catch ex As Exception
                MessageBox.Show("Problem opening file ")
            End Try
        End If
    End Sub

    Private Sub picCategoryImage_DragEnter(sender As System.Object, e As System.Windows.Forms.DragEventArgs)
        If e.Data.GetDataPresent(DataFormats.FileDrop) Then
            e.Effect = DragDropEffects.Copy
        Else
            e.Effect = DragDropEffects.None
        End If
    End Sub

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Try

            conn_string = My.Settings.DatabaseConnectionString.Trim()
            RefreshDatabaseConnectionStatus()

            txtProductImageFolder.Text = My.Settings.ProductImageFolder
            RefreshProductImageFolderStatus()
            EnsureProductImageFolderExists()

            'folderPath = GetFolderPath(SpecialFolder.MyPictures) & "\ShoppingCart_New\"
            'If Not Directory.Exists(folderPath) Then
            '    ' If it doesn't, create it
            '    Directory.CreateDirectory(folderPath)
            '    'Console.WriteLine("Folder created: " & folderPath)
            '    'Else
            '    '    Console.WriteLine("Folder already exists: " & folderPath)
            'End If


            ProgressPanel3.Hide()
            ProgressPanel3.Hide()

            'txtNamePosition.Text = My.Settings.NamePosition
            'txtPOSSelectFile.Text = My.Settings.FilePosition
            txtBarcodelookup.Text = String.Empty
            'txtDescription.Text = String.Empty
            'txtPrice.Text = String.Empty
            ProgressPanel3.Hide()
            'PictureBox1.AllowDrop = True

            PaintSplitContainerDarkEdges()

            InitializeEchoConvertUi()

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try

    End Sub

    Private Sub InitializeEchoConvertUi()
        EchoConvertRunner.EnsureLayout()
        Dim root = EchoConvertRunner.GetEchoConvertRoot()
        txtEchoInput.Text = Path.Combine(root, "source", "inventory.csv")
        txtEchoOutput.Text = Path.Combine(root, "result", "Inventory_Final.csv")
        txtEchoDept.Text = Path.Combine(root, "source", "dep.csv")
        txtEchoLog.Clear()
    End Sub

    Private Sub AppendEchoLog(text As String)
        If txtEchoLog.TextLength > 0 Then txtEchoLog.AppendText(vbCrLf)
        txtEchoLog.AppendText(text)
        txtEchoLog.SelectionStart = txtEchoLog.TextLength
        txtEchoLog.ScrollToCaret()
    End Sub

    Private Sub btnEchoBrowseInput_Click(sender As Object, e As EventArgs) Handles btnEchoBrowseInput.Click
        OpenFileDialogEcho.FileName = If(String.IsNullOrWhiteSpace(txtEchoInput.Text), "inventory.csv", Path.GetFileName(txtEchoInput.Text))
        If Not String.IsNullOrWhiteSpace(txtEchoInput.Text) Then
            Try
                OpenFileDialogEcho.InitialDirectory = Path.GetDirectoryName(txtEchoInput.Text)
            Catch
            End Try
        End If
        If OpenFileDialogEcho.ShowDialog(Me) = DialogResult.OK Then
            txtEchoInput.Text = OpenFileDialogEcho.FileName
        End If
    End Sub

    Private Sub btnEchoBrowseOutput_Click(sender As Object, e As EventArgs) Handles btnEchoBrowseOutput.Click
        SaveFileDialogEcho.FileName = If(String.IsNullOrWhiteSpace(txtEchoOutput.Text), "Inventory_Final.csv", Path.GetFileName(txtEchoOutput.Text))
        If Not String.IsNullOrWhiteSpace(txtEchoOutput.Text) Then
            Try
                SaveFileDialogEcho.InitialDirectory = Path.GetDirectoryName(txtEchoOutput.Text)
            Catch
            End Try
        End If
        If SaveFileDialogEcho.ShowDialog(Me) = DialogResult.OK Then
            txtEchoOutput.Text = SaveFileDialogEcho.FileName
        End If
    End Sub

    Private Sub btnEchoBrowseDept_Click(sender As Object, e As EventArgs) Handles btnEchoBrowseDept.Click
        OpenFileDialogEcho.FileName = If(String.IsNullOrWhiteSpace(txtEchoDept.Text), "dep.csv", Path.GetFileName(txtEchoDept.Text))
        If Not String.IsNullOrWhiteSpace(txtEchoDept.Text) Then
            Try
                OpenFileDialogEcho.InitialDirectory = Path.GetDirectoryName(txtEchoDept.Text)
            Catch
            End Try
        End If
        If OpenFileDialogEcho.ShowDialog(Me) = DialogResult.OK Then
            txtEchoDept.Text = OpenFileDialogEcho.FileName
        End If
    End Sub

    Private Sub btnEchoRunExport_Click(sender As Object, e As EventArgs) Handles btnEchoRunExport.Click
        Try
            If String.IsNullOrWhiteSpace(txtEchoInput.Text) OrElse Not File.Exists(txtEchoInput.Text.Trim()) Then
                MessageBox.Show(Me, "Choose an existing raw inventory CSV file.", "Echo.Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            If String.IsNullOrWhiteSpace(txtEchoOutput.Text) Then
                MessageBox.Show(Me, "Choose an export output path.", "Echo.Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim outDir = Path.GetDirectoryName(txtEchoOutput.Text.Trim())
            If Not String.IsNullOrEmpty(outDir) Then Directory.CreateDirectory(outDir)
            Dim r = EchoConvertRunner.RunInventoryExport(txtEchoInput.Text.Trim(), txtEchoOutput.Text.Trim(), txtEchoDept.Text.Trim())
            AppendEchoLog(r.Output)
            If r.ExitCode <> 0 Then
                MessageBox.Show(Me, "inventory_export.py exited with code " & r.ExitCode.ToString(), "Echo.Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private Sub btnEchoValidate_Click(sender As Object, e As EventArgs) Handles btnEchoValidate.Click
        Try
            If String.IsNullOrWhiteSpace(txtEchoOutput.Text) OrElse Not File.Exists(txtEchoOutput.Text.Trim()) Then
                MessageBox.Show(Me, "The ""Export result"" file must exist (run export first or pick a CSV with a UPCA column).", "Echo.Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim p = txtEchoOutput.Text.Trim()
            Dim invalidOut = Path.Combine(Path.GetDirectoryName(p), Path.GetFileNameWithoutExtension(p) & "_invalid.csv")
            Dim r = EchoConvertRunner.RunValidateUpca(p, invalidOut)
            AppendEchoLog(r.Output)
            If r.ExitCode <> 0 Then
                MessageBox.Show(Me, "validate_upca_check.py exited with code " & r.ExitCode.ToString(), "Echo.Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private Sub btnEchoExtract_Click(sender As Object, e As EventArgs) Handles btnEchoExtract.Click
        Try
            If String.IsNullOrWhiteSpace(txtEchoInput.Text) OrElse Not File.Exists(txtEchoInput.Text.Trim()) Then
                MessageBox.Show(Me, "Choose an existing raw inventory CSV file.", "Echo.Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim root = EchoConvertRunner.GetEchoConvertRoot()
            Dim extracted = Path.Combine(root, "source", "extracted.csv")
            Directory.CreateDirectory(Path.GetDirectoryName(extracted))
            Dim r = EchoConvertRunner.RunExtractInventory(txtEchoInput.Text.Trim(), extracted, txtEchoDept.Text.Trim())
            AppendEchoLog(r.Output)
            If r.ExitCode <> 0 Then
                MessageBox.Show(Me, "extract_inventory.py exited with code " & r.ExitCode.ToString(), "Echo.Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private Sub btnEchoAddUpca_Click(sender As Object, e As EventArgs) Handles btnEchoAddUpca.Click
        Try
            Dim root = EchoConvertRunner.GetEchoConvertRoot()
            Dim extracted = Path.Combine(root, "source", "extracted.csv")
            Dim withUpca = Path.Combine(root, "result", "extracted_with_upca.csv")
            If Not File.Exists(extracted) Then
                MessageBox.Show(Me, "Run ""Extract only"" first (expected: " & extracted & ").", "Echo.Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Directory.CreateDirectory(Path.Combine(root, "result"))
            Dim r = EchoConvertRunner.RunAddUpca(extracted, withUpca, txtEchoDept.Text.Trim())
            AppendEchoLog(r.Output)
            If r.ExitCode <> 0 Then
                MessageBox.Show(Me, "add_upca.py exited with code " & r.ExitCode.ToString(), "Echo.Convert", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private Sub lnkEchoGithub_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles lnkEchoGithub.LinkClicked
        Try
            Process.Start(New ProcessStartInfo("https://github.com/exestiel/Echo.Convert") With {.UseShellExecute = True})
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private splitOverlayPending As Boolean

    Private Sub SplitContainer1_ChromePaint(sender As Object, e As PaintEventArgs) Handles SplitContainer1.Paint
        ScheduleSplitContainerChromeOverlay()
    End Sub

    Private Sub SplitContainer1_ChromeResize(sender As Object, e As EventArgs) Handles SplitContainer1.Resize
        ScheduleSplitContainerChromeOverlay()
    End Sub

    Private Sub ScheduleSplitContainerChromeOverlay()
        If Not IsHandleCreated Then Return
        If splitOverlayPending Then Return
        splitOverlayPending = True
        BeginInvoke(New MethodInvoker(Sub()
                                          splitOverlayPending = False
                                          PaintSplitContainerDarkEdges()
                                      End Sub))
    End Sub

    Private Sub PaintSplitContainerDarkEdges()
        If Not SplitContainer1.IsHandleCreated Then Return
        Try
            Using g = SplitContainer1.CreateGraphics()
                g.SmoothingMode = SmoothingMode.None
                g.PixelOffsetMode = PixelOffsetMode.Half
                Dim cw = SplitContainer1.ClientSize.Width
                Dim ch = SplitContainer1.ClientSize.Height
                Dim t = Math.Max(6, Math.Min(12, CInt(Math.Round(SplitContainer1.DeviceDpi / 20.0))))
                Dim c48 = Color.FromArgb(48, 48, 48)
                Using b As New SolidBrush(c48)
                    g.FillRectangle(b, 0, ch - t, cw, t)
                    g.FillRectangle(b, 0, 0, t, ch)
                    g.FillRectangle(b, cw - t, 0, t, ch)
                End Using
            End Using
        Catch
        End Try
    End Sub

    Private Sub ShowCurrentLocalImage()
        Try

            'create the folder if they dont exist

            Dim path = GetProductImageFilePath(txtBarcodelookup.Text.Trim())
            If System.IO.File.Exists(path) Then
                picGooglePickPreview.ImageLocation = path
                picGooglePickPreview.SizeMode = PictureBoxSizeMode.Zoom
                picGooglePickPreview.Refresh()
                'Timer1.Stop()

                'If txtPackSku.Text = String.Empty Then
                '    txtPackSku.Focus()
                'End If
            Else

                ''now keep checking for logitech picture
                'ProgressPanel3.Visible = True
                'ProgressPanel3.IsRunning = True

                ''now check the logitech folder path for a new image
                'Dim folderPath_Camera As String = My.Computer.FileSystem.SpecialDirectories.MyPictures & "\ShoppingCart_New\"
                'Dim files() As String = IO.Directory.GetFiles(folderPath_Camera)
                'For Each file As String In files
                '    ' Do work, example
                '    Dim text As String = IO.File.ReadAllText(file)
                'Next

                ''now if 
                'If files.Count > 0 Then
                '    Dim FileFromCamera As String = files(0).ToString
                '    Dim FileToShoppingCart As String = folderPath & txtBarcodelookup.Text & ".jpg"
                '    'now move this file to folderpath and rename it
                '    My.Computer.FileSystem.MoveFile(FileFromCamera,
                '                                    FileToShoppingCart,
                '                                    FileIO.UIOption.AllDialogs,
                '                                    FileIO.UICancelOption.ThrowException)

                '    pView.ImageLocation = folderPath & txtBarcodelookup.Text & ".jpg"
                '    pView.SizeMode = PictureBoxSizeMode.Zoom
                '    pView.Refresh()
                '    'Timer1.Stop()


                '    'ProgressPanel3.Visible = False
                '    'ProgressPanel3.IsRunning = False

                '    'If txtPackSku.Text = String.Empty Then
                '    '    txtPackSku.Focus()
                '    'End If

                'End If


            End If




        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub NotifyDatabaseConfigurationNeeded(detail As String)
        MessageBox.Show(detail, "Database connection", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        TabControl1.SelectedIndex = 1
        cmdConfigureDatabaseConnection.Focus()
    End Sub

    Private Sub cmdSearchBL_Click(sender As Object, e As EventArgs) Handles cmdSearchBL.Click
        Try
            If FlowLayoutPanel2.Controls.Count > 0 Then
                ClearControls()
            End If

            If String.IsNullOrWhiteSpace(txtBarcodelookup.Text) Then
                txtMessage.Text = "Enter a barcode first."
                Exit Sub
            End If

            If String.IsNullOrWhiteSpace(conn_string) Then
                txtMessage.Text = "Configure the database on the Settings tab."
                NotifyDatabaseConfigurationNeeded("Add your SQL Server connection on the Settings tab.")
                Exit Sub
            End If

            ProgressPanel3.Show()
            ProgressPanel3.BringToFront()

            Dim dt As DataTable = GetItem(txtBarcodelookup.Text.Trim)
            If dt.Rows.Count > 0 Then
                picGooglePickPreview.ImageLocation = ""
                txtBarcodelookup.SelectAll()
                txtBarcodelookup.Focus()

                ShowCurrentLocalImage()

                txtMessage.Text = "Item found — loading Google Images…"
                ProgressPanel3.Hide()
            Else
                picGooglePickPreview.ImageLocation = ""
                txtMessage.Text = "Item not found."
                txtBarcodelookup.SelectAll()
                txtBarcodelookup.Focus()
                ProgressPanel3.Hide()
                ProgressPanel3.Hide()
                Exit Sub
            End If

            'now look to see if the image already exists in the local folder



            'Dim UPCCode As String = txtBarcodelookup.Text.Trim

            ''If SmallUPC = False Then
            ''    UPCCode = txtUPC.Text.Trim()
            ''Else
            ''    SmallUPC = False
            ''    UPCCode = TextBox1.Text.Trim()

            ''End If

            'Dim formtedtext As String = String.Format("https://www.barcodelookup.com/restapi?barcode={0}&formatted=y&key=35vd9lmhk8uwjcxoricmwhy2lynwiv", UPCCode)
            'Dim req As Net.HttpWebRequest = Net.WebRequest.Create(formtedtext)
            'ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12
            'Dim response As Net.WebResponse = req.GetResponse
            'Dim stream As System.IO.Stream = response.GetResponseStream
            'Dim buffer As Byte() = New Byte(1000) {}
            'Dim data As New List(Of Byte)
            'Dim bytesRead = stream.Read(buffer, 0, buffer.Length)

            'Do Until bytesRead = 0
            '    For i = 0 To bytesRead - 1
            '        data.Add(buffer(i))
            '    Next

            '    bytesRead = stream.Read(buffer, 0, buffer.Length)
            'Loop

            'Dim resp As String
            'resp = System.Text.Encoding.UTF8.GetString(data.ToArray)
            'If resp.Contains(": []") Then
            '    ProgressPanel3.Hide()
            '    TabControl1.SelectedIndex = 1
            '    'Button2_Click(Nothing, Nothing)
            '    Exit Sub
            'End If

            'Dim s As Object

            'Dim jss As New JavaScriptSerializer()
            'Dim dict As Dictionary(Of Object, Object) = jss.Deserialize(Of Dictionary(Of Object, Object))(resp)

            's = dict("result")(0)("images")

            'For value As Integer = 0 To 5
            '    Dim url As String
            '    Try
            '        url = s(value)

            '    Catch ex As Exception
            '        If value = 0 Then
            '            TabControl1.SelectedIndex = 1
            '            'Button2_Click(Nothing, Nothing)
            '            Exit Sub
            '            'txtMessage.Text = "No images found on WEB API"
            '            'ProgressPanel3.Show()
            '            ProgressPanel3.Hide()
            '            ProgressPanel3.Hide()
            '            'For Each c As Control In FlowLayoutPanel2.Controls
            '            '    If TypeOf (c) Is PictureBox Then
            '            '        Dim pi As PictureBox = c
            '            '        pi.Image = Nothing
            '            '    End If
            '            'Next
            '        End If

            '        Exit For
            '    End Try

            '    'ProgressPanel3.Show()
            '    ProgressPanel3.Hide()
            '    ProgressPanel3.Hide()

            '    Dim tClient As WebClient = New WebClient
            '    Dim tImage As Bitmap = Bitmap.FromStream(New MemoryStream(tClient.DownloadData(url)))
            '    CopyPicturebox(FlowLayoutPanel2, value, tImage, url)
            'Next
            'response.Close()
            'stream.Close()

            cmdSearchGoogle_Click(Nothing, Nothing)

        Catch ex As SqlException
            ProgressPanel3.Hide()
            ProgressPanel3.Hide()
            txtMessage.Text = "Could not connect to the database."
            NotifyDatabaseConfigurationNeeded("Unable to reach the database. Verify your SQL Server settings on the Settings tab." & vbCrLf & vbCrLf & ex.Message)
        Catch ex As Exception
            ProgressPanel3.Hide()
            ProgressPanel3.Hide()
            MessageBox.Show(ex.Message, "Barcode search", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub
    Private Sub CopyPicturebox(ByVal controladd As FlowLayoutPanel, ByVal no As String, ByRef i As Bitmap, ByVal imgurl As String)
        Dim pnl As PictureBox = New PictureBox()
        'pnl.Location = New Point(x, y)
        pnl.Size = controladd.Size
        pnl.Visible = True
        pnl.Name = "picbox" & no
        pnl.BorderStyle = BorderStyle.None
        pnl.Tag = imgurl
        pnl.Image = i
        pnl.SizeMode = PictureBoxSizeMode.StretchImage
        AddHandler pnl.Click, AddressOf Me.pnl_Click

        controladd.Controls.Add(pnl)
    End Sub
    Private Sub ClearControls()
        Try

            For i As Integer = FlowLayoutPanel2.Controls.Count - 1 To 0 Step -1
                If TypeOf FlowLayoutPanel2.Controls(i) Is PictureBox Then
                    FlowLayoutPanel2.Controls.RemoveAt(i)
                End If
            Next

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private Sub pnl_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
        Try


            'delete the old image first
            'delete the image and start the timer
            Dim FileToShoppingCart As String = GetProductImageFilePath(txtBarcodelookup.Text.Trim())
            If System.IO.File.Exists(FileToShoppingCart) Then
                My.Computer.FileSystem.DeleteFile(FileToShoppingCart)
            End If

            'If Timer1.Enabled = False Then
            '    Timer1.Start()
            'End If

            Dim pnl As PictureBox = sender
            pnl.BorderStyle = BorderStyle.FixedSingle
            'Dim c As Control = DirectCast(DirectCast(sender, ToolStripMenuItem).Owner, ContextMenuStrip).SourceControl
            'Dim picBox = DirectCast(c, PictureBox)
            Dim tClient As WebClient = New WebClient
            Dim tImage As Bitmap = Bitmap.FromStream(New MemoryStream(tClient.DownloadData(pnl.Tag.ToString())))
            Dim folderPath_Camera As String = GetProductImageFilePath(txtBarcodelookup.Text.Trim())

            tImage.Save(folderPath_Camera, System.Drawing.Imaging.ImageFormat.Jpeg)

            txtMessage.Text = "Image Saved Successfully"
            txtBarcodelookup.SelectAll()
            txtBarcodelookup.Focus()

            'MsgBox("Your Image Save Successfully", MsgBoxStyle.DefaultButton1, "Success")

            'now start the resize and crop
            'resizeimage(folderPath_Camera)

            'load the image
            ShowCurrentLocalImage()
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private Sub resizeimage(ByVal imagepath As String)
        Try
            Dim image As Image = Image.FromFile(imagepath)
            Dim maxheight As Integer = 337

            If image.Height <> maxheight Then
                Dim ratio As Double = CDbl(image.Width) / CDbl(image.Height)
                Dim newHeight As Integer = maxheight
                Dim newWidth As Integer = CInt(Math.Round(newHeight * ratio))

                Using newImage As Bitmap = New Bitmap(newWidth, newHeight)
                    Using graphics As Graphics = Graphics.FromImage(newImage)
                        graphics.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
                        graphics.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
                        graphics.SmoothingMode = Drawing2D.SmoothingMode.HighQuality
                        graphics.DrawImage(image, 0, 0, newWidth, newHeight)
                    End Using

                    ' Save the new image to the disk
                    'My.Computer.FileSystem.SpecialDirectories.MyPictures & "\DoorDash\" & txtBarcodelookup.Text.Trim() & ".jpeg"

                    newImage.Save(My.Computer.FileSystem.SpecialDirectories.MyPictures & "\DoorDash_Resize\" & txtBarcodelookup.Text.Trim() & ".jpeg", System.Drawing.Imaging.ImageFormat.Jpeg)
                End Using
            End If


            'SaveFinalImage(My.Computer.FileSystem.SpecialDirectories.MyPictures & "\DoorDash_Resize\" & txtBarcodelookup.Text.Trim() & ".jpeg")

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    'Private Sub SaveFinalImage(ByVal imagepath As String)
    '    Try

    '        Dim imagehere As Image = Image.FromFile(imagepath)

    '        Dim pointx, pointy As Integer
    '        Dim desiredw, desiredh As Integer
    '        desiredh = imagehere.Height
    '        desiredw = imagehere.Width

    '        pointx = (600 - desiredw) / 2
    '        pointy = (337 - desiredh) / 2

    '        Dim bmp As Bitmap = New Bitmap(600, 337)

    '        'PictureBox1.Image = bmp
    '        Using g As Graphics = Graphics.FromImage(bmp)
    '            g.Clear(Color.White)

    '            g.DrawImage(imagehere, pointx, pointy, desiredw, desiredh)
    '        End Using
    '        'PictureBox1.Image = bmp
    '        'txtBarcodelookup.Text.Trim()
    '        Dim ItemNumber As Integer = txtItemNumber.Value
    '        bmp.Save(My.Computer.FileSystem.SpecialDirectories.MyPictures & "\DoorDash_Post\" & ItemNumber & "-" & txtBarcodelookup.Text.Trim() & ".jpeg", System.Drawing.Imaging.ImageFormat.Jpeg)
    '        txtItemNumber.Value = txtItemNumber.Value + 1
    '        txtBarcodelookup.Text = "Image created successfully"
    '        'txtBarcodelookup.SelectAll()
    '        'txtBarcodelookup.SelectAll()
    '        TabControl1.SelectedIndex = 0
    '        txtBarcodelookup.Focus()
    '        txtBarcodelookup.SelectAll()
    '    Catch ex As Exception
    '        MessageBox.Show(ex.Message)
    '    End Try
    'End Sub


    Private Sub btnGoogleGet_Click(sender As Object, e As EventArgs) Handles btnGoogleGet.Click
        FlowLayoutPanel2.Controls.Clear()
        ProgressPanel3.Show()
        GetImages(txtBarcodelookup.Text.Trim(), 15, "0")
    End Sub


    Public Sub GetImages(ByVal serval As String, ByVal totrec As String, ByVal strindx As Integer)
        Dim ArrResult As ArrayList = New ArrayList
        Dim strurl As String
        strurl = String.Format("http://images.google.com/images?q={0}&ndsp={1}&start={2}&filter=0&safe=moderate", serval, totrec, strindx)

        Dim req As Net.HttpWebRequest = Net.WebRequest.Create(strurl)
        Dim response As Net.WebResponse = req.GetResponse
        Dim stream As Stream = response.GetResponseStream

        Dim reader As StreamReader = New StreamReader(stream)
        Dim resdata As String

        resdata = reader.ReadToEnd()

        Dim imgScrs As List(Of String) = New List(Of String)
        Dim doc As HtmlDocument = New HtmlDocument
        doc.LoadHtml(resdata)

        Try
            Dim nodes = doc.DocumentNode.SelectNodes("//img[@src]")

            For Each img In nodes
                Dim att As HtmlAttribute = img.Attributes("src")
                imgScrs.Add(att.Value)
                If imgScrs.Count >= totrec Then
                    Exit For
                End If
            Next

            ProgressPanel3.Hide()
        Catch ex As Exception
            txtMessage2.Text = "There are no more images."
            txtMessage.Text = "There are no more images."
            ProgressPanel3.Hide()
            Return
        End Try



        response.Close()
        stream.Close()

        For value As Integer = 0 To imgScrs.Count - 1

            If imgScrs(value).ToString.Contains("http") Then
                Dim tClient As WebClient = New WebClient

                Dim tImage As Bitmap = Bitmap.FromStream(New MemoryStream(tClient.DownloadData(imgScrs(value))))


                'CopyPicturebox2(FlowLayoutPanel2, value, tImage)
            End If

        Next

    End Sub

    'Private Sub CopyPicturebox2(ByVal controladd As FlowLayoutPanel, ByVal no As String, ByRef i As Bitmap)
    '    Dim pnl As PictureBox = New PictureBox()
    '    'pnl.Location = New Point(x, y)
    '    pnl.Size = i.Size
    '    pnl.Visible = True
    '    pnl.Name = "picbox" & no
    '    pnl.BorderStyle = BorderStyle.None
    '    'pnl.Tag = imgurl
    '    pnl.Image = i
    '    pnl.SizeMode = PictureBoxSizeMode.Zoom
    '    AddHandler pnl.Click, AddressOf Me.pnl2_Click

    '    controladd.Controls.Add(pnl)
    'End Sub
    'Private Sub pnl2_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)

    '    'delete the old image first
    '    'delete the image and start the timer
    '    Dim folderPath As String = My.Computer.FileSystem.SpecialDirectories.MyPictures & "\DoorDash_Temp\"
    '    Dim FileToShoppingCart As String = folderPath & txtBarcodelookup.Text & ".jpg"
    '    pView.ImageLocation = ""
    '    If System.IO.File.Exists(FileToShoppingCart) Then
    '        My.Computer.FileSystem.DeleteFile(FileToShoppingCart)
    '    End If



    '    Dim pnl As PictureBox = sender
    '    pnl.BorderStyle = BorderStyle.FixedSingle
    '    'Dim c As Control = DirectCast(DirectCast(sender, ToolStripMenuItem).Owner, ContextMenuStrip).SourceControl
    '    'Dim picBox = DirectCast(c, PictureBox)
    '    'Dim tClient As WebClient = New WebClient
    '    'Dim tImage As Bitmap = Bitmap.FromStream(New MemoryStream(tClient.DownloadData(pnl.Tag.ToString())))
    '    Dim folderPath_Camera As String = My.Computer.FileSystem.SpecialDirectories.MyPictures & "\DoorDash_Temp\" & txtBarcodelookup.Text.Trim() & ".jpeg"

    '    'tImage.Save(folderPath_Camera, System.Drawing.Imaging.ImageFormat.Jpeg)
    '    Dim c As Control = sender
    '    Dim picBox = DirectCast(c, PictureBox)
    '    picBox.Image.Save(folderPath_Camera, System.Drawing.Imaging.ImageFormat.Jpeg)


    '    txtMessage2.Text = "Image Saved Successfully"

    '    'now start the resize and crop
    '    resizeimage(folderPath_Camera)


    '    'goback to main screen
    '    TabControl1.SelectedIndex = 0
    '    'MsgBox("Your Image Save Successfully", MsgBoxStyle.DefaultButton1, "Success")
    'End Sub



    'Private Sub txtBarcodelookup_DoubleClick(sender As Object, e As EventArgs) Handles txtBarcodelookup.DoubleClick
    '    txtBarcodelookup.Clear()
    '    txtBarcodelookup.Text = Clipboard.GetText
    '    cmdSearchBL_Click(Nothing, Nothing)
    'End Sub

    Private Sub TabPage2_DoubleClick(sender As Object, e As EventArgs) Handles TabPage2.DoubleClick


        MessageBox.Show("You charm with a smile that outshines the sun :)")

        Write_Trace_2("entered")




        'Dim userMsg As String
        'userMsg = Microsoft.VisualBasic.InputBox("What's the PIN?", "Message Entry Form", "Hint: Anniversary :)")
        'If userMsg = "04" Then
        '    Write_Trace_2("pin correct")
        '    'I love this. You're really smart. Now do you have Ears?
        '    Dim result As DialogResult = MessageBox.Show("I love this. You're really smart. Now do you have Ears?", "Question?", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        '    If result = DialogResult.No Then
        '        MessageBox.Show("Great! Now that it's just us, turn up your volume :)")
        '        Dim appPath As String = Application.StartupPath() & "\frank.wav"
        '        'now play a sound
        '        My.Computer.Audio.Play(appPath, AudioPlayMode.WaitToComplete)

        '    End If


        'Else
        '    Write_Trace_2("pin not correct-" & userMsg.ToString)
        '    MessageBox.Show("Try Again :/")
        'End If
    End Sub

    Private Sub Write_Trace_2(ByVal Msg As String)
        Dim appPath As String = Application.StartupPath()

        Dim strFile As String = appPath & "\Trace_" & DateTime.Today.ToString("dd-MMM-yyyy") & ".txt"
        Dim str As String = Msg


        Dim sw As StreamWriter
        Try
            If (Not File.Exists(strFile)) Then
                sw = File.CreateText(strFile)
                sw.WriteLine("Start Trace Log for today")
            Else
                sw = File.AppendText(strFile)
            End If
            'sw.WriteLine(DateTime.Now)
            sw.WriteLine(DateTime.Today & "  " & Now.ToString(“HH:mm:ss.fff”) & " - " & str)
            sw.Close()
        Catch ex As IOException
            MsgBox("Error writing to log file.")
        End Try
    End Sub










    Public Sub ResponsiveSleep(ByRef iMilliSeconds As Integer)
        Dim i As Integer, iHalfSeconds As Integer = iMilliSeconds / 500
        For i = 1 To iHalfSeconds
            Threading.Thread.Sleep(500) : Application.DoEvents()
        Next i
    End Sub

    Public Sub LeftClick()
        mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0)
        Thread.Sleep(100) 'Wait required
        mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, 0)
    End Sub

    Dim MSelection As String
    'Name
    'SavePhoto
    'SelectFile
    'FileName




    Private Sub cmdFilePosition_Click(sender As Object, e As EventArgs) Handles cmdFilePosition.Click
        My.Settings.FilePosition = txtPOSSelectFile.Text
        My.Settings.Save()
    End Sub

    Private Shared Sub ResetSqlConnection()
        If sql_conn IsNot Nothing Then
            Try
                If sql_conn.State = ConnectionState.Open Then
                    sql_conn.Close()
                End If
            Catch
            End Try
            sql_conn.Dispose()
            sql_conn = Nothing
        End If
    End Sub

    Private Sub RefreshDatabaseConnectionStatus()
        Dim s = My.Settings.DatabaseConnectionString.Trim()
        If s.Length = 0 Then
            lblDatabaseStatus.Text = "Not configured."
            Return
        End If
        Try
            Dim b As New SqlConnectionStringBuilder(s)
            Dim auth As String = If(b.IntegratedSecurity, "Windows authentication", "SQL Server authentication")
            lblDatabaseStatus.Text = "Server: " & b.DataSource & "   Database: " & b.InitialCatalog & "   (" & auth & ")"
        Catch
            lblDatabaseStatus.Text = "Connection is saved but could not be summarized."
        End Try
    End Sub

    Private Sub cmdConfigureDatabaseConnection_Click(sender As Object, e As EventArgs) Handles cmdConfigureDatabaseConnection.Click
        Using dlg As New DatabaseConnectionForm()
            dlg.ConnectionString = My.Settings.DatabaseConnectionString
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                My.Settings.DatabaseConnectionString = dlg.ConnectionString
                My.Settings.Save()
                conn_string = My.Settings.DatabaseConnectionString.Trim()
                ResetSqlConnection()
                RefreshDatabaseConnectionStatus()
            End If
        End Using
    End Sub

    ''' <summary>Resolved folder; default My Pictures\ShoppingCart when setting is empty.</summary>
    Private Function GetProductImageFolder() As String
        Dim s = My.Settings.ProductImageFolder.Trim()
        If s.Length = 0 Then
            Return Path.Combine(My.Computer.FileSystem.SpecialDirectories.MyPictures, "ShoppingCart")
        End If
        Return Path.GetFullPath(s)
    End Function

    Private Sub EnsureProductImageFolderExists()
        Try
            Directory.CreateDirectory(GetProductImageFolder())
        Catch
        End Try
    End Sub

    Private Function SanitizeUpcFileName(upc As String) As String
        Dim invalid = Path.GetInvalidFileNameChars()
        Dim s = upc.Trim()
        For Each c In invalid
            s = s.Replace(c, "_"c)
        Next
        Return s
    End Function

    Private Function GetProductImageFilePath(upc As String) As String
        Return Path.Combine(GetProductImageFolder(), SanitizeUpcFileName(upc) & ".jpeg")
    End Function

    Private Sub RefreshProductImageFolderStatus()
        lblProductImageFolderStatus.Text = "Saving to: " & GetProductImageFolder()
    End Sub

    Private Sub cmdBrowseProductImageFolder_Click(sender As Object, e As EventArgs) Handles cmdBrowseProductImageFolder.Click
        Try
            FolderBrowserDialogProductImage.SelectedPath = GetProductImageFolder()
            If FolderBrowserDialogProductImage.ShowDialog(Me) = DialogResult.OK Then
                txtProductImageFolder.Text = FolderBrowserDialogProductImage.SelectedPath
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Browse folder", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub cmdSaveProductImageFolder_Click(sender As Object, e As EventArgs) Handles cmdSaveProductImageFolder.Click
        My.Settings.ProductImageFolder = txtProductImageFolder.Text.Trim()
        My.Settings.Save()
        RefreshProductImageFolderStatus()
        EnsureProductImageFolderExists()
    End Sub









    ''' <summary>Same RGB as WebView22 DefaultBackgroundColor (24,24,24); shown until the first Google search navigates away.</summary>
    Private Const WebViewIdleHtml As String = "<!DOCTYPE html><html><head><meta charset=""utf-8""/><style>html,body{margin:0;height:100%;background:#181818;color:#b0b0b0;font:14px 'Segoe UI',sans-serif;display:flex;align-items:center;justify-content:center;text-align:center;padding:16px;}</style></head><body>Enter a barcode and search to load Google Images.</body></html>"

    Private Async Sub WebView22_CoreWebView2InitializationCompleted(sender As Object, e As CoreWebView2InitializationCompletedEventArgs) Handles WebView22.CoreWebView2InitializationCompleted
        If Not e.IsSuccess Then Return
        Try
            WebView22.DefaultBackgroundColor = Color.FromArgb(24, 24, 24)
            AddHandler WebView22.CoreWebView2.WebMessageReceived, AddressOf CoreWebView2_WebMessageReceived
            AddHandler WebView22.CoreWebView2.NewWindowRequested, AddressOf CoreWebView2_NewWindowRequested
            Dim js As String = "document.addEventListener('click',function(e){var t=e.target;if(!t)return;var img=(t.tagName&&t.tagName.toUpperCase()==='IMG')?t:(t.closest?t.closest('img'):null);if(!img)return;var u=(img.currentSrc||img.src||'').trim();if(!u)return;var low=u.toLowerCase();if(low.indexOf('blob:')===0||low.indexOf('data:')===0)return;try{window.chrome.webview.postMessage(u);}catch(x){}},true);"
            Await WebView22.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(js)
            If Not webViewSkipIdlePage Then
                WebView22.CoreWebView2.NavigateToString(WebViewIdleHtml)
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message, "WebView2 setup", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub CoreWebView2_WebMessageReceived(sender As Object, e As CoreWebView2WebMessageReceivedEventArgs)
        Dim url As String = Nothing
        Try
            url = e.TryGetWebMessageAsString()
        Catch
            Return
        End Try
        If String.IsNullOrWhiteSpace(url) Then Return
        Dim u = url.Trim()
        Dim ul = u.ToLowerInvariant()
        If ul.StartsWith("blob:") OrElse ul.StartsWith("data:") Then Return
        BeginInvoke(Sub()
                        txtGooglePickUrl.Text = u
                        StartGooglePickPreviewLoad(u)
                    End Sub)
    End Sub

    Private Sub StartGooglePickPreviewLoad(url As String)
        If String.IsNullOrWhiteSpace(url) Then Return
        Dim ul = url.Trim().ToLowerInvariant()
        If ul.StartsWith("blob:") OrElse ul.StartsWith("data:") Then Return

        If googlePickPreviewLoadCts IsNot Nothing Then
            googlePickPreviewLoadCts.Cancel()
            googlePickPreviewLoadCts.Dispose()
        End If
        googlePickPreviewLoadCts = New CancellationTokenSource()
        Dim token = googlePickPreviewLoadCts.Token
        Dim urlCopy = url.Trim()
        Task.Run(Sub()
                     Try
                         Dim bytes = DownloadUrlBytesWithBrowserHeaders(urlCopy)
                         token.ThrowIfCancellationRequested()
                         Dim bmp As Bitmap = Nothing
                         Using mi As New MagickImage(bytes)
                             mi.Format = MagickFormat.Png
                             Using msPng As New MemoryStream()
                                 mi.Write(msPng)
                                 msPng.Position = 0
                                 Using tmp As New Bitmap(msPng)
                                     bmp = New Bitmap(tmp)
                                 End Using
                             End Using
                         End Using
                         token.ThrowIfCancellationRequested()
                         BeginInvoke(Sub()
                                         If token.IsCancellationRequested Then
                                             If bmp IsNot Nothing Then bmp.Dispose()
                                             Return
                                         End If
                                         txtMessage.Text = ""
                                         Dim oldImg = picGooglePickPreview.Image
                                         picGooglePickPreview.Image = bmp
                                         If oldImg IsNot Nothing Then oldImg.Dispose()
                                     End Sub)
                     Catch
                         BeginInvoke(Sub()
                                         If Not token.IsCancellationRequested Then
                                             Dim oldImg = picGooglePickPreview.Image
                                             picGooglePickPreview.Image = Nothing
                                             If oldImg IsNot Nothing Then oldImg.Dispose()
                                             txtMessage.Text = "Preview unavailable for this image. Try another result, or use Confirm if download still works."
                                         End If
                                     End Sub)
                     End Try
                 End Sub)
    End Sub

    ''' <summary>Clears WebView-picked URL, preview image, and any in-flight preview download.</summary>
    Private Sub ClearGooglePickSelection()
        txtGooglePickUrl.Clear()
        If googlePickPreviewLoadCts IsNot Nothing Then
            googlePickPreviewLoadCts.Cancel()
            googlePickPreviewLoadCts.Dispose()
            googlePickPreviewLoadCts = Nothing
        End If
        picGooglePickPreview.ImageLocation = Nothing
        Dim oldImg = picGooglePickPreview.Image
        picGooglePickPreview.Image = Nothing
        If oldImg IsNot Nothing Then oldImg.Dispose()
    End Sub

    Private Sub cmdGooglePickConfirm_Click(sender As Object, e As EventArgs) Handles cmdGooglePickConfirm.Click
        Try
            If String.IsNullOrWhiteSpace(txtBarcodelookup.Text) Then
                MessageBox.Show("Enter a barcode first.", "Confirm image", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Dim url = txtGooglePickUrl.Text.Trim()
            If String.IsNullOrWhiteSpace(url) Then
                MessageBox.Show("Click an image in Google to select it, or use Save from clipboard URL.", "Confirm image", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Dim dest = GetProductImageFilePath(txtBarcodelookup.Text.Trim())
            SaveImageFromUrl(url, dest)
            ClearGooglePickSelection()
            txtBarcodelookup.Clear()
            txtMessage.Clear()
            txtBarcodelookup.Focus()
        Catch ex As WebException
            Dim detail = ex.Message
            Dim httpResp = TryCast(ex.Response, HttpWebResponse)
            If httpResp IsNot Nothing AndAlso httpResp.StatusCode = HttpStatusCode.Forbidden Then
                detail = "The image host blocked this download (403 Forbidden). Try another result from Google Images, or an image from a host that allows direct downloads."
            End If
            MessageBox.Show(detail, "Confirm image", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Confirm image", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub cmdGooglePickClear_Click(sender As Object, e As EventArgs) Handles cmdGooglePickClear.Click
        ClearGooglePickSelection()
    End Sub

    Private Sub CoreWebView2_NewWindowRequested(ByVal sender As Object, ByVal e As Microsoft.Web.WebView2.Core.CoreWebView2NewWindowRequestedEventArgs)
        e.Handled = True
    End Sub





    Public Sub SaveImageFromUrl(url As String, savePath As String)
        Dim data As Byte() = DownloadUrlBytesWithBrowserHeaders(url)
        Using stream As New MemoryStream(data)
            Using image As New MagickImage(stream)
                image.Format = MagickFormat.Jpeg
                image.Write(savePath)
            End Using
        End Using
    End Sub

    Private Sub Form1_KeyDown(sender As Object, e As KeyEventArgs) Handles Me.KeyDown
        'If e.KeyCode = Keys.F6 Then
        '    e.SuppressKeyPress = True
        '    'this button takes you to next its just lazy named to button 6 because i was lazy
        '    Button6_Click(Nothing, Nothing)
        'End If
    End Sub

    Private Sub WebView21_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.F6 Then
            e.SuppressKeyPress = True
            'this button takes you to next its just lazy named to button 6 because i was lazy
            'Button6_Click(Nothing, Nothing)
        End If
    End Sub


    'Public Async Sub SaveWebView2ImageAsJpegAsync(webView As Microsoft.Web.WebView2.WinForms.WebView2, filePath As String)
    '    ' You need to add reference to System.IO
    '    Using stream As New System.IO.MemoryStream()
    '        ' CapturePreviewAsync captures the current WebView2 content
    '        Await webView.CoreWebView2.CapturePreviewAsync(Microsoft.Web.WebView2.Core.CoreWebView2CapturePreviewImageFormat.Jpeg, stream)

    '        ' Save the image to a file
    '        Using fileStream As New System.IO.FileStream(filePath, System.IO.FileMode.Create)
    '            stream.Position = 0
    '            Await stream.CopyToAsync(fileStream)
    '        End Using
    '    End Using
    'End Sub


    Private Shared Function ExecuteSqlDataset(conn As SqlConnection, cmdType As CommandType, sql As String) As DataSet
        Using cmd As New SqlCommand(sql, conn)
            cmd.CommandType = cmdType
            Using da As New SqlDataAdapter(cmd)
                Dim ds As New DataSet()
                da.Fill(ds)
                Return ds
            End Using
        End Using
    End Function

    Public Shared Function GetItem(ByVal UPCCode As String) As DataTable
        Dim strSql As String = String.Format("Select ItemDescription, MfrItemNumber from Inventory where UPCCode='{0}'", UPCCode)

        Dim ds As DataSet = ExecuteSqlDataset(SqlConn, CommandType.Text, strSql)


        Return ds.Tables(0)
        ds.Dispose()
        If (SqlConn.State = ConnectionState.Open) Then
            SqlConn.Close()
        End If
    End Function

    Public Shared Function GetItemDes(ByVal UPCCode As String) As String

        Dim strSql As String = String.Format("Select ItemDescription from Inventory where UPCCode='{0}'", UPCCode)
        Dim ds As DataSet = ExecuteSqlDataset(SqlConn, CommandType.Text, strSql)
        If ds.Tables(0).Rows.Count > 0 Then

            If IsDBNull(ds.Tables(0).Rows(0)(0)) Then
                Return String.Empty
            Else
                Return Convert.ToString(ds.Tables(0).Rows(0)(0))
            End If

        Else
            Return String.Empty
        End If
        ds.Dispose()
        If (SqlConn.State = ConnectionState.Open) Then
            SqlConn.Close()
        End If



    End Function

    Public Shared ReadOnly Property SqlConn() As SqlConnection
        Get
            If sql_conn Is Nothing Then
                sql_conn = New SqlConnection(conn_string)
            End If
            If sql_conn.State <> System.Data.ConnectionState.Open Then
                sql_conn.Open()
            End If
            Return sql_conn
        End Get
    End Property

    Private Sub txtBarcodelookup_KeyDown(sender As Object, e As KeyEventArgs) Handles txtBarcodelookup.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            cmdSearchBL_Click(Nothing, Nothing)
        End If
    End Sub

    Private Sub cmdSearchGoogle_Click(sender As Object, e As EventArgs)
        Try
            webViewSkipIdlePage = True

            Dim StrSearch As String = txtBarcodelookup.Text.Trim()
            If chkUseitemDesc.IsOn Then
                StrSearch = Convert.ToString(GetItemDes(txtBarcodelookup.Text.Trim()))
            End If
            If String.IsNullOrWhiteSpace(StrSearch) Then
                txtMessage.Text = "Nothing to search."
                Return
            End If

            Dim encodedQ As String = Uri.EscapeDataString(StrSearch)
            Dim strurl As String = String.Format("https://www.google.com/search?tbm=isch&q={0}&safe=moderate", encodedQ)

            WebView22.Source = New Uri(strurl)
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private Sub cmdWebViewtoJPG_Click(sender As Object, e As EventArgs)
        Try
            Dim folderPath_Camera As String = GetProductImageFilePath(txtBarcodelookup.Text.Trim())

            Dim path As String = Clipboard.GetText
            SaveImageFromUrl(path, folderPath_Camera)
            'now start the resize and crop
            'resizeimage(folderPath_Camera)

            'SaveWebView2ImageAsJpegAsync(WebView21, "C:\path\to\save\image.jpg")

            ShowCurrentLocalImage()
            txtMessage.Text = "Image Saved Successfully"
            txtBarcodelookup.SelectAll()
            txtBarcodelookup.Focus()
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private Sub Form1_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        txtBarcodelookup.Focus()

    End Sub

    Private Sub cmdeDeleteImage_Click(sender As Object, e As EventArgs) Handles cmdeDeleteImage.Click
        Try

            'create the folder if they dont exist

            'first check to see if we have this picture already in the folder
            Dim delPath = GetProductImageFilePath(txtBarcodelookup.Text.Trim())
            If System.IO.File.Exists(delPath) Then
                System.IO.File.Delete(delPath)
                picGooglePickPreview.ImageLocation = Nothing
                ' picGooglePickPreview.SizeMode = PictureBoxSizeMode.Zoom
                picGooglePickPreview.Refresh()
                'Timer1.Stop()

                'If txtPackSku.Text = String.Empty Then
                '    txtPackSku.Focus()
                'End If
            Else

                txtMessage.Text = "No image found"

            End If




        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
End Class
