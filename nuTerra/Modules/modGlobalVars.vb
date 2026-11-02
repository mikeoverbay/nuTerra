Imports System.Text
Imports OpenTK.Mathematics

Module modGlobalVars
    Public map_scene As MapScene

    Public BG_MAX_VALUE As Integer
    Public BG_VALUE As Integer
    Public BG_TEXT As String
    Public NAVMAP_Visable As Boolean = True

    ' VT params
    ' Overlay showing the baked sun depth map, for checking the sun camera
    ' actually frames the map.
    Public SHOW_SUN_SHADOW_VIEWER As Boolean = False
    Public SHOW_STATS_WINDOW As Boolean = False

    ' Mouse damping (Settings -> Camera), the three.js OrbitControls model:
    ' each frame the camera takes this fraction of the pending mouse delta
    ' (rotate, zoom and pan all ride it) and the rest carries over. Rides the
    ' per-map settings as "mouse_damp". OrbitControls ships 0.05; 1.0 is the
    ' old direct 1:1 response.
    Public ROT_DAMPING As Single = 0.1F

    '''<summary>
    ''' Metres added to every water surface at draw time. The data has no such
    ''' field - Fishing Bay authors exact heights and its mesh matches them to
    ''' the millimetre - so this is a viewer-side trim for judging by eye,
    ''' saved per map.
    '''</summary>
    Public WATER_Y_OFFSET As Single = 0.0F

    '''<summary>
    ''' Water is masked out where the pixel beneath it is a MODEL within this
    ''' many metres below the surface - which is what a boat interior is. The
    ''' game does this properly with excluded_water hull volumes baked into the
    ''' models; those are not parsed, and the G-buffer flag channel plus a depth
    ''' band is the viewer's stand-in. 0 disables. Saved per map.
    '''</summary>
    Public WATER_EXCLUDE_BAND As Single = 1.5F

    '''<summary>
    ''' Screen space reflections on wet surfaces. Reflects the geometry in the
    ''' frame that was just drawn, which is the only thing on hand that knows
    ''' where the buildings are - a cubemap cannot, it is the sky.
    '''</summary>
    ' Pooled water, driven by the global map's wet channel. Both are live
    ' sliders because the balance between them is an eye judgement: the
    ' reflection says surface and the bed darkening says depth, and how much
    ' of each a map wants is not something a measurement settles.
    ' Let a water body YIELD where the global map already says the ground is
    ' wet - the deferred wet path draws pooled water there, and a body over
    ' the top is the second water on the same pixels. Off by default: a lake
    ' bed that IS flagged wet would lose its lake.
    Public WATER_MASK_WET As Boolean = False
    Public WATER_MASK_MIN As Single = 0.5F
    Public WATER_DEPTH As Single = 0.45F   ' bed brightness under full water
    Public SSR_ENABLED As Boolean = True
    Public SSR_INTENSITY As Single = 0.7F
    Public SSR_STEPS As Integer = 32
    '''<summary>Metres a hit may sit behind the ray and still count. Too large
    ''' smears reflections across depth gaps; too small drops thin geometry.</summary>
    Public SSR_THICKNESS As Single = 1.5F
    '''<summary>Metres per march step, before the per-step growth.</summary>
    Public SSR_STRIDE As Single = 0.35F
    Public SHADOW_VIEW_LO As Single = 0.0F
    Public SHADOW_VIEW_HI As Single = 1.0F

    ' Map-wide sun shadow baked into the VT page. ON by default - it measured
    ' 222 fps against 218 with no shadows at all, so at steady state it is very
    ' nearly free, and it is the only thing shadowing terrain and static models
    ' now that the live cascades carry trees alone.
    '
    ' The cost it does have is at bake time (4 extra taps per page texel), and a
    ' page resolves it at its own mip, so neighbouring pages at different mips
    ' can seam at a chunk edge. Both are open problems, neither is a reason to
    ' ship it off.
    '
    ' This default matters more than it looks: modMapSettings.Load only applies
    ' keys the file actually contains, so every settings file written before the
    ' baked_shadow key existed falls through to whatever this says.
    Public BAKED_SHADOW_ENABLED As Boolean = True

    '''<summary>
    ''' Use Moment Shadow Maps for the baked shadow instead of PCF over a depth
    ''' map. Moments are linear, so the map can be blurred and mipmapped once at
    ''' bake time and sampled with a single trilinear fetch - which is the only
    ''' way to get soft edges and correct minification without spending taps
    ''' every frame. Toggling re-bakes.
    '''</summary>
    Public MSM_SHADOW_ENABLED As Boolean = False

    ''' <summary>Mix toward a well-conditioned distribution. Raise if the solve
    ''' goes unstable over flat ground; lower for tighter contact shadows.</summary>
    Public MSM_MOMENT_BIAS As Single = 0.0003F

    ''' <summary>
    ''' Penumbra shaping, applied to both shadow paths before the light sees them.
    ''' Filtering decides how far a transition reaches; these decide how much of
    ''' that reach is visible, so the footprint can stay wide - which is what
    ''' keeps minification and antialiasing well behaved - while the edge reads
    ''' tight. Narrowing the band sharpens; closing it would re-alias, so the
    ''' shader keeps a floor between them.
    '''
    ''' LO doubles as the light-leak control on the moment path.
    ''' </summary>
    Public SHADOW_PENUMBRA_LO As Single = 0.15F
    Public SHADOW_PENUMBRA_HI As Single = 1.0F
    Public UPLOADS_PER_FRAME As Integer = 1
    ' Instrument (default off): per-bake page identity + per-frame VT stats
    ' in the log, for VT churn hunts.
    Public VT_BAKE_TRACE As Boolean
    ' Trace every tree species' draw-call classification at load (the part
    ' classifier is heuristic and has misfiled trunks before).
    ''' <summary>Write every tree placement to a CSV beside the flight bake -
    ''' species, position, declared height and the placement's scale - so what
    ''' the bake read can be joined against what the asset says it is.</summary>
    Public TREE_DUMP As Boolean = False

    Public TREES_DECODE_TRACE As Boolean
    ' Multiplier on the authored water-fog inverse depth (BWWa +0x70) -
    ' above 1 the water goes opaque sooner, below 1 it clears up.
    Public WATER_FOG_MUL As Single = 10.0F

    ''' <summary>
    ''' Scales a water body's authored fresnel BIAS - the reflectance looking
    ''' straight down, and so how much sky is in the water from above.
    '''
    ''' 07_lakeville authors 0.200. Real water is about 0.02, and the sky cube
    ''' the reflection comes from is a LINEAR lighting input being sampled by a
    ''' pass that runs after the tone curve, so it arrives brighter than the
    ''' sky actually drawn. Between them that is most of why the water reads
    ''' washed out from above. 1.0 is as authored; 0 removes the floor and
    ''' leaves only the grazing-angle reflection the exponent gives.
    ''' </summary>
    Public WATER_FRESNEL_MUL As Single = 0.5F

    ''' <summary>
    ''' Scales a water body's authored fresnel EXPONENT. Higher confines the
    ''' reflection to grazing angles, so looking down you get water and looking
    ''' along it you still get a mirror. 07_lakeville authors 20.
    ''' </summary>
    Public WATER_FRESNEL_POW As Single = 1.0F

    ' ---- global fog (DeferredFog.frag / MapFog.vb) ----------------------
    ' The pass used to read its fog amount from the frame's alpha, which
    ' travels through the window's back buffer - requested with no alpha bits -
    ' so it arrived as 1.0 and the "fog" was a flat gamma lift with no depth in
    ' it at all (measured: fog_level 0.55 and 1.0 rendered the same frame).
    ' It now computes its own factor from gPosition, and these shape it.
    ''' <summary>Extinction per metre for the distance term, 1 - exp(-d*dist).
    ''' 0.012 halves the scene at ~58 m.</summary>
    Public FOG_DENSITY As Single = 0.012F
    ''' <summary>Metres above the fog floor over which the fog thins to 1/e.
    ''' Large = uniform fog.</summary>
    Public FOG_HEIGHT As Single = 40.0F
    ''' <summary>Fog floor, metres relative to the map's MEAN height. Below it
    ''' the height term is 1.</summary>
    Public FOG_FLOOR_OFFSET As Single = 0.0F
    ''' <summary>How much the drifting noise modulates the fog, 0..1. 0 is a
    ''' smooth haze; 1 is +-40% patches.</summary>
    Public FOG_NOISE As Single = 0.15F
    ''' <summary>Fog tint override, sRGB 0..1. Any component below 0 means
    ''' "use the map's own fog colour" (CommonProperties.fog_tint).</summary>
    ''' <summary>How much fog the sky gets, 0..1 of fog_level. Less than 1
    ''' keeps the sky texture showing through the haze.</summary>
    Public FOG_SKY As Single = 0.6F
    ''' <summary>Fog noise cell size in metres. Small is billows at street
    ''' scale; large is slow rolls across the map.</summary>
    Public FOG_NOISE_M As Single = 350.0F
    ''' <summary>How fast the fog noise drifts, in noise units per second.
    ''' 0 holds it still; 0.03 was the hard-coded value it had.</summary>
    Public FOG_SPEED As Single = 0.03F

    ''' <summary>Baked occlusion on models, the game's two curves. Ambient is
    ''' scaled by 1 - occl^power: 1 is linear, higher keeps more ambient in
    ''' the creases. Sun is scaled by 1 - occl * mult: 0 leaves the sun alone,
    ''' 1 lets full occlusion put a surface fully in shadow.</summary>
    Public MODEL_AO_POWER As Single = 1.0F
    Public MODEL_AO_SUN As Single = 1.0F

    ''' <summary>Log every render set that has no uv2 section. Off by default -
    ''' it is one line per section and most models neither have nor want one.
    ''' Turned on by the uv2audit launch argument.</summary>
    Public UV2_AUDIT As Boolean = False
    Public FOG_TINT_R As Single = -1.0F
    Public FOG_TINT_G As Single = -1.0F
    Public FOG_TINT_B As Single = -1.0F
    ' Per-pixel outland PBR from the cascade normal map (R = shine, B =
    ' metal) instead of constants. Default OFF: on Sand River R is the
    ' cutout mask (~0.91) and B is dead - it runs the sun spec hot.
    Public OUTLAND_PBR_NM As Boolean = False
    ' Outland specular intensity (gGMF.y) for the constant path - the field's
    ' sand pages run ~0.1-0.2 through this deferred; dial to match by eye.
    Public OUTLAND_SPEC As Single = 0.15F
    ' The candidate real detailAlbedoSml (TerrainSettings1.noise_texture) on
    ' the outland, A/B against the exact-no-op neutral. Repeats is a live
    ' slider because the game's factor (64 / g_chunks * uvScale) is engine-fed.
    Public OUTLAND_USE_DETAIL As Boolean = True
    Public OUTLAND_DETAIL_TILES As Single = 64.0F
    ' Blend the map-wide global_AM into the outland albedo bake, the same way
    ' t_mixer bakes it into every playfield VT page - without it the field is
    ' pulled toward the global map's tone and the outland stays raw tile
    ' colour: a visible colour step at the map edge.
    Public OUTLAND_GLOBAL_TINT As Boolean = True
    ' How much raw global remains blended in at full distance (the seam is
    ' always 100% global, matching the game's distant-terrain shader which
    ' writes g_globalAlbedoMap verbatim).
    Public OUTLAND_GLOBAL_BASE As Single = 0.35F
    ' Background outland decimation: threshold edge collapse per cull block
    ' after the weld, swapping in a new index buffer when done (91-94% fewer
    ' triangles at eps 0.25 in the offline prototype). eps is the max mean
    ' surface deviation in metres; the far cascade runs at 2x.
    Public OUTLAND_DECIMATE As Boolean = True
    Public OUTLAND_DECIMATE_EPS As Single = 0.25F
    ' Debug view: terrain tinted by the resident VT page's mip (checker =
    ' page cells), with a colour-key window. Settings -> VT shows the window;
    ' the window's own checkbox flips the overlay, its slider sets the blend.
    Public VT_PAGE_DEBUG As Boolean
    Public VT_PAGE_DEBUG_COLOR As Boolean = True
    Public VT_PAGE_DEBUG_MIX As Single = 0.45F
    ' Overlay shows mipfract greyscale instead of page colours - the moving
    ' bands are the trilinear blend sweeping between two coarse pages.
    Public VT_DEBUG_MIPFRACT As Boolean
    ' Test lever, affects REAL rendering: snap the VT trilinear blend to the
    ' nearest page mip. If the settling flicker dies with this on, the
    ' between-mips morph is the carrier.
    Public VT_NEAREST_MIP As Boolean
    ' 2048 is the hard ceiling - Texture2DArray depth. At TILE_SIZE 256 the atlas
    ' costs 256KB a tile (64 colour + 64 normal + 128 uncompressed specular), so
    ' this is a 512MB resident set. Bigger cache means fewer evictions, which
    ' means fewer re-bakes - and the bake is the expensive part.
    Public NUM_TILES As Integer = 2048
    Public VT_NUM_PAGES As Integer = 1024
    Public TILE_SIZE As Integer = 256
    Public FEEDBACK_WIDTH As Integer = 32
    Public FEEDBACK_HEIGHT As Integer = 32

    ' https://www.khronos.org/registry/OpenGL/extensions/NV/NV_representative_fragment_test.txt
    Public USE_REPRESENTATIVE_TEST As Boolean

    ' https://github.com/nvpro-samples/gl_occlusion_culling
    Public USE_RASTER_CULLING As Boolean = True

    Public WORK_GROUP_SIZE As Integer = 32

    Public USE_TESSELLATION As Boolean = False

    'Shading
    Public DUMMY_ATLAS As GLTexture
    Public FXAA_enable As Boolean = True
    Public FXAA_text As String = "FXAA On"
    Public TIME_OF_DAY As Single
    Public SUN_SCALE As Single
    Public RIPPLE_FRAME_NUMBER As Integer
    ''' <summary>Seconds since launch, for FX UV animation. Wrapped at an hour
    ''' so Single precision never gets grainy; every consumer uses it inside
    ''' fract()-like scrolling where the wrap is invisible.</summary>
    Public FX_TIME As Single

    ''' <summary>
    ''' Freeze the FX clock. The volumetric UV scroll rides FX_TIME, so two
    ''' captures of the same scene never match pixel for pixel while it runs -
    ''' which makes an automated before/after diff useless. Frozen, the only
    ''' thing that can move between two shots is the change under test.
    ''' </summary>
    Public FREEZE_FX As Boolean = False

    ''' <summary>
    ''' Camera handed in on the command line, applied once the map is up.
    ''' Format: cam=radius,xangle,yangle,lookX,lookY,lookZ - exactly the six
    ''' values Snapshot prints, so a saved snapshot can be pasted straight back.
    ''' </summary>
    Public STARTUP_CAM As Single() = Nothing

    ''' <summary>
    ''' Frames to wait after the map is up before firing Snapshot on its own,
    ''' then quitting. Zero means never. The harness cannot click the button,
    ''' so without this every automated run is judged from pixels alone - and
    ''' pixels cannot say whether a draw was even issued.
    ''' </summary>
    Public AUTO_SNAP_FRAMES As Integer = 0
    Public AUTO_SNAP_QUIT As Boolean = False

    ''' <summary>
    ''' Override for AUTO_SNAP_FRAMES, from the settle=N launch argument.
    ''' Zero means use the default. Raised when a capture has to wait for a
    ''' particle column to reach steady state - the emitters run at 1-5 per
    ''' second against 3-6 s lifetimes, so the default 150 frames catches a
    ''' column that is still filling.
    ''' </summary>
    Public SETTLE_FRAMES As Integer = 0

    ''' <summary>
    ''' Set for one frame to make the FX pass measure itself: the colour buffer
    ''' is read back either side of draw_fx and the difference logged. Two
    ''' glReadPixels stall the pipeline hard, so this is never left on.
    ''' </summary>
    Public FX_DIFF_THIS_FRAME As Boolean = False

    ''' <summary>Open at half the usual size - harness runs only.</summary>
    ''' <summary>
    ''' Draw the card particle system. OFF until the frame-blacking issue in
    ''' MapParticles.Draw is found - see the note at the call site.
    ''' </summary>
    Public PARTICLES_ENABLED As Boolean = True

    ''' <summary>
    ''' Draw particle cards as untextured wireframe, coloured by age (green new,
    ''' red old). Separates "is the simulation flowing correctly" from "are the
    ''' sprites right" - which is how the size bug was found: textured, a wrong
    ''' size track just looked like grey soup. Toggle in Settings -> Debug.
    ''' </summary>
    Public PARTICLES_WIRE As Boolean = False

    ''' <summary>
    ''' Light the particle cards. OFF restores the old path exactly - texture
    ''' times the authored tint, no probe, no exposure, no tone curve - which
    ''' is the A/B for the smoke silhouettes. See particle.frag for why the
    ''' unlit path cuts hard edges where two tints overlap.
    ''' </summary>
    Public CARD_LIT As Boolean = True

    ''' <summary>
    ''' Gain on the probe term of the card lighting, on top of the AMBIENT and
    ''' ambient_sat scaling the ground already gets. 1 puts a white card at the
    ''' ground's own ambient level.
    ''' </summary>
    Public CARD_AMBIENT As Single = 1.0F

    ''' <summary>
    ''' Flat share of the sun a card receives. Smoke has no normal to take a
    ''' cosine against and is not shadowed, so this is a fraction of
    ''' sunColor * sun_strength, not a dot product. 0 is sky light alone.
    ''' </summary>
    Public CARD_SUN As Single = 0.3F

    ''' <summary>
    ''' Soft-particle fade range as a fraction of the card's half-extent,
    ''' floored at 0.5 m in the shader. The fixed 0.5 m it replaces was a
    ''' knife edge where a 14 m card crossed a roof plane.
    ''' </summary>
    Public CARD_SOFT_FRAC As Single = 0.35F

    ''' <summary>
    ''' Opacity gain on the cards of any emitter whose name contains "big" -
    ''' on the monastery house that is smoke_Big, the emitter whose colour
    ''' track drifts blue over the card's life. The owner's call once the cards
    ''' were lit: the blue read too thin behind the grey. 1 is as authored.
    ''' Keyed on the emitter name because that is the only handle the data
    ''' offers - the colour is a track, not a tag.
    ''' </summary>
    Public CARD_ALPHA_BIG As Single = 1.6F

    ''' <summary>
    ''' Opacity gain on every other smoke emitter's cards - smoke_Slow and
    ''' smoke_Fast on the monastery house, the grey ones. Same call, the other
    ''' way: the grey read too solid. 1 is as authored.
    ''' </summary>
    Public CARD_ALPHA_SMALL As Single = 0.6F

    ''' <summary>Particle effect placements read from space.bin's BWPs section.</summary>
    Public PFX_PLACEMENTS As List(Of modParticles.PfxPlacement) = Nothing

    Public HALF_SIZE_WINDOW As Boolean = False

    ''' <summary>
    ''' Clear the colour buffer to black immediately before the FX pass, so the
    ''' frame contains the effects and nothing else. Done as a clear rather than
    ''' by editing deferred.frag: no shader is touched, and a rebuild cannot
    ''' silently undo it (copying shaders/ over bin/ did exactly that).
    ''' </summary>
    Public BLACK_BEFORE_FX As Boolean = False

    ''' <summary>
    ''' Strip the on-screen furniture - minimap and menu bar - for harness runs.
    ''' A frame meant to show one faint effect against black is ruined by UI
    ''' chrome: it dominates any pixel statistic taken over the whole frame.
    ''' Applied AFTER the per-map settings load, which would otherwise switch
    ''' the minimap back on.
    ''' </summary>
    Public CLEAN_VIEW As Boolean = False
    Public RIPPLE_MASK_TIME As Single
    Public MAX_MAP_HEIGHT As Single
    Public MIN_MAP_HEIGHT As Single
    Public MEAN_MAP_HEIGHT As Double
    Public TOTAL_HEIGHT_COUNT As Integer

    '============================================================
    ' this setting tweaks the mip biasing!
    Public GLOBAL_MIP_BIAS As Single = -0.75

    '============================================================
    'Render related
    Public T1_Y As Single
    Public T2_Y As Single
    Public DELTA_TIME As Single

    ''' <summary>
    ''' The step EVERYTHING animated advances by this frame. Set once per frame
    ''' in OnRenderFrame; read by the FX clock, the particles, the fog and the
    ''' water.
    '''
    ''' Not DELTA_TIME, because a capture frame does not take the time it
    ''' represents. A recorded frame stands for 1/60 s of video but costs about
    ''' 285 ms of wall clock to render, read back and encode - so anything riding
    ''' the real frame time runs roughly seventeen times too fast in the finished
    ''' file. Smoke boiling away while the camera creeps forward is exactly that.
    '''
    ''' Zero while the recorder is waiting for the virtual texture. The wait is
    ''' not part of the flight, so no time may pass during it - otherwise the
    ''' smoke advances by however long the terrain happened to take to stream,
    ''' which differs at every point on the route.
    ''' </summary>
    Public ANIM_DELTA As Single

    ''' <summary>Accumulated ANIM_DELTA. For animation that wants a clock rather
    ''' than a step - the water ripple loop reads this.</summary>
    Public ANIM_TIME As Double
    Public NORMAL_DISPLAY_MODE As Integer ' 0 None, 1 by vertex, 2 by face
    Public SHOW_BOUNDING_BOXES As Boolean
    '''<summary>Restrict the box overlay to GFX/volumetric instances.</summary>
    Public BOXES_VOLUMETRIC_ONLY As Boolean = True
    Public LOOP_COUNT As Integer = 200
    Public FPS_COUNTER As Integer
    Public FPS_TIME As Integer
    Public DONT_HIDE_HUD As Boolean = True
    Public DONT_HIDE_MINIMAP As Boolean = True
    Public SHOW_LOD_COLORS As Boolean
    'ascii characters
    Public ASCII_ID As GLTexture
    'wire flags
    Public WIRE_MODELS As Boolean
    Public WIRE_DECALS As Boolean
    Public WIRE_TERRAIN As Boolean
    Public WIRE_OUTLAND As Boolean
    'grid display
    Public SHOW_CHUNKS As Boolean
    Public SHOW_GRID As Boolean
    Public SHOW_BORDER As Boolean
    Public SHOW_CHUNK_IDs As Boolean
    'models
    Public DIRECTION_TEXTURE_ID As GLTexture
    Public MINI_WORLD_MOUSE_POSITION As Vector2
    Public MINI_MOUSE_CAPTURED As Boolean
    '============================================================
    ' background images
    Public nuTERRA_BG_IMAGE As GLTexture
    Public CHECKER_BOARD As GLTexture
    '============================================================
    Public LIGHT_POS As Vector3
    Public LIGHT_RADIUS As Single 'Used when orbiting the light
    Public LIGHT_ORBIT_ANGLE_X As Single 'Used when orbiting the light
    Public LIGHT_ORBIT_ANGLE_Z As Single 'Used when orbiting the light
    Public LIGHT_ORBIT_ANGLE As Single
    Public PAUSE_ORBIT As Boolean = True
    Public LIGHT_SPEED As Single = 0.02F


    '============================================================
    'mouse camera related
    Public MOVE_CAM_Z, M_DOWN, MOVE_MOD, Z_MOVE, M_SPIN As Boolean ' mouse control booleans
    Public WASD_SPEED As Single = 0
    Public WASD_VECTOR As Point
    Public M_MOUSE As New Point
    ' Boolean, not Integer. Its only two uses are a checkbox and an If;
    ' ImGui.NET 1.91 added ReadOnlySpan(Of Char) overloads, so passing an
    ' Integer to Checkbox's ByRef Boolean became an ambiguous narrowing
    ' call rather than the quiet copy-in/copy-out it used to be.
    Public SHOW_CURSOR As Boolean
    '============================================================
    Public PROJECTIONMATRIX As New Matrix4
    Public VIEWMATRIX As New Matrix4
    '============================================================
    'Map related
    Public PLAYER_FIELD_CELL_SIZE As Single
    Public MAP_SIZE As Vector2
    Public MINI_MAP_SIZE As Integer = 240
    Public MINI_MAP_NEW_SIZE As Integer = 240
    Public MAP_NAME_NO_PATH As String = ""
    Public STARTUP_MAP As String ' optional map name passed on the command line
    Public MAP_LOADED As Boolean = False 'Rendering/settings clause
    Public TEMP_STORAGE As String 'Work are on users SSD/HDD
    Public DUMMY_TEXTURE_ID As GLTexture 'texture id 
    Public MAP_SELECT_BACKGROUND_ID As GLTexture 'texture id 
    '
    Public SHOW_MAPS_SCREEN As Boolean = False 'show pick menu screen
    Public SHOW_LOADING_SCREEN As Boolean = False 'show loading screen flag
    Public BLOCK_MOUSE As Boolean 'pick menu flag
    Public FINISH_MAPS As Boolean 'pick menu flag
    '
    Public EXPORT_STL_MAP As Boolean

    'Block loading flags. They are used for skipping loading of data.
    Public DONT_BLOCK_TERRAIN As Boolean
    Public DONT_BLOCK_OUTLAND As Boolean
    Public DONT_BLOCK_TREES As Boolean
    '''<summary>Tree placements that survived the frustum this frame, and in total.</summary>
    Public TREES_DRAWN As Integer
    Public TREES_TOTAL As Integer
    '''<summary>Tree placements drawn into the shadow map this update.</summary>
    Public TREES_CASTING As Integer

    '''<summary>Visible-tree split by LOD, e.g. "88/210/641", for the stats
    ''' panel - the direct check that distance is actually demoting geometry.</summary>
    Public TREES_LOD_TEXT As String = ""
    Public DONT_BLOCK_DECALS As Boolean
    '''<summary>Fade decals out at the box edge when their texture runs to its border.</summary>
    ''' <summary>
    ''' L2 spherical harmonics for the map's diffuse ambient, 9 RGB coefficients,
    ''' read from environments/&lt;env&gt;/probes/global/rem_sh.xml. The game lights
    ''' ambient with these instead of a flat colour, which is what gives surfaces
    ''' form in shade - a wall facing the sky picks up blue, one facing the ground
    ''' picks up warm bounce. Identity fallback is a flat grey so a map without
    ''' probes still renders.
    ''' </summary>
    Public SH_AMBIENT(8) As Vector3
    ''' <summary>Brightest luminance in the probe, from rem_sh.xml/max_lum.</summary>
    Public SH_MAX_LUM As Single = 1.0F
    ''' <summary>True once rem_sh.xml has been read for the current map.</summary>
    Public SH_AMBIENT_LOADED As Boolean
    ''' <summary>Use the SH probe for ambient instead of the flat constant.</summary>
    Public USE_SH_AMBIENT As Boolean = True

    ' ------------------------------------------------------------------------
    ' SH probe FIELD - probes/sh_grid/<hash>_sh_grid.dds
    '
    ' Where SH_AMBIENT above is ONE probe stretched over the whole map, this is
    ' a baked grid of them: an RGBA16F volume, 8 slices, one probe every 5 m
    ' (Abbey is 280x280 over a 1400 m box). Seven slices carry a probe's packed
    ' SH9; slice 6's alpha is that probe's reference height; slice 7 is padding.
    '
    ' FOLDED INTO THE REAL LIGHTING. deferred.frag evaluates the field and
    ' blends it over the flat global probe's irradiance by sh_grid_mix, inside
    ' the sh_grid_enabled branch. USE_SH_GRID_FX extends the same field to the
    ' FX volumetrics so smoke and the ground under it agree.
    ' ------------------------------------------------------------------------

    '''<summary>The volume texture, Nothing when the map ships no grid.</summary>
    Public SH_GRID_ID As GLTexture
    '''<summary>True once both WGSH and the volume have loaded for this map.</summary>
    Public SH_GRID_LOADED As Boolean
    '''<summary>Master switch for sampling the field at all.</summary>
    Public USE_SH_GRID As Boolean = True

    '''<summary>World box of the bake, from the space.bin WGSH section.</summary>
    Public SH_GRID_CENTRE As Vector3
    Public SH_GRID_SIZE As Vector3
    '''<summary>Metres over which the field fades out to the global probe.</summary>
    Public SH_GRID_FADE As Single = 15.0F
    '''<summary>Metres between probes - size.x / grid width. 5 m on most maps.</summary>
    Public SH_GRID_SPACING As Single = 5.0F
    '''<summary>True once the WGSH section has been read.</summary>
    Public WGSH_LOADED As Boolean

    ''' <summary>
    ''' The FIELD'S OWN fallback probe, from the rem_sh.xml sitting beside the
    ''' grid texture. Emphatically not probes/global/rem_sh.xml - on Abbey the
    ''' global one is about 1.8x brighter, and fading the field out to it put a
    ''' bright band across the top of every wall.
    ''' </summary>
    Public SH_GRID_SH9(8) As Vector3

    ''' <summary>
    ''' Metres to push the lookup along the surface normal. At 5 m spacing a
    ''' good number of probes sit INSIDE buildings and bake to near black; a
    ''' wall's surface lands on the boundary between those and the open-air
    ''' probes, so the tap mixes lit against black. Pushing the lookup outward
    ''' samples open air only. Moves the LOOKUP, never the height test.
    ''' </summary>
    Public SH_GRID_OFFSET As Single = 1.5F

    ''' <summary>
    ''' Light the FX volumetrics from the baked field as well as the ground.
    '''
    ''' DEFAULT OFF, and it is a look decision, not a bug fix. The field is
    ''' measurably darker than the flat global probe the FX uses today, so lit
    ''' smoke gets dimmer and shifts hue when this is on. Some of the smoke's
    ''' current visibility is the accident that the ground is already
    ''' grid-darkened and the smoke is not; this removes that. The smoke was
    ''' fought back from invisible once, which is why the owner turns this on,
    ''' not the code.
    '''
    ''' Only lit materials move - the ambient sits inside volumetric.vert's
    ''' g_enableAO gate, which additive fire usually authors False. On maps
    ''' that author additive AND lit together this DOES change fire.
    ''' </summary>
    Public USE_SH_GRID_FX As Boolean = False

    ''' <summary>
    ''' The FX pass's own normal push, SEPARATE from SH_GRID_OFFSET and zero by
    ''' default. The 1.5 m push exists to keep a wall's lookup out of the
    ''' near-black probes baked inside buildings - a job a smoke card floating
    ''' in open air does not have. Its normals are not a coherent billboard, so
    ''' a per-normal push scatters neighbouring vertices' lookups by up to a
    ''' whole probe cell and splits one column left to right. Kept as a
    ''' variable only so it can be A/B'd; 0 is the answer.
    ''' </summary>
    Public SH_GRID_OFFSET_FX As Single = 0.0F

    ''' <summary>
    ''' Bloom on the FX pass - the halo around fire.
    '''
    ''' Only possible now that the FX accumulate into a float target: the glow
    ''' is built from energy the old Rgba8 path had already flattened away.
    ''' Blending straight into an 8 bit buffer left nothing to glow with -
    ''' every hot pixel was white by the time the pass was done.
    ''' </summary>
    ''' <summary>
    ''' Debug view: render every model's VERTEX COLOUR stream as its albedo.
    '''
    ''' The stream is mostly unused - it defaults to white for any mesh that
    ''' ships no colour section - but it is load-bearing on the GFX volumetric
    ''' meshes, and it is the authored signal behind g_vertexColorMode. On the
    ''' D-Day trenches it marks a thin band of dark verts around the top rim at
    ''' ground level, which is the lip that dissolves into the terrain.
    '''
    ''' Driven by a #ifdef, not a uniform, so with the view off the shader
    ''' compiles to exactly the program it did before. Toggling recompiles, the
    ''' same way ModelPicker toggles PICK_MODELS.
    ''' </summary>
    Public SHOW_VERTEX_COLOURS As Boolean = False

    Public FX_GLOW As Boolean = True

    ''' <summary>
    ''' How much of the FX glow a nearer surface blocks.
    '''
    ''' The FX cards are already depth-tested - fx_fbo borrows gDepth - so fire
    ''' behind a building is correctly hidden. The BLUR is not: it spreads in
    ''' screen space after that test and the composite adds it fullscreen, so
    ''' glow lands on building faces turned away from the fire that made it.
    '''
    ''' 0 would be the old behaviour and 1 blocks it entirely. 0.85 is the
    ''' owner's tuning, judged on screen: it stops the glow reading as light on
    ''' faces turned away from the fire while leaving a little spill, because
    ''' glare over a foreground silhouette is a real camera effect and removing
    ''' all of it reads flat.
    ''' </summary>
    Public Const FX_GLOW_OCCLUSION As Single = 0.85F

    ''' <summary>
    ''' Depth gap over which the block fades in, in raw depth-buffer units.
    ''' Non-linear, so it is coarse far away and fine up close - which is the
    ''' right way round, since that is where the artefact is visible.
    ''' </summary>
    ''' <summary>Raised from 0.003 when the blur targets went 8-bit: one step of
    ''' an 8-bit alpha is 1/255 = 0.0039, so the old bias was NARROWER THAN ONE
    ''' QUANTUM and the smoothstep collapsed to a hard flip. 0.012 spans three
    ''' steps, which is the least that still fades.</summary>
    Public Const FX_GLOW_OCCLUSION_BIAS As Single = 0.012F

    ' ----------------------------------------------------------------------
    ' Glow shape. HARD WIRED at the owner's call, after tuning them live
    ' against the fire on 19_monastery. Const, not variables: these are a
    ' settled look, and the sliders that set them are gone. Change them here
    ' and rebuild, or put the sliders back to re-tune.
    ' ----------------------------------------------------------------------

    ''' <summary>
    ''' How much of the blurred energy to add back. 1.0 would add it at the
    ''' strength it was emitted; 2.0 deliberately overdrives it, because the
    ''' halo is spread over far more pixels than the core it came from and at
    ''' unity it reads as a soft edge rather than as light coming off a fire.
    ''' </summary>
    Public Const FX_GLOW_STRENGTH As Single = 2.0F

    ''' <summary>
    ''' Where the bright pass starts keeping energy.
    '''
    ''' NOTE THIS IS BELOW 1.0, and that is a deliberate look choice, not an
    ''' oversight. 1.0 is the principled value - gFX_HDR holds the
    ''' premultiplied sum before composite_fx scales it back, so above 1.0 is
    ''' exactly the energy that used to clip against Rgba8, and glowing only
    ''' that is defensible from first principles.
    '''
    ''' 0.42 reaches below it, so SMOKE GLOWS TOO - and that is the point of
    ''' the exact value. It is a FLOOR found by eye, not a midpoint: under 0.42
    ''' the smoke starts glowing badly, and at 0.42 it is only lightly lit,
    ''' which is what was wanted. Lower it and the smoke will bloom; there is
    ''' no headroom below this number.
    '''
    ''' Any comment claiming the bright pass ignores smoke is describing the
    ''' 1.0 threshold, not this one.
    ''' </summary>
    Public Const FX_GLOW_THRESHOLD As Single = 0.42F

    ''' <summary>
    ''' Encode range for the 8-bit blur targets.
    '''
    ''' fx_bright divides by this and fx_composite multiplies back, so energy up
    ''' to this many times over-range survives a buffer that only holds 0..1.
    ''' Anything brighter clips - which is the old Rgba8 failure, just moved to
    ''' a threshold we choose rather than sitting at 1.0.
    '''
    ''' 4 because the bright pass has already SUBTRACTED the threshold, so what
    ''' reaches here is the excess, not the absolute value - a fire at 4.4 in
    ''' gFX_HDR arrives as 4.0. Raising it buys headroom at the cost of
    ''' precision in the faint halo, which is where banding lives.
    ''' </summary>
    Public Const FX_GLOW_RANGE As Single = 4.0F

    ''' <summary>
    ''' Dither added as the FX leave float, in destination LSBs. 0 is off.
    '''
    ''' A variable and not a Const because it exists to be A/B'd: the question
    ''' is whether the banding on smoke goes away, and that is judged by
    ''' toggling it with the plume on screen, not by reading a number. See the
    ''' note in fx_composite.frag for why that pass is the right place.
    '''
    ''' 1 LSB is the textbook TPDF amplitude - enough to decorrelate the
    ''' quantisation error completely, small enough to sit under what the eye
    ''' picks out of a moving frame.
    ''' </summary>
    Public FX_DITHER As Single = 1.0F

    ''' <summary>
    ''' How far the glow reaches, as a multiple of one blur texel.
    '''
    ''' Scales the STEP between the blur's taps. The kernel is a fixed 9 taps,
    ''' so widening this way costs nothing at all - but it also spreads those 9
    ''' taps thinner, and far enough out they stop overlapping and the halo can
    ''' show faint rings. FX_GLOW_PASSES is the cure for that, not a smaller
    ''' radius.
    '''
    ''' Taps land on texel centres at whole numbers and between them at
    ''' fractional ones, where the Linear filter averages two texels and hides
    ''' the gaps - which is why this is 2.7 and not 3.
    ''' </summary>
    ' ONE TEXEL PER TAP, which is what these weights were built for.
    '
    ' msm_blur is a 9 tap sigma~2 Gaussian with the standard weights
    ' 0.227/0.195/0.122/0.054/0.016 - the same kernel Tank Exporter uses, which
    ' has no banding. The difference was here: TE steps by 1.0/textureSize, one
    ' texel per tap, and this stepped by 2.7.
    '
    ' Stretching the taps apart while KEEPING the weights does not widen the
    ' Gaussian, it turns it into a comb: samples land at 0, +-2.7, +-5.4, +-8.1,
    ' +-10.8 texels and nothing between them is ever read. That is the banding -
    ' the kernel drawing its own spacing, not a precision or pass-count problem.
    '
    ' Radius comes from the REDUCED RESOLUTION instead, which is free: at
    ' BLOOM_DIV 4 one bloom texel is 4 screen pixels, so 4 taps reach 16 pixels
    ' and each extra pass widens that by root 2. Buy more halo with passes or a
    ' smaller BLOOM_DIV, never by spreading these taps.
    Public Const FX_GLOW_RADIUS As Single = 1.0F

    ''' <summary>
    ''' How many horizontal+vertical blur pairs to run.
    '''
    ''' Convolving a Gaussian with itself N times widens it by sqrt(N), so this
    ''' is a much more expensive way to buy radius than FX_GLOW_RADIUS - but it
    ''' adds taps rather than spreading them, so it is what fills in a wide
    ''' radius that has started to band. Three pairs is six quarter-resolution
    ''' fullscreen draws, which is nothing.
    ''' </summary>
    ' SIX, not three. At radius 2.7 the nine taps are far enough apart that
    ' three pairs leave visible concentric rings in the halo - measured by
    ' differencing a still against the same frame with noglow, which isolates
    ' the bloom and shows them plainly at 6x gain. Convolving the Gaussian with
    ' itself fills the gaps between taps; a smaller radius would too, but it
    ' would also shrink the halo, and the halo is the point.
    '
    ' Six pairs is twelve quarter-resolution fullscreen draws. At 1/4 on each
    ' axis that is 12/16 of one full-screen pass in total - still nothing.
    ''' <summary>
    ''' Horizontal+vertical blur pairs. TWO.
    '''
    ''' Was six while the targets were float, to fill the gaps a 2.7 texel tap
    ''' spacing leaves between taps. Two is the owner's call alongside the 8-bit
    ''' move; if the concentric ringing comes back this is the number that cured
    ''' it before, and a smaller FX_GLOW_RADIUS is the other lever.
    ''' </summary>
    Public Const FX_GLOW_PASSES As Integer = 2

    ''' <summary>
    ''' Replace the deferred pass with the probe field inspector - a separate
    ''' shader program, so nothing about this view can reach the real lighting.
    ''' </summary>
    Public SH_GRID_DEBUG As Boolean = False

    ''' <summary>
    ''' How far the ambient travels from the global probe toward the field.
    ''' 0 is the global probe alone, 1 is the field exactly, and above 1 keeps
    ''' going - exaggerating how far the field departs from the flat global
    ''' probe. Past 1 it is not physical, but this is a viewer.
    '''
    ''' FIXED at 0.5 - half way between the global probe and the field - by the
    ''' owner's call, not by derivation. It was 1.0, behind a "probe mix" slider
    ''' that has been removed, so this line is now the only thing that sets it:
    ''' nothing persists it and no UI moves it. Do not "restore" it to the field
    ''' value on the assumption that 1.0 is the correct one; 0.5 is the chosen
    ''' look. Put the slider back next to "normal offset m" in Window.vb if it
    ''' ever needs exploring again.
    ''' </summary>
    Public SH_GRID_MIX As Single = 0.5F

    ''' <summary>
    ''' Shape of the probe field's departure from the global probe, applied
    ''' before SH_GRID_MIX. Probes baked next to geometry are far darker than
    ''' open ones, so a straight mix drove contact shade to near black.
    '''
    ''' Both work on the RATIO field/global, so where the two agree nothing
    ''' moves. CURVE below 1 lifts the darks; FLOOR bounds how far under the
    ''' global probe the field may pull. The defaults are the identity, so the
    ''' frame is unchanged until one of them is moved.
    ''' </summary>
    ''' <summary>
    ''' Swap deferred.frag's specular for the game's model - GGX D, Schlick-
    ''' Gaussian Fresnel, Smith-Schlick visibility, and an env lookup indexed
    ''' (alphaRoughness, NdotV) instead of the current Phong lobe.
    '''
    ''' Off by default. The bar is that with it off the frame is bit-identical
    ''' to the one that shipped, which is checked by sha256.
    ''' </summary>
    Public PBR_SPEC As Boolean = False

    ''' <summary>
    ''' The tank shader's material model on map models, in the PBR path: the
    ''' Tank Exporter GMM curves, no diffuse on a metal, its Fresnel and its
    ''' gloss-gated lobe, and the environment read off the sky cube the way
    ''' tank_gbuffer.frag reads it. Off: not one instruction of it runs.
    ''' Persisted as tank_mat.
    ''' </summary>
    Public TANK_MAT As Boolean = False

    ''' <summary>
    ''' How a model's gloss/metal bytes are read under TANK_MAT: 0 raw, 1 the
    ''' Tank Exporter curves (gloss = pow(R / 0.8, 7), metal = min(pow(G / 0.5,
    ''' 5) * 1.5, 1)), 2 the game's own decode (pow(x, 2.2) on both). Persisted
    ''' as gmm_curve.
    ''' </summary>
    Public GMM_CURVE As Integer = 2

    ''' <summary>
    ''' Gain on the environment term under TANK_MAT. 1 is the tank's own
    ''' weighting (NdotV x gloss, times Ambient Level). Persisted as tank_env.
    ''' </summary>
    Public TANK_ENV As Single = 1.0F

    ''' <summary>
    ''' Under TANK_MAT, read the sky cube for the environment term with the
    ''' game's PMREM decode (rgb^2 * 2^(9a) / 8 - the encoding the file has)
    ''' rather than as sRGB the way the tank shader does. Persisted as env_pmrem.
    ''' </summary>
    Public ENV_PMREM As Boolean = True

    Public SH_GRID_CURVE As Single = 1.0F
    Public SH_GRID_FLOOR As Single = 0.0F

    '''<summary>Display gain for the inspector. Raw irradiance runs past 1.</summary>
    Public SH_GRID_EXPOSURE As Single = 0.25F

    '''<summary>Draw one line per probe, for counting cells against the world.</summary>
    Public SH_GRID_SHOW_LATTICE As Boolean = True

    Public DECAL_EDGE_FADE As Boolean = True
    Public DONT_BLOCK_MODELS As Boolean = False
    ''' <summary>
    ''' Draw the FX pass at all - the volumetric fire/smoke meshes AND the
    ''' particle cards, which modRender brackets together as one pass. Named for
    ''' the DONT_BLOCK_* convention the rest of Section Visibility uses.
    '''
    ''' Skipping the pass is safe for the state downstream inherits: draw_fx
    ''' already returns early when nothing is in the frustum, so the base rings
    ''' and the minimap cannot have been relying on the state it leaves.
    ''' </summary>
    Public DONT_BLOCK_FX As Boolean = True
    Public DONT_BLOCK_BASES As Boolean
    Public DONT_BLOCK_SKY As Boolean
    Public DONT_BLOCK_WATER As Boolean
    '---------------------
    Public WATER_LINE As Single
    '---------------------
    ''' <summary>
    ''' Where the game actually starts tanks, from the arena def's
    ''' gameplayTypes/&lt;mode&gt;/teamSpawnPoints - beside the teamBasePositions
    ''' nuTerra already reads out of the same file.
    '''
    ''' EMPTY ON MOST MAPS. Only 37 of the arena defs carry spawn points, and
    ''' 19_monastery is not one of them - its def is 2822 bytes and its tag
    ''' dictionary has teamBasePositions and nothing else. The richer files are
    ''' the ones with several gameplay modes: karelia, malinovka, himmelsdorf,
    ''' prohorovka. So a caller must handle empty rather than assume.
    '''
    ''' Stored RAW, X not negated, exactly as TEAM_1 is - the negation is the
    ''' ring's display convention and belongs at the point of use.
    ''' </summary>
    Public TEAM_1_SPAWNS As New List(Of Vector3)
    Public TEAM_2_SPAWNS As New List(Of Vector3)

    Public TEAM_1 As Vector3
    Public TEAM_2 As Vector3
    ''' <summary>Fly the camera along the baked path in cam_paths.</summary>
    Public FLY_CAM_PATH As Boolean = False
    ''' <summary>Draw the baked camera path in the world.</summary>
    Public SHOW_CAM_PATH As Boolean = False

    ''' <summary>
    ''' Advance the flight by a FIXED step per rendered frame instead of by the
    ''' wall clock.
    '''
    ''' This is the whole of why a recorded flight judders. MapCamera samples the
    ''' path with DELTA_TIME, so the camera's speed IS the frame time - a VT page
    ''' streaming in, a shader compiling, anything that costs 30 ms instead of 16
    ''' moves the camera twice as far that frame. No recorder can fix that,
    ''' because the motion really was uneven.
    '''
    ''' With a fixed step every frame is the same distance along the route, so the
    ''' motion is even whatever the frame took. The trade is that it is no longer
    ''' tied to real time: at CAPTURE_FPS 60 the flight runs at true speed only
    ''' while the app holds 60 fps, and drifts slow or fast otherwise. That is the
    ''' right trade for capture and the wrong one for flying around, so it is off
    ''' by default and forced on while recording.
    ''' </summary>
    Public FLY_FIXED_STEP As Boolean = False

    ''' <summary>Frames per second the fixed step represents, and the rate the
    ''' written sequence is meant to be encoded at.</summary>
    Public CAPTURE_FPS As Integer = 30

    ''' <summary>
    ''' Write every rendered frame to disk while the flight is running.
    '''
    ''' The reliable way to get smooth video: an external recorder samples the
    ''' screen on its own clock and duplicates or drops frames whenever the app
    ''' does not match it. Writing each rendered frame means the sequence is
    ''' complete by construction - encode it at CAPTURE_FPS and every frame is
    ''' exactly one frame. It runs far below real time, which does not matter,
    ''' because nothing is sampling a clock.
    ''' </summary>
    Public RECORD_FLIGHT As Boolean = False

    ''' <summary>Frames written since recording was switched on.</summary>
    Public RECORD_FRAME_INDEX As Integer = 0

    ''' <summary>
    ''' Freeze the flight for a frame. The recorder raises this while it waits
    ''' for the virtual texture to finish streaming.
    '''
    ''' The camera has to stop, not just the shutter. Letting it keep moving
    ''' while pages load means the view has changed by the time they arrive, so
    ''' the streaming never catches up and the wait never ends.
    ''' </summary>
    Public RECORD_HOLD As Boolean = False

    ''' <summary>Set by the capture button: stop the flight when the lap is
    ''' recorded, instead of looping round and overwriting nothing.</summary>
    Public RECORD_STOP_AT_END As Boolean = True

    ''' <summary>
    ''' A single still is pending - one frame from the camera where it stands,
    ''' no flight. Set to 1 to ask for it; cleared the moment it is written.
    '''
    ''' ONE frame, not a burst. It was a burst of 180 because the feature was
    ''' built for one job - watching fire and smoke loop at a fixed camera,
    ''' where a run of frames is the only way to see whether an animation is
    ''' actually running. That job is finished, and a thing called "still" that
    ''' writes 180 files is not a still.
    '''
    ''' Still an Integer rather than a Boolean: it is tested as RECORD_STILL > 0
    ''' in the animation clock, the HUD gate and the capture gate, and those
    ''' read the same either way.
    '''
    ''' Writes to a 'still' subfolder so a test can never land in the middle of
    ''' a flight sequence.
    ''' </summary>
    Public RECORD_STILL As Integer = 0

    ''' <summary>
    ''' Hold each captured frame until the virtual texture has finished
    ''' streaming, and freeze the flight while it does.
    '''
    ''' On by default, because it is the difference between a video whose
    ''' terrain is sharp throughout and one that visibly resolves as it goes.
    ''' Off is worth having: it is roughly twice the throughput, which matters
    ''' for a rough pass over a long route, and on a map whose working set never
    ''' fits it is the only way to avoid waiting out the ceiling on every frame.
    ''' </summary>
    Public WAIT_VT As Boolean = True

    ''' <summary>
    ''' Capture paused - space bar, or the button in Flight Recorder.
    '''
    ''' Freezes the flight and every animated clock along with the shutter, so a
    ''' pause costs nothing but time. Resuming continues the same file at the
    ''' next frame number: nothing about the output records that it happened.
    ''' </summary>
    Public RECORD_PAUSED As Boolean = False

    ''' <summary>Drop the on-screen HUD while capturing, so it stays out of the
    ''' video.</summary>
    Public RECORD_HIDE_HUD As Boolean = True

    ''' <summary>
    ''' Leave the frames already in the output folder alone when a capture
    ''' starts. OFF by default, which means the folder is emptied first.
    '''
    ''' A capture is the input to one encode and the PNGs have no life after
    ''' it - a lap is thousands of files and several gigabytes, and letting
    ''' those pile up silently is how a drive fills. Clearing is therefore the
    ''' default and keeping is the deliberate choice.
    '''
    ''' Keeping is not merely untidy. Frames are numbered from zero every run,
    ''' so a shorter capture overwrites the head of a longer one and leaves its
    ''' tail behind; an encoder reading the folder then splices the end of an
    ''' old flight onto the new one, and nothing about the files says so.
    ''' </summary>
    Public RECORD_KEEP_PNGS As Boolean = False

    ''' <summary>
    ''' Client area a capture runs at. 0 means "leave the window alone".
    '''
    ''' The window is resized to this when a capture starts and put back the
    ''' moment it ends - size, position and border all restored. Nothing about
    ''' the window itself is persisted, ONLY this choice, which is what stops a
    ''' 640x360 selection from becoming a window too small to reach the menu
    ''' that would change it back.
    '''
    ''' Resizing the window rather than rendering to an off-screen target of
    ''' this size is the deliberately unambitious option: OnResize already
    ''' rebuilds MainFBO and the ImGui surface correctly, where a fixed-size
    ''' render target would mean moving the whole composite tail off
    ''' framebuffer 0 - which is the locked-down FX path.
    ''' </summary>
    ''' <summary>
    ''' Draw the .campath's lights as translucent spheres at their range.
    '''
    ''' Sits with SHOW_CAM_PATH rather than with the Overlays group: both are
    ''' overlays of the SAME FILE, and both have to re-read it when switched on
    ''' because a Save in Flight Studio is what changes it.
    ''' </summary>
    Public SHOW_CAM_LIGHTS As Boolean = False

    ''' <summary>
    ''' Shadow the .campath lamps against a depth cube baked per lamp.
    '''
    ''' On by default, unlike the sun's BAKED_SHADOW_ENABLED. Without it a lamp
    ''' has no visibility term at all and lights straight through walls, which
    ''' is not a look anyone would choose - measured, a range 50 lamp lit 65% of
    ''' the frame. Maps with no lamps pay nothing: the bake returns on the empty
    ''' list before allocating.
    ''' </summary>
    ''' <summary>
    ''' The BULB lights - one per instance of every model a bulb is placed on,
    ''' which on 19_monastery is 55 street lamps from 3 bulb records.
    '''
    ''' Off simply leaves them out of the upload. Nothing is unloaded, the bulb
    ''' table is untouched and the baked shadow cubes stay where they are, so
    ''' turning it back on costs one frame and no re-bake.
    ''' </summary>
    Public STREET_LIGHTS_ON As Boolean = True

    ''' <summary>
    ''' The .campath file's OWN lights - the ones placed in Flight Studio, which
    ''' come first in lights() and are what the shadow cubes are baked for.
    ''' Same deal: left out of the upload, nothing destroyed.
    ''' </summary>
    Public PATH_LIGHTS_ON As Boolean = True

    ''' <summary>
    ''' The environment cubemap, drawn as a 1 m box standing on the look-at
    ''' point. Each of its six faces shows the matching face of the cube, so
    ''' the map's orientation is something you can look at rather than argue
    ''' about - the edges name the axes (red X, green Y, blue Z, bright for
    ''' positive). It is what caught the missing handedness flip in the pool
    ''' reflection; see the DEBUG block at the foot of deferred.frag.
    '''
    ''' Off by default, and off costs nothing: the shader skips the whole
    ''' block on a uniform test.
    ''' </summary>
    Public DEBUG_CUBE_ON As Boolean = False

    ''' <summary>
    ''' The tank's own shading, ported from the Tank Exporter's mesh.frag. The
    ''' tank writes GFLAG_UNLIT and lights itself, so these are its ENTIRE
    ''' lighting rig - nothing in the map reaches it.
    '''
    ''' TANK_LIGHT is the exporter's metal_scale ("Light" slider): direct light
    ''' from the three-point rig. TANK_AMBIENT is shine_scale ("Ambient"): the
    ''' flat fill. Both default to 1.0, which is what the exporter's sliders
    ''' start at, so nuTerra opens on the look the exporter opens on.
    ''' </summary>
    ''' 1.5, which is the ORIGINAL's direct gain. tank_fragment.glsl scales its
    ''' direct term by a flat * 5.0 per light; the Python port rewrote that as
    ''' 10.0 * metal_scale / NUM_LIGHTS, which is 3.33 at metal_scale 1. 5.0/3.33
    ''' is 1.5, so this is the same light, expressed in the port's units.
    Public TANK_LIGHT As Single = 0.35F
    ''' 0.5 - the exporter's A_level, shipped at 50 of 100. Mine defaulted to
    ''' 1.0, which is double, on top of every other term also being double.
    ''' 0 for now, on the owner's call: "Ambient isn't working".
    ''' It is wired and arriving - shine_scale, uploaded every frame - but it is
    ''' structurally about a tenth of the direct term, because direct carries a
    ''' 10*sun/3 gain and ambient carries none. The original has the same
    ''' imbalance (ambient * A_level * 0.25 against * 5.0 on direct), so it is
    ''' inherited rather than introduced. Parked, not removed.
    Public TANK_AMBIENT As Single = 0.0F
    Public TANK_NORMAL_MAP As Boolean = True
    Public TANK_AO As Boolean = True
    ''' <summary>
    ''' The environment half of the tank's PBR: irradiance, the raw cube and the
    ''' BRDF LUT. Off, metal has nothing to reflect and the whole vehicle reads
    ''' as plastic - which is exactly how it looked before this was wired.
    ''' </summary>
    Public TANK_IBL As Boolean = True
    ''' <summary>
    ''' GPU skinning for the tank. Off forces an identity skin, which is the
    ''' bind pose - exactly how the tank drew before the path existed. Kept as a
    ''' switch because it makes the null test repeatable: with an identity
    ''' palette, on and off must produce a byte-identical frame, and anything
    ''' else is a plumbing fault rather than an animation one.
    ''' </summary>
    Public TANK_SKINNING As Boolean = True

    ''' <summary>Run the guns.</summary>
    ''' <summary>
    ''' Sweep every turret and gun across the envelope its own def file allows.
    '''
    ''' A SWEEP RATHER THAN AN AIM, because there is nothing to aim at and the
    ''' point is the envelope: a turret that stops at three degrees is a
    ''' casemate, and a gun that is pushed back up as the turret passes the
    ''' rear is the depression curve pinching over the engine deck. Both are in
    ''' the file and neither shows if everything sits at zero.
    ''' </summary>
    ''' OFF by default now: the guns hold where they start while the muzzle
    ''' effects are being judged, because a barrel that is sweeping moves the
    ''' flame between one frame and the next. The sweep, the envelope and the
    ''' rates all still work - this only stops them being driven.
    ''' <summary>
    ''' Load the vehicles at map load, without being asked.
    '''
    ''' OFF. Thirty tanks is a few seconds and several hundred megabytes on a
    ''' map that otherwise has nothing to do with them, and most sessions here
    ''' are not about the tanks at all. The Tank Lighting menu has a button, and
    ''' the `tanks` argument sets this for a debugging run that wants them up
    ''' without a click.
    ''' </summary>
    ''' <summary>Write the navigation grid out as a PNG when it is built.
    ''' One pixel a cell, coloured by WHY a cell is closed - open, wall,
    ''' slope, water, trunk, outland, or learned. Off by default: it is a
    ''' megabyte a map load and only wanted when the tanks are behaving
    ''' oddly and the question is what they think the map looks like.
    ''' </summary>
    ''' <summary>
    ''' Drive the vehicles instead of sliding them.
    '''
    ''' On, each tank picks somewhere open on the navigation grid, turns and
    ''' drives at it, gives way to other hulls and pins what stops it. Off,
    ''' the old shuttle runs - one shared distance sliding every hull along
    ''' its own heading, which is the mode to be in when the question is
    ''' whether a track band scrolls at the rate the hull moves.
    '''
    ''' Falls back to the shuttle on its own if the grid was never built.
    ''' </summary>
    ' OFF BY DEFAULT. Driving is the interesting mode and the wrong one to
    ' land in when what you want is a steady look at the vehicles - tracks,
    ' recoil, armour, lighting - which is most of the time. The checkbox in
    ' TANKS! turns it on without a rebuild.
    Public TANK_AI As Boolean = True

    ''' <summary>
    ''' Load only this vehicle, one a base, instead of the full thirty.
    '''
    ''' For working on ONE tank, where thirty of them is a minute of loading
    ''' and five gigabytes to look at a wheel. Empty means the whole roster.
    ''' Set to a roster tag - the item_def file name, e.g.
    ''' F108_Panhard_EBR_105.
    ''' </summary>
    ''' <summary>
    ''' Tint the sun shadow by which of the four baked tiles it was sampled
    ''' from - red, green, blue, yellow for the four quadrants.
    '''
    ''' A CHECK, NOT A FEATURE. Whether all four tiles are being drawn from is
    ''' otherwise a number in a log, and a seam in the wrong place is invisible
    ''' until something looks subtly wrong at a distance. Only the shadowed part
    ''' of a pixel is tinted, so the map still reads normally.
    ''' </summary>
    ''' <summary>
    ''' Let the baked sun shadow reach the tanks.
    '''
    ''' They shade themselves and are passed through the resolve unlit, so
    ''' nothing shadowed them - a tank in a building's shadow was lit as though
    ''' it stood in open sun. The factor was already being computed at those
    ''' pixels and thrown away; this spends it.
    ''' </summary>
    ''' <summary>Tanks CAST - a 512 map per tank, rebuilt every frame. Separate
    ''' from TANK_SHADOW, which is only about a tank RECEIVING.</summary>
    ''' <summary>Paint where the tanks cast, in green, instead of shadowing.
    ''' Answers "is it landing, where, what shape" in one frame.</summary>
    Public TANK_SHADOW_DEBUG As Boolean = False

    Public TANK_CAST_SHADOW As Boolean = True

    ''' <summary>Metres from the camera past which a tank stops casting. Its
    ''' shadow is a few pixels by then and both halves of the cost - a draw here
    ''' and a sample in the shader - buy nothing.</summary>
    Public TANK_SHADOW_RANGE As Single = 250.0F

    ''' <summary>Where the fade begins, as a fraction of the range. The last
    ''' stretch fades out so a tank crossing the boundary does not pop.</summary>
    Public TANK_SHADOW_FADE As Single = 0.75F

    Public TANK_SHADOW As Boolean = True

    ''' <summary>What fraction of a tank's own colour survives in full shadow.
    ''' Not zero: the colour is already finished and carries its own ambient, so
    ''' scaling it out paints a black tank rather than a shaded one.</summary>
    Public TANK_SHADOW_FLOOR As Single = 0.5F

    Public SUN_TILE_TINT As Boolean = False

    Public TANK_SOLO_TAG As String = ""

    ''' <summary>
    ''' Vehicles a side at the next load. 15 is a real team - what the roster
    ''' holds and what the tank pass was measured on - and 2 is a route test.
    '''
    ''' READ ONCE, inside MapTanks.Load, so it has to be set before the button is
    ''' pressed. That is why the slider lives next to that button and vanishes
    ''' with it: the vehicles are placed once and there is no reload path, so a
    ''' control that stayed on screen afterwards would look live and do nothing.
    '''
    ''' Clamped at the load to half the roster. The placement splits the list at
    ''' PER_TEAM - team = If(i &lt; PER_TEAM, 1, 2) - so 20 against a roster of 30
    ''' does not field 20 a side, it fields 20 against 10.
    ''' </summary>
    Public TANK_PER_TEAM As Integer = 15

    Public TANK_NAV_DUMP As Boolean = False

    ''' <summary>
    ''' A MAP EXPLORER AND NOTHING ELSE. True hides every tank, navigation and
    ''' simulation control.
    '''
    ''' The owner, 2026-10-30, of the published build: "I want to remove or
    ''' hide all the stuff about navigation and drawing tanks and all of
    ''' that. I just want to be able to let people explore the map."
    '''
    ''' TRUE BY DEFAULT, because the default is what gets published. A plain
    ''' `nuTerra.exe 19_monastery` is the explorer now, and nothing has to be
    ''' remembered at package time for that to hold.
    '''
    ''' HIDES, DOES NOT REMOVE. Every control is still compiled and every
    ''' global still works; the panels are simply not submitted. Deleting them
    ''' would have deleted the only way to reach a tank sim two sessions are
    ''' still working on, and "remove or hide" left the choice open.
    '''
    ''' IT TURNS ITSELF OFF when the command line asks for tanks - see
    ''' Program.vb. Existing launch lines keep working untouched, and nobody
    ''' has to pair `tanks` with a second flag to get the panel that drives
    ''' it.
    ''' </summary>
    Public MAP_ONLY As Boolean = True

    Public TANK_AUTOLOAD As Boolean = False

    ''' <summary>Set by the button. Cleared once the load has run.</summary>
    Public TANK_LOAD_NOW As Boolean = False

    ''' <summary>
    ''' Re-cut the nav grid and the route catalogues, without reloading anything.
    ''' Set by F7 and by the panel button; MapTanks clears it when it has run.
    '''
    ''' A FLAG RATHER THAN A CALL, for three reasons, and the third is the one
    ''' that matters. It is the shape TANK_LOAD_NOW already uses, so the panel
    ''' has one idiom and not two. It compiles against a master where the
    ''' rebuild does not exist yet, so the control and the thing it drives can
    ''' land in either order - we have already lost time to the mirror image of
    ''' that. And it moves the work off the input handler: the rebuild is about
    ''' 800 ms and touches the card, and OnKeyDown and the ImGui pass are the
    ''' wrong places for either.
    '''
    ''' Until MapTanks consumes it, pressing the key logs a request that nothing
    ''' answers. That is deliberate and visible rather than silent.
    ''' </summary>
    Public TANK_ROUTES_REBUILD_NOW As Boolean = False

    ''' <summary>
    ''' Draw each tank's ray to where it is going, on the ground, live.
    '''
    ''' ON by default, which is safe because it draws nothing until vehicles are
    ''' loaded and vehicles are not loaded until asked for. Anyone who has tanks
    ''' on screen is looking at the tanks, and this is the part of that which
    ''' was previously only in the log.
    ''' </summary>
    Public SHOW_TANK_RAYS As Boolean = True

    ''' <summary>
    ''' Throw away the saved flight bake and build it again.
    '''
    ''' Set by `rebake` on the command line, or by the panel button, which then
    ''' reloads the map - the bake runs inside load_map and its render target is
    ''' created once, so going round the existing load path rebuilds everything
    ''' safely rather than making the bake re-entrant for one button.
    '''
    ''' Stays set for the run. A session that asked for a fresh bake once wants a
    ''' fresh one for every map it opens after, and the log says on every load
    ''' that the rebuild was forced.
    ''' </summary>
    Public FLIGHT_REBAKE As Boolean = False

    ''' <summary>Write every model name the kind classifier saw, and what it
    ''' decided, to &lt;map&gt;_kinds.csv beside the bake.</summary>
    Public KIND_DUMP As Boolean = False

    Public TANK_AIM As Boolean = False

    ''' <summary>
    ''' Whether the guns run at all. OFF by default.
    '''
    ''' It was on, and the fleet opened fire at load: fireIn is staggered
    ''' 0.21 s per vehicle and TANK_FIRE_PERIOD is 2 s, so thirty tanks put a
    ''' round downrange every 67 ms from the moment they spawned, for ever, at
    ''' nothing. That is a demo cadence and it reads as a bug, because firing
    ''' is supposed to mean a gun decided to shoot at something.
    '''
    ''' Target selection is not written yet - see the handoff's next-steps, the
    ''' radar fan then the gun pointed at what it sees. Until it is, the honest
    ''' default is silent: a gun that fires at nothing is worse than a gun that
    ''' does not fire, because it looks like behaviour. The TANKS! panel still
    ''' has the switch for anyone who wants the muzzle effects to look at.
    ''' </summary>
    Public TANK_FIRING As Boolean = False

    ''' <summary>
    ''' Trace every shot and light both ends of it.
    '''
    ''' The ray runs against MapFlightBake - the same occupancy the tanks were
    ''' parked against and the camera flight avoids - plus the vehicles' own
    ''' boxes, which are not in the bake because they move.
    ''' </summary>
    Public TANK_SHOTS As Boolean = True

    ''' <summary>How hard the flashes and bursts hit the FX buffer. They land in
    ''' gFX_HDR before the bright pass, so this is over-range on purpose - the
    ''' part above the glow threshold is what becomes the halo.</summary>
    Public TANK_FX_GAIN As Single = 3.0F

    ''' <summary>
    ''' Light the world from the muzzle, not just the sprite.
    '''
    ''' The flame is drawn into the FX buffer, which glows but lights nothing:
    ''' a gun going off beside a wall leaves the wall dark. This puts a real
    ''' point light in the deferred pass at the muzzle for the ninety
    ''' milliseconds the game's own table says the light lasts, so hulls,
    ''' ground and scenery near the gun flare with it.
    ''' </summary>
    Public TANK_GUN_LIGHTS As Boolean = True

    ''' <summary>How bright a flash is at its peak. The game's keys run to a
    ''' multiplier of 25 and that is divided back out, so this reads as "a
    ''' flash at full is this bright" rather than as an arbitrary scale.</summary>
    Public TANK_GUN_LIGHT_LEVEL As Single = 6.0F

    ''' <summary>
    ''' Stretch the flash's life by this much.
    '''
    ''' The def gives 0.09 s and that is the truth about a real gun, but at
    ''' sixty frames it is five frames of light and reads as a flash cube
    ''' rather than as a gun. The whole envelope stretches - the colour keys
    ''' with it - so the flash still whitens as it peaks and falls to red.
    ''' 1.0 is exactly what the file says.
    ''' </summary>
    Public TANK_GUN_LIGHT_HOLD As Single = 3.0F

    ''' <summary>Scale on the light's reach. The def's outerRadius is 8 m for a
    ''' tank gun and 15 for the big ones; this multiplies it.</summary>
    Public TANK_GUN_LIGHT_RADIUS As Single = 1.0F

    ''' <summary>
    ''' How fast a round flies, metres per second, FOR THE EYE.
    '''
    ''' Not the real muzzle velocity. A tank shell leaves at 700 to 1500 m/s and
    ''' crosses this map in under a second, so at the real number a tracer is one
    ''' frame long and there is nothing to see. TEPY slows its rounds for the
    ''' same reason. 180 reads as fast and still draws a streak.
    ''' </summary>
    ''' <summary>
    ''' Shell speed, m/s. A SINGLE NUMBER FOR EVERY GUN ON THE ROSTER, which
    ''' is wrong and is known to be: the owner, 2026-09-25, asked for the
    ''' specs off the most costly gun, and a 90 mm and a 152 mm do not send
    ''' their rounds at the same speed. Kept as the fallback until the real
    ''' per-gun field is confirmed present - see TankVehicle.DumpGunSpec.
    ''' </summary>
    Public TANK_SHELL_MPS As Single = 180.0F

    ''' <summary>Print every field the chosen gun carries, local and shared,
    ''' at vehicle load. `gunspec` on the command line.</summary>
    Public TANK_GUN_SPEC_DUMP As Boolean = False

    ''' <summary>
    ''' Seconds between shots on the free-running cadence. 0 fires only at
    ''' the ends of the shuttle run.
    '''
    ''' The shuttle turns round about every twenty seconds at the default
    ''' crawl, which is too sparse to watch a recoil by, so the two triggers
    ''' are both live: the reversal is a volley, the cadence is the ripple in
    ''' between. A gun already running its cycle ignores either.
    ''' </summary>
    Public TANK_FIRE_PERIOD As Single = 2.0F

    ''' <summary>
    ''' Give each vertex the share of the recoil its weights put on the barrel.
    '''
    ''' On is the drape: a vertex straddling the barrel and the mount takes the
    ''' fraction in between, and the mantlet cover stretches rather than either
    ''' recoiling whole or standing still. That is 1.3% of gun vertices across
    ''' the corpus and it is the only fabric there is - no gun in WoT has a
    ''' cloth bone or a cloth material.
    '''
    ''' Off is the binary rule - the whole travel if slot x is a barrel bone,
    ''' nothing otherwise - which is what TEPY's shader does. Both run off the
    ''' same per-tank bone classification, so the switch compares the two rules
    ''' and nothing else.
    ''' </summary>
    Public TANK_RECOIL_WEIGHTED As Boolean = True

    ''' <summary>Draw the ID and condition card over each tank.</summary>
    Public TANK_TAGS As Boolean = True

    ''' <summary>
    ''' How tall a marker is on screen, in pixels. Exactly, at every range.
    '''
    ''' The card is not a quad in the world: the anchor is projected to a point
    ''' and the card is built around it in screen pixels, so nothing about the
    ''' camera changes its size. A marker is part of the interface.
    ''' </summary>
    ''' <summary>Sized to the CARD, not picked flat: the cell grew a row for
    ''' the gun, and holding the on-screen height while the content got taller
    ''' would shrink every bar on it by a sixth.</summary>
    Public TANK_TAG_PX As Single = 56.0F

    ''' <summary>
    ''' Sweep the two condition bars so they can be seen working.
    '''
    ''' A STAND-IN, NOT DATA. There is no damage model, so with this off
    ''' every bar sits at 100% and neither the bar drawing nor the re-bake
    ''' that follows a change can be checked at all. The values it writes are
    ''' a per-tank sawtooth and mean nothing about the vehicle.
    ''' </summary>
    Public TANK_HP_DEMO As Boolean = True
    ''' <summary>
    ''' Track speed in m/s, which the wheels are spun from. The tank does not
    ''' move - this drives the ROTATION only, so the wheels turn as if it were
    ''' running at this speed. 0 parks them.
    '''
    ''' The vehicle's real speedLimits live in its item_defs xml in scripts.pkg
    ''' and ResMgr.openXML already decodes that packed format; wiring the two
    ''' together is the next step, once the rotation itself is trusted.
    ''' </summary>
    ''' 0.5 m/s - crawling, so wheel and tread motion can be compared by eye.
    ''' Both come off the same track_distance_m accumulator, so this slows them
    ''' TOGETHER and any drift between them is the sync being wrong rather than
    ''' the two being sampled at different times.
    Public TANK_SPEED As Single = 0.5F
    ''' <summary>
    ''' UV units the track band scrolls per metre travelled.
    '''
    ''' The band's texture tiles some unknown number of times along the loop -
    ''' the tread pitch is not in anything decoded so far, and PBS_tank.fx's
    ''' uvtransform sibling is one of the 21 the carve did not cover. So this
    ''' is set by eye: turn it until the tread pattern travels at the same
    ''' surface speed as the road wheels' rims, which is a thing the eye judges
    ''' far better than a number does.
    ''' </summary>
    ''' 2.5, from the band's own UV span rather than from nothing. Measured on
    ''' the M53/M55: u spans 0.99 and v spans 38.00, so the texture tiles 38
    ''' times around the loop and V is the running axis. The loop is roughly
    ''' 15 m - the bottom run across the road wheels doubled, plus the wraps -
    ''' which puts one tile at about 0.4 m of travel and the scroll at 38/15.
    ''' The 15 is an estimate; the slider is there because the eye settles it.
    ''' 1.0 - a TRIM now, not the conversion. The metres-to-UV factor is
    ''' measured off each band's own mesh (TankMesh.MeasureUVScale), so the
    ''' tread advances the distance the wheels rolled on every vehicle rather
    ''' than on the one this was eyeballed against.
    Public TANK_TRACK_UV As Single = 1.0F


    ''' <summary>
    ''' Total level - the exporter's T_level, a scale on the ENCODED colour
    ''' after the gamma rather than on the light going in. Shipped at 50 of 100.
    ''' The Python port has no equivalent, which is one reason nuTerra's tank
    ''' read so much hotter than the exporter's at the same slider settings.
    ''' </summary>
    ''' 0.925, which is the exporter's 0.5 times 1.85.
    '''
    ''' The original ACCUMULATES GAMMA-ENCODED, once per light:
    '''     gColor += vec4(pow(colorMix, vec3(1.0 / 2.2)), 1.0) * T_level;
    ''' inside the light loop. Three lights are encoded separately and summed.
    ''' This shader sums first and encodes once, and pow is concave, so the two
    ''' differ by 3^(1 - 1/2.2) = 1.85 for the same light. Measured against the
    ''' owner's reference the gap was 0.660/0.396 = 1.67, which is that factor.
    ''' 0.5 * 1.85 puts the same light on screen without restructuring the loop.
    ''' 0.70, set against a MEASURED reference rather than an estimate.
    '''
    ''' Two things fold into it. The original accumulates GAMMA-ENCODED once per
    ''' light - gColor += pow(colorMix, 1/2.2) * T_level inside the loop - so
    ''' three lights are encoded separately and summed, where this shader sums
    ''' first and encodes once. pow is concave, so the two differ by
    ''' 3^(1 - 1/2.2) = 1.85 for the same light, and 0.5 * 1.85 = 0.925 matches
    ''' it. Then readme_images/TE_Ref_render.png was measured directly rather
    ''' than eyeballed: the reference tank is RGB 0.534/0.500/0.423 over 172k
    ''' pixels, not the 0.660/0.630/0.510 I had guessed from looking at it, so
    ''' 0.925 was 1.32x too hot. 0.925 * 0.759 is this.
    Public TANK_TOTAL As Single = 0.70F
    ''' <summary>
    ''' Specular level. Scales the highlight terms only - the Phong scratch and
    ''' the microfacet lobe - and never the diffuse, so the paint's brightness
    ''' is unaffected. 1.0 is the original's own weight.
    ''' </summary>
    ''' 0.5 - the exporter's S_level, shipped at 50 of 100. It gates the
    ''' specular AND the environment, exactly as tank_fragment.glsl does.
    Public TANK_SPECULAR As Single = 0.3F

    Public LAMP_SHADOW_ENABLED As Boolean = True

    ''' <summary>
    ''' Constant depth bias, in the 0..1 encoding the cube stores.
    ''' Raise if lit surfaces stipple; lower if contact shadows float.
    ''' </summary>
    Public LAMP_SHADOW_BIAS As Single = 0.0015F

    ''' <summary>
    ''' How far along the surface normal the shadow is sampled from, metres.
    '''
    ''' Does the work a depth bias does badly. Depth bias has to grow with the
    ''' slope to stop acne on grazing surfaces, and by the time it is large
    ''' enough there the contact shadow has lifted off everywhere else. Moving
    ''' the sample point off the surface fixes the grazing case and leaves the
    ''' face-on case where it was.
    ''' </summary>
    Public LAMP_SHADOW_NORMAL_BIAS As Single = 0.06F

    ''' <summary>
    ''' Draw the lamp shadow term instead of the lit frame. White is visible to
    ''' a lamp, black is occluded, blue is out of every lamp's range.
    ''' </summary>
    Public LAMP_SHADOW_DEBUG As Boolean = False

    ''' <summary>
    ''' Scatter the lamps' light through the fog - the shafts.
    '''
    ''' The only thing in this renderer that shades EMPTY AIR. Everything else
    ''' runs at a surface, which is why no amount of fog produced a beam: the
    ''' fog pass is a screen-space tint by depth and does not know where a lamp
    ''' is. This marches the view ray inside each lamp's sphere and tests the
    ''' baked shadow cube at every step, and that test is what carves the shaft.
    '''
    ''' The one feature here with real PER-FRAME cost - the shadow bake is free
    ''' after load, a march is not. Measured headroom before adding it: 6.8 ms
    ''' of a 16.7 ms frame at 60 fps.
    ''' </summary>
    Public LAMP_FOG As Boolean = True

    ''' <summary>
    ''' How much light the air scatters. Pure look, no physical meaning - the
    ''' fog here has no density anyone measured.
    '''
    ''' 0.6 was the first guess and it saturated: measured against the same
    ''' frame with the pass off, it added a peak of 255/255 and clipped. The
    ''' march sums ~24 steps, each already carrying the phase function and the
    ''' falloff, so the useful range for this number is well under 0.1.
    ''' </summary>
    ' 0.12, and the arithmetic behind it is worth keeping.
    '
    ' 0.6 at a falloff of 12 read well. Dropping the falloff to 2 raises the
    ' AVERAGE scattering across the sphere about five fold on its own, so
    ' holding the look meant dividing the gain by roughly the same. Raising it
    ' to 1.6 at the same time made the frame about thirteen times brighter than
    ' intended - three blown white balls, and 3.2% of the frame clipped.
    '
    ' Two multiplicative controls moved the same way at once. Move one at a
    ' time.
    Public LAMP_FOG_GAIN As Single = 0.45F

    ''' <summary>
    ''' Extinction per metre, and the reason one gain works at any distance.
    '''
    ''' Without it the march is a plain sum: it grows with the path length, so
    ''' the same gain that was a faint haze from outside a lamp whited the
    ''' screen out from inside one - about 20x more light across a 20 m sphere.
    ''' Beer-Lambert makes it converge.
    '''
    ''' 0.06 puts the half-light distance around 12 m, which is the scale of a
    ''' street. Higher is thicker air: a shorter, FAINTER shaft. It only ever
    ''' dims - the integrand has no scattering coefficient of its own, the
    ''' strength slider stands in for it, so density cannot make the air read
    ''' as denser near the bulb. Turn strength up for that.
    ''' </summary>
    ' 0.02, not 0.06. At 0.06 the rim of a 20 m lamp keeps only exp(-1.19)
    ' = 30% of what the bulb scatters, which shrinks the visible glow on top of
    ' whatever the falloff already took.
    Public LAMP_FOG_DENSITY As Single = 0.07F

    ''' <summary>
    ''' How fast the SCATTERING falls off across a lamp's radius.
    '''
    ''' Separate from PATH_LIGHT_FALLOFF on purpose. That one shapes the pool on
    ''' the ground; this one decides how much of the sphere is lit air worth
    ''' looking at. Sharing them made the glow read as far smaller than the
    ''' authored range: at 12, scattering at 90% of the radius is 1% of the
    ''' centre, so a 20 m lamp showed about a 10 m ball.
    '''
    ''' 2 keeps roughly a third of the centre's scattering out at the rim, which
    ''' is what makes the lit volume look the size it actually is.
    ''' </summary>
    ' 8, not 2. Reference night photography has a TIGHT halo at each lamp -
    ' a couple of metres - with the atmosphere doing the rest. 2 spread the
    ' scattering over the whole 20 m sphere and read as a glowing ball rather
    ' than a lamp in fog.
    ' RETIRED 2026-09-06: the shaft reads a per-light curve texture instead
    ' (VM_FOG_Curve_<n>.png, MapLampFog.ensure_curves). Kept so fogfall= on an
    ' old command line still parses; nothing reads it.
    Public LAMP_FOG_FALLOFF As Single = 8.0F

    ''' <summary>
    ''' Henyey-Greenstein g. Forward scattering, so looking TOWARD a lamp is
    ''' brighter than looking across it - which is most of what reads as a beam
    ''' rather than a flat glow. 0 is isotropic and looks like haze.
    ''' </summary>
    Public LAMP_FOG_PHASE As Single = 0.55F

    ''' <summary>Isotropic share of the shaft scattering, 0..1. At 0 the phase
    ''' is pure Henyey-Greenstein and a beam is sixteen times dimmer from the
    ''' side than looking into it - so it was only there with the camera in it.
    ''' 0.35 keeps a side view at about a third of the head-on brightness.</summary>
    Public LAMP_FOG_ISO As Single = 0.35F

    ''' <summary>
    ''' Steps along the ray, inside the sphere only. Too few shows as shells;
    ''' the ordered dither in the shader hides a lot of that, which is what
    ''' makes 24 usable where a naive march would want three times as many.
    ''' </summary>
    ' 48, not 24. A shaft cast by a lamp FIXTURE is a narrow wedge, and a
    ' coarse march steps straight over one: the shadowed samples that should
    ' carve it get skipped and the beam averages back into the glow.
    Public LAMP_FOG_STEPS As Integer = 48

    ''' <summary>
    ''' Log every static model instance whose asset path contains this, with its
    ''' world position. Set by findmodel= on the command line.
    '''
    ''' For placing a light exactly AT something - a street lamp's bulb, say.
    ''' A shaft needs the caster between the light and the air, so a lamp post
    ''' with the light a few metres to one side of it casts nothing, and there
    ''' is no way to see that from the render: it just looks like the shafts do
    ''' not work.
    ''' </summary>
    Public FIND_MODEL As String = Nothing

    ' Where scanlights= writes its per-map tables. Nothing means do not scan.
    Public SCAN_LIGHTS_OUT As String = Nothing

    ''' <summary>The Light Bulb Placer - four ortho views of one model with a
    ''' 3D cursor, for reading a bulb's height off the mesh instead of guessing
    ''' it.</summary>
    Public SHOW_LAMP_VIEW As Boolean = False

    ''' <summary>
    ''' Penumbra width on the lamp shadows, in SHADOW MAP TEXELS.
    '''
    ''' Texels rather than metres. The thing being fixed is a texel-scale
    ''' staircase on the shadow edge, and a fixed metre radius spans a different
    ''' number of texels at every distance - most of them close to the lamp,
    ''' where the texels are smallest and the shadow detail is finest. At 0.15 m
    ''' that stopped reading as a soft edge and started reading as lost detail.
    '''
    ''' 1 texel is a gentle smoothing on top of the hardware 2x2. Past about 3
    ''' it starts to spread rather than soften.
    '''
    ''' 0 turns the disc off and falls back to the single fetch, which makes the
    ''' slider its own A/B - and its own cost measurement, since the twelve taps
    ''' are the only thing that changes.
    ''' </summary>
    Public LAMP_SHADOW_SOFT As Single = 1.0F

    ''' <summary>
    ''' Intensity scale on the .campath's point lights.
    '''
    ''' A light's authored level is 0..1 - a fraction, not an amount of light -
    ''' and inverse-square falloff turns a level of 1 into roughly 0.03 on the
    ''' ground under the lamp. That is a real contribution and an invisible one
    ''' next to daylight. This is the missing quantity, kept as one number so
    ''' the 0..1 authoring range keeps its meaning.
    '''
    ''' 8 makes a level 1, 12 m lamp read clearly on ground beneath it without
    ''' blowing out. It is a starting point, not a measurement.
    ''' </summary>
    ' 30, not 100. 100 was tuned when the debug path bypassed the albedo AND
    ' the contribution went through a saturating curve that hid how large it
    ' was. Added linearly against a real albedo, 30 puts a lamp's pool near the
    ' top of the range without pushing it past 1 and clipping the falloff off
    ' again at the other end.
    ' 10, because the attenuation changed scale. It used to peak near 0.024 -
    ' inverse square in metres - and now peaks at 1.0 inside the radius, so the
    ' same look needs a far smaller number in front of it.
    ' A falloff of 12, arrived at by rendering the same street at a range of
    ' settings and looking. Nothing matches a reference photograph here - the
    ' game ships no lit lamps, so there is no ground truth to match to - these
    ' are what read as a street lamp against THIS palette.
    '
    ' 8, down from 20. 20 was picked while a bright pool still clipped to
    ' white, which cost the lamp its colour and took the per-light LEVEL with
    ' it: measured at the monastery courtyard, doubling the light at gain 10
    ' moved the pool only 1.38x where 2.00x is linear, so half the authoring
    ' range did nothing you could see. The same doubling at gain 3 measures
    ' 1.88x. 8 keeps the pool bright while leaving level's whole 0..1 range
    ' worth turning - the slider still reaches 200 for a deliberately blown
    ' look.
    Public PATH_LIGHT_GAIN As Single = 8.0F

    ''' <summary>
    ''' How sharply a lamp falls off inside its own radius. Higher is a tighter,
    ''' brighter core; lower spreads it toward a flat disc.
    ''' </summary>
    Public PATH_LIGHT_FALLOFF As Single = 12.0F

    ''' <summary>
    ''' Draw the visible SOURCE of each lamp - a small very bright disc at the
    ''' bulb - into the FX buffer, where the existing bright pass and blur turn
    ''' it into glare. Without it a lamp lights the ground and the pole but the
    ''' lamp itself is not there, which reads as light with no source.
    ''' </summary>
    ''' <summary>
    ''' The bulb sprite - the ball at the light's position, and the glow_star
    ''' glare with it. OFF by default now that the pane itself is emissive.
    '''
    ''' It was the whole lamp at distance: min_px holds the ball at a ten pixel
    ''' floor however far away it is, so once the pane shrank past that the ball
    ''' was all that was left, and it read as a bead sitting in front of the
    ''' lantern rather than as the lantern being lit. The pane does that job now
    ''' and does it at the right size.
    '''
    ''' Off, not removed - the Bulbs checkbox brings the whole path back.
    ''' </summary>
    Public LAMP_BULB As Boolean = False

    ''' <summary>
    ''' The bulb's size in metres. SMALL on purpose: the look wanted is a
    ''' fierce little point that blooms into a halo, not a lit ball. The halo's
    ''' size comes from the glow blur, not from this.
    ''' </summary>
    Public LAMP_BULB_SIZE As Single = 0.11F

    ''' <summary>
    ''' How bright the bulb is. Far over 1: the FX buffer is float16 and the
    ''' bright pass keeps what is above FX_GLOW_THRESHOLD, so the halo is made
    ''' out of exactly the energy that would otherwise have clipped.
    ''' </summary>
    Public LAMP_BULB_GAIN As Single = 60.0F

    ''' <summary>
    ''' Floor on the bulb's on-screen radius, in FULL RESOLUTION pixels. A
    ''' sub-pixel bulb flickers as the camera moves and the sample point crosses
    ''' it; a real street lamp does not go out when you walk away from it.
    '''
    ''' 10, not 2. The floor has to be read against the GLOW buffer, not the
    ''' screen: gFX_BloomA is quarter resolution on each axis, so one bloom
    ''' texel is four pixels here, and msm_blur spaces its nine taps
    ''' FX_GLOW_RADIUS - 2.7 - texels apart. At a 2 px floor the core was half
    ''' a bloom texel and the taps mostly missed it, so what came out was the
    ''' KERNEL's own dot pattern rather than a halo. It showed on zooming out,
    ''' because that is when every bulb is down at the floor. 10 px is two and
    ''' a half bloom texels, which the taps overlap properly.
    ''' </summary>
    Public LAMP_BULB_MIN_PX As Single = 10.0F

    ''' <summary>How far the glare reaches, as a multiple of the bulb's own
    ''' radius. Only the quad grows; the core keeps its size inside it.</summary>
    ''' <summary>How hard a street lamp's glass glows. Multiplies the pane's
    ''' OWN albedo, which is already warm, so the glow keeps the art's variation
    ''' instead of reading as a printed rectangle.</summary>
    Public LAMP_PANE_GAIN As Single = 3.0F

    ''' <summary>How much of a lit pane reaches the BLOOM. Separate from the
    ''' pane's own brightness because the two land in different buffers: the pane
    ''' is a G-buffer surface and the glow is built from gFX_HDR, so one gain
    ''' cannot serve both.</summary>
    Public LAMP_PANE_GLOW As Single = 4.0F

    Public LAMP_BULB_GLARE As Single = 6.0F

    ''' <summary>The wide soft surround, relative to the core. Small on purpose -
    ''' a halo that washes the fixture out takes away the ironwork silhouette,
    ''' which is most of what reads as a lamp.</summary>
    Public LAMP_BULB_HALO As Single = 0.02F

    ''' <summary>The four-armed cross, relative to the core. Fades with the
    ''' SQUARE of distance so only near lamps flare.</summary>
    ''' <summary>
    ''' The glow_star glare sprite, off by default.
    '''
    ''' Zero rather than removed: the texture still loads and the sprite still
    ''' draws, so raising this brings it straight back. It is a LENS artefact -
    ''' right for a dry night, wrong for the fog references, where the rays come
    ''' from scattering in the air and are the shaft pass's job.
    ''' </summary>
    Public LAMP_BULB_SPIKE As Single = 0.0F

    ''' <summary>Thinness of the cross arms. Higher is thinner.</summary>
    Public LAMP_BULB_SPIKE_SHARP As Single = 12.0F

    ''' <summary>
    ''' How deep an occluder a bulb still shines through, in metres.
    '''
    ''' A bulb is INSIDE its fixture, so the depth buffer in front of it holds
    ''' the housing. Testing against the bulb's own depth hides it; testing per
    ''' pixel carves the disc into a donut. The test is against a point this
    ''' far in FRONT of the bulb, so it shines through its own glass and hood
    ''' and a wall still stops it. Roughly the depth of a lamp fixture.
    ''' </summary>
    Public LAMP_BULB_SEE_THRU As Single = 0.45F

    ''' <summary>
    ''' Paint the point lights' contribution solid red.
    '''
    ''' On by default while this is being brought up: the first question is
    ''' whether the light reaches the surface at all, and a warm lamp on brown
    ''' ground in daylight cannot answer it.
    ''' </summary>
    ' Off now. It answered its question - the light arrives, and it arrives
    ' where the overlay sphere says it does - and a real colour is what the
    ' look has to be judged on from here.
    Public PATH_LIGHT_DEBUG_RED As Boolean = False

    Public CAPTURE_W As Integer = 1920
    Public CAPTURE_H As Integer = 1080

    ''' <summary>
    ''' An mp4 assembly is running on a background thread.
    '''
    ''' Read by the UI to show progress, and to refuse to start a capture while
    ''' it is set: a capture clears the folder, and the encoder is reading the
    ''' very frames it would delete.
    ''' </summary>
    Public ENCODE_RUNNING As Boolean = False

    ''' <summary>Frames encoded so far, and the number there are to do.</summary>
    Public ENCODE_DONE As Integer = 0
    Public ENCODE_TOTAL As Integer = 0

    ''' <summary>
    ''' What the last assembly did - the file it wrote, or why it stopped.
    ''' Shown in the panel so a failure is not something to go and find in
    ''' the log.
    ''' </summary>
    Public ENCODE_MESSAGE As String = Nothing

    ''' <summary>
    ''' Frames in this capture that were shot with the virtual texture still
    ''' unsettled, because the wait hit its ceiling rather than because the
    ''' terrain arrived.
    '''
    ''' The settle gate is a rule with an escape hatch: a map whose working set
    ''' never fits at the finest bias would otherwise wait for ever and the
    ''' capture would silently stop producing frames. Taking the escape is the
    ''' right call - but it means the footage contains frames the rule was
    ''' supposed to prevent, and a single log line is not where that belongs.
    ''' Counted so the capture can say so afterwards, in capture.txt and on
    ''' screen.
    ''' </summary>
    Public RECORD_FORCED_FRAMES As Integer = 0

    ''' <summary>
    ''' True when the HUD must be suppressed because a capture is running.
    '''
    ''' The ImGui panels are already safe - the frame is read back before the
    ''' controller renders. The HUD is not: the minimap and the shadow-map viewer
    ''' are drawn by modRender inside draw_scene, on the wrong side of the
    ''' readback, so they land in the file.
    '''
    ''' Derived rather than stored, so nothing has to remember to put
    ''' DONT_HIDE_HUD back when a capture stops or is cancelled.
    ''' </summary>
    Public ReadOnly Property HUD_HIDDEN_FOR_CAPTURE As Boolean
        Get
            Return RECORD_HIDE_HUD AndAlso (RECORD_FLIGHT OrElse RECORD_STILL > 0)
        End Get
    End Property

    ''' <summary>
    ''' Open borderless at the monitor's size. The capture reads the framebuffer,
    ''' so the window size IS the video size - this is how a recording gets made
    ''' at screen resolution instead of whatever the window happened to be.
    ''' </summary>
    Public FULLSCREEN_WINDOW As Boolean = False

    ''' <summary>
    ''' Where the frame sequence goes.
    '''
    ''' A folder on a real drive, not %TEMP% - a lap is tens of thousands of
    ''' PNGs and tens of GB, which is not something to leave in a temp folder.
    ''' The root of C: rather than under Documents or AppData for the same
    ''' reason: it has to be somewhere obvious that can be pointed at another
    ''' drive when it fills.
    '''
    ''' This value is only the fallback. The real one is My.Settings.record_dir,
    ''' loaded over it at startup, so a folder chosen once survives a restart.
    ''' out= on the command line beats both and is NOT written back.
    ''' </summary>
    Public RECORD_DIR As String = "C:\nuTerra_ScreenCaps"

    ''' <summary>
    ''' Multiplies every LOD switch distance, for models and trees alike. 1 is
    ''' what the assets and the cull shader ask for; 2 holds each level of
    ''' detail twice as far out.
    '''
    ''' One knob for both on purpose. Models and trees stand next to each other
    ''' in every shot, so a building that keeps its detail to 200 m beside a
    ''' tree that drops its at 60 m looks worse than either setting does alone.
    '''
    ''' It is not free, and the cost lands on trees rather than models: there
    ''' are far more of them, and the reason the per-distance LOD was added at
    ''' all was a forest drawing full detail at 800 m, which is what made Trees
    ''' the red row in the stats panel. Watch that row when raising this.
    ''' </summary>
    Public LOD_DISTANCE_SCALE As Single = 2.0F

    Public MAP_BB_UR As Vector2
    Public MAP_BB_BL As Vector2

End Module

