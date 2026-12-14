**Italiano** · [English](JSON-model)

# Il modello JSON

Il modello è un **albero di forme** in JSON, nello stile di OpenSCAD. È quello che l'assistente scrive e che si vede (e si modifica) nella scheda **Modello (JSON)**.

- unità: **millimetri**; **Z** verso l'alto
- il piano di stampa è **z = 0**, centrato sull'origine; il davanti è verso −Y
- ogni nodo è un oggetto con `"type"`

```json
{ "type": "difference", "children": [
    { "type": "cylinder", "d": 60, "h": 80 },
    { "type": "cylinder", "d": 56, "h": 80, "translate": [0, 0, 3] } ] }
```
*Un bicchiere Ø60 × 80 mm con pareti da 2 mm e fondo da 3 mm.*

## Forme
| Tipo | Parametri | Note |
|---|---|---|
| `cube` | `size` [x,y,z] o numero, `center` | angolo nell'origine, o centrato |
| `rounded_box` | `size`, `r`, `center` | spigoli **verticali** arrotondati: sopra e sotto piatti, ottimo da stampare |
| `rounded_cube` | `size`, `r`, `center` | **tutti** gli spigoli arrotondati |
| `cylinder` | `h`, `r` o `d`, `r1`/`r2` (o `d1`/`d2`), `center`, `fn` | base a z = 0; cono con `r2: 0`; prisma con `fn` (6 = esagono) |
| `sphere` | `r` o `d` | centrata nell'origine |
| `torus` | `R` (anello), `r` (tubo) | nel piano XY |
| `linear_extrude` | `points` [[x,y],...], `height`, `top_scale`, `center` | poligono semplice (anche concavo) alzato da z = 0; `top_scale` stringe la faccia sopra (0 = piramide) |
| `rotate_extrude` | `points` [[r,z],...], `angle` | profilo fatto ruotare attorno a Z: vasi, manopole, anelli |
| `text` | `text`, `size`, `height`, `font`, `bold`, `italic`, `halign`, `valign` | testo con un font di Windows; `size` = altezza delle maiuscole in mm; `\n` per andare a capo |

## Gruppi
| Tipo | Parametri | Cosa fa |
|---|---|---|
| `union` (o `group`) | `children` | unisce |
| `difference` | `children` | il primo meno tutti gli altri |
| `intersection` | `children` | solo la parte comune |
| `hull` | `children` | inviluppo convesso: la forma più piccola che li avvolge tutti, come una pellicola tesa |
| `linear_array` | `count`, `step` [dx,dy,dz], `children` | copie in fila |
| `polar_array` | `count`, `angle`, `children` | copie in cerchio attorno a Z |
| `translate` / `rotate` / `scale` / `mirror` | `v`, `children` | come in OpenSCAD |

## Su ogni nodo
| Chiave | Esempio | Note |
|---|---|---|
| `translate` | `[0, 0, 5]` | sposta |
| `rotate` | `[90, 0, 0]` | gradi, prima X poi Y poi Z |
| `scale` | `[1, 1, 2]` o `2` | |
| `mirror` | `[1, 0, 0]` | specchia rispetto al piano con quella normale |
| `fn` | `64` | lati dei cerchi, vale anche per i figli; di solito automatico (~0,8 mm per lato) |
| `name` | `"foro"` | etichetta, compare nei messaggi d'errore |

Ordine delle trasformazioni: mirror, scale, rotate, translate.

## Esempi
Piastra con angoli arrotondati fatta con `hull`:
```json
{ "type": "hull", "children": [
    { "type": "cylinder", "r": 5, "h": 3, "translate": [0, 0, 0] },
    { "type": "cylinder", "r": 5, "h": 3, "translate": [30, 0, 0] },
    { "type": "cylinder", "r": 5, "h": 3, "translate": [0, 20, 0] },
    { "type": "cylinder", "r": 5, "h": 3, "translate": [30, 20, 0] } ] }
```

Scritta incisa di 0,8 mm su una piastra spessa 4:
```json
{ "type": "difference", "children": [
    { "type": "rounded_box", "size": [90, 30, 4], "r": 4, "center": true, "translate": [0, 0, 2] },
    { "type": "text", "text": "CIAO", "size": 10, "height": 2, "bold": true,
      "halign": "center", "valign": "center", "translate": [0, 0, 3.2] } ] }
```

Dieci fori in fila:
```json
{ "type": "linear_array", "count": 10, "step": [10, 0, 0], "children": [
    { "type": "cylinder", "d": 3.4, "h": 5, "translate": [5, 15, -1] } ] }
```

## Consigli
- Quando un taglio deve attraversare una faccia, fai il pezzo che taglia un po' più lungo (0,1–1 mm): non resta una pellicola sottilissima.
- Le **differenze** e le **intersezioni** con molte superfici curve sono le operazioni più pesanti: se il modello è lento, abbassa `fn`.
- Un file `.json` con solo il modello si apre anche con **Apri...**.

## Il progetto `.c3d`
```json
{ "app": "Corbol3D", "version": 1, "name": "targhetta",
  "model": { ... },
  "print": { "material": "PLA", "layer_height": 0.16, "walls": 3, "infill": 20, "infill_pattern": "gyroid",
             "speed": "normal", "supports": false, "brim": false, "orientation": "...", "notes": "..." } }
```
