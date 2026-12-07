import csv
import math
import textwrap
from collections import Counter
from itertools import accumulate

import Eto.Drawing as drawing
import Eto.Forms as forms
import Rhino
import rhinoscriptsyntax as rs
import scriptcontext as sc
from System import Array, Guid, String
from System.Collections.Generic import List


HEADERS = ("ITEM", "PART NO", "DESCRIPTION", "QTY")
MISSING_DESCRIPTION = "Missing description"


def source_objects():
    source = rs.GetString(
        "Choose blocks to count", "BOMLayer", ("Selected", "BOMLayer", "AllBlocks")
    )
    if source == "Selected":
        return rs.GetObjects("Select block instances", rs.filter.instance, preselect=True)
    if source == "BOMLayer":
        if not rs.IsLayer("BOM"):
            print("The BOM layer does not exist.")
            return None
        return rs.ObjectsByLayer("BOM") or []
    if source == "AllBlocks":
        return rs.ObjectsByType(rs.filter.instance) or []
    return None


def count_parts(object_ids):
    placed = Counter()
    nested = Counter()
    definitions = {}

    def count_instance(obj, totals, ancestors):
        definition = obj.InstanceDefinition
        if definition is None or definition.Id in ancestors:
            return
        key = definition.Id
        definitions[key] = definition
        totals[key] += 1
        for member in definition.GetObjects() or ():
            if isinstance(member, Rhino.DocObjects.InstanceObject):
                count_instance(member, nested, ancestors | {key})

    for object_id in object_ids:
        obj = sc.doc.Objects.FindId(object_id)
        if isinstance(obj, Rhino.DocObjects.InstanceObject) and not obj.Attributes.IsInstanceDefinitionObject:
            count_instance(obj, placed, set())
    return placed, nested, definitions


def control(control_type, **properties):
    widget = control_type()
    for name, value in properties.items():
        setattr(widget, name, value)
    return widget


