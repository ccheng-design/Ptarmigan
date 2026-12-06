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
  rh_obj = sc.doc.Objects.FindId(objs)

  pageview = sc.doc.Views.GetPageViews()

  pagenames = []

  details = []
  pageGuid = []

  for page in pageview:
      names = page.PageName
      pageid = page.GetDetailViews()
      pageGuid.append(pageid)

      Id = page.ActiveViewportID

      for detail in pageid:
          detailList = detail.Document
          details.append(detailList)
      
      pagenames.append((names,False))
      #details.append(detailObjs)
  print(len(pageGuid))
  print(len(details))


  checkboxResult = rs.CheckListBox(pagenames,"Layout Names")

  vertical_flip = np.flip(checkboxResult, axis=0)

  booltoggles = []
  for row in vertical_flip:
    booltoggles.append(row[1])


  indices = []

  for i in range(len(vertical_flip)):
      if vertical_flip[i][1] == 'True':
          indices.append(i)

  print(indices)

  for i in indices:
    p = pageGuid[i]

        
    for i in p:
      attributes = rh_obj.Attributes

      attributes.AddHideInDetailOverride(i.Id)
      rh_obj.CommitChanges()

  sc.doc.Views.Redraw()





if __name__ =="__main__":
    HideInAllDetails()

