Imports System.Diagnostics
Imports System.IO
Imports System.Text
Imports System.Windows.Forms

''' <summary>
''' Runs Echo.Convert Python scripts from the bundled EchoConvert folder (same layout as
''' <see href="https://github.com/exestiel/Echo.Convert"/>).
''' Requires Python 3.11+ with <c>py</c> or <c>python</c> on PATH.
''' </summary>
Friend NotInheritable Class EchoConvertRunner

    Private Sub New()
    End Sub

    Friend Shared Function GetEchoConvertRoot() As String
        Return Path.Combine(Application.StartupPath, "EchoConvert")
    End Function

    Friend Shared Sub EnsureLayout()
        Dim root = GetEchoConvertRoot()
        Directory.CreateDirectory(Path.Combine(root, "scripts"))
        Directory.CreateDirectory(Path.Combine(root, "source"))
        Directory.CreateDirectory(Path.Combine(root, "result"))
    End Sub

    Friend Shared Function FindPythonExecutable() As String
        Dim names = {"py.exe", "python.exe", "python3.exe"}
        For Each name In names
            Dim found = FindOnPath(name)
            If found IsNot Nothing Then Return found
        Next
        Return Nothing
    End Function

    Private Shared Function FindOnPath(fileName As String) As String
        Dim pathVar = Environment.GetEnvironmentVariable("PATH")
        If String.IsNullOrEmpty(pathVar) Then Return Nothing
        For Each dirRaw In pathVar.Split(";"c)
            Dim dir = dirRaw.Trim()
            If dir.Length = 0 Then Continue For
            Dim candidate = Path.Combine(dir, fileName)
            If File.Exists(candidate) Then Return candidate
        Next
        Return Nothing
    End Function

    Private Shared Function IsPyLauncher(pythonPath As String) As Boolean
        Return String.Equals(Path.GetFileName(pythonPath), "py.exe", StringComparison.OrdinalIgnoreCase)
    End Function

    Private Shared Function QuotePath(path As String) As String
        Return """" & path.Trim() & """"
    End Function

    Friend Shared Function RunInventoryExport(inputCsv As String, outputCsv As String, deptCsv As String) As EchoRunResult
        Dim args = "-i " & QuotePath(inputCsv) & " -o " & QuotePath(outputCsv)
        If Not String.IsNullOrWhiteSpace(deptCsv) AndAlso File.Exists(deptCsv) Then
            args &= " --dept-file " & QuotePath(deptCsv)
        End If
        Return RunScript("inventory_export.py", args)
    End Function

    Friend Shared Function RunValidateUpca(inputCsv As String, invalidOutCsv As String) As EchoRunResult
        Dim args = "-i " & QuotePath(inputCsv) & " -o " & QuotePath(invalidOutCsv)
        Return RunScript("validate_upca_check.py", args)
    End Function

    Friend Shared Function RunExtractInventory(inputCsv As String, outputCsv As String, deptCsv As String) As EchoRunResult
        Dim args = "-i " & QuotePath(inputCsv) & " -o " & QuotePath(outputCsv)
        If Not String.IsNullOrWhiteSpace(deptCsv) AndAlso File.Exists(deptCsv) Then
            args &= " --dept-file " & QuotePath(deptCsv)
        End If
        Return RunScript("extract_inventory.py", args)
    End Function

    Friend Shared Function RunAddUpca(inputCsv As String, outputCsv As String, deptCsv As String) As EchoRunResult
        Dim args = "-i " & QuotePath(inputCsv) & " -o " & QuotePath(outputCsv)
        If Not String.IsNullOrWhiteSpace(deptCsv) AndAlso File.Exists(deptCsv) Then
            args &= " --dept-file " & QuotePath(deptCsv)
        End If
        Return RunScript("add_upca.py", args)
    End Function

    Private Shared Function RunScript(scriptFileName As String, scriptArguments As String) As EchoRunResult
        Dim result As New EchoRunResult()
        EnsureLayout()
        Dim root = GetEchoConvertRoot()
        Dim script = Path.Combine(root, "scripts", scriptFileName)
        If Not File.Exists(script) Then
            result.ExitCode = 1
            result.Output = "Missing script: " & script
            Return result
        End If

        Dim py = FindPythonExecutable()
        If py Is Nothing Then
            result.ExitCode = 1
            result.Output = "Python was not found on PATH. Install Python 3.11+ from python.org and ensure ""py"" or ""python"" is available."
            Return result
        End If

        Dim argBuilder As New StringBuilder()
        If IsPyLauncher(py) Then
            argBuilder.Append("-3 ")
        End If
        argBuilder.Append(QuotePath(script)).Append(" ").Append(scriptArguments)

        Dim psi As New ProcessStartInfo(py, argBuilder.ToString()) With {
            .WorkingDirectory = root,
            .UseShellExecute = False,
            .RedirectStandardOutput = True,
            .RedirectStandardError = True,
            .CreateNoWindow = True
        }

        Using proc As New Process()
            proc.StartInfo = psi
            Dim stdout As New StringBuilder()
            Dim stderr As New StringBuilder()
            AddHandler proc.OutputDataReceived, Sub(s, e) If e.Data IsNot Nothing Then stdout.AppendLine(e.Data)
            AddHandler proc.ErrorDataReceived, Sub(s, e) If e.Data IsNot Nothing Then stderr.AppendLine(e.Data)
            proc.Start()
            proc.BeginOutputReadLine()
            proc.BeginErrorReadLine()
            proc.WaitForExit()
            result.ExitCode = proc.ExitCode
            result.Output = stdout.ToString()
            If stderr.Length > 0 Then
                If result.Output.Length > 0 Then result.Output &= vbCrLf
                result.Output &= stderr.ToString()
            End If
        End Using

        Return result
    End Function

End Class

Friend NotInheritable Class EchoRunResult
    Public Property ExitCode As Integer
    Public Property Output As String
End Class
