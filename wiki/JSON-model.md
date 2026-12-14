[Italiano](Modello-JSON) · **English**

# The JSON model

The model is a **tree of shapes** in JSON, in the style of OpenSCAD. It is what the assistant writes and what you see (and can edit) in the **Model (JSON)** tab.

- units: **millimetres**; **Z** points up
- the build plate is **z = 0**, centred on the origin; the front is towards −Y
- every node is an object with `"type"`

```json
{ "type": "difference", "children": [
    { "type": "cylinder", "d": 60, "h": 80 },
    { "type": "cylinder", "d": 56, "h": 80, "translate": [0, 0, 3] } ] }
```
*A Ø60 × 80 mm cup with 2 mm walls and a 3 mm bottom.*

## Shapes
| Type | Parameters | Notes |
|---|---|---|
| `cube` | `size` [x,y,z] or number, `center` | corner at the origin, or centred |
| `rounded_box` | `size`, `r`, `center` | **vertical** edges rounded: flat top and bottom, great for printing |
| `rounded_cube` | `size`, `r`, `center` | **all** edges rounded |
| `cylinder` | `h`, `r` or `d`, `r1`/`r2` (or `d1`/`d2`), `center`, `fn` | base at z = 0; cone with `r2: 0`; prism with `fn` (6 = hexagon) |
| `sphere` | `r` or `d` | centred on the origin |
| `torus` | `R` (ring), `r` (tube) | in the XY plane |
| `linear_extrude` | `points` [[x,y],...], `height`, `top_scale`, `center` | simple polygon (concave too) raised from z = 0; `top_scale` shrinks the top face (0 = pyramid) |
| `rotate_extrude` | `points` [[r,z],...], `angle` | profile revolved around Z: vases, knobs, rings |
| `text` | `text`, `size`, `height`, `font`, `bold`, `italic`, `halign`, `valign` | text with a Windows font; `size` = height of capital letters in mm; `\n` for a new line |

## Groups
| Type | Parameters | What it does |
|---|---|---|
| `union` (or `group`) | `children` | joins |
| `difference` | `children` | the first minus all the others |
| `intersection` | `children` | only the common part |
| `hull` | `children` | convex hull: the smallest shape wrapping them all, like stretched film |
| `linear_array` | `count`, `step` [dx,dy,dz], `children` | copies in a row |
| `polar_array` | `count`, `angle`, `children` | copies in a circle around Z |
| `translate` / `rotate` / `scale` / `mirror` | `v`, `children` | as in OpenSCAD |

## On every node
| Key | Example | Notes |
|---|---|---|
| `translate` | `[0, 0, 5]` | moves |
| `rotate` | `[90, 0, 0]` | degrees, X first, then Y, then Z |
| `scale` | `[1, 1, 2]` or `2` | |
| `mirror` | `[1, 0, 0]` | mirrors across the plane with that normal |
| `fn` | `64` | sides of circles, also for the children; usually automatic (~0.8 mm per side) |
| `name` | `"hole"` | label, shown in error messages |

Transform order: mirror, scale, rotate, translate.

## Examples
Plate with rounded corners made with `hull`:
```json
{ "type": "hull", "children": [
    { "type": "cylinder", "r": 5, "h": 3, "translate": [0, 0, 0] },
    { "type": "cylinder", "r": 5, "h": 3, "translate": [30, 0, 0] },
    { "type": "cylinder", "r": 5, "h": 3, "translate": [0, 20, 0] },
    { "type": "cylinder", "r": 5, "h": 3, "translate": [30, 20, 0] } ] }
```

Text engraved 0.8 mm into a 4 mm plate:
```json
{ "type": "difference", "children": [
    { "type": "rounded_box", "size": [90, 30, 4], "r": 4, "center": true, "translate": [0, 0, 2] },
    { "type": "text", "text": "HELLO", "size": 10, "height": 2, "bold": true,
      "halign": "center", "valign": "center", "translate": [0, 0, 3.2] } ] }
```

Ten holes in a row:
```json
{ "type": "linear_array", "count": 10, "step": [10, 0, 0], "children": [
    { "type": "cylinder", "d": 3.4, "h": 5, "translate": [5, 15, -1] } ] }
```

## Tips
- When a cut must go through a face, make the cutter a little longer (0.1–1 mm): no paper-thin skin is left.
- **Differences** and **intersections** with many curved surfaces are the heaviest operations: if the model is slow, lower `fn`.
- A `.json` file with just the model also opens with **Open...**.

## The `.c3d` project
```json
{ "app": "Corbol3D", "version": 1, "name": "name-plate",
  "model": { ... },
  "print": { "material": "PLA", "layer_height": 0.16, "walls": 3, "infill": 20, "infill_pattern": "gyroid",
             "speed": "normal", "supports": false, "brim": false, "orientation": "...", "notes": "..." } }
```
