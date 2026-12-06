#r "pip: numpy>=2.5.5"

#! python3

import rhinoscriptsyntax as rs
import scriptcontext as sc
import math

import System
import System.Collections.Generic
import Rhino
import numpy as np

#only works for rhino 8, waiting for rhino 9 to fix

def HideInAllDetails():

  objs=rs.GetObject("Select Object to Hide")
  if objs is None:
    return

  rh_obj = sc.doc.Objects.FindId(objs)
  

  pageview = sc.doc.Views.GetPageViews()
  pagenames = []

  details = []
  pageGuid = []
  pagenum = []
  pagenames = []


  for page in pageview:
    names = page.PageName
    pagenum.append(page.PageNumber)
    pageid = page.GetDetailViews()
    pageGuid.append(pageid)

    Id = page.ActiveViewportID

    for detail in pageid:
        detailList = detail.Document
        details.append(detailList)
    
    pagenames.append((names,False))
    #details.append(detailObjs)


  checkboxResult = rs.CheckListBox(pagenames,"Layout Names")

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

  for i in indices:
    p = pageview[i]
    isolDet = p.GetDetailViews()
    for i in isolDet:
      attributes = rh_obj.Attributes

      attributes.AddHideInDetailOverride(i.Id)
      rh_obj.CommitChanges()

        


  sc.doc.Views.Redraw()





if __name__ =="__main__":
    HideInAllDetails()