class BomReview:
    def __init__(self, placed, nested, definitions):
        self.dialog = forms.Dialog[bool]()
        self.dialog.Title = "Review Bill of Materials"
        self.dialog.ClientSize = drawing.Size(760, 500)
        self.placed = placed
        self.nested = nested
        self.definitions = definitions
        self.excluded = set()
        self.rows = []

        self.title_input = control(forms.TextBox, Text="Bill of Materials")
        self.height_input = control(forms.TextBox, Text="0.1")
        self.sort = forms.DropDown()
        self.sort.DataStore = Array[String](["Part number (A–Z)", "Quantity (highest first)"])
        self.sort.SelectedIndex = 0
        self.include_nested = control(forms.CheckBox, Text="Include nested parts", Checked=False)
        self.include_nested.Enabled = bool(nested)
        self.export = control(forms.CheckBox, Text="Export CSV after placement", Checked=False)
        self.summary = forms.Label()
        self.error = forms.Label()
        self.preview = forms.Scrollable()
        self.dialog.DefaultButton = control(forms.Button, Text="Place table")
        self.dialog.AbortButton = control(forms.Button, Text="Cancel")

        layout = forms.DynamicLayout()
        layout.Padding = drawing.Padding(12)
        layout.Spacing = drawing.Size(8, 6)
        layout.AddSeparateRow(
            control(forms.Label, Text='Table title'), self.title_input,
            control(forms.Label, Text='Text height'), self.height_input
        )
        layout.AddSeparateRow(control(forms.Label, Text="Sort by"), self.sort, self.include_nested, None)
        layout.AddRow(self.summary)
        layout.Add(self.preview, True, True)
        layout.AddRow(self.error)
        layout.AddSeparateRow(self.export, None, self.dialog.AbortButton, self.dialog.DefaultButton)
        self.dialog.Content = layout

        self.sort.SelectedIndexChanged += self.refresh
        self.include_nested.CheckedChanged += self.refresh
        self.dialog.DefaultButton.Click += self.accept
        self.dialog.AbortButton.Click += self.cancel
        self.refresh()

    def refresh(self, sender=None, event=None):
        totals = self.placed + self.nested if self.include_nested.Checked else self.placed
        parts = sorted(totals, key=lambda key: self.definitions[key].Name.casefold())
        if self.sort.SelectedIndex == 1:
            parts.sort(key=lambda key: -totals[key])
        self.parts = [
            (key, self.definitions[key].Name,
             (self.definitions[key].Description or "").strip(), totals[key])
            for key in parts
        ]

        table = forms.DynamicLayout()
        table.Padding = drawing.Padding(6)
        table.Spacing = drawing.Size(8, 4)
        table.AddRow(*(control(forms.Label, Text=label) for label in ("Include",) + HEADERS))
        self.item_labels = {}
        for key, name, description, quantity in self.parts:
            include = control(forms.CheckBox, Checked=key not in self.excluded)
            include.CheckedChanged += self.toggle_part(key)
            item = forms.Label()
            self.item_labels[key] = item
            description_label = control(forms.Label, 
                Text=textwrap.fill(description or MISSING_DESCRIPTION, width=46)
            )
            table.AddRow(include, item, control(forms.Label, Text=name), description_label,
                         control(forms.Label, Text=str(quantity)))
        table.AddRow(None)
        self.preview.Content = table
        self.update_rows()

    def toggle_part(self, key):
        def on_change(sender, event):
            if sender.Checked:
                self.excluded.discard(key)
            else:
                self.excluded.add(key)
            self.update_rows()
        return on_change

    def update_rows(self):
        self.rows = []
        for key, name, description, quantity in self.parts:
            if key in self.excluded:
                self.item_labels[key].Text = ""
                continue
            item = len(self.rows) + 1
            self.item_labels[key].Text = str(item)
            self.rows.append((item, name, description, quantity))
        quantity = sum(row[3] for row in self.rows)
        missing = sum(not row[2] for row in self.rows)
        self.summary.Text = "{} of {} parts included · {} instances · {} missing descriptions".format(
            len(self.rows), len(self.parts), quantity, missing
        )
        self.dialog.DefaultButton.Enabled = bool(self.rows)

    def accept(self, sender, event):
        try:
            height = float(self.height_input.Text.strip())
        except ValueError:
            height = 0
        if not math.isfinite(height) or height <= 0:
            self.error.Text = "Enter a positive text height in document units."
            return
        self.text_height = height
        self.table_title = self.title_input.Text.strip() or "Bill of Materials"
        self.dialog.Close(True)

    def cancel(self, sender, event):
        self.dialog.Close(False)


