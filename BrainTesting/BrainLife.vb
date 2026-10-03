Imports OpenTK.Mathematics

''' <summary>
''' HEALTH, CREW, AND DEAD IS DEAD.
'''
''' "tanks need to dish and accept damage. dead is dead. no respawn. Some shots
''' kiil crew depending on hit area. dead gunners can't aim." - the owner,
''' 2026-10-01.
'''
''' This is the FRAME, and the numbers in it are placeholders that say so. Every
''' value a real one would use is either absent from the game data as parsed or
''' needs a mapping nuTerra Work has only started:
'''
'''   shell DAMAGE          not parsed anywhere. shelldmg is a tunable.
'''   vehicle maxHealth     not parsed. maxhp is a tunable.
'''   armour by HIT AREA    TankVehicle.armorMm has plate name -> millimetres,
'''                         but which TRIANGLE is which plate lives in the part's
'''                         .havok and TankHavok is "a start on the havok that
'''                         maps them". Until that lands, armour here is three
'''                         numbers by facing, not a plate lookup.
'''
''' SO THE ZONES ARE GEOMETRY, NOT PLATES. The impact point is transformed into
''' the target's own frame and classified front / side / rear by where it lands on
''' the hull box. That is a real answer to "which way was it hit from" and an
''' honest approximation of "which plate" - and it is marked as an approximation
''' so nobody builds a balance pass on it.
'''
''' WHAT IS NOT A PLACEHOLDER: shellPiercing is real, read off the shell by
''' nuTerra Work, so the penetration COMPARISON is live even though what it is
''' compared against is not.
'''
''' DAMAGE LANDS WHEN THE SHELL DOES. BrainGun resolves a shot instantly - it is
''' hitscan against a hull box - while the tracer flies. Applying damage at the
''' trigger would kill a tank a quarter of a second before anything reached it,
''' which at 1200 m/s over 300 m is plainly visible. So a hit is QUEUED with its
''' flight time and delivered on arrival. The queue lives here rather than on the
''' shot because TankShotPool is nuTerra Work's file and carries no target hull.
''' </summary>
Module BrainLife

    Public Enum Role
        Commander = 0
        Gunner
        Driver
        Loader
        Radio
    End Enum

    Public Enum Facing
        Front = 0
        Side
        Rear
    End Enum

    Private Class Tank
        Public hp As Single
        Public maxhp As Single
        Public alive As Boolean = True
        ''' <summary>One per Role. A dead gunner cannot aim - see GunnerUp.</summary>
        Public crew() As Boolean
        Public hits As Integer = 0
        Public pens As Integer = 0
        Public bounces As Integer = 0
        Public killedBy As Integer = -1
    End Class

    Private Structure Inbound
        Public target As Integer
        Public from As Integer
        Public dmg As Single
        Public pierceMm As Single
        Public point As Vector3
        Public left As Single          ' seconds of flight remaining
    End Structure

    Private tanks As Dictionary(Of Integer, Tank)
    Private flight As New List(Of Inbound)

    Public Kills As Integer = 0

    Public Sub Rearm()
        tanks = Nothing
        flight.Clear()
        Kills = 0
    End Sub

    Private Function of_(hull As Integer) As Tank
        If tanks Is Nothing Then tanks = New Dictionary(Of Integer, Tank)
        Dim t As Tank = Nothing
        If tanks.TryGetValue(hull, t) Then Return t
        Dim full = Math.Max(1.0F, BrainTune.Get_("maxhp", 1000.0F))
        t = New Tank With {.hp = full, .maxhp = full}
        ReDim t.crew(4)
        For i = 0 To 4
            t.crew(i) = True
        Next
        tanks(hull) = t
        Return t
    End Function

    Public Function Alive(hull As Integer) As Boolean
        Return of_(hull).alive
    End Function

    Public Function Hp(hull As Integer) As Single
        Return of_(hull).hp
    End Function

    ''' <summary>Health as 0..1, for a bar or a colour.</summary>
    Public Function Frac(hull As Integer) As Single
        Dim t = of_(hull)
        Return Math.Max(0.0F, Math.Min(1.0F, t.hp / Math.Max(1.0F, t.maxhp)))
    End Function

    Public Function CrewUp(hull As Integer, r As Role) As Boolean
        Dim t = of_(hull)
        If Not t.alive Then Return False
        Return t.crew(CInt(r))
    End Function

    ''' <summary>
    ''' CAN THIS TANK AIM. "dead gunners can't aim" - so BrainGun asks this
    ''' rather than assuming every hull is crewed.
    ''' </summary>
    Public Function GunnerUp(hull As Integer) As Boolean
        Return CrewUp(hull, Role.Gunner)
    End Function

    Public Function Hits(hull As Integer) As Integer
        Return of_(hull).hits
    End Function

    Public Function Pens(hull As Integer) As Integer
        Return of_(hull).pens
    End Function

    Public Function Bounces(hull As Integer) As Integer
        Return of_(hull).bounces
    End Function

    Public Function CrewLost(hull As Integer) As Integer
        Dim t = of_(hull)
        Dim n = 0
        For i = 0 To 4
            If Not t.crew(i) Then n += 1
        Next
        Return n
    End Function

    ''' <summary>
    ''' A shell is on its way. Queued with its flight time, not applied now.
    ''' </summary>
    Public Sub Incoming(fromHull As Integer, target As Integer, point As Vector3,
                        rangeM As Single, mps As Single, pierceMm As Single)
        If target < 0 Then Return
        If Not Alive(target) Then Return
        flight.Add(New Inbound With {
            .target = target, .from = fromHull,
            .dmg = BrainTune.Get_("shelldmg", 300.0F),
            .pierceMm = pierceMm, .point = point,
            .left = rangeM / Math.Max(50.0F, mps)})
    End Sub

    ''' <summary>Fly the shells in, and land the ones that arrive.</summary>
    Public Sub Tick(dt As Single, hulls As BrainHull())
        If flight.Count = 0 Then Return
        For i = flight.Count - 1 To 0 Step -1
            Dim s = flight(i)
            s.left -= dt
            flight(i) = s
            If s.left > 0.0F Then Continue For
            flight.RemoveAt(i)
            land(s, hulls)
        Next
    End Sub

    Private Sub land(s As Inbound, hulls As BrainHull())
        Dim t = of_(s.target)
        If Not t.alive Then Return
        t.hits += 1

        Dim face = facing_of(s, hulls)
        Dim mm = armour_mm(face)
        If s.pierceMm > 0.0F AndAlso s.pierceMm < mm Then
            t.bounces += 1
            LogThis("brain: hull {0} BOUNCED a shell from hull {1} - {2:0} mm of " &
                    "piercing against {3:0} mm of {4} armour.",
                    s.target, s.from, s.pierceMm, mm, face.ToString().ToLowerInvariant())
            Return
        End If

        t.pens += 1
        t.hp = Math.Max(0.0F, t.hp - s.dmg)

        ' CREW BY FACING, which is the approximation named in the header. A
        ' driver sits at the front, a loader and the commander in the turret
        ' behind, so where the shell came in decides who is at risk. Plate
        ' geometry would decide it properly and the mapping for that is not
        ' finished.
        Dim risk = BrainTune.Get_("crewrisk", 0.25F)
        If rnd_() < risk Then
            Dim who As Role
            Select Case face
                Case Facing.Front : who = If(rnd_() < 0.6F, Role.Driver, Role.Gunner)
                Case Facing.Side : who = If(rnd_() < 0.5F, Role.Loader, Role.Gunner)
                Case Else : who = If(rnd_() < 0.5F, Role.Commander, Role.Radio)
            End Select
            If t.crew(CInt(who)) Then
                t.crew(CInt(who)) = False
                LogThis("brain: hull {0} lost its {1} to a {2} hit from hull {3}.",
                        s.target, who.ToString().ToLowerInvariant(),
                        face.ToString().ToLowerInvariant(), s.from)
            End If
        End If

        If t.hp <= 0.0F Then
            t.alive = False
            t.killedBy = s.from
            Kills += 1
            ' DEAD IS DEAD - no respawn anywhere in this module, deliberately.
            LogThis("brain: hull {0} is DESTROYED by hull {1}. {2} hit(s), {3} " &
                    "penetration(s), {4} crew lost. No respawn.",
                    s.target, s.from, t.hits, t.pens, CrewLost(s.target))
        End If
    End Sub

    ''' <summary>
    ''' WHICH WAY WAS IT HIT FROM, by putting the impact in the hull's own frame.
    '''
    ''' The shell's arrival point against the target's heading - so a hull that
    ''' turned after the shot left is hit where it is NOW, which is what a shell
    ''' in flight does.
    ''' </summary>
    Private Function facing_of(s As Inbound, hulls As BrainHull()) As Facing
        If hulls Is Nothing OrElse s.target < 0 OrElse s.target >= hulls.Length Then
            Return Facing.Side
        End If
        Dim h = hulls(s.target)
        Dim rel = New Vector2(s.point.X, s.point.Z) - h.pos
        If rel.Length < 0.01F Then Return Facing.Side
        ' Into the hull's frame: +Z along its nose, +X across.
        Dim c = CSng(Math.Cos(-h.headingRad)), sn = CSng(Math.Sin(-h.headingRad))
        Dim lz = rel.X * sn + rel.Y * c
        Dim lx = rel.X * c - rel.Y * sn
        If Math.Abs(lz) >= Math.Abs(lx) Then
            Return If(lz >= 0.0F, Facing.Front, Facing.Rear)
        End If
        Return Facing.Side
    End Function

    ''' <summary>Armour by facing, in millimetres. THREE TUNABLES, not a plate
    ''' lookup - see the header for why, and change them here rather than
    ''' scattering numbers.</summary>
    Private Function armour_mm(f As Facing) As Single
        Select Case f
            Case Facing.Front : Return BrainTune.Get_("armfront", 150.0F)
            Case Facing.Side : Return BrainTune.Get_("armside", 80.0F)
            Case Else : Return BrainTune.Get_("armrear", 60.0F)
        End Select
    End Function

    ''' <summary>
    ''' A deterministic-by-seed roll.
    '''
    ''' NOT Random.Shared: two runs of the same scenario should be comparable,
    ''' and this project has spent real time on run-to-run divergence - the whole
    ''' value of obeying the flood field was that repeats became identical to the
    ''' second. A shot randomiser that reseeds itself per process would throw
    ''' that away, so the seed is a tunable and the sequence is reproducible.
    ''' </summary>
    Private rng As Random = Nothing

    Private Function rnd_() As Single
        If rng Is Nothing Then rng = New Random(CInt(BrainTune.Get_("seed", 12345.0F)))
        Return CSng(rng.NextDouble())
    End Function

End Module
