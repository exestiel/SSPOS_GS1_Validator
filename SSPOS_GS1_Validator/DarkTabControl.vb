Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

''' <summary>
''' TabControl that paints dark overlays after the native control to hide bright themed borders.
''' Fills the full left/right/bottom gutters outside DisplayRectangle plus thick client-edge strips.
''' Tab header pixels are excluded from overlays and repainted last so inactive tabs do not pick up
''' overlay tints that made them look selected.
''' </summary>
Public Class DarkTabControl
    Inherits TabControl

    Private Shared ReadOnly Chrome As Color = Color.FromArgb(48, 48, 48)
    Private Shared ReadOnly EdgeCover As Color = Color.FromArgb(48, 48, 48)
    ''' <summary>Selected tab — slightly lighter than the strip so the active page reads clearly.</summary>
    Private Shared ReadOnly TabSelectedBg As Color = Color.FromArgb(58, 58, 58)
    ''' <summary>Unselected tabs — same as <see cref="Chrome"/> so they sit flat on the strip (not a second “active” treatment).</summary>
    Private Shared ReadOnly TabUnselectedBg As Color = Color.FromArgb(48, 48, 48)
    Private Shared ReadOnly TabTextColor As Color = Color.Gainsboro

    Private overlayScheduled As Boolean

    <DllImport("uxtheme.dll", CharSet:=CharSet.Unicode)>
    Private Shared Function SetWindowTheme(hWnd As IntPtr, pszSubAppName As String, pszSubIdList As String) As Integer
    End Function

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        If IsHandleCreated Then SetWindowTheme(Handle, "", "")
    End Sub

    Private Sub DarkTabControl_DrawItem(sender As Object, e As DrawItemEventArgs) Handles Me.DrawItem
        PaintTabHeader(e.Graphics, e.Index)
    End Sub

    Private Sub PaintTabHeader(g As Graphics, index As Integer)
        If index < 0 OrElse index >= TabPages.Count Then Return
        Dim r = GetTabRect(index)
        Dim selected = (SelectedIndex = index)
        Dim bg = If(selected, TabSelectedBg, TabUnselectedBg)
        Using br As New SolidBrush(bg)
            g.FillRectangle(br, r)
        End Using
        TextRenderer.DrawText(g, TabPages(index).Text, Font, r, TabTextColor,
            TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis)
    End Sub

    Private Sub RedrawAllTabHeaders(g As Graphics)
        For i = 0 To TabPages.Count - 1
            PaintTabHeader(g, i)
        Next
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        MyBase.WndProc(m)
        If m.Msg = &HF AndAlso Visible AndAlso TabPages.Count > 0 AndAlso IsHandleCreated Then
            ScheduleOverlay()
        End If
    End Sub

    Private Sub ScheduleOverlay()
        If Not IsHandleCreated Then Return
        If overlayScheduled Then Return
        overlayScheduled = True
        BeginInvoke(New MethodInvoker(Sub()
                                          overlayScheduled = False
                                          PaintDarkOverlays()
                                      End Sub))
    End Sub

    Private Function EdgeThickness() As Integer
        Dim d = DeviceDpi
        Return Math.Max(6, Math.Min(10, CInt(Math.Round(d / 20.0))))
    End Function

    Private Sub PaintDarkOverlays()
        If Not IsHandleCreated OrElse TabPages.Count = 0 Then Return
        Using g = CreateGraphics()
            g.SmoothingMode = SmoothingMode.None
            g.PixelOffsetMode = PixelOffsetMode.Half
            g.CompositingMode = CompositingMode.SourceOver
            g.ResetClip()

            Dim cw = ClientSize.Width
            Dim ch = ClientSize.Height
            Dim dr = DisplayRectangle
            Dim bandH = Math.Max(5, CInt(Font.Height \ 4) + 2)
            Dim t = EdgeThickness()

            ' Do not paint overlay fills on tab headers — they were tinting inactive tabs lighter than
            ' the selected color and read as "active". Clip to client minus all tab rects.
            Using clipNoTabs As New Region(ClientRectangle)
                For i = 0 To TabPages.Count - 1
                    clipNoTabs.Exclude(GetTabRect(i))
                Next
                g.SetClip(clipNoTabs, CombineMode.Replace)

                ' Band between tab row and page area
                Using b As New SolidBrush(EdgeCover)
                    g.FillRectangle(b, 0, Math.Max(0, dr.Top - bandH), cw, bandH)
                End Using

                ' Tab strip empty regions
                Dim last = GetTabRect(TabPages.Count - 1)
                If last.Right < cw - 1 Then
                    Using b As New SolidBrush(Chrome)
                        g.FillRectangle(b, last.Right, 0, cw - last.Right, last.Bottom + 2)
                    End Using
                End If
                Dim first = GetTabRect(0)
                If first.Top > 0 Then
                    Using b As New SolidBrush(Chrome)
                        g.FillRectangle(b, 0, 0, cw, first.Top)
                    End Using
                End If
                If first.Left > 0 Then
                    Using b As New SolidBrush(Chrome)
                        g.FillRectangle(b, 0, 0, first.Left, first.Bottom + 2)
                    End Using
                End If

                ' Full gutters outside the page rectangle (where themed chrome usually shows white)
                Using b As New SolidBrush(Chrome)
                    If dr.Left > 0 Then
                        g.FillRectangle(b, 0, dr.Top, dr.Left, Math.Max(0, ch - dr.Top))
                    End If
                    If dr.Right < cw Then
                        g.FillRectangle(b, dr.Right, dr.Top, cw - dr.Right, Math.Max(0, ch - dr.Top))
                    End If
                    If dr.Bottom < ch Then
                        g.FillRectangle(b, 0, dr.Bottom, cw, ch - dr.Bottom)
                    End If
                End Using

                ' Inner line on DisplayRectangle (covers 1–2 px bright inner border)
                Using b As New SolidBrush(EdgeCover)
                    g.FillRectangle(b, dr.Left, dr.Top, dr.Width, t)
                    g.FillRectangle(b, dr.Left, dr.Bottom - t, dr.Width, t)
                    g.FillRectangle(b, dr.Left, dr.Top, t, dr.Height)
                    g.FillRectangle(b, dr.Right - t, dr.Top, t, dr.Height)
                End Using

                ' Outer client left, right, bottom (thick; skip top so tabs stay readable)
                Using b As New SolidBrush(Chrome)
                    g.FillRectangle(b, 0, ch - t, cw, t)
                    g.FillRectangle(b, 0, 0, t, ch)
                    g.FillRectangle(b, cw - t, 0, t, ch)
                End Using
            End Using

            g.ResetClip()
            RedrawAllTabHeaders(g)
        End Using
    End Sub

    Protected Overrides Sub OnSelectedIndexChanged(e As EventArgs)
        MyBase.OnSelectedIndexChanged(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnResize(e As EventArgs)
        MyBase.OnResize(e)
        Invalidate()
    End Sub
End Class
