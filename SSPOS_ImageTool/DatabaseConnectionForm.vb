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

    Private Sub btnOK_Click(sender As Object, e As EventArgs) Handles btnOK.Click
        Dim server = txtServer.Text.Trim()
        Dim catalog = txtDatabase.Text.Trim()
        If server.Length = 0 Then
            MessageBox.Show("Please enter a server name.", Me.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtServer.Focus()
            Return
        End If
        If catalog.Length = 0 Then
            MessageBox.Show("Please enter a database name.", Me.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtDatabase.Focus()
            Return
        End If
        If cboAuth.SelectedIndex = 1 AndAlso txtUserId.Text.Trim().Length = 0 Then
            MessageBox.Show("Please enter a user name for SQL Server authentication.", Me.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtUserId.Focus()
            Return
        End If

        Try
            Dim b As New SqlConnectionStringBuilder With {
                .DataSource = server,
                .InitialCatalog = catalog
            }
            If cboAuth.SelectedIndex = 0 Then
                b.IntegratedSecurity = True
            Else
                b.IntegratedSecurity = False
                b.UserID = txtUserId.Text.Trim()
                b.Password = txtPassword.Text
                b.PersistSecurityInfo = True
            End If
            ConnectionString = b.ConnectionString
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            MessageBox.Show(ex.Message, Me.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
