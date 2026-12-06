# Palette generation

Five palettes exist: primary, secondary, accent, neutral, and custom. Custom has a display name that can be renamed. Each palette has shades 50, 100, 200, 300, 400, 500, 600, 700, 800, and 900. White and black are utility colors, not a sixth palette.

`generateShadeFamily` builds one family from a base color. Shade 500 is the base. Shades 50–400 mix toward white. Shades 600–900 mix toward black. The generator changes only the palette being edited.

`applyShadeFamily` keeps shades marked Keep shade unless Overwrite kept shades is selected. Re-generate Brand Colors shows the proposed family first. Apply writes that proposal. Nothing is applied by generating the preview alone.
