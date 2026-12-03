# Kenney Factory Kit — Asset Inventory (`Assets/FactoryKit`)

- **Total files in `Assets/FactoryKit`:** 143 (142 `.fbx` models + 1 texture `Textures/colormap.png`)
- **Scale note:** Models import at `globalScale: 1` with Kenney's native scale (~0.25–0.35 m/unit). Existing scene props in `SampleScene.unity` use `(3, 3, 3)` to `(4, 4, 4)` relative to `PlayerArmature` at `(1, 1, 1)` (with `Start_Pad` at `(6, 4, 6)` and small belt boxes at `(2.5, 2.5, 2.5)`).
- **Material note:** Uses `Assets/Materials/colormap.mat` (`Universal Render Pipeline/Lit`, `_BaseMap = Assets/FactoryKit/Textures/colormap.png`).

---

## 1. Crates / Boxes (4)
- `box-large.fbx`
- `box-long.fbx`
- `box-small.fbx`
- `box-wide.fbx`

## 2. Barrels (0 in FactoryKit)
- *None in `Assets/FactoryKit`.*
- **Plan:** Build clean primitive/composite cylindrical barrels (with rim rings and optional colour bands) for dressing and Paint Gun refill stations.

## 3. Pallets (0 in FactoryKit)
- *None in `Assets/FactoryKit`.*
- **Plan:** Build clean primitive slatted pallets under `Assets/PaintRush/Prefabs/`.

## 4. Shelves (0 dedicated in FactoryKit)
- *None dedicated in `Assets/FactoryKit`.*
- **Plan:** Build clean primitive industrial shelving units (or frame posts + `top.fbx` shelves) under `Assets/PaintRush/Prefabs/`.

## 5. Conveyors (38)
**Belt Conveyors (26):**
- `conveyor.fbx`
- `conveyor-corner.fbx`
- `conveyor-cross.fbx`
- `conveyor-junction-t.fbx`
- `conveyor-long.fbx`
- `conveyor-long-part-end.fbx`
- `conveyor-long-part-middle.fbx`
- `conveyor-long-sides.fbx`
- `conveyor-long-sides-part-end.fbx`
- `conveyor-long-sides-part-middle.fbx`
- `conveyor-long-stripe.fbx`
- `conveyor-long-stripe-sides.fbx`
- `conveyor-long-stripe-sides-part-end.fbx`
- `conveyor-long-stripe-sides-part-middle.fbx`
- `conveyor-sides.fbx`
- `conveyor-sides-cross.fbx`
- `conveyor-sides-junction-t.fbx`
- `conveyor-stripe.fbx`
- `conveyor-stripe-corner.fbx`
- `conveyor-stripe-cross.fbx`
- `conveyor-stripe-junction-t.fbx`
- `conveyor-stripe-part-end.fbx`
- `conveyor-stripe-part-middle.fbx`
- `conveyor-stripe-sides.fbx`
- `conveyor-stripe-sides-cross.fbx`
- `conveyor-stripe-sides-junction-t.fbx`

**Roller / Bar Conveyors (12):**
- `conveyor-bars.fbx`
- `conveyor-bars-fence.fbx`
- `conveyor-bars-fence-slope.fbx`
- `conveyor-bars-high.fbx`
- `conveyor-bars-high-slope.fbx`
- `conveyor-bars-sides.fbx`
- `conveyor-bars-stripe.fbx`
- `conveyor-bars-stripe-fence.fbx`
- `conveyor-bars-stripe-fence-slope.fbx`
- `conveyor-bars-stripe-high.fbx`
- `conveyor-bars-stripe-high-slope.fbx`
- `conveyor-bars-stripe-side.fbx`

## 6. Machines & Mechanical Assemblies (31)
**Machine Housings (7):**
- `machine.fbx`
- `machine-bed.fbx`
- `machine-connection-hole.fbx`
- `machine-connection-pipe.fbx`
- `machine-fortified.fbx`
- `machine-window.fbx`
- `machine-window-bar.fbx`

**Hoppers & Scanners (6):**
- `hopper-high-round.fbx`
- `hopper-high-square.fbx`
- `hopper-round.fbx`
- `hopper-square.fbx`
- `scanner-high.fbx`
- `scanner-low.fbx`

**Cranes, Pistons & Cogs (12):**
- `crane.fbx`
- `crane-lift.fbx`
- `crane-magnet.fbx`
- `piston-round.fbx`
- `piston-square.fbx`
- `piston-thin-round.fbx`
- `piston-thin-square.fbx`
- `cog-a.fbx`
- `cog-b.fbx`
- `cog-c.fbx`
- `cog-d.fbx`
- `cog-e.fbx`

