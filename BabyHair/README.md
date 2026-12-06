# Registered hair growth artwork

216 full-canvas transparent hair overlays and 216 same-size region maps cover nine ages, two poses, four hairstyles and three growth states. The first four ages use the original BAIby baby hair-free Base poses. The five later ages register to the 600 × 700 AwakeHairFree.png and RestHairFree.png files from BabyAges.zip. Use the matching hair-free base in each case.

## Select a drawing

The path is Age/Pose/Style/State.png. Pose is Awake or Rest. The styles are Curls, Coils, Smooth and Tuft. The states are FreshTrim, GrowingOut and ReadyForTrim. For example, Walker/Awake/Coils/GrowingOut.png fits the game's Walker base. Draw a single growth overlay at (0, 0), then apply the selected headwear at its own anchor. ReadyForTrim has greater hair-silhouette area than GrowingOut, which has greater area than FreshTrim for every pose and style. The original pose's full canvas and floor origin are retained. The shortest version of each style is a trim, including the Tuft style.

The illustration and its StateRegions.png share the same pixel grid. The region map contains the game's hair weight in green, with red, blue and alpha zero. Read this map as raw RGBA8 data with all four channels preserved, as in the existing .bytes pipeline. The map thumbnail appears blank in applications that respect alpha; its green data is present. Weight is zero outside the hair. The dark outline remains separately weighted.

## Hair colors

Chestnut is the identity colour with reference (129, 77, 54). Use the game's AppearanceRecolor and AppearancePalette.Hair with the supplied map. Black = (46,36,34), Espresso = (82,54,40), Auburn = (150,70,40), Honey = (200,146,80), Platinum = (224,206,168). Preserve the source alpha. A single flat sprite tint would also change the outline and highlights. The existing recolor function instead uses the green weight to blend the original channels with the source × target/reference result.

## Integration and QA

Select the overlay by growth state when building the pose, including that state in any sprite-cache key. Convert to PNG-encoded .bytes if using the existing runtime decoder, preserving region-map RGB data at zero alpha. To crop the overlay for resource size, crop the illustration and mask to the same bounding box and record the identical top-left offset. The full canvases here can be composed directly.

The previews show the layers over the matching hair-free poses. The exported PNGs were checked for registration, nonempty silhouette, growing area by state, and all 1,296 hairstyle/pose/state/colour combinations with the project's own recolor code. In-game tests should check hats, especially around the fuller coils, flooring, and the trim/reset transition.
