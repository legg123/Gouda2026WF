Imports System.Drawing.Drawing2D

''' <summary>Iconos vectoriales minimalistas compartidos (sidebar y tiles).</summary>
Public Module Iconos

    ''' <summary>Dibuja un icono centrado en el punto c con el color dado.</summary>
    Public Sub Dibujar(g As Graphics, nombre As String, c As Point, color As Color, Optional stroke As Single = 1.7F)
        Dim cx = c.X, cy = c.Y
        Dim sm = g.SmoothingMode
        g.SmoothingMode = SmoothingMode.AntiAlias
        Using p As New Pen(color, stroke) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round}
            Using b As New SolidBrush(color)
                Select Case nombre
                    Case "home"
                        g.DrawLines(p, New Point() {New Point(cx - 7, cy + 1), New Point(cx, cy - 7), New Point(cx + 7, cy + 1)})
                        g.DrawRectangle(p, cx - 5, cy + 1, 10, 6)
                    Case "tag"
                        g.DrawPolygon(p, New Point() {New Point(cx - 6, cy - 1), New Point(cx - 1, cy - 6),
                            New Point(cx + 6, cy - 6), New Point(cx + 6, cy + 1), New Point(cx + 1, cy + 6), New Point(cx - 6, cy - 1)})
                        g.FillEllipse(b, cx + 2, cy - 4, 2.4F, 2.4F)
                    Case "people"
                        g.DrawEllipse(p, cx - 7, cy - 6, 5, 5)
                        g.DrawArc(p, cx - 9, cy - 1, 9, 10, 180, 180)
                        g.DrawEllipse(p, cx + 1, cy - 5, 4, 4)
                        g.DrawArc(p, cx - 1, cy - 1, 8, 9, 200, 160)
                    Case "box"
                        g.DrawLines(p, New Point() {New Point(cx - 6, cy - 3), New Point(cx, cy - 7),
                            New Point(cx + 6, cy - 3), New Point(cx, cy + 1), New Point(cx - 6, cy - 3)})
                        g.DrawLine(p, cx - 6, cy - 3, cx - 6, cy + 5)
                        g.DrawLine(p, cx + 6, cy - 3, cx + 6, cy + 5)
                        g.DrawLine(p, cx, cy + 1, cx, cy + 8)
                        g.DrawLine(p, cx - 6, cy + 5, cx, cy + 8)
                        g.DrawLine(p, cx + 6, cy + 5, cx, cy + 8)
                    Case "building"
                        g.DrawRectangle(p, cx - 6, cy - 7, 12, 14)
                        For yy = cy - 4 To cy + 2 Step 4
                            g.DrawLine(p, cx - 3, yy, cx - 1, yy)
                            g.DrawLine(p, cx + 1, yy, cx + 3, yy)
                        Next
                    Case "folder"
                        g.DrawLines(p, New Point() {New Point(cx - 7, cy + 6), New Point(cx - 7, cy - 4),
                            New Point(cx - 2, cy - 4), New Point(cx, cy - 6), New Point(cx + 7, cy - 6),
                            New Point(cx + 7, cy + 6), New Point(cx - 7, cy + 6)})
                    Case "cart"
                        g.DrawLines(p, New Point() {New Point(cx - 8, cy - 5), New Point(cx - 5, cy - 5),
                            New Point(cx - 3, cy + 3), New Point(cx + 6, cy + 3), New Point(cx + 8, cy - 3), New Point(cx - 4, cy - 3)})
                        g.DrawEllipse(p, cx - 3, cy + 5, 2.6F, 2.6F)
                        g.DrawEllipse(p, cx + 4, cy + 5, 2.6F, 2.6F)
                    Case "truck"
                        g.DrawRectangle(p, cx - 8, cy - 4, 9, 8)
                        g.DrawLines(p, New Point() {New Point(cx + 1, cy - 1), New Point(cx + 5, cy - 1),
                            New Point(cx + 8, cy + 2), New Point(cx + 8, cy + 4), New Point(cx + 1, cy + 4)})
                        g.DrawEllipse(p, cx - 6, cy + 4, 2.6F, 2.6F)
                        g.DrawEllipse(p, cx + 4, cy + 4, 2.6F, 2.6F)
                    Case "swap"
                        g.DrawLines(p, New Point() {New Point(cx + 4, cy - 6), New Point(cx + 7, cy - 3), New Point(cx + 4, cy)})
                        g.DrawLine(p, cx - 7, cy - 3, cx + 7, cy - 3)
                        g.DrawLines(p, New Point() {New Point(cx - 4, cy), New Point(cx - 7, cy + 3), New Point(cx - 4, cy + 6)})
                        g.DrawLine(p, cx - 7, cy + 3, cx + 7, cy + 3)
                    Case "settings"
                        For i = 0 To 2
                            Dim yy = cy - 6 + i * 6
                            g.DrawLine(p, cx - 7, yy, cx + 7, yy)
                            g.FillEllipse(b, cx - 7 + (i * 5) + 2, yy - 2, 4, 4)
                        Next
                    Case "file"
                        g.DrawLines(p, New Point() {New Point(cx - 5, cy - 7), New Point(cx + 2, cy - 7),
                            New Point(cx + 5, cy - 4), New Point(cx + 5, cy + 7), New Point(cx - 5, cy + 7), New Point(cx - 5, cy - 7)})
                        g.DrawLines(p, New Point() {New Point(cx + 2, cy - 7), New Point(cx + 2, cy - 4), New Point(cx + 5, cy - 4)})
                        g.DrawLine(p, cx - 3, cy, cx + 3, cy)
                        g.DrawLine(p, cx - 3, cy + 3, cx + 3, cy + 3)
                    Case "palette"
                        g.DrawArc(p, cx - 7, cy - 7, 14, 14, 0, 300)
                        g.FillEllipse(b, cx - 4, cy - 4, 2.4F, 2.4F)
                        g.FillEllipse(b, cx, cy - 5, 2.4F, 2.4F)
                        g.FillEllipse(b, cx + 3, cy - 2, 2.4F, 2.4F)
                    Case Else ' dot
                        g.FillEllipse(b, cx - 2, cy - 2, 4, 4)
                End Select
            End Using
        End Using
        g.SmoothingMode = sm
    End Sub

End Module
