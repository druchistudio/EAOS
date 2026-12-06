# Semantic color dictionary

Semantic colors are references. A value may point at a palette shade, white, black, a hex color, or another semantic ref. Light and Dark each have their own mapping.

Base pairs: primary, secondary, accent, surface, and background, each with a foreground. Status groups: success, warning, error, and info, each with background, foreground, and border. Additional contract keys: muted background and foreground, border, subtle border, ring, disabled foreground, placeholder foreground, overlay, and selection background and foreground.

The Theme Builder edits these keys. It does not add semantic tokens that the contract does not already define, and it does not rewrite the protected dictionary literals.