def build_table(rows, title, height, plane):
    style = sc.doc.DimStyles.Current
    padding = height * 0.65
    geometry = Rhino.Geometry
    flat = geometry.Plane.WorldXY

    def text_cell(value, text_height):
        text = geometry.TextEntity.Create(value, flat, style, False, 0.0, 0.0)
        if text is None:
            raise RuntimeError("Rhino could not create a table label.")
        text.DimensionScale = 1.0
        text.TextHeight = text_height
        bounds = text.GetBoundingBox(True)
        if not bounds.IsValid:
            raise RuntimeError("Rhino could not measure a table label.")
        return text, bounds

    values = [HEADERS]
    for item, name, description, quantity in rows:
        wrapped = textwrap.fill(" ".join((description or "—").split()), width=46)
        values.append((str(item), name, wrapped, str(quantity)))

    cells = [[text_cell(value, height) for value in row] for row in values]
    title_text, title_box = text_cell(title, height * 1.2)
    widths = [
        max(box.Max.X - box.Min.X for _, box in column) + 2 * padding
        for column in zip(*cells)
    ]
    title_width = title_box.Max.X - title_box.Min.X
    widths[2] += max(0, title_width + 2 * padding - sum(widths))
    edges = [0.0] + list(accumulate(widths))
    title_height = max(height * 1.2, title_box.Max.Y - title_box.Min.Y) + 2 * padding
    bottom = title_height
    row_edges = [0.0, bottom]
    texts = []

    def place(text, box, x, center_y):
        text.Plane = geometry.Plane(
            plane.PointAt(x - box.Min.X, center_y - (box.Min.Y + box.Max.Y) / 2),
            plane.XAxis, plane.YAxis
        )
        texts.append(text)

    place(title_text, title_box, (edges[-1] - title_width) / 2, -title_height / 2)
    for row in cells:
        row_height = max(height, max(box.Max.Y - box.Min.Y for _, box in row))
        row_height += 2 * padding
        for index, (text, box) in enumerate(row):
            x = edges[index] + padding
            if index in (0, 3):
                x = (edges[index] + edges[index + 1] - (box.Max.X - box.Min.X)) / 2
            place(text, box, x, -bottom - row_height / 2)
        bottom += row_height
        row_edges.append(bottom)

    lines = [
        geometry.Line(plane.PointAt(0, -y), plane.PointAt(edges[-1], -y))
        for y in row_edges
    ]
    for index, x in enumerate(edges):
        top = 0 if index in (0, len(edges) - 1) else title_height
        lines.append(geometry.Line(plane.PointAt(x, -top), plane.PointAt(x, -bottom)))
    return texts, lines


def place_table(rows, title, height):
    point = rs.GetPoint("Pick the upper-left corner of the BOM table")
    if point is None:
        return False

    view = sc.doc.Views.ActiveView
    viewport = view.ActiveViewport
    on_page = isinstance(view, Rhino.Display.RhinoPageView) and viewport.Id == view.MainViewport.Id
    orientation = Rhino.Geometry.Plane.WorldXY if on_page else viewport.ConstructionPlane()
    plane = Rhino.Geometry.Plane(rs.coerce3dpoint(point), orientation.XAxis, orientation.YAxis)
    attributes = sc.doc.CreateDefaultAttributes()
    if on_page:
        attributes.Space = Rhino.DocObjects.ActiveSpace.PageSpace
        attributes.ViewportId = view.MainViewport.Id

    texts, lines = build_table(rows, title, height, plane)
    objects = sc.doc.Objects
    added = List[Guid]()
    try:
        for items, add in ((texts, objects.AddText), (lines, objects.AddLine)):
            for item in items:
                object_id = add(item, attributes)
                if object_id == Guid.Empty:
                    raise RuntimeError("Rhino could not add a BOM table object.")
                added.Add(object_id)
        if sc.doc.Groups.Add(added) < 0:
            raise RuntimeError("Rhino could not group the BOM table.")
    except Exception:
        for object_id in added:
            objects.Delete(object_id, True)
        raise
    finally:
        sc.doc.Views.Redraw()
    return True


def BOM():
    object_ids = source_objects()
    if object_ids is None:
        return
    placed, nested, definitions = count_parts(object_ids)
    if not placed:
        print("No block instances were found in the chosen source.")
        return

    review = BomReview(placed, nested, definitions)
    parent = Rhino.UI.RhinoEtoApp.MainWindowForDocument(sc.doc)
    if not review.dialog.ShowModal(parent):
        return
    try:
        if not place_table(review.rows, review.table_title, review.text_height):
            return
    except RuntimeError as error:
        print("BOM table could not be placed: {}".format(error))
        return

    if review.export.Checked:
        path = rs.SaveFileName("Save BOM CSV", "CSV files (*.csv)|*.csv||")
        if path:
            try:
                with open(path, "w", encoding="utf-8-sig", newline="") as output:
                    writer = csv.writer(output)
                    writer.writerow(HEADERS)
                    writer.writerows(review.rows)
                print("BOM CSV saved to {}".format(path))
            except OSError as error:
                print("The BOM table was placed. CSV export failed: {}".format(error))


if __name__ == "__main__":
    BOM()
