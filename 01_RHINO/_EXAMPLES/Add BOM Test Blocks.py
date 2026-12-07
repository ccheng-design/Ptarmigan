"""Insert a small set of BOM test blocks into the active Rhino model."""

import uuid

import Rhino
import rhinoscriptsyntax as rs
import scriptcontext as sc


def add_test_blocks():
    anchor = rs.GetPoint("Pick an open spot for the BOM test blocks")
    if anchor is None:
        return

    doc = sc.doc
    geometry = Rhino.Geometry
    layer_index = doc.Layers.FindByFullPath("BOM", -1)
    if layer_index < 0:
        layer = Rhino.DocObjects.Layer()
        layer.Name = "BOM"
        layer_index = doc.Layers.Add(layer)
        if layer_index < 0:
            raise RuntimeError("Could not create the BOM layer.")

    prefix = "BOM-Test-" + uuid.uuid4().hex[:6]
    axis = geometry.Vector3d.ZAxis
    origin = geometry.Point3d.Origin
    plane = geometry.Plane(origin, axis)
    plate = geometry.BoundingBox(origin, geometry.Point3d(14, 9, 2)).ToBrep()
    spacer = geometry.Cylinder(geometry.Circle(plane, 3), 7).ToBrep(True, True)
    shim = geometry.BoundingBox(origin, geometry.Point3d(9, 7, 1)).ToBrep()

    attributes = doc.CreateDefaultAttributes()
    attributes.LayerIndex = layer_index
    parts = (
        ("Plate", 'Base plate, 14 x 9', plate, 3),
        ("Spacer", 'Round spacer, 6 diameter', spacer, 2),
        ("Shim", "", shim, 1),
    )
    for row, (name, description, shape, quantity) in enumerate(parts):
        definition = doc.InstanceDefinitions.Add(
            "{}-{}".format(prefix, name), description, origin, shape, attributes
        )
        if definition < 0:
            raise RuntimeError("Could not create the {} block.".format(name))
        for column in range(quantity):
            translation = geometry.Transform.Translation(
                anchor.X + column * 20, anchor.Y - row * 16, anchor.Z
            )
            object_id = doc.Objects.AddInstanceObject(definition, translation, attributes)
            if object_id == System.Guid.Empty:
                raise RuntimeError("Could not insert the {} block.".format(name))

    doc.Views.Redraw()
    print("BOM test blocks added on the BOM layer: Plate ×3, Spacer ×2, Shim ×1.")


if __name__ == "__main__":
    import System
    add_test_blocks()