**Controls, Levers & Floor Buttons (6):**
- `button-floor-round.fbx`
- `button-floor-round-small.fbx`
- `button-floor-square.fbx`
- `button-floor-square-small.fbx`
- `lever-double.fbx`
- `lever-single.fbx`

## 7. Robot Arms (2)
- `robot-arm-a.fbx`
- `robot-arm-b.fbx`

## 8. Pipes (18)
**Metal Pipes (9):**
- `pipe-large.fbx`
- `pipe-large-bend.fbx`
- `pipe-large-bump.fbx`
- `pipe-large-cross.fbx`
- `pipe-large-curve.fbx`
- `pipe-large-junction.fbx`
- `pipe-large-long.fbx`
- `pipe-large-side.fbx`
- `pipe-large-valve.fbx`

**Glass Pipes (9):**
- `pipe-glass-large.fbx`
- `pipe-glass-large-bend.fbx`
- `pipe-glass-large-bump.fbx`
- `pipe-glass-large-cross.fbx`
- `pipe-glass-large-curve.fbx`
- `pipe-glass-large-junction.fbx`
- `pipe-glass-large-long.fbx`
- `pipe-glass-large-side.fbx`
- `pipe-glass-large-valve.fbx`

## 9. Tanks (0 dedicated in FactoryKit)
- *None dedicated in `Assets/FactoryKit`.* (`hopper-high-round.fbx` and `pipe-glass-large-long.fbx` can act as vertical/process vessels.)
- **Plan:** Build clean primitive/composite cylindrical industrial storage tanks (with support legs, bands, and gauge pipes) under `Assets/PaintRush/Prefabs/`.

## 10. Railings (0 standalone in FactoryKit)
- *No standalone railing prefab in `Assets/FactoryKit`.* (`catwalk-*` and `conveyor-bars-fence*` include integrated side rails.)
- **Plan:** Build clean primitive modular safety railings (posts + horizontal bars) under `Assets/PaintRush/Prefabs/`.

## 11. Catwalks & Stairs (6)
**Catwalks (4):**
- `catwalk-corner.fbx`
- `catwalk-cross.fbx`
- `catwalk-junction.fbx`
- `catwalk-straight.fbx`

**Stairs (2):**
- `catwalk-stairs.fbx`
- `catwalk-stairs-loop.fbx`

## 12. Pillars / Structural Frames (8)
- `structure-high.fbx`
- `structure-medium.fbx`
- `structure-short.fbx`
- `structure-tall.fbx`
- `structure-yellow-high.fbx`
- `structure-yellow-medium.fbx`
- `structure-yellow-short.fbx`
- `structure-yellow-tall.fbx`

## 13. Lamps (0 in FactoryKit)
- *None in `Assets/FactoryKit`.*
- **Plan:** Build clean primitive hanging/ceiling/wall industrial lamp fixtures with emissive lens surfaces and URP Spot/Point lights.

## 14. Signs, Screens & Floor Indicators (18)
**Warning Signs (2):**
- `warning-orange.fbx`
- `warning-traffic.fbx`

**Screens & Control Panels (8):**
- `screen-flat.fbx`
- `screen-hanging-small.fbx`
- `screen-hanging-wide.fbx`
- `screen-panel-flat.fbx`
- `screen-panel-small.fbx`
- `screen-panel-wide.fbx`
- `screen-small.fbx`
- `screen-wide.fbx`

**Arrows & Floor Indicators (8):**
- `arrow.fbx`
- `arrow-basic.fbx`
- `arrow-basic-rounded.fbx`
- `arrow-rounded.fbx`
- `indicator-special-area.fbx`
- `indicator-special-arrow.fbx`
- `indicator-special-cross.fbx`
- `indicator-special-lines.fbx`

## 15. Cones (1)
- `cone.fbx`

## 16. Cables (0 in FactoryKit)
- *None in `Assets/FactoryKit`.*
- **Plan:** Build clean primitive segmented cable bundles / floor conduits under `Assets/PaintRush/Prefabs/`.

## 17. Doors (4)
- `door.fbx`
- `door-wide-closed.fbx`
- `door-wide-half.fbx`
- `door-wide-open.fbx`

## 18. Walls & Structural Wall Modules (7)
- `structure-wall.fbx`
- `structure-corner-inner.fbx`
- `structure-corner-outer.fbx`
- `structure-doorway.fbx`
- `structure-doorway-wide.fbx`
- `structure-window.fbx`
- `structure-window-wide.fbx`

## 19. Floors & Roof/Platform Tops (5)
- `floor.fbx`
- `floor-large.fbx`
- `top.fbx`
- `top-large.fbx`
- `top-large-checkerboard.fbx`

## 20. Misc (1)
- `oopi.fbx`
