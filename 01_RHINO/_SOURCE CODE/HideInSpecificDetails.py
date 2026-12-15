#r "pip: numpy>=2.5.5"

#! python3

import rhinoscriptsyntax as rs
import scriptcontext as sc
import math

import System
import System.Collections.Generic
import Rhino
import numpy as np

def HideInAllDetails():

  objs=rs.GetObjects("Select Objects to Hide")
  if objs is None:
    return

  pageview = sc.doc.Views.GetPageViews()
  pagenames = []

  details = []
  pageGuid = []
  pagenum = []
  pagenames = []


  for page in pageview:
    names = page.PageName
    pagenum.append(page.PageNumber)
    pageid = page.GetDetailViews() or []
    pageGuid.append(pageid)

    Id = page.ActiveViewportID

    for detail in pageid:
        detailList = detail.Document
        details.append(detailList)
    
    pagenames.append((names,False))
    #details.append(detailObjs)


  checkboxResult = rs.CheckListBox(pagenames,"Layout Names")

  if checkboxResult is None:
    return

  vertical_flip = [item[1] for item in checkboxResult]

  if sum(vertical_flip) == 0:
    print("No Pages are Selected")
    return



  print(vertical_flip)



  indices = []

  for i in range(len(vertical_flip)):
      if vertical_flip[i] == True:
          indices.append(i)
  print(indices)

  for obj in objs:
    rh_obj = sc.doc.Objects.FindId(obj)
    if rh_obj is None:
      continue

    attributes = rh_obj.Attributes
    for i in indices:
      for detail in pageGuid[i]:
        if Rhino.RhinoApp.ExeVersion >= 9:
          attributes.AddActiveInViewportOverride(detail.Id, False)
        else:
          attributes.AddHideInDetailOverride(detail.Id)

    rh_obj.CommitChanges()

  sc.doc.Views.Redraw()





if __name__ =="__main__":
    HideInAllDetails()

