Imports OpenTK.Mathematics

''' <summary>
''' WHO CAN SEE WHOM. A line through the bake, walked in integers.
'''
''' "raed a line using int math from each tank to each tank in our bake looking
''' for something between the 2 tanks. any colision is a blocker" - the owner,
''' 2026-10-01, and that is exactly what this is.
'''
''' NOTHING COULD SEE FURTHER THAN FORTY METRES BEFORE THIS. BrainRadar's sweep
''' is REACH_M, forty, and it already reports hulls it touches - "hull 1 SEES hull
''' 2, 8 of 120 rays on its hull box". But forty metres is a sensor for not
''' driving into each other, not for spotting: a tank is in view range at three
''' hundred and the rays have nothing to say about it. So spotting is its own
''' question and gets its own answer.
'''
''' ===================== WHY INTEGER BRESENHAM, NOT BrainNav.Clear ===========
'''
''' Clear() exists and is the wrong tool twice over. It steps in FLOATS at half a
''' cell, so it samples every cell twice, and it asks Standable - which tests a
''' BOX of some radius and samples the ground. Sight is not a box and does not
''' care about slope underfoot; it is one question per cell, "is there something
''' here", and BlockedCell answers it with a bit test.
'''
''' Bresenham also cannot TUNNEL. Stepping along a line at a fixed distance can
''' straddle a thin wall and miss it, and a tank seeing through a wall is a much
''' worse failure than one that costs a few more cell reads. Every cell the line
''' crosses is visited, so a one-cell wall stops it.
'''
''' ===================== THE COST, AND WHY IT IS AT 10 Hz ====================
'''
''' Twenty-five cross-team pairs on a five a side, up to about 1200 cells on a
''' 600 m line at half a metre: 30,000 cell reads a frame. That is nothing in
''' itself, but WoT's own spotting runs on about a tenth of a second and nothing
''' here needs better, so this runs at sighthz and costs a sixth of that.
'''
''' COUNTED SEPARATELY from BrainNav.CellTests, which the heartbeat reports for
''' the radar. Sight reads enough cells to swamp that number and make a useful
''' diagnostic useless.
'''
''' ===================== WHAT THIS IS NOT ====================================
'''
''' TWO DIMENSIONAL. The bake's block bit is the only occluder, so sight is a
''' flat question: there is no height, and a hull on a ridge cannot see over a
''' low wall that a real one would. CellHeight was deliberately deleted from
''' BrainNav - 31 MB for a plane the radar no longer needed - so adding height
''' back is a decision with a price tag, not an oversight.
'''
''' AND TREES DO NOT BLOCK IT. nuTerra Work made every tree and shrub passable in
''' the bake (commit "Crushable: every tree and shrub is passable again, trunk
''' included"), which is right for driving and wrong for sight - in the game a
''' standing tree hides a tank until it is felled. Fixing that needs a bit the
''' bake does not currently expose, so it is named here rather than guessed at.
'''
''' VIEW RANGE IS A TUNABLE, NOT GAME DATA. WoT carries circularVisionRadius per
''' vehicle and nuTerra does not parse it yet, so viewm is a plain default and
''' says so. Every other number this brain uses about a gun now comes from the
''' vehicle; this one should too, once it is read.
''' </summary>
Module BrainSight

    ''' <summary>One enemy, as a hull currently understands it.</summary>
    Public Structure Contact
        Public hull As Integer
        Public team As Integer
        ''' <summary>Where it was when last book - which is not where it is, once
        ''' ageS is above zero. The distinction is the whole value of keeping a
        ''' contact after the line breaks.</summary>
        Public pos As Vector2
        Public headingRad As Single
        Public speed As Single
        Public rangeM As Single
        ''' <summary>Off the SEER'S nose, so it can be steered or aimed at
        ''' without the caller redoing the trigonometry.</summary>
        Public bearingRad As Single
        ''' <summary>Seconds since the line of sight last held. Zero means now.</summary>
        Public ageS As Single
    End Structure

    Private book As Dictionary(Of Integer, Dictionary(Of Integer, Contact))
    Private due As Single = 0.0F

    ''' <summary>Cells the sight lines read, kept apart from BrainNav.CellTests
    ''' so neither number lies about the other.</summary>
    Public SightCells As Long = 0
    Public Lines As Long = 0
    Private saidFirst As Boolean = False

    Public Sub Rearm()
        book = Nothing
        due = 0.0F
        SightCells = 0
        Lines = 0
        saidFirst = False
    End Sub

    ''' <summary>
    ''' IS THERE ANYTHING BETWEEN THESE TWO POINTS. Integer Bresenham over the
    ''' bake's cells; the first blocked one answers no.
    '''
    ''' The two END cells are not tested. A hull sits on standable ground, but a
    ''' hull parked hard against a wall can have its own cell read blocked, and a
    ''' tank that blinds itself by touching a building would be a maddening bug
    ''' to find.
    ''' </summary>
    Public Function LineOfSight(a As Vector2, b As Vector2) As Boolean
        If Not BrainNav.Ready Then Return True
        Dim x0 = BrainNav.ColOf(a.X), y0 = BrainNav.RowOf(a.Y)
        Dim x1 = BrainNav.ColOf(b.X), y1 = BrainNav.RowOf(b.Y)
        Lines += 1

        ' ---- SYMMETRIC BY CONSTRUCTION -----------------------------------
        '
        ' BRESENHAM IS NOT SYMMETRIC. Walking A to B can visit different cells
        ' from B to A, because the error term breaks ties toward whichever end it
        ' started at. Through a diagonal gap that is the difference between a
        ' clear line and a blocked one - so one tank could see another that could
        ' not see it back.
        '
        ' In a game that is not a rounding detail, it is unfairness that looks
        ' like a bug in the shooting. Ordering the endpoints canonically means
        ' both hulls walk the IDENTICAL cell list and must agree.
        If x1 < x0 OrElse (x1 = x0 AndAlso y1 < y0) Then
            Dim tx = x0 : x0 = x1 : x1 = tx
            Dim ty = y0 : y0 = y1 : y1 = ty
        End If
        If x0 = x1 AndAlso y0 = y1 Then Return True

        Dim dx = Math.Abs(x1 - x0), dy = Math.Abs(y1 - y0)
        Dim sx = If(x0 < x1, 1, -1), sy = If(y0 < y1, 1, -1)
        Dim err = dx - dy
        Dim x = x0, y = y0
        ' A step count that cannot run away even if the arithmetic is wrong -
        ' a non-terminating loop inside a per-frame sweep takes the app with it.
        Dim cap = dx + dy + 2
        For k = 0 To cap
            Dim e2 = 2 * err
            If e2 > -dy Then
                err -= dy
                x += sx
            End If
            If e2 < dx Then
                err += dx
                y += sy
            End If
            If x = x1 AndAlso y = y1 Then Return True
            SightCells += 1
            If BrainNav.BlockedCell(x, y) Then Return False
        Next
        Return True
    End Function

    ''' <summary>
    ''' Re-spot everyone, at sighthz. Called once a frame, before the brains run.
    ''' </summary>
    Public Sub Tick(dt As Single, hulls As BrainHull())
        If hulls Is Nothing OrElse hulls.Length = 0 Then Return
        If book Is Nothing Then book = New Dictionary(Of Integer, Dictionary(Of Integer, Contact))

        ' Age what we already hold, every frame, so a contact's age is honest
        ' even between sweeps.
        For Each kv In book
            Dim ks = New List(Of Integer)(kv.Value.Keys)
            For Each k In ks
                Dim c = kv.Value(k)
                c.ageS += dt
                kv.Value(k) = c
            Next
        Next

        due -= dt
        Dim hz = Math.Max(1.0F, BrainTune.Get_("sighthz", 10.0F))
        If due > 0.0F Then Return
        due = 1.0F / hz

        Dim far = BrainTune.Get_("viewm", 400.0F)
        Dim forget = BrainTune.Get_("forgetS", 3.0F)

        For i = 0 To hulls.Length - 1
            Dim me_ = hulls(i)
            If Not book.ContainsKey(i) Then book(i) = New Dictionary(Of Integer, Contact)
            Dim mine = book(i)

            For j = 0 To hulls.Length - 1
                If j = i Then Continue For
                Dim him = hulls(j)
                If him.team = me_.team Then Continue For

                Dim d = him.pos - me_.pos
                Dim rng = d.Length
                If rng > far Then Continue For
                If Not LineOfSight(me_.pos, him.pos) Then Continue For

                Dim c As New Contact With {
                    .hull = j, .team = him.team, .pos = him.pos,
                    .headingRad = him.headingRad, .speed = him.speed,
                    .rangeM = rng, .ageS = 0.0F,
                    .bearingRad = wrap_pi(CSng(Math.Atan2(d.X, d.Y)) - me_.headingRad)}
                Dim isNew = Not mine.ContainsKey(j)
                mine(j) = c
                If isNew Then
                    LogThis("brain: hull {0} SPOTS hull {1} (team {2}) at {3:0} m, " &
                            "{4:0} deg off the nose.", i, j, him.team, rng,
                            MathHelper.RadiansToDegrees(c.bearingRad))
                End If
            Next

            ' FORGET SLOWLY. A contact that drops the instant the line breaks
            ' makes a hull blink targets on and off behind every wall it passes;
            ' a remembered one is what "there WAS a tank there" means.
            Dim stale = New List(Of Integer)
            For Each kv In mine
                If kv.Value.ageS > forget Then stale.Add(kv.Key)
            Next
            For Each k In stale
                mine.Remove(k)
            Next
        Next

        If Not saidFirst AndAlso Lines > 0 Then
            saidFirst = True
            LogThis("brain: sight - {0} line(s) walked, {1:N0} cell(s) read, view " &
                    "range {2:0} m at {3:0} Hz. View range is a DEFAULT, not game " &
                    "data - WoT's circularVisionRadius is not parsed yet.",
                    Lines, SightCells, far, hz)
        End If
    End Sub

    ''' <summary>What this hull knows about the enemy, freshest first.
    '''
    ''' The store behind this is `book`, NOT `seen`: VB is case-insensitive, so
    ''' Seen() and seen are one name and the module will not compile. Fifth time
    ''' in this session - marks/Marks went the same way an hour ago.</summary>
    Public Function Seen(hull As Integer) As List(Of Contact)
        Dim o As New List(Of Contact)
        If book Is Nothing Then Return o
        Dim mine As Dictionary(Of Integer, Contact) = Nothing
        If Not book.TryGetValue(hull, mine) Then Return o
        For Each kv In mine
            o.Add(kv.Value)
        Next
        o.Sort(Function(a, b) a.ageS.CompareTo(b.ageS))
        Return o
    End Function

    ''' <summary>How many enemies this hull can see RIGHT NOW - age zero only,
    ''' not remembered ones. "# bad guys it sees" means book, not recalled.</summary>
    Public Function LiveCount(hull As Integer) As Integer
        Dim n = 0
        For Each c In Seen(hull)
            If c.ageS <= 0.0001F Then n += 1
        Next
        Return n
    End Function

    Private Function wrap_pi(a As Single) As Single
        Dim x = a
        While x > Math.PI
            x -= CSng(Math.PI * 2.0)
        End While
        While x < -Math.PI
            x += CSng(Math.PI * 2.0)
        End While
        Return x
    End Function

End Module
