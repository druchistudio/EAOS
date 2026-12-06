# Typography role catalogue

Typography Scale and Layout Typography are separate.

The scale is one number from 0.6 to 3.0, step 0.1, default 1.0. It changes typography size only. It does not change spacing, control height, icons, borders, radii, or shell geometry. It is applied through typography variables, not root font size, zoom, or transforms. A stored legacy scale that is not on the step, including 0.95, is preserved and reported. It is not silently rounded.

Layout roles include the ten shell and content roles: application name, page header, page description, section header, section description, panel title, primary content, secondary content, card title, and card description. The contract also defines navigation, navigation group, breadcrumb, tab, button, form label, input, placeholder, helper, table header, table cell, badge, caption, footer status, and tooltip roles. Each role stores font family, size key, weight, line height, letter spacing, text transform, and italic.

Button is the element that consumes a role today (`button-text`). The other roles are editable and validated. They are not yet mapped onto every element.
