# Ptarmigan 0.1.1 for Rhino 9

Review a bill of materials before placing it, match views across layout details, and resize parts by a precise amount. This Rhino 9 build includes 28 commands, five more than the last tagged Rhino 8 beta.

## Bill of materials

With `BOM`, choose selected blocks, blocks on the BOM layer, or all blocks in the model. Include nested parts when you need a breakdown of an assembly.

- Sort the preview by part number or quantity, spot missing descriptions, and exclude rows. Item numbers update as you filter.
- Set the title and text height, then place the table in model space or on a layout. The grouped text and grid lines stay editable in Rhino. Columns fit their contents and long descriptions wrap.
- Export the reviewed rows to CSV. Descriptions containing commas or quotation marks stay in one field.

This update also fixes a Rhino 9 Script Editor error that could prevent the BOM review dialog from opening.

## Five new commands

| Command | What you can do |
| --- | --- |
| `CopyViewFromDetail` | Pick a reference detail and copy its camera position, target, and scale to other details. |
| `ZoomExtentInDetail` | Fit the view in selected details and optionally round to an architectural scale. |
| `HideInAllDetails` | Hide selected objects across all layout details while keeping them visible in model space. |
| `DetailNumber` | Number selected text objects in selection order. Each number is stored under the user text key `DETAIL#`. |
| `Scale1DIncrement` | Pick a base point and direction, then enter a length or an increment. Choose 1D to change one dimension or 3D to scale proportionally. |

## Version comparison

Compared with the Rhino 8 tag `ptarmigan-0.1.9548-beta+23941-rh8-any`. All 23 command names from that beta are present in the Rhino 9 project.
