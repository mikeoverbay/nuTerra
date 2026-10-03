Imports ImGuiNET
Imports OpenTK.Mathematics

''' <summary>
''' THE OBSERVER'S PANEL. Two teams, their health, what they can see, and a map.
'''
''' "I need 2 columns on the right. Team one and Team 2. I need a status color of
''' health. I need Info about targets seen and ids. it would also be good to have
''' a basic mini map of tanks locations and headings. We need some more
''' infrastructure for me to observer." - the owner, 2026-10-01.
'''
''' EVERY NUMBER HERE IS READ, NEVER COMPUTED. The panel asks BrainLife for
''' health, BrainSight for contacts and BrainTanks for pose, and does no thinking
''' of its own. A panel that works something out for itself is a second opinion
''' that drifts from the first, and the one on screen is the one that gets
''' believed.
'''
''' DRAWN WITH THE DRAW LIST rather than ProgressBar or a table, matching the node
''' editor: AddRectFilled and AddLine are the two calls this project already
''' relies on across every ImGui version it has seen.
''' </summary>
Module BrainTeams

    Private Const BG As UInteger = &HFF141A22UI
    Private Const EDGE As UInteger = &HFF55708AUI
    Private Const TRACK As UInteger = &HFF2A3340UI
    Private Const DEAD As UInteger = &HFF606060UI
    Private Const T1 As UInteger = &HFF40E040UI      ' green, team 1
    Private Const T2 As UInteger = &HFF4040FFUI      ' red, team 2

    Public Show As Boolean = True

    ''' <summary>ABGR, the order every colour constant in this project uses.</summary>
    Private Function rgb(r As Integer, g As Integer, b As Integer) As UInteger
        Return CUInt(&HFF000000UI) Or (CUInt(b) << 16) Or (CUInt(g) << 8) Or CUInt(r)
    End Function

    ''' <summary>
    ''' GREEN THROUGH AMBER TO RED, so a glance reads as a glance.
    '''
    ''' Interpolated rather than three bands: a tank on 31% and one on 29% are in
    ''' the same trouble and banding would paint them differently.
    ''' </summary>
    Private Function health_col(f As Single) As UInteger
        Dim x = Math.Max(0.0F, Math.Min(1.0F, f))
        If x > 0.5F Then
            Dim u = (x - 0.5F) * 2.0F
            Return rgb(CInt(255.0F * (1.0F - u) + 64.0F * u),
                       CInt(200.0F * (1.0F - u) + 224.0F * u), 48)
        End If
        Dim v = x * 2.0F
        Return rgb(CInt(224.0F * (1.0F - v) + 255.0F * v),
                   CInt(48.0F * (1.0F - v) + 200.0F * v), 48)
    End Function

    Public Sub Draw()
        If Not Show Then Return
        Dim io = ImGui.GetIO()
        Dim w = 336.0F
        ImGui.SetNextWindowPos(New System.Numerics.Vector2(io.DisplaySize.X - w - 12.0F, 12.0F),
                               ImGuiCond.Once)
        ImGui.SetNextWindowSize(New System.Numerics.Vector2(w, io.DisplaySize.Y - 24.0F),
                                ImGuiCond.Once)
        If Not ImGui.Begin("Teams") Then
            ImGui.End()
            Return
        End If

        ' tmap=0 hides the map and keeps the columns - the map is the expensive
        ' half to look at on a small screen.
        If BrainTune.Get_("tmap", 1.0F) > 0.0F Then
            minimap()
            ImGui.Separator()
        End If

        Dim bodies = BrainTanks.Bodies
        If bodies Is Nothing OrElse bodies.Count = 0 Then
            ImGui.TextDisabled("no tanks")
            ImGui.End()
            Return
        End If

        ImGui.Columns(2, "teams", True)
        ImGui.TextColored(New System.Numerics.Vector4(0.25F, 0.88F, 0.25F, 1.0F), "TEAM 1")
        ImGui.NextColumn()
        ImGui.TextColored(New System.Numerics.Vector4(1.0F, 0.25F, 0.25F, 1.0F), "TEAM 2")
        ImGui.NextColumn()
        ImGui.Separator()

        ' Both columns walked in one pass per team, so a team with four tanks and
        ' one with six still line up instead of interleaving.
        For side = 1 To 2
            For i = 0 To bodies.Count - 1
                If bodies(i).team <> side Then Continue For
                row(i, bodies(i))
            Next
            If side = 1 Then ImGui.NextColumn()
        Next
        ImGui.Columns(1)

        ImGui.Separator()
        ' ---- TOTALS ON SCREEN, NOT IN A CAPPED LOG LINE -------------------
        '
        ' Three times in one day a throttled log hid the number being looked for:
        ' dead ends capped at 8, the downhill report at 6, and BrainGun's FIRES at
        ' 8 - which made four shots a side read as the whole match. A total that
        ' is always current cannot do that, and the panel is where it gets read.
        Dim a1 = 0, a2 = 0, p1 = 0, p2 = 0, k1 = 0, k2 = 0
        For i = 0 To bodies.Count - 1
            If bodies(i).team = 2 Then
                a2 += BrainLife.Hits(i) : p2 += BrainLife.Pens(i)
                If Not BrainLife.Alive(i) Then k2 += 1
            Else
                a1 += BrainLife.Hits(i) : p1 += BrainLife.Pens(i)
                If Not BrainLife.Alive(i) Then k1 += 1
            End If
        Next
        ' TAKEN, not dealt - a1 is what team 1 absorbed. Dealt would need the
        ' shooter recorded per hit and taken is the number that explains a bar.
        ImGui.TextDisabled(String.Format("taken  T1 {0} hit/{1} pen/{2} lost   " &
                                         "T2 {3} hit/{4} pen/{5} lost",
                                         a1, p1, k1, a2, p2, k2))
        ImGui.TextDisabled(String.Format("shots fired {0}   |   hp, armour and shell " &
                                         "damage are PLACEHOLDERS - see BrainLife",
                                         BrainGun.Fired))
        ImGui.End()
    End Sub

    ''' <summary>One tank: who, health, crew, and what it can see.</summary>
    Private Sub row(hull As Integer, b As BrainTanks.Body)
        Dim live = BrainLife.Alive(hull)
        Dim f = BrainLife.Frac(hull)

        ' The hull number the logs use, then the vehicle - trimmed, because
        ' "R110_Object_260" in a 160 px column pushes everything else off.
        Dim tag = If(String.IsNullOrEmpty(b.tag), "?", b.tag)
        If tag.Length > 14 Then tag = tag.Substring(0, 14)
        If live Then
            ImGui.Text(String.Format("H{0}  {1}", hull, tag))
        Else
            ImGui.TextDisabled(String.Format("H{0}  {1}  DEAD", hull, tag))
        End If

        ' ---- the bar ----
        Dim dl = ImGui.GetWindowDrawList()
        Dim p = ImGui.GetCursorScreenPos()
        Dim bw = Math.Max(60.0F, ImGui.GetColumnWidth() - 16.0F)
        Dim bh = 9.0F
        dl.AddRectFilled(p, New System.Numerics.Vector2(p.X + bw, p.Y + bh), TRACK)
        If f > 0.0F Then
            dl.AddRectFilled(p, New System.Numerics.Vector2(p.X + bw * f, p.Y + bh),
                             If(live, health_col(f), DEAD))
        End If
        dl.AddRect(p, New System.Numerics.Vector2(p.X + bw, p.Y + bh), EDGE)
        ImGui.Dummy(New System.Numerics.Vector2(bw, bh + 2.0F))

        Dim lost = BrainLife.CrewLost(hull)
        Dim hp = String.Format("{0:0} hp", BrainLife.Hp(hull))
        If lost > 0 Then hp &= String.Format("   -{0} crew", lost)
        If Not BrainLife.GunnerUp(hull) AndAlso live Then hp &= " (no gunner)"
        ImGui.TextDisabled(hp)

        ' ---- what it can see ----
        Dim cs = BrainSight.Seen(hull)
        Dim nowN = BrainSight.LiveCount(hull)
        If cs.Count = 0 Then
            ImGui.TextDisabled("sees nothing")
        Else
            Dim ids As New List(Of String)
            For Each c In cs
                ' A remembered contact in brackets - "there WAS one there" is a
                ' different claim from "there is one there", and the panel should
                ' not blur them.
                ids.Add(If(c.ageS <= 0.0001F,
                           String.Format("H{0}@{1:0}", c.hull, c.rangeM),
                           String.Format("(H{0})", c.hull)))
            Next
            ImGui.TextWrapped(String.Format("sees {0}: {1}", nowN, String.Join(" ", ids)))
        End If
        ImGui.Dummy(New System.Numerics.Vector2(1.0F, 4.0F))
    End Sub

    ''' <summary>
    ''' EVERY TANK ON ONE SQUARE, with a stalk for its heading.
    '''
    ''' Bounds from the nav grid rather than the bases, so the map covers the
    ''' ground the tanks can actually drive on. Z is flipped going in, because the
    ''' bake's rows run the opposite way to world Z - BrainNav.WorldOf is the only
    ''' thing that knows that and it is asked rather than reimplemented.
    ''' </summary>
    Private Sub minimap()
        Dim dl = ImGui.GetWindowDrawList()
        Dim p0 = ImGui.GetCursorScreenPos()
        Dim side = Math.Max(120.0F, ImGui.GetContentRegionAvail().X - 4.0F)
        Dim p1 = New System.Numerics.Vector2(p0.X + side, p0.Y + side)
        dl.AddRectFilled(p0, p1, BG)
        dl.AddRect(p0, p1, EDGE)

        Dim lo As Vector2, hi As Vector2
        If BrainNav.Ready AndAlso BrainNav.CellCols > 1 Then
            Dim a = BrainNav.WorldOf(0, 0)
            Dim c = BrainNav.WorldOf(BrainNav.CellCols - 1, BrainNav.CellRows - 1)
            lo = New Vector2(Math.Min(a.X, c.X), Math.Min(a.Y, c.Y))
            hi = New Vector2(Math.Max(a.X, c.X), Math.Max(a.Y, c.Y))
        ElseIf BrainTanks.HasBases Then
            Dim a = BrainTanks.Base1, c = BrainTanks.Base2
            lo = New Vector2(Math.Min(a.X, c.X) - 300.0F, Math.Min(a.Y, c.Y) - 300.0F)
            hi = New Vector2(Math.Max(a.X, c.X) + 300.0F, Math.Max(a.Y, c.Y) + 300.0F)
        Else
            ImGui.Dummy(New System.Numerics.Vector2(side, side))
            Return
        End If
        Dim span = Math.Max(1.0F, Math.Max(hi.X - lo.X, hi.Y - lo.Y))

        ' World to panel. +Z is NORTH and screen Y grows downward, so Z is
        ' inverted here; a map with the top and bottom swapped is worse than no
        ' map, because it reads as the tanks driving the wrong way.
        Dim toPx = Function(q As Vector2) New System.Numerics.Vector2(
            p0.X + (q.X - lo.X) / span * side,
            p0.Y + side - (q.Y - lo.Y) / span * side)

        If BrainTanks.HasBases Then
            dl.AddCircle(toPx(BrainTanks.Base1), 7.0F, T1)
            dl.AddCircle(toPx(BrainTanks.Base2), 7.0F, T2)
        End If

        ' Flank points, when they are in use - the fan is easier to judge drawn
        ' than listed.
        If BrainFlank.On_ Then
            For Each m In BrainFlank.Marks()
                Dim q = toPx(m)
                dl.AddLine(New System.Numerics.Vector2(q.X - 3.0F, q.Y),
                           New System.Numerics.Vector2(q.X + 3.0F, q.Y), EDGE)
                dl.AddLine(New System.Numerics.Vector2(q.X, q.Y - 3.0F),
                           New System.Numerics.Vector2(q.X, q.Y + 3.0F), EDGE)
            Next
        End If

        Dim bodies = BrainTanks.Bodies
        If bodies Is Nothing Then
            ImGui.Dummy(New System.Numerics.Vector2(side, side))
            Return
        End If
        For i = 0 To bodies.Count - 1
            Dim b = bodies(i)
            ' Body.spawn IS the live position - BrainSim.Apply writes it every
            ' step. Its own comment used to say "fixed"; it is not.
            Dim q = toPx(b.spawn)
            Dim col = If(Not BrainLife.Alive(i), DEAD, If(b.team = 2, T2, T1))
            dl.AddCircleFilled(q, 3.0F, col)
            ' The stalk is the HEADING, so a line of tanks facing the wrong way is
            ' visible without reading a number.
            Dim n = New Vector2(CSng(Math.Sin(b.headingRad)), CSng(Math.Cos(b.headingRad)))
            dl.AddLine(q, New System.Numerics.Vector2(q.X + n.X * 9.0F,
                                                      q.Y - n.Y * 9.0F), col)
            If BrainRadar.HULL = i Then dl.AddCircle(q, 6.0F, &HFF3CDCFFUI)
        Next

        ImGui.Dummy(New System.Numerics.Vector2(side, side))
    End Sub

End Module
