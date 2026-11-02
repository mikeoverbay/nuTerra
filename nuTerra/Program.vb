Imports System.Reflection

Module Program
    Public main_window As Window

    Sub Main(args As String())
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance)

        ' preload
        Dim asm = Assembly.Load("nuTerraCPP")

        ' A one-off out= must not become the saved preference, so it is
        ' remembered and skipped when the settings are written back.
        Dim record_dir_from_cli = False

        ' nuTerra.exe <map_name> [cam=r,ax,ay,lx,ly,lz] [freezefx] [clean]
        '                        [snap|snapquit] [settle=N]
        '
        ' settle=N overrides how many frames to wait after MAP_LOADED before the
        ' automatic Snapshot fires. The default 150 is about 2.5 s at 60 fps,
        ' which is NOT long enough for a particle column to fill: the emitters
        ' run at 1-5 per second against 3-6 s lifetimes, so a steady-state column
        ' needs several seconds of simulation before it is representative.
        ' Capturing at 150 photographs a column that is still building.
        '
        ' Note the sim advances on REAL dt while this counts FRAMES, so the
        ' amount of smoke at capture depends on the frame rate unless the
        ' timestep is pinned. For a bit-exact before/after, pin the timestep as
        ' well as raising this.
        '
        ' The cam form is exactly what Snapshot prints, so a view can be set up
        ' by hand, saved, and reproduced verbatim on every later launch. That
        ' makes an automated before/after screenshot diff meaningful - without
        ' a fixed viewpoint the camera moves between runs and the comparison is
        ' worthless.
        For Each a In args
            If a.StartsWith("cam=", StringComparison.OrdinalIgnoreCase) Then
                Dim parts = a.Substring(4).Split(","c)
                If parts.Length = 6 Then
                    Dim v(5) As Single
                    Dim ok = True
                    For i = 0 To 5
                        If Not Single.TryParse(parts(i), Globalization.NumberStyles.Float,
                                               Globalization.CultureInfo.InvariantCulture, v(i)) Then ok = False
                    Next
                    If ok Then STARTUP_CAM = v
                End If
            ElseIf a.Equals("tanks", StringComparison.OrdinalIgnoreCase) Then
                ' Load the vehicles without waiting for the button. For a
                ' debugging run - they are off by default because thirty of
                ' them cost seconds and hundreds of megabytes on a map that
                ' otherwise has nothing to do with them.
                TANK_AUTOLOAD = True
            ElseIf a.StartsWith("solo=", StringComparison.OrdinalIgnoreCase) Then
                ' One vehicle a base instead of thirty, for working on one of
                ' them: solo=F108_Panhard_EBR_105
                TANK_SOLO_TAG = a.Substring(5)
            ElseIf a.StartsWith("perteam=", StringComparison.OrdinalIgnoreCase) Then
                ' Vehicles a side: perteam=2 for a route test, 15 for a team.
                ' A count the roster cannot fill is clamped at the load, not
                ' here - the roster lives in MapTanks and this runs long before
                ' it. An unparseable value keeps the default, and the load logs
                ' the number it actually used, so nothing has to be guessed
                ' from out here.
                Dim per_team As Integer
                If Integer.TryParse(a.Substring(8), per_team) AndAlso per_team > 0 Then
                    TANK_PER_TEAM = per_team
                End If
            ElseIf a.StartsWith("ai=", StringComparison.OrdinalIgnoreCase) Then
                ' Drive the tanks, or shuttle them on the spot: ai=1 / ai=0.
                '
                ' BOTH DIRECTIONS ON PURPOSE, rather than a bare `ai` that only
                ' turns it on. TANK_AI's default is moving - it is off here and
                ' on in the branch that does the driving - and a switch that can
                ' only raise a flag stops working the day the default meets it.
                ' A run that wants the shuttle can then no longer ask for it.
                Dim on_off As Integer
                If Integer.TryParse(a.Substring(3), on_off) Then
                    TANK_AI = (on_off <> 0)
                End If
            ElseIf a.StartsWith("set=", StringComparison.OrdinalIgnoreCase) Then
                ' set=<map setting>=<value>, forced AFTER the map's own file
                ' loads so it actually sticks - modMapSettings.ApplyOverrides.
                '
                ' Every one of the ~100 per-map settings becomes A/B-testable
                ' from the command line with this, which is what CLI_FORCED was
                ' built for and has never been wired to. Its own comment says
                ' so: "Route them through here when someone next needs one of
                ' them to work." An unknown key is reported by Load rather than
                ' swallowed, so a typo is visible.
                Dim kv = a.Substring(4)
                Dim eq = kv.IndexOf("="c)
                If eq > 0 Then
                    Dim v As Single
                    If Single.TryParse(kv.Substring(eq + 1),
                                       Globalization.NumberStyles.Float,
                                       Globalization.CultureInfo.InvariantCulture, v) Then
                        modMapSettings.CLI_FORCED(kv.Substring(0, eq).Trim().ToLowerInvariant()) = v
                    End If
                End If
            ElseIf a.Equals("gunspec", StringComparison.OrdinalIgnoreCase) Then
                ' Every field the chosen gun carries, at load. The most costly
                ' rule picks the gun; this says what that gun actually holds.
                TANK_GUN_SPEC_DUMP = True
            ElseIf a.Equals("kinddump", StringComparison.OrdinalIgnoreCase) Then
                ' Every name the kind classifier saw, and what it answered.
                KIND_DUMP = True
            ElseIf a.Equals("rebake", StringComparison.OrdinalIgnoreCase) Then
                ' Ignore the saved flight bake and build it fresh. The bake is
                ' kept between runs now, so this is how a run says the saved one
                ' is not to be trusted - after changing what the bake DRAWS
                ' without bumping BAKE_VERSION, which is the case no automatic
                ' check can see.
                FLIGHT_REBAKE = True
            ElseIf a.Equals("navdump", StringComparison.OrdinalIgnoreCase) Then
                ' Write the tank navigation grid as a PNG when it is built.
                TANK_NAV_DUMP = True
            ElseIf a.Equals("treedump", StringComparison.OrdinalIgnoreCase) Then
                ' Every tree placement to a CSV beside the flight bake.
                TREE_DUMP = True
            ElseIf a.Equals("treetrace", StringComparison.OrdinalIgnoreCase) Then
                ' Print every tree species' per draw call verdict at load: LOD,
                ' part kind, vertex and index counts, and the texture it named.
                ' The part classifier is heuristic - palmetto and olive both
                ' misfiled trunks once - so when a species looks wrong this is
                ' the first thing to read. Written already; it just had no way
                ' to be switched on short of a rebuild.
                TREES_DECODE_TRACE = True
            ElseIf a.Equals("freezefx", StringComparison.OrdinalIgnoreCase) Then
                FREEZE_FX = True
            ElseIf a.Equals("clean", StringComparison.OrdinalIgnoreCase) Then
                CLEAN_VIEW = True
            ElseIf a.Equals("half", StringComparison.OrdinalIgnoreCase) Then
                HALF_SIZE_WINDOW = True
            ElseIf a.Equals("noglow", StringComparison.OrdinalIgnoreCase) Then
                ' Turn the FX glow off, so a run WITH and a run WITHOUT this
                ' argument are an A/B of the glow at one camera. There is no
                ' other headless way to move it - FX_GLOW's only other writer
                ' is the ImGui checkbox.
                CLI_FORCED("fx_glow") = 0.0F
            ' glowradius= / glowpasses= / glowstrength= are gone with the
            ' sliders - those three are Const now and cannot be assigned.
            ' noglow survives because FX_GLOW is still a real toggle, and it is
            ' the only headless way to A/B the glow at all.
            ElseIf a.Equals("gridfx", StringComparison.OrdinalIgnoreCase) Then
                ' Light the FX volumetrics from the baked probe field. Off by
                ' default, so a run WITHOUT this argument is the bit-identical
                ' negative control for free.
                CLI_FORCED("sh_grid_fx") = 1.0F
            ElseIf a.StartsWith("gridfxoffset=", StringComparison.OrdinalIgnoreCase) Then
                ' Only for A/B'ing the normal push against 0. See
                ' SH_GRID_OFFSET_FX - 0 is the shipped answer.
                Dim gf As Single
                If Single.TryParse(a.Substring(13), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, gf) Then
                    CLI_FORCED("sh_grid_offset_fx") = gf
                End If
            ElseIf a.Equals("blackfx", StringComparison.OrdinalIgnoreCase) Then
                BLACK_BEFORE_FX = True
            ElseIf a.Equals("fullscreen", StringComparison.OrdinalIgnoreCase) Then
                FULLSCREEN_WINDOW = True
            ElseIf a.Equals("fly", StringComparison.OrdinalIgnoreCase) Then
                ' Start on the baked path the moment the map finishes loading.
                FLY_CAM_PATH = True
            ElseIf a.Equals("record", StringComparison.OrdinalIgnoreCase) Then
                ' Implies fly - the recorder only writes while the flight is
                ' actually driving the camera, so 'record' alone would sit there
                ' producing nothing.
                FLY_CAM_PATH = True
                RECORD_FLIGHT = True
            ElseIf a.Equals("placer=1", StringComparison.OrdinalIgnoreCase) Then
                ' Open the Light Bulb Placer as soon as the map is up.
                SHOW_LAMP_VIEW = True
            ElseIf a.StartsWith("out=", StringComparison.OrdinalIgnoreCase) Then
                RECORD_DIR = a.Substring(4)
                record_dir_from_cli = True
            ElseIf a.StartsWith("still=", StringComparison.OrdinalIgnoreCase) Then
                ' Take ONE still from wherever the camera starts, no flight.
                ' Pair it with cam= to shoot the same view twice.
                '
                ' The count is parsed and then ignored - still capture is a
                ' single frame now, not a burst. The argument keeps its shape so
                ' an existing script still runs instead of failing to parse, and
                ' any positive number means the same thing: take one.
                Dim sn As Integer
                If Integer.TryParse(a.Substring(6), sn) AndAlso sn > 0 Then
                    RECORD_STILL = 1
                End If
            ElseIf a.Equals("uv2audit", StringComparison.OrdinalIgnoreCase) Then
                ' Name every render set loading without a uv2 section.
                UV2_AUDIT = True
            ElseIf a.StartsWith("modelao=", StringComparison.OrdinalIgnoreCase) Then
                ' Model baked AO, headless: modelao=<power>,<sun>.
                '
                ' Same reason lightgain= exists below. These two are the only
                ' controls over how much of a model's baked occlusion reaches
                ' the frame, their defaults of 1/1 were a guess, and answering
                ' "is the AO arriving at all" means shooting the same view at
                ' several values. Without this each value costs a rebuild.
                ' Through CLI_FORCED, not straight at the globals:
                ' both are per-map fields and the map's own file loads after
                ' this, so a direct write is undone before the first frame.
                Dim parts = a.Substring(8).Split(","c)
                Dim p As Single, s As Single
                If parts.Length > 0 AndAlso
                   Single.TryParse(parts(0), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, p) Then
                    CLI_FORCED("model_ao_power") = Math.Max(0.0F, p)
                End If
                If parts.Length > 1 AndAlso
                   Single.TryParse(parts(1), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, s) Then
                    CLI_FORCED("model_ao_sun") = Math.Max(0.0F, s)
                End If
            ElseIf a.StartsWith("lightgain=", StringComparison.OrdinalIgnoreCase) Then
                ' Intensity of the .campath lamps, headless.
                '
                ' PATH_LIGHT_GAIN's only other writer is the ImGui slider, so
                ' without this every trial of a value costs a rebuild. Tuning a
                ' look means a dozen trials, and a dozen rebuilds is how tuning
                ' stops happening.
                Dim g As Single
                If Single.TryParse(a.Substring(10), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, g) Then
                    CLI_FORCED("light_gain") = Math.Max(0.0F, g)
                End If
            ElseIf a.StartsWith("scanlights=", StringComparison.OrdinalIgnoreCase) Then
                ' Scan EVERY installed space for light-emitting models and write
                ' the tables to this path, then quit. space.bin only - no map is
                ' ever fully loaded, so this is seconds per space.
                SCAN_LIGHTS_OUT = a.Substring(11)
            ElseIf a.StartsWith("findmodel=", StringComparison.OrdinalIgnoreCase) Then
                FIND_MODEL = a.Substring(10)
            ElseIf a.Equals("nolampfog", StringComparison.OrdinalIgnoreCase) Then
                ' Null control for the shafts: a run with and without this
                ' differ only by the scattering pass.
                CLI_FORCED("lamp_shafts") = 0.0F
            ElseIf a.StartsWith("foggain=", StringComparison.OrdinalIgnoreCase) Then
                Dim g As Single
                If Single.TryParse(a.Substring(8), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, g) Then
                    CLI_FORCED("shaft_gain") = Math.Max(0.0F, g)
                End If
            ElseIf a.StartsWith("fogfall=", StringComparison.OrdinalIgnoreCase) Then
                Dim g As Single
                If Single.TryParse(a.Substring(8), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, g) Then
                    LAMP_FOG_FALLOFF = Math.Max(0.0F, g)
                End If
            ElseIf a.StartsWith("fogdens=", StringComparison.OrdinalIgnoreCase) Then
                Dim g As Single
                If Single.TryParse(a.Substring(8), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, g) Then
                    CLI_FORCED("shaft_density") = Math.Max(0.0F, g)
                End If
            ElseIf a.StartsWith("fogphase=", StringComparison.OrdinalIgnoreCase) Then
                Dim g As Single
                If Single.TryParse(a.Substring(9), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, g) Then
                    CLI_FORCED("shaft_phase") = g
                End If
            ElseIf a.StartsWith("fogsteps=", StringComparison.OrdinalIgnoreCase) Then
                Dim n As Integer
                If Integer.TryParse(a.Substring(9), n) AndAlso n > 0 Then
                    CLI_FORCED("shaft_steps") = CSng(n)
                End If
            ElseIf a.Equals("lampdebug", StringComparison.OrdinalIgnoreCase) Then
                ' Draw the lamp shadow term rather than the frame.
                LAMP_SHADOW_DEBUG = True
            ElseIf a.Equals("nolampshadow", StringComparison.OrdinalIgnoreCase) Then
                ' The null control for the whole feature: a run WITHOUT this
                ' argument and a run with it differ only by the shadow term.
                CLI_FORCED("lamp_shadows") = 0.0F
            ElseIf a.StartsWith("lampbias=", StringComparison.OrdinalIgnoreCase) Then
                Dim b As Single
                If Single.TryParse(a.Substring(9), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, b) Then
                    CLI_FORCED("lamp_shadow_bias") = b
                End If
            ElseIf a.StartsWith("lampsoft=", StringComparison.OrdinalIgnoreCase) Then
                ' 0 is the hard edged single fetch, which is the A/B partner for
                ' any softened value AND the way to price the twelve taps.
                Dim b As Single
                If Single.TryParse(a.Substring(9), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, b) Then
                    CLI_FORCED("lamp_shadow_soft") = Math.Max(0.0F, b)
                End If
            ElseIf a.StartsWith("lampnbias=", StringComparison.OrdinalIgnoreCase) Then
                Dim b As Single
                If Single.TryParse(a.Substring(10), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, b) Then
                    CLI_FORCED("lamp_shadow_nbias") = b
                End If
            ElseIf a.StartsWith("falloff=", StringComparison.OrdinalIgnoreCase) Then
                ' Companion to lightgain: how tight the core is inside the
                ' radius. Same reason - it is a shader constant otherwise.
                Dim k As Single
                If Single.TryParse(a.Substring(8), Globalization.NumberStyles.Float,
                                   Globalization.CultureInfo.InvariantCulture, k) Then
                    CLI_FORCED("light_falloff") = Math.Max(0.0F, k)
                End If
            ElseIf a.StartsWith("settle=", StringComparison.OrdinalIgnoreCase) Then
                ' Parsed independently of snap/snapquit and applied after the
                ' loop, so the order of the arguments on the command line does
                ' not matter.
                Dim n As Integer
                If Integer.TryParse(a.Substring(7), n) AndAlso n > 0 Then
                    SETTLE_FRAMES = n
                End If
            ElseIf a.Equals("snap", StringComparison.OrdinalIgnoreCase) Then
                AUTO_SNAP_FRAMES = 150
            ElseIf a.Equals("snapquit", StringComparison.OrdinalIgnoreCase) Then
                AUTO_SNAP_FRAMES = 150
                AUTO_SNAP_QUIT = True
            ElseIf STARTUP_MAP Is Nothing Then
                STARTUP_MAP = a
            End If
        Next

        ' THE TANK UI FOLLOWS THE COMMAND LINE. Asking for tanks and then not
        ' being given the panel that drives them would be a trap, so any
        ' tank-shaped argument turns the explorer-only default off. `dev` does
        ' it on its own, for working on the panel without loading a fleet.
        '
        ' SCANNED FROM THE RAW ARGS rather than inferred from the globals they
        ' set, because not all of them set one: `routes` is read inside
        ' TankRenderer straight off GetCommandLineArgs and leaves nothing here
        ' to test.
        For Each a In args
            Dim la = a.Trim().ToLowerInvariant()
            If la = "dev" OrElse la = "tanks" OrElse la = "routes" OrElse
               la.StartsWith("solo=") OrElse la.StartsWith("perteam=") OrElse
               la.StartsWith("ai=") Then
                MAP_ONLY = False
                Exit For
            End If
        Next
        ' SAID OUT LOUD. A published build quietly in a different mode from the
        ' one someone expects is the kind of thing that gets reported as a
        ' missing feature, so the log states which it is either way.
        LogThis("tank: {0}", If(MAP_ONLY,
                "map explorer only - tank, navigation and sim panels hidden (pass dev or tanks for them)",
                "full build - tank and navigation panels shown"))

        ' Applied after the loop so "settle=600 snapquit" and "snapquit
        ' settle=600" behave the same. Only meaningful when a snap was asked
        ' for at all.
        If SETTLE_FRAMES > 0 AndAlso AUTO_SNAP_FRAMES > 0 Then
            AUTO_SNAP_FRAMES = SETTLE_FRAMES
        End If

        If My.Settings.UpgradeRequired Then
            My.Settings.Upgrade()
            My.Settings.UpgradeRequired = False
            My.Settings.Save()
        End If

        ' AFTER the upgrade, or a fresh install reads the pre-upgrade store. The
        ' guard is what makes the setting survive a first run: an install with no
        ' record_dir yet falls through to the default already in RECORD_DIR
        ' rather than being handed an empty string.
        If Not record_dir_from_cli AndAlso
           Not String.IsNullOrWhiteSpace(My.Settings.record_dir) Then
            RECORD_DIR = My.Settings.record_dir
        End If

        ' The rest of the Flight Recorder panel. Restored AFTER the command line
        ' has been parsed would undo an explicit switch, so anything settable
        ' from the command line has to guard itself the way record_dir does -
        ' none of these are, today.
        '
        ' capture_fps is validated rather than trusted: the combo can only
        ' offer 15, 30 and 60, but a hand-edited user.config can hold anything,
        ' and a rate the UI cannot represent would show an empty combo and
        ' encode at a speed nothing asked for.
        If My.Settings.capture_fps = 15 OrElse My.Settings.capture_fps = 30 OrElse
           My.Settings.capture_fps = 60 Then
            CAPTURE_FPS = My.Settings.capture_fps
        End If
        WAIT_VT = My.Settings.wait_vt
        RECORD_HIDE_HUD = My.Settings.record_hud
        FLY_FIXED_STEP = My.Settings.fixed_step
        RECORD_STOP_AT_END = My.Settings.stop_at_end
        RECORD_KEEP_PNGS = My.Settings.keep_pngs

        ' Validated against the offered list, not trusted. A hand-edited config
        ' could otherwise ask for a size the combo cannot show, and the capture
        ' would run at a resolution nothing in the UI admits to - the combo
        ' would fall back to displaying "Window" while the capture used
        ' something else entirely.
        If Window.is_offered_capture_size(My.Settings.capture_w, My.Settings.capture_h) Then
            CAPTURE_W = My.Settings.capture_w
            CAPTURE_H = My.Settings.capture_h
        End If

        main_window = New Window
        main_window.Run()

        ' Per-map settings first - it reads the live values, and only writes
        ' when something actually moved since the map was loaded.
        If MAP_LOADED Then
            modMapSettings.SaveIfChanged(MAP_NAME_NO_PATH)
        End If

        If Not record_dir_from_cli Then My.Settings.record_dir = RECORD_DIR
        My.Settings.capture_fps = CAPTURE_FPS
        My.Settings.wait_vt = WAIT_VT
        My.Settings.record_hud = RECORD_HIDE_HUD
        My.Settings.fixed_step = FLY_FIXED_STEP
        My.Settings.stop_at_end = RECORD_STOP_AT_END
        My.Settings.keep_pngs = RECORD_KEEP_PNGS
        My.Settings.capture_w = CAPTURE_W
        My.Settings.capture_h = CAPTURE_H
        My.Settings.use_tessellation = USE_TESSELLATION
        CommonProperties.SaveToSettings()
        My.Settings.Save()
    End Sub
End Module
