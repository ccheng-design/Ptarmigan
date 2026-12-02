
#! python3

import rhinoscriptsyntax as rs
import scriptcontext as sc
import math

import System
import System.Collections.Generic
import Rhino

def ResetPageViews():


    doc = Rhino.RhinoDoc.ActiveDoc
    #rs.ZoomExtents(all=True)

    pageViews = sc.doc.Views.GetPageViews()

    for page in pageViews:
        doc.Views.ActiveView=page


        height = page.PageHeight
        width = page.PageWidth
        print(height)

        #Creates rectangle
        plane = rs.WorldXYPlane()
        bb=rs.AddRectangle(plane,width,height)
        rs.SelectObjects(bb)
        rs.ZoomSelected()
        rs.DeleteObjects(bb)

        page.Redraw()

if __name__ == "__main__":
    ResetPageViews()