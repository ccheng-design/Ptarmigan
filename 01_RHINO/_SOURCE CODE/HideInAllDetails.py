
#! python3

import rhinoscriptsyntax as rs
import scriptcontext as sc
import math

import System
import System.Collections.Generic
import Rhino

def HideInAllDetails():

    objs=rs.GetObjects("Select Objects to Hide")
    if objs is None:
      return

    rhino_obj = []
    for objects in objs:
      rh_obj = sc.doc.Objects.FindId(objects)
      rhino_obj.append(rh_obj)


    details=rs.ObjectsByType(32768)

    print(details)

    for detail in details:
        
        
        for i in rhino_obj:

          attributes = i.Attributes

          attributes.AddHideInDetailOverride(detail)
          i.CommitChanges()
          sc.doc.Views.Redraw()

    sc.doc.Views.Redraw()

if __name__ == "__main__":
    HideInAllDetails()

