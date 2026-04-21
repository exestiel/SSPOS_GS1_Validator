Imports System.Data.SqlClient
Imports System.Windows.Forms

''' <summary>
''' Structured SQL Server connection dialog (server, database, Windows vs SQL authentication).
''' </summary>
Public Class DatabaseConnectionForm
    Inherits Form

    Public Sub New()
        InitializeComponent()
        cboAuth.Items.Clear()
        cboAuth.Items.Add("Windows Authentication")
        cboAuth.Items.Add("SQL Server Authentication")
        cboAuth.SelectedIndex = 1
    End Sub

    ''' <summary>Gets or sets the connection string to edit or return.</summary>
    Public Property ConnectionString As String

    Private Sub DatabaseConnectionForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If String.IsNullOrWhiteSpace(ConnectionString) Then
            UpdateAuthUi()
            Return
        End If
        Try
            Dim b As New SqlConnectionStringBuilder(ConnectionString)
            txtServer.Text = b.DataSource
            txtDatabase.Text = b.InitialCatalog
            If b.IntegratedSecurity Then
                cboAuth.SelectedIndex = 0
                txtUserId.Clear()
                txtPassword.Clear()
            Else
                cboAuth.SelectedIndex = 1
                txtUserId.Text = b.UserID
                txtPassword.Text = b.Password
            End If
        Catch
            cboAuth.SelectedIndex = 1
        End Try
        UpdateAuthUi()
    End Sub

    Private Sub cboAuth_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboAuth.SelectedIndexChanged
        UpdateAuthUi()
    End Sub

    Private Sub UpdateAuthUi()
        Dim sqlAuth = (cboAuth.SelectedIndex = 1)
        lblUser.Enabled = sqlAuth
        txtUserId.Enabled = sqlAuth
        lblPassword.Enabled = sqlAuth
        txtPassword.Enabled = sqlAuth
    End Sub

    Private Const TestConnectTimeoutSeconds As Integer = 8

    ''' <summary>Opens SQL Server with a short connect timeout; does not change the string passed in.</summary>
    Private Shared Function TryOpenSqlConnection(connectionString As String, ByRef errorMessage As String) As Boolean
        errorMessage = Nothing
        Try
            Dim testB As New SqlConnectionStringBuilder(connectionString) With {
                .ConnectTimeout = TestConnectTimeoutSeconds
            }
            Using conn As New SqlConnection(testB.ConnectionString)
                conn.Open()
            End Using
            Return True
        Catch ex As SqlException
            errorMessage = ex.Message
            Return False
        Catch ex As Exception
            errorMessage = ex.Message
            Return False
        End Try
    End Function

    ''' <summary>Validates fields and builds a connection string builder; shows a message and returns False on failure.</summary>
    Private Function TryValidateAndBuild(ByRef b As SqlConnectionStringBuilder) As Boolean
        b = Nothing
        Dim server = txtServer.Text.Trim()
        Dim catalog = txtDatabase.Text.Trim()
        If server.Length = 0 Then
            MessageBox.Show("Please enter a server name.", Me.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtServer.Focus()
            Return False
        End If
        If catalog.Length = 0 Then
            MessageBox.Show("Please enter a database name.", Me.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtDatabase.Focus()
            Return False
        End If
        If cboAuth.SelectedIndex = 1 AndAlso txtUserId.Text.Trim().Length = 0 Then
            MessageBox.Show("Please enter a user name for SQL Server authentication.", Me.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtUserId.Focus()
            Return False
        End If

        Try
            Dim built As New SqlConnectionStringBuilder With {
                .DataSource = server,
                .InitialCatalog = catalog
            }
            If cboAuth.SelectedIndex = 0 Then
                built.IntegratedSecurity = True
            Else
                built.IntegratedSecurity = False
                built.UserID = txtUserId.Text.Trim()
                built.Password = txtPassword.Text
                built.PersistSecurityInfo = True
            End If
            b = built
            Return True
        Catch ex As Exception
            MessageBox.Show(ex.Message, Me.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return False
        End Try
    End Function

    Private Sub btnOK_Click(sender As Object, e As EventArgs) Handles btnOK.Click
        Dim b As SqlConnectionStringBuilder = Nothing
        If Not TryValidateAndBuild(b) Then Return

        Dim connectErr As String = Nothing
        If Not TryOpenSqlConnection(b.ConnectionString, connectErr) Then
            MessageBox.Show(
                "Could not connect to SQL Server with these settings." & Environment.NewLine & Environment.NewLine & connectErr,
                Me.Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)
            Return
        End If

        ConnectionString = b.ConnectionString
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub btnTestConnection_Click(sender As Object, e As EventArgs) Handles btnTestConnection.Click
        Dim b As SqlConnectionStringBuilder = Nothing
        If Not TryValidateAndBuild(b) Then Return

        Dim connectErr As String = Nothing
        If TryOpenSqlConnection(b.ConnectionString, connectErr) Then
            MessageBox.Show("Connection succeeded.", Me.Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
        Else
            MessageBox.Show(
                "Connection failed." & Environment.NewLine & Environment.NewLine & connectErr,
                Me.Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)
        End If
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
