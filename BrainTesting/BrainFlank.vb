Imports OpenTK.Mathematics

''' <summary>
''' GO AT THE BASE, BUT NOT UP THE MIDDLE.
'''
''' "I am trying to find a way to not have all tanks head to the center paths to
''' get to base." - the owner, 2026-10-01.
'''
''' The reason they all take the middle is that they are all right. One flood
''' field is deterministic - measured, identical arrival times to the second on
''' repeated runs - so five hulls descending one surface take one route. That is
''' the field working, not failing, and no change applied to the field itself can
''' fix it: weight an axis, penalise a corridor, do what you like, and all five
''' get the same modified surface and converge on a different single route.
'''
''' Convergence is caused by SAMENESS. The cure has to be five different
''' questions, not one better answer.
'''
''' So each hull gets its own flank point out to the side, and the field solves
''' getting there. Five goals, five fields, five routes - and the field cache
''' makes that affordable: 11 ms a flood and about 1 MB, where before the coarse
''' grid it was 205 ms and 16 MB.
'''
''' ===================== THE AXIS IS MEASURED, NOT ASSUMED ===================
'''
''' "not all bases are on the top and bottom.. some are left and right."
'''
''' Nothing here knows which way the map runs. The forward direction is
''' Base2 - Base1 and the across direction is its perpendicular, both taken from
''' the bases as loaded, so a left-right map needs no special case and no flag.
''' BrainPath.across_axis has done it this way since the road fan was written;
''' this is the same convention, which is the point - two ideas of "across" would
''' be a bug waiting for the first map that disagrees.
'''
''' ===================== TWO PHASES, BECAUSE A FLANK IS NOT A GOAL ===========
'''
''' A point 150 m beside the enemy base is a point a hull drives to and STOPS at.
''' So the flank point is a waypoint, not a destination: head out to it, and once
''' it is reached turn in and seek the base. The route bows away from the centre
''' and still ends where it has to.
'''
''' ===================== AND IT CANNOT BE TRAPPED BY ACCIDENT =================
'''
''' "We just can't trap it by accident." - the owner, same message, and it is the
''' reason this is safe to switch on. Every flank point is snapped to the nearest
''' cell the hull can actually stand in before it is ever used, so a point that
''' lands in rocks becomes the nearest point that does not. Pair 7 was a marker
''' 3.3 m inside a rock face and cost a day of blaming the driving; a flank point
''' is chosen by arithmetic rather than by hand, so it would do that silently and
''' often. It is checked instead.
''' </summary>
Module BrainFlank

    ''' <summary>Where each hull is headed first, and whether it has got there.
    ''' Indexed by hull, because every other per-hull latch in this project that
    ''' was module-wide had to be fixed later - BrainTrap did exactly this, one
    ''' hull raising a flag another hull 338 m away then dropped.</summary>
    Private flankAt() As Vector2
    Private reached() As Boolean
    Private said() As Boolean

    Public ReadOnly Property On_ As Boolean
        Get
            Return BrainTune.Get_("flank", 0.0F) > 0.0F
        End Get
    End Property

    ''' <summary>
    ''' FORGET EVERY PHASE. Called from the same place BrainPath.Rearm is.
    '''
    ''' Reset has failed to clear a latch twice in this project's history and both
    ''' times it read as the AI having got worse. A per-hull phase that survives a
    ''' Reset would put every tank straight into its second phase on the next run,
    ''' which looks exactly like "it ignores its flank point now".
    ''' </summary>
    Public Sub Rearm()
        flankAt = Nothing
        reached = Nothing
        said = Nothing
    End Sub

    Private Sub fit(n As Integer)
        If flankAt IsNot Nothing AndAlso flankAt.Length = n Then Return
        ReDim flankAt(Math.Max(0, n - 1))
        ReDim reached(Math.Max(0, n - 1))
        ReDim said(Math.Max(0, n - 1))
    End Sub

    ''' <summary>
    ''' Set this hull's goal: its flank point, or the enemy base once reached.
    '''
    ''' Mirrors BrainPath.Aim - called once per hull immediately before that
    ''' hull's brain ticks, so BrainGoal.Target belongs to the hull asking.
    ''' </summary>
    ''' <param name="pos">The hull's LIVE position, handed in by the caller.
    ''' BrainTanks.Body carries only its fixed spawn, and asking "have we got
    ''' there yet" of a spawn point answers about the start of the run forever.
    ''' </param>
    Public Sub Aim(hull As Integer, pos As Vector2)
        If Not BrainTanks.HasBases Then
            BrainGoal.HasTarget = False
            Return
        End If
        Dim bodies = BrainTanks.Bodies
        If bodies Is Nothing OrElse hull < 0 OrElse hull >= bodies.Count Then
            BrainGoal.HasTarget = False
            Return
        End If
        fit(bodies.Count)

        Dim team = bodies(hull).team
        Dim here = If(team = 2, BrainTanks.Base2, BrainTanks.Base1)
        Dim away = If(team = 2, BrainTanks.Base1, BrainTanks.Base2)

        If flankAt(hull) = Vector2.Zero Then flankAt(hull) = flank_for(hull, team, here, away)

        Dim closeM = BrainTune.Get_("flankreach", 45.0F)
        If Not reached(hull) AndAlso (pos - flankAt(hull)).Length <= closeM Then
            reached(hull) = True
            LogThis("brain: hull {0} rounded its flank point - turning in on the base.",
                    hull)
        End If

        BrainGoal.Follow = False
        ' ---- AND SNAP THE BASE TOO ---------------------------------------
        '
        ' THE BASE CENTRE IS NOT NECESSARILY STANDABLE. On 19_monastery it is
        ' not: the enemy base at (0.4, 397.4) fails for a 4.0 m hull by ONE
        ' METRE THREE. So every hull that rounded its flank point switched to
        ' phase two and instantly had no route - 221 of 412 nav readings in the
        ' first flanking match, all of them after the turn-in.
        '
        ' A base is a fifty metre RING, so driving at its exact centre was never
        ' the requirement; arriving inside it is. Snapping to the nearest point
        ' the hull can stand keeps that true and costs a cached lookup.
        '
        ' BrainPath's lanes END at the enemy base too and have the same latent
        ' problem - see its build_lane comment, "MAKE IT END AT THE ENEMY BASE".
        BrainGoal.Target = If(reached(hull), base_goal(hull, away), flankAt(hull))
        BrainGoal.HasTarget = True
    End Sub

    ''' <summary>
    ''' This hull's flank point: out to one side, halfway down the field.
    '''
    ''' RANKED ACROSS THE FRONT by spawn position, the same ordering the road fan
    ''' uses, so the hull on the left flanks left. Sending the left-hand tank to
    ''' the right flank would cross all five paths over each other in the first
    ''' hundred metres.
    '''
    ''' THE CENTRE IS SKIPPED, which is the whole request: the smallest offset any
    ''' hull gets is flankmin, so nobody is sent up the middle. With an odd number
    ''' per team the middle hull has no symmetric place to go and is pushed to one
    ''' side by that minimum - deliberately, and said here because it makes one
    ''' team's fan very slightly lopsided.
    ''' </summary>
    Private Function flank_for(hull As Integer, team As Integer,
                               here As Vector2, away As Vector2) As Vector2
        Dim fwd = away - here
        If fwd.Length < 1.0F Then Return away
        Dim ax = New Vector2(-Vector2.Normalize(fwd).Y, Vector2.Normalize(fwd).X)

        ' Rank among this team's hulls, left to right across the front.
        Dim mates As New List(Of Tuple(Of Integer, Single))
        For i = 0 To BrainTanks.Bodies.Count - 1
            If BrainTanks.Bodies(i).team <> team Then Continue For
            mates.Add(Tuple.Create(i, Vector2.Dot(BrainTanks.Bodies(i).spawn - here, ax)))
        Next
        mates.Sort(Function(a, b) a.Item2.CompareTo(b.Item2))
        Dim rank = mates.FindIndex(Function(t) t.Item1 = hull)
        Dim n = Math.Max(1, mates.Count)
        If rank < 0 Then rank = 0

        ' -1 at the far left, +1 at the far right.
        Dim t0 = If(n = 1, 0.0F, CSng(2.0 * rank / (n - 1) - 1.0))
        Dim lo = BrainTune.Get_("flankmin", 55.0F)
        Dim hi = Math.Max(lo + 1.0F, BrainTune.Get_("flankm", 170.0F))
        Dim side = If(t0 < 0.0F, -1.0F, 1.0F)
        Dim mag = lo + Math.Abs(t0) * (hi - lo)

        ' HALFWAY DOWN, so it is a way round rather than a detour beside the
        ' target. Tunable because how far out the bow should start is a
        ' judgement about the map, not a fact about the geometry.
        Dim along = BrainTune.Get_("flankalong", 0.5F)
        Dim want = here + fwd * along + ax * (side * mag)

        ' AND SNAP IT, because this point was chosen by arithmetic and the map was
        ' not consulted. See the header: a goal in the rocks is unreachable and
        ' every route to it reads as blocked.
        Dim r = BrainTanks.Bodies(hull).half.X + 0.3F
        Dim fix = BrainReach.NearestStandable(want, r)
        If fix.HasValue AndAlso (fix.Value - want).Length > 0.01F Then
            LogThis("brain: hull {0} flank point ({1:0.0}, {2:0.0}) was not standable - " &
                    "moved {3:0.0} m to ({4:0.0}, {5:0.0}).",
                    hull, want.X, want.Y, (fix.Value - want).Length,
                    fix.Value.X, fix.Value.Y)
            want = fix.Value
        End If

        LogThis("brain: hull {0} (team {1}) flanks {2} {3:0} m, {4:0}% of the way " &
                "across, to ({5:0.0}, {6:0.0}).",
                hull, team, If(side < 0.0F, "left", "right"), mag, along * 100.0F,
                want.X, want.Y)
        Return want
    End Function

    ''' <summary>
    ''' A point inside the enemy base this hull can actually stand in.
    '''
    ''' Said once per hull, because a base centre in the rocks is a map fact
    ''' worth knowing and not a per-tick complaint.
    ''' </summary>
    Private Function base_goal(hull As Integer, away As Vector2) As Vector2
        Dim r = BrainTanks.Bodies(hull).half.X + 0.3F
        Dim fix = BrainReach.NearestStandable(away, r)
        If Not fix.HasValue Then Return away
        If (fix.Value - away).Length > 0.01F AndAlso Not said(hull) Then
            said(hull) = True
            LogThis("brain: hull {0} - the enemy base centre ({1:0.0}, {2:0.0}) is not " &
                    "standable for a {3:0.0} m hull; aiming {4:0.0} m inside it at " &
                    "({5:0.0}, {6:0.0}) instead.",
                    hull, away.X, away.Y, r * 2.0F, (fix.Value - away).Length,
                    fix.Value.X, fix.Value.Y)
        End If
        Return fix.Value
    End Function

    ''' <summary>Every live flank point, for the overlay to draw.
''' NOT named the same as the array behind it - VB is case-insensitive,
''' so Marks() and marks() are one name and the module would not
''' compile. Fourth time this has bitten in this project.</summary>
    Public Function Marks() As List(Of Vector2)
        Dim o As New List(Of Vector2)
        If flankAt Is Nothing Then Return o
        For i = 0 To flankAt.Length - 1
            If flankAt(i) <> Vector2.Zero AndAlso Not reached(i) Then o.Add(flankAt(i))
        Next
        Return o
    End Function

End Module
